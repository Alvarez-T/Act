# 05 — Templates: safety, user surface, capabilities

## 1. Safety and feedback (D2)

### 1.1 Run-as (D10, ⚑J22)

The instance stores `RunAs = ActorIdentity` (the creator by default; `ActorKind.Service` when an admin with
`jobs.instances.edit-any` picks a service actor). The generated template adapter checks, **before the body**:

```
IJobRunAsCheck.CheckAsync(runAs, scope, templatePermission)      // Authorization package → IPermissionDirectory
  Holds          → run
  Unavailable    → JobOutcome.Deferred(now + recheck, "run-as directory unavailable")   (offline-safe; not a failure)
  DoesNotHold    → this run fails with jobs.run-as.forbidden (no retry), audit RunAsForbidden, notify the owner — ⚑J22
                   the instance stays active: every later run tries again and notifies again until someone fixes it
                   (grants the permission back or changes RunAs)
  UnknownSubject → same as DoesNotHold
```

No core change: the check runs inside the handler the engine already calls, so conditions stay sync and I/O-free.
**Open (must be verified in YFex.Authorization before D2 is built):** how a background run gets an ambient
`IAuthorizationContext` for `RunAs`, so a template body that dispatches a command (D11) is authorized as that actor.
`IAuthorizationContextFactory.Create(ClaimsPrincipal, …)` needs a principal; there may be no supported way to build one
for a subject without a token. If there is none, that is an additive request to YFex.Authorization, not something Jobs
fakes. **Checked 2026-11-04: there is none.** Worse, inside a background run the built-in accessors return the desktop's
signed-in user, or anonymous on a server. The request is drafted in
`YFex/docs/internal/authorization-consolidation/10-run-as-context.md` (`IActorCallerResolver` over `IRoleDirectory`,
`CallerContext.Enter`, an Audit adapter; ⚑RA1–⚑RA8 open). If accepted, it replaces the `IJobRunAsCheck` sketch above (⚑RA5),
and a run is recorded as actor = `RunAs`, real actor = `job:{template}#{id}` (`ActorKind.Job`), relation `Delegation` (⚑RA2,
matching `Audit 02 §3`).

