# 04 — Templates and user-defined jobs (Product D)

Builds on [01-engine.md](01-engine.md) (engine) and [02-extensions.md](02-extensions.md) phases 6–8 (control API,
ownership, bounds on YFex.Validation, change policy, per-scope fan-out, definition sources). Does not need the Hub.
Phase states are in [README](README.md) (J-P8b, JT-P0–JT-P3); names in code blocks are sketches unless 04 §3 says
they were read from code.

What it is: the part of Jobs that people use at run time — admins and operators create and configure jobs from
templates the developer declares, inside limits the developer sets, without writing code or cron.

Order: DP (engine prerequisites in `YFex.Jobs`, J-P8b) → D0 → D1 → D2 (JT-P0–JT-P2b), then J-P9.

## 1. Packages (⚑J5)

Apps that only schedule code (most libraries, the generic host) must not carry templates, a catalog, permission
checks, secrets and notifications. `YFex.Jobs.Templates` adds them on top of the engine; the engine stays small.

| Package | Contents | Depends on |
|---|---|---|
| `YFex.Jobs.Templates` | template contract and generator output, instances (`IJobInstances`), catalog (`IJobCatalog`), user settings (`IJobUserSettings`), schedule presets + preview, seams: `IJobActionAuthorizer`, `IJobRunAsCheck`, `IJobSecrets`, `IJobNotifier`, `IJobScopeTimeZones` | YFex.Jobs (→ YFex core, YFex.Tenancy, YFex.Validation) |
| `YFex.Jobs.Templates.Authorization` | the Jobs verb permissions as a `[PermissionCatalog]`; `IJobActionAuthorizer` over `IAuthorizationContext`; `IJobRunAsCheck` over `IPermissionDirectory` | YFex.Jobs.Templates, YFex.Authorization.Public |
| `YFex.Jobs.Templates.Cryptography` (⚑J23) | `IJobSecrets` over YFex.Cryptography `ISecretStore` | YFex.Jobs.Templates, YFex.Cryptography |
| `YFex.Jobs.Templates.Cqrs` (⚑J24) | `CommandJobTemplate<TCommand, TResult>` — "send this command on a schedule" through `IDispatcher` | YFex.Jobs.Templates, YFex.Cqrs |
| `YFex.Jobs.Capabilities` (05 §3, ⚑J29) | `ICapabilitySource` over `IJobCatalog`: templates and instance verbs as capabilities for search and AI agents | YFex.Jobs.Templates, YFex.Capabilities |

Change from the first draft: **no `YFex.Jobs.Templates.Validation` package.** Since phase 8 (⚑J15) Jobs core already
references YFex.Validation, so template parameter types are `[Validatable]` and are checked by `YFex.Jobs.Templates`
itself. Jobs core still never references YFex.Authorization, YFex.Cryptography, YFex.Cqrs or YFex.Rules.

```
YFex.Jobs.Templates               ──► YFex.Jobs ──► YFex.Validation, YFex.Tenancy, YFex core
YFex.Jobs.Templates.Authorization ──► YFex.Jobs.Templates + YFex.Authorization.Public
YFex.Jobs.Templates.Cryptography  ──► YFex.Jobs.Templates + YFex.Cryptography
YFex.Jobs.Templates.Cqrs          ──► YFex.Jobs.Templates + YFex.Cqrs
YFex.Jobs.Rules (exists)          ──► change policy also sees user rows (ScheduleChange.UserOwned, already built)
```

## 2. Features

