# 02 — Extensions (Product A, phases 6–10)

Builds on [01-engine.md](01-engine.md) (phases 0–5, principles 01 §1, Hub seams 01 §14). Phase states are in
[README](README.md) (J-P6–J-P10); names in code blocks are sketches, the built names are in the log. User-defined
jobs, templates and the user-configurable surface are in [04-templates.md](04-templates.md); central definitions
and status (D6, G5) in 06 §17; the launcher as a host module (H3) in 07 §17. Origin: the YFex.Hosting design
([hosting](../hosting/README.md), ⚑H10: Jobs is always on in the host).

Order: phases 6 → 7 → 8 → Templates (J-P8b, JT-P0–JT-P3) → 9 → 10 last. Phase 10 updates the existing ecosystem
libraries and is deliberately last (user).

## 1. Why, and what exists

The ecosystem's libraries each run their own background loops (`PeriodicTimer` in Offline, timers in Installations, a
Channel loop in Profiling…), and nobody can see when they ran, run them now, or change their schedules per store. Jobs
can take over the **scheduled and rare-event** part of that work. It must not take over data pipelines or servers
(02 §10).

**Two kinds of jobs.** **System jobs** are declared in code (by YFex libraries or apps) and governed by bounds the
developer sets. **User jobs** are created at run time from templates (Plan D). Both run on the same engine.

Already in A (not repeated): method/class/inline forms, Cron/Interval/Fixed triggers, IANA zones and DST, calendars,
start/end windows, retries + backoff + dead-letter, typed payloads, `[ScopedTo]`, tags, overrides + audit,
`IExecutionPolicy` (Open/Reporting/Hub; Deny/Defer/Block), `IJobObserver` + OpenTelemetry, in-memory and EF Core
stores, clustering by claim, `yfexjobs` CLI.

Read from the engine code (not benchmarked): `SchedulerHost` polls the store every `PollInterval` (default 5 s) with
`Task.Delay` and cannot be woken early; each run pays a claim (the in-memory store sorts every row with LINQ per tick),
a policy evaluation, observer calls, an `Activity`, store updates and an audit append. **A job is never faster than a
`PeriodicTimer`** — up to one poll interval later, with more work per run. Its value is control and visibility, which
is why wake-up and fire-now (02 §2) come first.

## 2. Triggers — more ways to start a job

| # | Feature | Spec |
|---|---|---|
| A1 | **Fire now** | `IJobControl.FireAsync(JobKey, reason, payload?)` makes a registered job due immediately (one run), recorded with the reason and caller. Used by the host's CLI/tray "run now" and by event triggers |
| A2 | **Scheduler wake-up** | the tick loop waits on "next due time **or** a wake signal" instead of a fixed `Task.Delay`; fire-now and newly due rows start in milliseconds; `PollInterval` becomes a safety net (can grow to 30–60 s) |
| A3 | **Coalescing** | fires that arrive while a run is queued or running produce **at most one** further run (`Coalesce.Queue1` default, `Coalesce.Drop`, `Coalesce.QueueAll`) |
| A4 | **Signal trigger + safety interval** | `[OnSignal("rpc.connected")]` combined with an ordinary trigger on the same job; the library raises the signal (`jobs.Signal("rpc.connected")`), Jobs maps signal → jobs |
| A5 | **Debounce / throttle** | `[OnSignal(…, Debounce = "00:00:10")]` runs 10 s after the last signal; `Throttle = "00:01:00"` at most once a minute |
| A6 | **Threshold trigger** | the library fires with a reason (`"spool > 80 %"`); A1 + A3, documented as the pattern for spool drains |
| A7 | **Lifecycle triggers** | `[OnStart]` (after the host starts, e.g. catch-up), `[OnStopping]` (bounded by the host shutdown timeout, e.g. final flush) |
| A8 | **Missed-run policy** | per job: `RunOnce` (default: one catch-up run), `RunAll` (each missed fire, bounded), `Skip`; evaluated when the scheduler starts or the clock jumps forward |
| A9 | **Jitter** | `[Cron(…, Jitter = "00:05:00")]` spreads fires randomly but **stable per installation** (hash of instance + key), so 40 stores do not call central at the same second |

## 3. Runtime — how runs behave