**Decided 2026-11-04 (user, ⚑RA1–⚑RA8):** RA2–RA7 as recommended. **RA1:** the run-as caller comes from a source chosen when the
instance is created, from those the app allows per placement and the template narrows: **Directory** (`IRoleDirectory.GetRolesAsync`),
**Signed-in user** (a user already connected on the machine; runs only while that session is present) or **Captured at creation** (the
creator authenticates when creating the job; an instance-bound grant kept as an instance secret) — `authorization-consolidation 10 §2.6.`
**RA8:** the actor types move to YFex core (`authorization-consolidation 10 §2.7`) — **built differently:** the user chose a separate package, **YFex.Actors**
(actors ⚑AC1; AC0 + AC1a 2026-11-05, AC1b 2026-11-09). ⚑RA10 (one `ActorKind` numbering) and ⚑RA11 (namespace `YFex.Actors`) are
settled there; ⚑RA9 (grant) stays open. Built in AC1b for this plan: `JobKey` (template + instance id, `jobKey.ToActor(home)`,
⚑AC14) replaces the `JobKeys`/`JobInstanceIds` strings in every contract, and each run already enters its job actor
(`ActorScope.Of(jobKey.ToActor(scope))`, origin = the scheduler's installation, ⚑AC16), so D2b only adds `RunAs` on top as
actor = `RunAs`, real actor = the job, relation `Delegation`.
**D2b order:** (1) actor types — done (YFex.Actors); (2) Authorization: `IActorCallerResolver`, `CallerContext`, the
accessor line, `GetRolesAsync`; (3) Audit adapter; (4) Authentication grant (after ⚑RA9); (5) Jobs D2b: `RunAs` + `RunAsSource` on
instances, the check before the body, `YFex.Jobs.Templates.Cqrs`.

### 1.2 Secrets by reference (D9, ⚑J23)

`SecretRef` (Templates, `readonly record struct`, a validated name) is what parameters hold. Admin screens write the
value with `IJobSecrets.SetAsync(instance, parameterPath, value)`; the name is chosen by Templates
(`jobs/{scope}/{instanceId}/{parameter}`), so a user cannot point a parameter at another job's secret. The body reads it
with `ctx.Secrets().GetTextAsync(p.SmtpPassword)`, and the adapter clears returned buffers after the run. Deleting an
instance deletes its secrets. Audit, history, `IJobCatalog`, logs and `PayloadJson` contain only names. Default
`IJobSecrets` throws "no secret store configured" when a template uses `SecretRef`, failing start-up, not the run.

### 1.3 History and notifications (D8, ⚑J9)

- `IJobInstances.GetHistoryAsync(instance, caller)` filters by owner unless the caller holds `jobs.history.view-all`.
- `[NotifyOn(JobNotify.Failure | DeadLetter | Late)]` — a run-as failure (⚑J22) is a `Failure` with code
  `jobs.run-as.forbidden` and is always notified, even when the template does not list `Failure`. on the template (fluent `.NotifyOn(...)`; the
  instance may narrow it and add recipients). A Templates `IJobObserver` turns outcomes into `JobNotification`
  values and queues them to a bounded channel; a background loop calls `IJobNotifier.NotifyAsync`. Observer callbacks
  stay sync and never block a run; a full channel drops the oldest notification and counts it on the `YFex.Jobs` meter.
- Repeats are limited (⚑J28): first failure at once, the same code at most once per `RepeatAfter` with a count, one
  "recovered" notice.
- Default `IJobNotifier` = no-op. **Delivery is not written in Jobs or in the app** (review O4, 2026-11-04): the bridge
  `YFex.Jobs.Templates.Notifications` implements `IJobNotifier` over `YFex.Notifications` (plan `YFex/docs/internal/notifications`,
  ⚑N1–⚑N12 open), which owns channels, templates, recipients and the outbox. Jobs keeps which outcomes notify and ⚑J28.

### 1.4 Command templates (D11, ⚑J24)

```csharp
// (sketch) YFex.Jobs.Templates.Cqrs — "close the day at 23:30 for each store"
t.CommandTemplate<CloseDay, Unit>("cqrs.close-day", permission: "sales.day.close",
    build: static (in CommandTemplateContext c, CloseDayParameters p) => new CloseDay(c.Scope, p.Register));
// body = IDispatcher.CommandAsync<CloseDay, Unit>(command, ct) under RunAs (05 §1.1): the Cqrs pipeline's own
// authorization, validation and audit apply; a QueueableResult that was queued offline → JobOutcome.Deferred
```

A2 E4 (`[JobCommand<T>]` for system jobs, phase 9) then reuses this adapter instead of building its own.

## 2. The user-configurable surface (D0)

**S5 — what users may change.**

```csharp
// (sketch)
[Job("stock.reorder-suggestions"), Fixed("06:00", TimeZone = "scope")]           // DP7
[JobDisplay("job.stock.reorder.name", Description = "job.stock.reorder.description", Category = "job.category.stock")]
[UserConfigurable(JobSetting.Schedule | JobSetting.Enabled | JobSetting.Window, Permission = "stock.jobs.configure")]
[ScheduleBounds(MinInterval = "01:00:00", Presets = SchedulePresets.Daily | SchedulePresets.Weekly | SchedulePresets.BusinessDays)]
public Task SuggestReorders(JobContext ctx, CancellationToken ct) { … }

// fluent equivalent
.Job(StockJobKeys.SuggestReorders, j => j
    .Display("job.stock.reorder.name", "job.stock.reorder.description", "job.category.stock")
    .UserConfigurable(JobSetting.Schedule | JobSetting.Enabled | JobSetting.Window, permission: "stock.jobs.configure")
    .Bounds(b => b.MinInterval(TimeSpan.FromHours(1)).Presets(SchedulePresets.Daily | SchedulePresets.Weekly | SchedulePresets.BusinessDays)))
```

- `JobSetting` = `Schedule | Enabled | Window | Calendar` — exactly what DP4 `JobSettingsChange` can carry. Timeout,
  retries, concurrency, conditions stay developer settings.
- `[UserConfigurable]`, `[JobDisplay]` and `Presets` are code-only (attribute + fluent), like bounds. `Presets` may
  only tighten.
- **Catalog (⚑J25):** `IJobCatalog.GetAsync(scope, caller)` is built at **run time** from the resolved settings (so fluent
  and configuration are included) and lists every system job with `[UserConfigurable]` and every template: key,
  display keys, category, configurable settings, bounds, allowed presets, effective value with its source and scope,
  parameter manifest (fields, types, required, rules, secret fields). `yfexjobs catalog --out jobs-catalog.json` writes
  the same document for central and admin tooling. The generator emits only the static parts (display keys, parameter
  manifest) as C#.
- **Where changes come from (⚑J25):** the catalog is the read side; every writer goes through the same checked path
  (permission → validation → change policy → write) and is audited with its origin:

  | Origin | Path |
  |---|---|
  | central | definition sets (A2 D6 + DP6), delivered by YFex.Hosting's profile or another `IJobDefinitionSource` |
  | admin UI (later) | `IJobCatalog` + `IJobUserSettings` / `IJobInstances`, in process or over RPC |
  | tray / host CLI | YFex.Hosting's control channel → the same services, as the signed-in local user |

**S6 — presets (⚑J14).** `SchedulePreset` compiles to the existing triggers; nothing new reaches the store.

| Preset | Example | Becomes |
|---|---|---|
| `Every(n, unit)` | every 2 h | Interval |
| `DailyAt(time)` | 06:00 | Fixed |
| `WeeklyOn(days, time)` | Mon, Thu at 07:00 | Cron `0 7 * * 1,4` |
| `BusinessDaysAt(time, holidays?)` | 08:00, holidays skipped | Cron `0 8 * * 1-5` + `CalendarSpec { HolidayCalendar }`, `Skip` |
| `MonthlyOn(day, time)` / `MonthlyLastBusinessDay(time)` | day 5 at 09:00 | Cron `0 9 5 * *` / Cron `0 9 L * *` + holiday calendar, `Previous` (DP9) |

`SchedulePreset.TryRecognize(ScheduleDefinition, CalendarSpec?)` maps a stored schedule back to its preset so the form
reopens on the same choice; a schedule that matches no preset shows as cron (read-only without `jobs.schedule.cron`).
Every edit shows `PreviewAsync` (DP8) — next 5 runs in the scope's zone. "Pause until …" = pause + a resume at a time
(`JobSettingsChange.Enabled = false` with `Until`), audited as one action.

**S7 — per-scope user settings.** A user change is saved at the scope the user chose (tenant, site, installation) and
resolved like A2 D5 (exact scope > parents > unscoped). The catalog shows the scope each value comes from;
`IJobUserSettings.ResetAsync(job, scope, settings)` (DP4) returns a scope to the inherited value. All user changes are
run-time overrides (02 §9 layer 4): inside the code bounds, through the change policy, persisted, audited.

## 3. Capabilities source — `YFex.Jobs.Capabilities` (⚑J29)

Replaces `YFex.Capabilities.Jobs` from `capabilities-design §3A` (renamed 2026-11-04: the bridge lives in this repo, like
`YFex.Jobs.Rules`, because Jobs owns the metadata). Templates and instances are what an AI agent or the universal search acts on
("schedule the nightly backup for store 12", "run the price import now").

**What it contributes** (`ICapabilitySource.Contribute`, read from `YFex.Capabilities/Sources.cs` 2026-11-04 — runs once at
`CompiledCapabilityRegistry.Build`):

| Capability | Per | Side effect | Parameters | Policy key / permission |
|---|---|---|---|---|
| `jobs.template.<key>.create` | each registered template | Mutating + Background | the template's parameter manifest + schedule preset + scope | the template's app-declared permission + Jobs create verb (04 §5) |
| `jobs.instance.run-now` / `.pause` / `.resume` / `.delete` | once (generic) | Mutating + Background (delete: Irreversible) | instance key (`{template}#{id}`) | Jobs verbs (04 §5) |
| `jobs.instance.list` / `.history` | once (generic) | ReadOnly | template (optional), scope | Jobs read verb |
| `jobs.system.<key>.run-now` | each `[UserConfigurable]` system job | Mutating + Background | none | ConfigureSystem verb |

- Display text and description: the template's display name + XML docs, seeded with `SeedResource` / `SeedKeywords`.
- **Instances are not one capability each.** The registry is built once at start; instances are created at run time. The generic
  instance verbs take the key, and the agent finds keys through `jobs.instance.list`. A per-instance capability needs the
  Capabilities overlay registry (`IDynamicCapabilitySource`, asked for by `Composer §16`) — not in this phase.
- Execution goes through the same checked path as the catalog/UI (05 §2): validation, change policy, authorization, audit. The bridge
  adds no new way to change a job.
- AOT: descriptors come from the generator-emitted template manifest; no reflection.

**Acceptance:** every registered template appears as one `create` capability with its parameters and permission; an agent creates an
instance through the capability and it runs like one created from the catalog; a caller without the template permission gets
`Denied`; invalid parameters fail with typed paths; AOT smoke 0 warnings.

**Phase:** D3 — **built 2026-11-04** (the log), before D2b: until run-as exists, an instance an agent creates is owned by the agent's `JobCaller`; D2b's run-as then applies to it like to any instance.

## 4. Boundaries

- No UI in these packages: catalog, contracts, validation and preview only; admin screens are app/YFex.UI work.
- No new trigger kinds: presets compile to Interval/Fixed/Cron + calendars (DP9 adds an exclusion mode, not a trigger).
- Instances from central use DP6 + A2 D6; central governance is Plan B.
- Libraries are not changed for Plan D (ecosystem integration stays A2 phase 10). The run-as context question (05 §1.1) is
  raised with YFex.Authorization, not worked around.

## 5. Phases DP–D3: content and acceptance

| Phase | Content | Acceptance (headline) |
|---|---|---|
| **DP — Engine prerequisites** (`YFex.Jobs`, J-P8b) | DP1–DP11 (04 §3.1, 04 §3.2) | two rows `a#1`, `a#2` of one registered handler run with their own payloads; `Payload<T>()` works in the AOT smoke; `ChangeAsync` of a window at a site + `ResetAsync` returns the tenant value; pause through a denying change policy is refused; a definition set with rows applies all or nothing and removes rows it no longer lists; `TimeZone = "scope"` fires at 06:00 in two zones; preview equals the next real fires (jitter, window, calendar); last business day lands on the previous business day before a holiday; a `local` job runs on each installation under its own scope with an installation-level setting winning over the site; `ctx.Occurrence` is equal on two nodes computing the same fire |
| **D0 — Surface** (JT-P0) | S5 attributes + fluent + `IJobCatalog` + CLI export, S6 presets + `TryRecognize` + preview, S7 per-scope user settings + reset, "pause until" | the catalog lists every configurable job with bounds, presets and value sources; each preset round-trips to the same preset; a site value overrides the tenant and can be reset; a disallowed preset is refused |
| **D1 — Templates** (JT-P1) | D2 templates + instances + generator (typed template keys, adapter, parameter manifest), D7 validation, D4 permissions + `YFex.Jobs.Templates.Authorization`, template versions + missing templates | an admin creates an instance from a template and it runs with its parameters; invalid parameters are refused when saved with typed paths; a user without the template permission gets `Denied`; an incompatible stored instance fails each run and notifies, without stopping the scheduler; AOT smoke 0 warnings |
| **D2a — Secrets and feedback** (JT-P2a) | D9 secrets + `YFex.Jobs.Templates.Cryptography`, D8 history filter + notifier (the log) | no secret appears in payload, logs, audit or catalog; a failure notifies through the app's notifier without delaying the run; repeats limited (⚑J28); one recovered notice |
| **D2b — Run-as** (JT-P2b; waits for the core/Authorization/Audit steps of 05 §1.1 and ⚑RA9) | D10 run-as, D9 secrets + `YFex.Jobs.Templates.Cryptography`, D8 history + notifier, D11 `YFex.Jobs.Templates.Cqrs` | the creator loses the permission and every following run fails with `jobs.run-as.forbidden` and notifies, while the instance stays active; `Unavailable` defers without failing; no secret appears in payload, logs, audit or catalog; a failure notifies through the app's notifier without delaying the run; a command template dispatches through the Cqrs pipeline as the run-as actor |
| **D3 — Capabilities** (JT-P3) | 05 §3 `YFex.Jobs.Capabilities` | see 05 §3 acceptance |