| # | Feature | Phase |
|---|---|---|
| S5 | **User-configurable surface** — the author decides what users may change, who and within which limits; `IJobCatalog` lists it | D0 |
| S6 | **Schedule presets** with a next-runs preview (⚑J14) | D0 |
| S7 | **Per-scope user settings** with "reset to inherited" | D0 |
| D2 | **Templates + instances** — template + parameters + trigger + scope, owned `JobOwner.User` | D1 |
| D4 | **Permissions** — Jobs verbs + the template's own permission (⚑J19) | D1 |
| D7 | **Parameter validation** — YFex.Validation when an instance is saved, not at 02:00 | D1 |
| D10 | **Run-as** — a user job runs as its creator (or a service actor); the permission is checked again at **each** run | D2 |
| D9 | **Secrets by reference** — parameters hold `SecretRef`; the value never reaches payload, logs or audit | D2 |
| D8 | **User history and notifications** — owner sees their instances' history; `IJobNotifier` seam (⚑J9) | D2 |
| D11 | **Command templates** — `CommandJobTemplate<TCommand, TResult>` (⚑J24) | D2 |

## 3. What phase 8 gives, and what is missing (read from code 2026-11-03)

Read from `src/YFex.Jobs.Abstractions` and `src/YFex.Jobs`; these names are real.

| Needed by Plan D | Exists | Missing → where it is added |
|---|---|---|
| User-owned rows | `JobOwner.User(createdBy, ScopeIdentity)`, `ScheduleRow.Owner`, `JobSelector.Owner` | nothing creates them → `IJobInstances` (D1) |
| Several instances of one template | `JobRegistry` maps **one key → one factory/descriptor**; the store's unique key is `(JobKey, Scope)` | an instance needs its own key and must resolve to its template's handler → **DP1** |
| Parameters per instance | `ScheduleRow.PayloadJson` / `PayloadTypeName`; `JobContext.PayloadJson`; `JobContext.Payload<T>()` **still unwired** | **DP2** |
| Instance metadata (template, name, run-as, recipients, template version) | none | **DP3** (⚑J20) |
| Change more than the schedule | `IJobControl.OverrideAsync(JobRef, ScheduleDefinition, …)` changes the schedule only; pause/resume skip the change policy | **DP4** |
| Reset a scope to the inherited value | none (phase 8 known gap) | **DP4** |
| Delete a row | `IJobStore` has no delete | **DP5** |
| Bounds check | `JobSettingsProposal` (`[Validatable]`) + `JobSettingViolation` | reuse as is |
| Organization limits + approval | `IJobChangePolicy` → `JobChangeDecision` (Allowed / Warned / NeedsApproval / Denied), `JobChangeApproval`; Rules bridge `ScheduleChange` (`UserOwned` field) | add `JobChangeKind.Create / Edit / Delete / Pause / Resume` (DP4) |
| Instances from central | `IJobDefinitionSource`, `JobDefinitionSet`, `IJobDefinitions.ApplyAsync` (all-or-nothing, `UpsertSchedulesAsync`) | a set cannot carry instances → **DP6** |
| "Run at 06:00 in the store's zone" | zones are IANA ids per schedule; YFex.Tenancy has no time zone per scope | **DP7** (⚑J21) |
| Next-runs preview | `NextFireCalculator.ComputeNext(ScheduleRow, DateTimeOffset)` (internal to core) | expose a preview on `IJobControl` → **DP8** |
| Business-day / monthly presets | `CalendarSpec` (weekdays, dates, `HolidayCalendar`), `CalendarExclusionMode.Skip / Defer` | "last business day" needs a backwards move → **DP9** |
| Run-as re-check per run | — | no core change: the template handler adapter checks before the body (05 §1.1) |
| Notifications | `IJobObserver` (sync callbacks), `IJobAuditSink` | no core change: an observer in Templates queues to the notifier (05 §1.3) |

From sibling repos (read from source): YFex.Authorization.Public has `IAuthorizationContext` (`Actor`, `Scope`,
`HasPermission(in Permission)`), `IPrincipalAccessor.Current`, `ActorIdentity(Subject, ActorKind, HomeScope)` with
`ActorKind.User / Service / Device / Agent`, `[PermissionCatalog]` + `[Permission("id")]` static partial properties, and
`IPermissionDirectory.HasPermissionAsync(subject, scope, permission)` → `PermissionDirectoryAnswer.Unavailable / Holds /
DoesNotHold / UnknownSubject`. YFex.Cryptography has `ISecretStore` (`GetAsync / SetAsync / DeleteAsync` by name,
`GetTextAsync` extension). YFex.Cqrs has `IDispatcher.CommandAsync<TCommand, TResult>`.