| # | Feature | Spec |
|---|---|---|
| B1 | **No overlap by default** | a job never runs twice at once on one instance (stated and tested); `[Concurrency(Max = n)]` opts in; clustered stores keep it across instances through the lease |
| B2 | **Timeout per run** | `[Timeout("00:10:00")]` cancels the token, then records `TimedOut`; a run that ignores cancellation is reported `Abandoned` after a grace period |
| B3 | **Resource limits** | `[UsesResource("network.central")]` + `ResourceLimits.Set("network.central", 1)`: at most N running jobs per resource on this instance |
| B4 | **Priority** | `[Priority(High)]`; due jobs are claimed and started by priority, then due time |
| B5 | **Progress and heartbeat** | `ctx.Report(0.4, "file 4/10")`; a run without heartbeat for `HeartbeatTimeout` is flagged `Stalled` |
| B6 | **Cooperative pause / checkpoint** | `ctx.Checkpoint(state)` persists a small typed cursor; an interrupted run resumes from it |
| B7 | **Richer outcomes** | `JobOutcome.Completed / NothingToDo / Partial(n of m) / Deferred(until, reason) / Failed`; `NothingToDo` keeps history quiet; `Deferred` reschedules without counting as a failure (`JobOutcome.Deferred("rede móvel/medida")` already appears in YFex.Networking's README) |
| B8 | **Runtime idempotency** | `[Idempotent(Key = nameof(Payload.InvoiceId))]` suppresses a second **successful** run with the same key within a window (store-backed). Still at-least-once |

## 4. Conditions — built-in rules on the existing policy seam

Conditions are small, composable `IExecutionPolicy` stages evaluated before the job's own policy. Each returns `Grant`
or `Defer(until, reason)`; none awaits the network (01 §15 risk 6). Each is a seam with a `Grant` default in A, so
A gains no dependency (principle 2).

| # | Condition | Source |
|---|---|---|
| C1 | `[RequiresNetwork(Internet / Unmetered / LocalNetwork)]` | core `INetworkConditions` (YFex.Networking engine when installed) |
| C2 | `[RunsOn("site-broker:active")]`, `[RunsOn("central")]`, per-site singleton | an app/library-supplied `IJobPlacement` (Installations roster for brokers). Scope vs placement, installation-local jobs and the central → broker → terminal fallback chain (phase 10, with YFex.Offline): 04 §3.2 (⚑J26) |
| C3 | `[Window("after-hours")]` — named windows from calendars + per-site settings | Jobs calendars + scope settings (02 §6.1 D5) |
| C4 | `[RequiresMachine(OnAcPower, MinFreeDisk = "1 GB", MaxCpu = 70)]` | an `IMachineConditions` seam (YFex.System implementation) |
| C5 | `[RequiresTrustedTime]` — defer while the clock is suspect | core `TimeProvider` + a trusted-time probe (YFex.Time) |
| C6 | `[RequiresLicense("fiscal")]` | an `ILicenseCheck` seam (YFex.Licensing when it exists) |
| C7 | `[RequiresConsent(ConsentLevel.Analytics)]` | core `YFex.Consent` |
| C8 | **Business conditions as rules** — `.UseRules(…)` over a `JobRunSituation`; per-tenant/site parameters and tables, editable at run time | `YFex.Rules` through the bridge package `YFex.Jobs.Rules` (02 §4.1) |

C1–C7 stay built in: each knows its own rule, so it can defer to the exact instant it becomes true (a window
defers to its opening). C8 cannot (a rule returns a verdict, not a time), so a denied run is re-checked after a fixed
delay.

### 4.1 YFex.Validation and YFex.Rules — who checks what

Decided as ⚑J15 and ⚑J16; built in J-P7 and J-P8a. Both libraries live in the YFex core repo (`YFex.Validation`) and are built.
Signatures below were read from their source, except `DirectiveWriter.Limit(min: …)` and `RawValue.From(string)`,
which are inferred from tests and must be confirmed before coding.

| Question | Tool | Where | Phase |
|---|---|---|---|
| Is this setting acceptable? — configuration, run-time overrides, (Plan D) user jobs against the **code** bounds | **YFex.Validation** `[Validatable]` + `[Invariant]` + value rules → `ValidationResult` (codes, paths, localizable messages; the `Error.Validation` of D3) | Jobs core — Validation depends only on YFex core, already in the graph through Tenancy | 8 (D3); may be pulled forward as a small refactor of the phase-6 checks |
| Does the organization allow this change, at this tier, by this actor? — per-tenant/site limits on overrides, approval above them | **YFex.Rules** over a `ScheduleChange` situation: `[Requested]` fields, `Limit(…, onExceed: Exceed.RequireApproval, permission: …)`, parameters published per tier | `YFex.Jobs.Rules` bridge | 8 / Plan D |
| May this run start now? — business conditions | **YFex.Rules** over a `JobRunSituation` (C8) | `YFex.Jobs.Rules` bridge | 7 |
| Network, placement, window, trusted time, machine, license, consent | built-in conditions (C1–C7) | Jobs core | 6, 7, 9 |

Validation is not used as a per-run condition: it has no tiers, parameters, approvals or retry time, and Rules
already carries Validation's `Violation`/`ViolationList` in its verdicts, so both share codes and messages.

```
YFex.Jobs (core)  ──► YFex.Validation ──► YFex core          (no new edge: Tenancy already references YFex core)
YFex.Jobs.Rules   ──► YFex.Jobs + YFex.Rules (──► YFex.Validation, YFex.Authorization.Public)
Jobs core never references YFex.Rules.
```

```csharp
// (sketch) Validation in Jobs core — code bounds; used at start-up/reload and by IJobControl.OverrideAsync
[Validatable]
public readonly partial record struct ScheduleProposal(
    string JobKey, ValueSource Source, TriggerKind Kind,
    [property: ValidateWith<CronRule>] string? Cron,
    [property: ValidateWith<IanaZoneRule>] string TimeZone,
    [property: ValidateWith<PositiveDuration>] TimeSpan? Interval,
    [property: ValidateWith<PositiveDuration>] TimeSpan? Timeout,
    [property: Range(1, 64)] int MaxConcurrency,
    bool Enabled,
    ScheduleBounds Bounds,          // code only (attribute + fluent)
    TimeSpan? ShortestGap)          // measured by Jobs before validating (cron sampled)
{
    [Invariant]
    static void WithinBounds(in ScheduleProposal p, ref ViolationWriter w)
    {
        if (p.ShortestGap is { } gap && p.Bounds.MinInterval is { } min && gap < min)
            w.Add(FieldPath.Of(nameof(Interval)), "jobs.schedule.below-min-interval",
                  RawValue.From(gap.ToString("c")), RawValue.From(min.ToString("c")));
        if (!p.Enabled && !p.Bounds.CanDisable)
            w.Add(FieldPath.Of(nameof(Enabled)), "jobs.schedule.cannot-disable");
    }
}

public readonly struct PositiveDuration : IValueRule<TimeSpan?>
{
    public static RuleCode Code => "jobs.duration.not-positive";
    public static bool IsValid(in TimeSpan? value) => value is not { } v || v > TimeSpan.Zero;
}

// start-up:  if (Validator.Validate(in proposal) is { IsValid: false } r) errors.Add(r);   // JobsConfigurationException carries ValidationResult
// override:  return JobControlResult.Refused(r);                                            // JobControlResult gains Violations
```

```csharp
// (sketch) Rules in YFex.Jobs.Rules — organization policy on overrides (phase 8 / Plan D)
[Situation("job-schedule-change")]
public readonly partial record struct ScheduleChange(
    [property: RuleTier] string Tenant,
    [property: RuleTier] string? Site,
    [property: RuleEffectiveDate] DateOnly Today,
    string JobKey, string? Group, string ActorRole,
    [property: Requested] int IntervalMinutes,
    [property: Requested] bool Disable);

[RuleSet<ScheduleChange>("jobs.schedule-policy")]
public static partial class SchedulePolicy
{
    public static readonly Stage Limits = Stage.First("limits");
    public static readonly RuleGroup Caps = new(Limits, Resolve.MostRestrictive);
}

[Rule("jobs.min-interval-by-site", Group = nameof(SchedulePolicy.Caps))]
public readonly struct MinIntervalBySite : IRule<ScheduleChange>
{
    public static readonly RuleParameter<int> Minutes =
        new("min-minutes", 15, [nameof(ScheduleChange.Tenant), nameof(ScheduleChange.Site)]);
    public static bool Applies(in ScheduleChange c) => c.Group == "sync";
    public static void Evaluate(in ScheduleChange c, in RuleContext ctx, ref DirectiveWriter d)
        => d.Limit(ScheduleChange.Fields.IntervalMinutes, min: ctx.Get(Minutes),
                   onExceed: Exceed.RequireApproval, permission: JobPermissions.AggressiveSchedule);
}

// IJobControl.OverrideAsync order: 1) Validation (code bounds) → Refused; 2) Rules policy:
//   Allowed → apply · NeedsApproval → JobControlResult.NeedsApproval(approvals) (YFex.Authorization approvals) · Denied → Refused
```

```csharp
// (sketch) Rules in YFex.Jobs.Rules — C8, may this run start now? (phase 7)
[Situation("job-run")]
public readonly partial record struct JobRunSituation(
    [property: RuleTier] string Tenant,
    [property: RuleTier] string? Site,
    [property: RuleEffectiveDate] DateOnly LocalDate,     // gathered by Jobs in the site's zone; rules never read clocks
    int LocalMinuteOfDay,
    string JobKey, string? Group, int Attempt,
    InternetReachability Internet, bool Metered, bool ClockTrusted);

[Rule("jobs.heavy-sync-off-peak", Group = nameof(JobConditionRules.Gates))]
public readonly struct HeavySyncOffPeak : IRule<JobRunSituation>
{
    public static readonly RuleParameter<int> PeakFrom = new("peak-from", 11 * 60, [nameof(JobRunSituation.Tenant), nameof(JobRunSituation.Site)]);
    public static readonly RuleParameter<int> PeakTo   = new("peak-to",   14 * 60, [nameof(JobRunSituation.Tenant), nameof(JobRunSituation.Site)]);
    public static bool Applies(in JobRunSituation s) => s.Group == "sync.heavy";
    public static void Evaluate(in JobRunSituation s, in RuleContext c, ref DirectiveWriter d)
    {
        if (s.LocalMinuteOfDay >= c.Get(PeakFrom) && s.LocalMinuteOfDay < c.Get(PeakTo))
            d.Deny(FieldPath.Of("LocalMinuteOfDay"), "jobs.peak-hours", RawValue.From(s.JobKey));
    }
}

services.AddYFexJobs(jobs => jobs
    .AddGeneratedJobs()
    .UseRules(JobConditionRules.CreateHost(),
        situation: static (in JobConditionContext c) => new JobRunSituation(/* gathered synchronously from cached readings */),
        deferFor: TimeSpan.FromMinutes(5)));
// Verdict → PolicyDecision: Allowed → Grant · Warned → Grant + audit · Denied → Defer(now + deferFor, violation code)
//   · NeedsApproval → Deny (nobody approves a background run)
```

Requirements: Jobs core gains an `IJobCondition` seam (sync, no I/O, `Grant` default) that the bridge implements; the
situation is gathered once per run, never per tick; both libraries must pass the Jobs AOT smoke gate (F5) before
they ship in it (neither has been published with Native AOT from Jobs yet).

## 5. Composition — small, not Orchestration

| # | Feature | Spec |
|---|---|---|
| E1 | **Dependencies** | `[After("imports.nightly", On = Success)]` — B becomes due when A completes |
| E2 | **Fan-out / fan-in (small)** | a job enqueues child runs and an optional join; bounded count; compensation, long waits or many steps belong in **YFex.Orchestration** |
| E3 | **Partitioned / cursor jobs** | `IJobPartitions<T>` + checkpoint (B6): one logical job over N items, resumable |
| E4 | **CQRS bridge** | `[JobCommand<CloseDay>]` — a job whose body dispatches a command through YFex.Cqrs (authorization, validation and audit in the normal pipeline); also the common shape of user jobs — proposed to be built first in Plan D2 (`YFex.Jobs.Templates.Cqrs`, ⚑J24) and reused here |

## 6. System jobs, storage and AOT

### 6.1 System-job engine features (also the base for Plan D)

| # | Feature | Spec |
|---|---|---|
| D1 | **Ownership** on every schedule row | `JobOwner.System` (from code) or `JobOwner.User` (created at run time, with creator and scope — Plan D) |
| D3 | **Override bounds** | the developer bounds what may change: `[Interval("00:01:00", Min = "00:00:30", Max = "1.00:00:00", CanDisable = false)]`; an override outside the bounds is refused when saved (`Error.Validation`), like Offline's limit keys. Code bounds are checked with YFex.Validation; per-tenant/site limits on top of them (with approval) with YFex.Rules in `YFex.Jobs.Rules` (02 §4.1) |
| D5 | **Per-scope fan-out** | one system job definition runs **once per scope** (tenant/site) on the YFex.Tenancy chain, each run under that scope (`ScopeOverride.Enter`); overrides per scope, most specific wins |
| D6 | **Definitions from a source** | `IJobDefinitionSource`: schedules, overrides and user-job instances can arrive as data (central, the host's signed profile) and are applied atomically. The central side is 06 §17 / YFex.Hosting |

### 6.2 Storage and AOT

| # | Feature | Spec |
|---|---|---|
| F1 | **`IJobStore` over YFex.Persistence `IKeyValueStore`** | new provider `YFex.Jobs.Persistence.KeyValue`: AOT, encrypted, SQLite/file; the default for the host and terminals (EF Core is not AOT-friendly) |
| F2 | **YFex.Data store** | provider over YFex.Data (generated mapping) for central; replaces the planned Dapper adapter |
| F3 | **History retention and sampling** | keep all failures, sample successes of frequent jobs, cap by age/size |
| F4 | **Due-queue structure** | in-memory store keeps a priority queue keyed by next fire (no LINQ sort per tick) |
| F5 | **AOT smoke test** | the Phase 4 gate that is still missing (01 §13) |

## 7. Visibility and control

| # | Feature | Spec |
|---|---|---|
| G1 | **In-process control API** | `IJobControl`: list, status, history, fire, pause, resume, override (within bounds), cancel a run; the CLI, the host's control channel and app admin screens use it |
| G2 | **YFex.Logging integration** | one operation per run (tags: job key, run id, scope, attempt); meters: runs, failures, duration, **lag** (start − due) |
| G3 | **YFex.Audit integration** | override, pause, fire-now, user-job changes as audit records (Jobs' own audit log stays the store's history) |
| G4 | **"Late" detection** | `[ExpectEvery("1.00:00:00")]` — an alert when a job has not **succeeded** in its expected period |
| G5 | **Status summary** | compact per-job summary (last outcome, next fire, late flag) exposed by `IJobControl`; sending it to central is Plan B / the host status relay |

## 8. Opening Jobs to libraries without a dependency

| # | Feature | Spec |
|---|---|---|
| H1 | **Periodic-work contract** | libraries declare timer work through a tiny contract; **without Jobs** a default runner uses a `PeriodicTimer` (today's behaviour); **with Jobs** the work becomes a system job. Location: ⚑J1 |
| H2 | **Pipeline health beside jobs** | data pipelines that are *not* jobs (Logging shipper, Profiling batch) report backlog and last send through an `IBackgroundHealth` seam shown next to jobs |
| H3 | **Launcher as a host module** | Product C's "launch other executables" as a module of `yfex-host` — see 07 §17 (⚑J10) |

```csharp
// (sketch) H1 — a library, no reference to YFex.Jobs
services.AddPeriodicWork("offline.relay-forward", TimeSpan.FromSeconds(30),
    static (sp, ct) => sp.GetRequiredService<OfflineRelayForwarder>().ForwardAsync(ct).AsTask());
// Jobs installed → system job "offline.relay-forward" (Interval 30 s, bounds from the declaration); otherwise a PeriodicTimer
```

## 9. Configuration syntax — attributes, fluent and configuration (all work together)

Today the only way to configure a job is attributes; the fluent part covers scheduler options only
(`AddYFexJobs(o => o.PollInterval = …)`), overrides go through `ScheduleManager.OverrideAsync` or the CLI, and start-up
needs two manual calls (`GeneratedJobInstaller.Register(registry)`, `RegisterDefaultsAsync()`). The proposal keeps
attributes and adds layers that **describe the same settings** and stack in a fixed order.

**Layers (lowest → highest precedence):**

| Layer | Written by | Typical use | May set bounds/locks? |
|---|---|---|---|
| 1. **Attribute** on the job | the job's author | defaults that travel with the code (library jobs) | **yes** |
| 2. **Fluent** at registration | the composition root (app or host) | per-app choices; jobs without attributes; global/group defaults | **yes** (may tighten, never widen the author's bounds) |
| 3. **Configuration** (`IConfiguration`, `YFex:Jobs`) | deployment (`appsettings.json`, the host's central profile) | per-environment or per-site values | no |
| 4. **Run-time override** (control API, CLI, admin UI, central) | operators and users (user-facing surface: Plan D) | change a schedule, pause | no — always inside the bounds |

Rules:
- Every effective value carries its **source** (`Attribute / Fluent / Configuration / Override`), extending today's
  `DiffersFromCodeDefault` flag.
- Bounds and locks come only from code (layers 1–2); a layer-3/4 value outside them is refused (configuration: at start,
  with a clear error; overrides: when saved, `Error.Validation`).
- Layer 3 is re-read on configuration reload (`IOptionsMonitor`); layer 4 is persisted and audited.
- Everything is AOT: attributes are read by the generator, fluent calls are plain code, configuration binds through the
  configuration-binding generator; no reflection.

**S1 — The same job, by attribute and by fluent code:**

```csharp
// (sketch) layer 1 — attributes
[Job("billing.dunning")]
[Cron("0 2 * * *", TimeZone = "America/Sao_Paulo", Jitter = "00:05:00")]
[Retry(MaxAttempts = 5, Backoff = "00:00:10")]
[Timeout("00:10:00")]
[RequiresNetwork(NetworkRequirement.Internet)]
[ScheduleBounds(MinInterval = "00:30:00", CanDisable = false)]
public Task RunDunning(JobContext ctx, CancellationToken ct) { … }

// (sketch) layer 2 — fluent; generated typed keys avoid string typos
services.AddYFexJobs(jobs => jobs
    .Scheduler(s => s.PollInterval(TimeSpan.FromSeconds(30)))
    .AddGeneratedJobs()                                    // replaces GeneratedJobInstaller.Register + RegisterDefaultsAsync
    .Defaults(d => d.Timeout(TimeSpan.FromMinutes(30)).Jitter(TimeSpan.FromMinutes(2)))        // every job
    .Group("maintenance", g => g.Window("after-hours").UsesResource("disk", max: 1))           // every job in a group
    .Job(BillingJobKeys.RunDunning, j => j
        .Cron("0 3 * * *", "America/Sao_Paulo")            // replaces the attribute's trigger (⚑J12: logged once, source = Fluent)
        .RequiresNetwork(NetworkRequirement.Unmetered))    // tightens the author's condition
    .Job<ArchiveOldFiles>("files.archive", j => j          // a job with no attributes: T : IJob, registered in DI
        .Interval(TimeSpan.FromHours(1))
        .Bounds(b => b.MinInterval(TimeSpan.FromMinutes(15))))
    .FromConfiguration(configuration.GetSection("YFex:Jobs")));   // layer 3
```

Both styles produce the same `ScheduleDefinition` + options. A job may be declared **only** by attribute, **only** by
fluent code (`Job<T>`), or by attribute and then adjusted by fluent code. Attribute-only libraries need no change.

**S2 — Generated typed keys.** For every job the generator emits a constant (`BillingJobKeys.RunDunning`) used by fluent
code, `FireAsync`, signals and tests; an unknown string key in `.Job("…")` fails at start with the list of known keys.

**S3 — Configuration (layer 3):**

```json
{
  "YFex": {
    "Jobs": {
      "Defaults": { "Timeout": "00:30:00" },
      "Groups": { "maintenance": { "Window": "after-hours" } },
      "billing.dunning": { "Cron": "0 3 * * *", "TimeZone": "America/Sao_Paulo", "Enabled": true },
      "offline.relay-forward": { "Interval": "00:01:00" }
    }
  }
}
```

In YFex.Hosting the same section arrives inside the central profile (per scope on the Tenancy chain), so a store's
schedules are set at central without touching the machine.

**S4 — Global and group defaults** (`Defaults`, `Group`) apply below a job's own settings: job attribute/fluent > group >
defaults, each still subject to the layer order.

**S5–S7** (user-configurable surface, schedule presets, per-scope user settings) are in 04 §3.

## 10. What stays out of Jobs

| Work | Why it is not a job | What Jobs offers instead |
|---|---|---|
| Log record writes, telemetry events | hot path (nanoseconds, zero allocation) | nothing |
| Batching "50 events or 30 s" (Profiling `TelemetryBatch`) | data-driven; a job would poll, add latency and fill history | H2 health |
| Servers: peer endpoints, broker channels, RPC handlers | request-driven, never "run and end" | nothing |
| Long multi-step flows with compensation and waits | YFex.Orchestration's job | E2 stays small |