### 3.1 Engine prerequisites (phase DP, in `YFex.Jobs`)

| # | Change | Shape (sketch) |
|---|---|---|
| DP1 | **Instance keys** | an instance row's key is `{template}#{instanceId}` (⚑J17); `JobRegistry.TryGetDescriptor/TryResolve` fall back to the template part when the full key is not registered and the row is user-owned. Fluent `.Job(key)`, configuration `YFex:Jobs:{key}` and signals keep working on templates (they apply to every instance below the instance's own settings) |
| DP2 | **Typed payloads** | `JobContext.Payload<T>()` deserializes `PayloadJson` with a `JsonTypeInfo<T>` the template supplies (⚑J18); the generator binds it; no reflection |
| DP3 | **Instance record on the row** | `ScheduleRow.TemplateKey` + `ScheduleRow.InstanceJson` (opaque to the engine), in-memory, KeyValue and EF (⚑J20); written in the same upsert as the schedule so an instance is never half-saved |
| DP4 | **Settings overrides + reset** | `IJobControl.ChangeAsync(JobRef, JobSettingsChange, reason, caller, approval?)` where `JobSettingsChange` holds optional `Schedule`, `Enabled`, `Window`, `Calendar` (the settings S5 can expose), checked by `JobSettingsProposal` then `IJobChangePolicy`; `ResetAsync(JobRef, JobSettingKinds)` removes the override at exactly that scope so the inherited value applies again. `OverrideAsync` becomes `ChangeAsync` with a schedule only. Pause/resume go through the change policy (`JobChangeKind.Pause/Resume`) — closes a phase-8 gap |
| DP5 | **Delete** | `IJobStore.DeleteScheduleAsync(JobRef)` (all three stores); history is kept; audited `ScheduleDeleted`. Only user rows may be deleted |
| DP6 | **Rows in definition sets** | `JobDefinitionSet.Rows` — additional rows applied in the same all-or-nothing write; Templates adds `set.Instance(...)` as an extension that fills it. A later set from the same source deletes the instance rows it no longer lists |
| DP7 | **Scope time zone** | `TimeZone = "scope"` on a trigger resolves through an `IJobScopeTimeZones` seam (core, `null` → the trigger fails start-up with a clear error) (⚑J21) |
| DP8 | **Preview** | `IJobControl.PreviewAsync(JobRef, ScheduleDefinition?, CalendarSpec?, count)` → next N fires in UTC and in the schedule's zone, with jitter, window and calendar applied; no write |
| DP9 | **Backwards calendar move** | `CalendarExclusionMode.Previous` — run on the previous allowed day (for "last business day") |
| DP10 | **Placement vocabulary + occurrence** | `JobPlacements` constants over the existing `[RunsOn]` / `IJobPlacement` (04 §3.2); `LocalInstallation.Current` (YFex core: id, `InstallationRole`, scope) answers `local`, `central`, `terminal`; the active broker comes from an Installations-supplied `IJobPlacement`. `JobContext.Occurrence` = (job key, scope, due UTC), identical on every node that computes the same fire (⚑J26) |
| DP11 | **Installation-level settings** | an installation is the most specific rung for a `local` job: settings resolve installation > site > tenant > unscoped. Delivered already resolved by YFex.Hosting's profile, or as `YFex:Jobs:Installations:{installationId}` (new reserved key) when there is no host |

### 3.2 Where a job runs — scope vs placement (⚑J26)

Two separate questions decide every job, system or user:

| Question | Answer comes from | Values |
|---|---|---|
| **Whose data / which settings?** (scope) | the row's `ScopeIdentity` on the YFex.Tenancy chain (A2 D5) | tenant, site, … ; for a `local` job also the installation (DP11) |
| **Which machine runs it?** (placement) | `[RunsOn]` + `IJobPlacement` (built in phase 6), roles from YFex.Installations | `local` (default: every installation that registers it, for itself), `central`, `site-broker:active`, `terminal`, app-declared names |

The engine already runs a job on whichever process registers it with its own store, so a job registered on a terminal is a
local job of that terminal. What is new is naming placements, scoping local jobs to their installation, and (later) a
fallback chain.

```csharp
// 1. Local, per installation — every machine cleans its own cache, at 03:00 store time
[Job("local.cache-cleanup"), Fixed("03:00", TimeZone = "scope")]
[RunsOn(JobPlacements.Local)]                 // the default, written here for clarity
public Task CleanCache(JobContext ctx, CancellationToken ct) { … }     // ctx.Scope = this installation's site

// set centrally for the whole store (Hosting profile, site layer) …
//   "YFex:Jobs": { "local.cache-cleanup": { "Fixed": "04:00" } }
// … and differently for one machine (profile installation layer, or without a host:)
//   "YFex:Jobs:Installations:7f3c…": { "local.cache-cleanup": { "Enabled": false } }

// 2. Central, once per store — runs at central under each site's scope
[Job("sales.daily-consolidation"), Fixed("23:30", TimeZone = "scope")]
[RunsOn(JobPlacements.Central), PerScope("sites")]
public Task Consolidate(JobContext ctx, CancellationToken ct) { … }    // ctx.Scope = "0=acme/1=centro", "0=acme/1=norte", …

// 3. Site broker, once per store — only on the broker marked Active in the roster
//    (library system jobs only: no app jobs on the broker, offline 07)
[Job("offline.site-journal-compact"), Interval("01:00:00")]
[RunsOn(JobPlacements.ActiveSiteBroker)]
public Task Compact(JobContext ctx, CancellationToken ct) { … }

// 4. Central with fallback (A2 phase 10, with YFex.Offline) — close the day even when the store is cut off
[Job("sales.close-day"), Fixed("23:30", TimeZone = "scope"), PerScope("sites")]
[RunsOn(JobPlacements.Central, Fallback = [JobPlacements.ActiveSiteBroker, JobPlacements.Terminal], FallbackAfter = "00:30:00")]
public async Task<JobOutcome> CloseDay(JobContext ctx, CancellationToken ct)
{
    // ctx.Occurrence is the same on every node ("sales.close-day", centro, 2026-11-04T02:30Z):
    // the body uses it as the idempotency key of the command it sends
    …
}

// 5. A user instance — the template says where instances may run, the admin picks
[JobTemplate("sales-report", Placements = [JobPlacements.Central, JobPlacements.Local])]
```

Rules:
- `local` jobs run under the installation's own scope (`LocalInstallation.Current.Scope`); a `[PerScope]` job must be
  `central` (a terminal holds only its own site).
- **Fallback (example 4)** runs only for jobs with an occurrence-based idempotency key, only after `FallbackAfter` past the
  due time, and only while the primary is unreachable (YFex.Offline `Reachability`). The fallback node reports the done
  occurrence through Offline's journal/relay; the primary skips an occurrence already reported. These mechanics belong to
  YFex.Offline and are built in A2 phase 10; Plan D only adds the vocabulary and `ctx.Occurrence` (DP10).
- The time zone follows the same model (⚑J21).

## 4. Templates and instances (D1)

```csharp
// (sketch) a template declared in code
[JobTemplate("sales-report", Permission = "reports.sales.send", Json = typeof(ReportsJson))]   // ⚑J18, ⚑J19
[JobDisplay("job.sales-report.name", Description = "job.sales-report.description", Category = "job.category.reports")]
[ScheduleBounds(MinInterval = "01:00:00")]
[NotifyOn(JobNotify.Failure | JobNotify.DeadLetter)]
public sealed partial class SalesReportJob(IReportService reports) : IJobTemplate<SalesReportParameters>
{
    public async ValueTask<JobOutcome> RunAsync(JobContext ctx, SalesReportParameters p, CancellationToken ct)
    {
        Report report = await reports.BuildAsync(p.Period, ct);
        await reports.SendAsync(report, p.Recipients, p.Format, ct);
        return JobOutcome.Completed;
    }
}

[Validatable]
public sealed partial record SalesReportParameters(
    ReportPeriod Period,
    [property: Count(1, 20)] ImmutableArray<EmailAddress> Recipients,
    ReportFormat Format,
    SecretRef? SmtpPassword);                                // D9: a name, never the value

[JsonSerializable(typeof(SalesReportParameters))]
internal sealed partial class ReportsJson : JsonSerializerContext;

// registration — attribute or fluent, as in 02 §9
services.AddYFexJobs(jobs => jobs
    .AddGeneratedJobs()
    .AddTemplates(t => t.AddGeneratedTemplates()));
```

```csharp
// (sketch) an admin screen creates an instance
JobInstanceResult r = await instances.CreateAsync(new JobInstanceRequest<SalesReportParameters>(
    Template: ReportsJobTemplates.SalesReport,                      // generated typed key
    Name: "Relatório semanal — Loja Centro",
    Scope: ScopeIdentity.Parse("0=acme/1=centro"),
    Trigger: SchedulePreset.WeeklyOn([DayOfWeek.Monday], new TimeOnly(7, 0)),
    Parameters: new(ReportPeriod.LastWeek, [EmailAddress.Parse("gerente@acme.example")], ReportFormat.Pdf, null),
    RunAs: null),                                                   // null = the caller (D10)
    caller, ct);
// r.Status: Created · Refused (r.Violations: parameters, bounds) · Denied (permission) · NeedsApproval (r.Approvals)
```

**Instance lifecycle.** `IJobInstances`: `CreateAsync`, `UpdateAsync` (parameters, name, trigger, recipients),
`DeleteAsync`, `GetAsync`, `ListAsync(selector)`; fire/pause/resume/history go through `IJobControl` with the instance's
`JobRef`. Every write runs, in order:

1. **Permission** — `IJobActionAuthorizer.Authorize(action, template, scope, caller)` (04 §5); Denied → `Denied`.
2. **Validation** — parameters (`Validator.Validate` on the `[Validatable]` type) and settings (`JobSettingsProposal`
   against the template's code bounds) → `Refused` with typed violations, paths prefixed `Parameters.` / `Schedule.`.
3. **Change policy** — `IJobChangePolicy` with `JobChangeKind.Create/Edit/Delete` and `Owner = User` (the Rules bridge
   already exposes `UserOwned`) → `Refused` / `NeedsApproval` (resubmit with a `JobChangeApproval`, as phase 8).
4. **Write** — row + instance record in one upsert (DP3), audited `InstanceCreated/Updated/Deleted` with parameters
   serialized **with secret fields as names only**.

**Template versions.** `[JobTemplate(Version = n)]`; the instance stores the version it was saved with. Like ⚑J22, a
broken instance is **never paused** and never stops the scheduler: it stays active, and **each run fails and notifies**
until someone edits it or restores the template (decided 2026-11-03):
- parameters that no longer deserialize or validate under the current version → the run fails with
  `jobs.template.incompatible` (no retry; the violations are in the run's error and in `JobStatus`); editing the
  instance re-validates it;
- template no longer registered → the run fails with `jobs.template.missing` (no retry); the row is kept. DP1's lookup
  returns "template missing" for such a row instead of skipping it;
- both are checked at start too, so `JobStatus` and the catalog show the problem before the first run;
- notifications follow ⚑J28 (first at once, then at most once per `RepeatAfter`, one "recovered").

## 5. Permissions (D4, ⚑J19)

The YFex.Authorization generator cannot see permissions emitted by another generator, so per-template generated
permissions (`jobs.templates.sales-report.create`, first draft) would never be declared in a `[PermissionCatalog]`. The
revised model uses **fixed Jobs verbs** plus **the template's own app-declared permission**:

```csharp
// (sketch) YFex.Jobs.Templates.Authorization
[PermissionCatalog]
public static partial class JobPermissions
{
    [Permission("jobs.instances.create", Name = "Create scheduled jobs")]         public static partial Permission Create { get; }
    [Permission("jobs.instances.edit", Name = "Edit scheduled jobs")]             public static partial Permission Edit { get; }
    [Permission("jobs.instances.edit-any", Name = "Edit other users' jobs")]      public static partial Permission EditAny { get; }
    [Permission("jobs.run-now", Name = "Run a job now")]                          public static partial Permission RunNow { get; }
    [Permission("jobs.pause", Name = "Pause and resume jobs")]                    public static partial Permission Pause { get; }
    [Permission("jobs.system.configure", Name = "Change system job schedules")]   public static partial Permission ConfigureSystem { get; }
    [Permission("jobs.history.view-all", Name = "See all job history")]           public static partial Permission ViewAllHistory { get; }
    [Permission("jobs.schedule.cron", Name = "Write cron expressions")]           public static partial Permission WriteCron { get; }
}
```

| Action | Requires |
|---|---|
| create an instance | `jobs.instances.create` **and** the template's `Permission` (in the instance's scope) |
| edit / delete own instance | `jobs.instances.edit` and the template's permission |
| edit / delete another user's instance | `jobs.instances.edit-any` and the template's permission |
| run now / pause / resume | `jobs.run-now` / `jobs.pause` (and, for an instance, the template's permission) |
| change a system job's user-configurable settings (S5) | the job's `[UserConfigurable(Permission = …)]`, else `jobs.system.configure` |
| cron text instead of a preset | `jobs.schedule.cron` |
| history of others' instances | `jobs.history.view-all`; owners always see their own |

**Optional per-action policies (⚑J19 C).** On top of the fixed check, the bridge asks YFex.Authorization's message gate
with a generated action type per template, so an app can add any requirement the library supports (roles, recent sign-in,
site presence, approvals, owner checks). No registered policy = nothing extra, so the two checks only add up:

```csharp
// generated per template (bridge namespace): CreateJobInstance<T>, EditJobInstance<T>, DeleteJobInstance<T>, RunJobInstance<T>
public sealed class ReportsJobAuthorization : IAuthorizationConfiguration
{
    public void Configure(AuthorizationBuilder b)
    {
        b.ForMessage<CreateJobInstance<SalesReportJob>>()
            .RequireRecentAuthentication(TimeSpan.FromMinutes(15));
        b.ForMessage<EditJobInstance<SalesReportJob>>()
            .Authorize((caller, a) => a.Owner == caller.Actor.Subject || caller.HasPermission(JobPermissions.EditAny));
    }
}
// Templates: 1) fixed verbs + template permission (A);
//            2) await gate.AuthorizeAsync(new CreateJobInstance<SalesReportJob>(scope, owner), caller, ct) (C)
```

The caller is resolved in the instance's scope (`ScopeOverride.Enter(scope)` then `IAuthorizationContextFactory`), so a
store manager's scoped grant counts for that store only.

`IJobActionAuthorizer` lives in `YFex.Jobs.Templates` with a default that **denies every user action** (safe when the
Authorization package is not installed, except when the app explicitly calls `t.AllowAllActions()` for tests and
single-user tools). The Authorization package implements it over the caller's `IAuthorizationContext`
(`HasPermission`), where `caller` is the context, not a string. Template permissions are validated at start: an id that
does not parse as a `Permission` fails start-up.
