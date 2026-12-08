# 01 — Engine (Product A, phases 0–5)

> The embedded, source-generated job scheduler. Self-contained and useful on its
> own; designed from day one with clean seams so that **YFex.Jobs.Hub** (Product B)
> can layer governance on top without changing a single line of a job author's code.
>
> **Vocabulary note:** the execution-permission seam is the **Policy** (`IExecutionPolicy`),
> not a "gate." Its three implementations are `OpenPolicy` / `ReportingPolicy` /
> `HubPolicy`. Authoring attributes are `[Job]`, `[MultiJobs]` (classes), `[Ignore]`.

## 1. Guiding principles

These are the non-negotiables that every decision below serves. When a later
choice seems arbitrary, it traces back to one of these.

1. **A is independently valuable and shippable.** A developer can `dotnet add
   package YFex.Jobs`, decorate a method, and schedule it — with no Hub, no agent,
   no external service. If A ever requires the Hub to function, the design has
   failed.
2. **The Hub is opt-in governance, never a dependency.** Everything the Hub needs
   is expressed as an *interface A defines and A ships a local no-op implementation
   of*. A references nothing in the Hub; the Hub references A.
3. **AOT-safe by default, with documented escape hatches.** (The chosen tier.) No
   reflection-based instantiation, no reflection-based JSON, no runtime expression
   compilation on the hot path. The source generator carries the weight. A
   reflection-based fallback path may exist but is opt-in and clearly marked
   "not AOT-safe."
4. **Minimize allocation on the execution hot path.** Job dispatch, policy
   evaluation, and the scheduler tick loop should be allocation-light. Favor
   structs for transient decision results (`PolicyDecision` is a `readonly
   struct`, deliberately *not* a C# 15 union — see 01 §17), pooled buffers, and
   `ValueTask` where it avoids allocation.
5. **At-least-once delivery + idempotency guidance.** We never promise
   exactly-once (it's unattainable across process death). Job authors are told,
   in docs and via an explicit marker, that handlers must be safe to re-run.
6. **Time is explicit and host-independent.** All scheduling resolves against an
   injected `TimeProvider` and an explicit IANA timezone — never `DateTime.Now`,
   never the machine's local zone.

## 2. The three-mode ladder (the architecture in one picture)

The *same job code* runs in all three modes. The only thing that changes is which
`IExecutionPolicy` is registered in DI.

| Mode | Policy registered | Talks to Hub? | Runs without Hub? | Use |
|------|----------------|---------------|-------------------|-----|
| **Standalone** | `OpenPolicy` | No | Always | Plain embedded scheduling. The TickerQ-equivalent. |
| **Enrolled + always-run** | `ReportingPolicy` | Reports only | Yes | Hub has *visibility and audit*, can push a stop/block, but the process runs on its own authority. |
| **Enrolled + gated** | `HubPolicy` | Asks per execution | No (gated jobs) | Hub can grant / deny / defer / order / cap before execution. |

`OpenPolicy` and `ReportingPolicy` ship in `YFex.Jobs`. `HubPolicy` ships in a thin
`YFex.Jobs.Hub.Client` package (so that A has zero gRPC/YFex-messaging
dependencies). This is the seam that keeps A clean.

## 3. Package decomposition

Versioned **lockstep** (one version number across all packages — this is why
TickerQ does it; independent versioning creates a support matrix nobody wants).

| Package | Contents | Depends on |
|---------|----------|------------|
| `YFex.Jobs.Abstractions` | Contracts only: `IExecutionPolicy`, `IJobStore`, `IJob`, `PolicyDecision`, attributes (`[Job]`, `[MultiJobs]`, `[Ignore]`), enums, `JobDescriptor`. No logic. | nothing (netstandard2.0 so the generator can reference it) |
| `YFex.Jobs.SourceGenerator` | Roslyn incremental generator. Emits registration table, job factories, JSON contexts. | Abstractions (analyzer ref) |
| `YFex.Jobs` | Core engine: scheduler loop, dispatcher, retry, calendars, cron, `OpenPolicy`, `ReportingPolicy`, in-memory store. | Abstractions + SourceGenerator |
| `YFex.Jobs.Persistence.EntityFrameworkCore` | EF Core `IJobStore` adapter. | YFex.Jobs |
| `YFex.Jobs.Persistence.Dapper` | Dapper/raw-SQL `IJobStore` adapter. | YFex.Jobs |
| `YFex.Jobs.Persistence.Redis` | Redis `IJobStore` + distributed coordination primitives. | YFex.Jobs |
| `YFex.Jobs.Hub.Client` | `HubPolicy`, enrollment client, gRPC-over-YFex-messaging plumbing. (Bridge to Product B.) | YFex.Jobs + YFex messaging |

> **Why `Abstractions` is separate and netstandard2.0:** the source generator runs
> inside the compiler and can only reference netstandard2.0 assemblies. Contracts
> the generated code touches must live there. This is the single most common
> structural mistake in source-gen libraries; we avoid it up front.

## 4. Job authoring model (the three shapes)

All three compile down to the **same** generated registration entry — a
`JobDescriptor` plus a non-reflective factory delegate. The generator is the
single registration path; there is no runtime scanning.

### 4.1 Method job

```csharp
public class BillingJobs
{
    [Job]                                     // key derived: "BillingJobs.GenerateInvoices"
    public async Task GenerateInvoices(JobContext ctx, CancellationToken ct) { ... }

    [Job("billing.dunning")]                  // explicit stable key (rename-safe)
    public Task RunDunning(JobContext ctx, CancellationToken ct) { ... }
}
```

`JobContext ctx` is the per-execution context (see 01 §4.5) — job id, stable key,
group, tenant, attempt number, the injected clock, typed payload accessor, and a
cooperative stop signal. It is **optional** in the signature: the generator
accepts `(JobContext, CancellationToken)`, `(JobContext)`, `(CancellationToken)`,
or `()` and binds whichever the author declares, so trivial jobs stay terse and
context-using jobs get the full object. No reflection — the binding shape is
resolved at compile time.

### 4.2 Class job (all public methods are jobs unless ignored)

```csharp
[MultiJobs]                                   // opt the whole class in
public class MaintenanceJobs
{
    public Task Vacuum(JobContext ctx, CancellationToken ct) { ... }     // job
    public Task Reindex(JobContext ctx, CancellationToken ct) { ... }    // job

    [Ignore]
    public Task Helper() { ... }              // NOT a job
}
```

The generator validates signatures at compile time and emits a diagnostic
(e.g. `YJOB001: public method on [MultiJobs] class has invalid job signature`)
rather than failing silently. A method on a `[MultiJobs]` class may also carry an
explicit `[Job("key")]` to override its derived key without changing that it is
already opted in.

### 4.3 Inline / one-liner (no class)

```csharp
scheduler.Run(() => Console.WriteLine("now"));                    // fire-now
scheduler.Schedule(TimeSpan.FromMinutes(5), () => DoThing());     // interval, in-memory
```

**Persistence rule (resolved earlier):** inline lambdas are **fire-now /
in-memory only — never persisted.** They have no stable identity and can't be
AOT-serialized. Anything that must survive a restart must be a named method or
class. This is enforced by the API surface: `scheduler.Run(...)` / `Schedule(...)`
take delegates and return an in-memory handle; only keyed jobs reach `IJobStore`.

### 4.4 Stable identity (the rename concern, Q11)

Every persistable job has a **stable string key**. Default = `Class.Method`;
override via attribute. Persisted schedule rows reference the *key*, not the
method name, so refactoring the C# method name does not orphan scheduled work.
The generator emits a compile-time error if two jobs resolve to the same key.

### 4.5 `JobContext` (using context inside a job)

The context object a job receives at execution. Designed to be allocation-cheap
(one per execution) and to carry everything a handler legitimately needs without
reaching for ambient/static state:

```csharp
public sealed class JobContext
{
    public Guid ExecutionId { get; }        // this run
    public string JobKey { get; }           // stable key
    public string? Group { get; }           // global group namespace
    public string? TenantId { get; }
    public int Attempt { get; }             // 1-based; >1 means a retry
    public TimeProvider Clock { get; }       // never DateTime.Now
    public CancellationToken Stopping { get; } // cooperative stop (Hub push or shutdown)

    public T Payload<T>();                   // typed, AOT-safe (generated JSON ctx)
    public IServiceProvider Services { get; } // scoped to this execution
}
```

Notes:
- **Payload access is AOT-safe** because the generator emits the
  `System.Text.Json` context for each payload type; `Payload<T>()` never uses
  reflective deserialization on the hot path.
- `Stopping` is the *same* token the Hub's push-stop flows into (01 §7.1). A job
  that observes it gets cooperative cancellation for free in all three modes; a
  job that ignores it falls under the "uncancellable, default let-it-finish"
  policy.
- The context is **optional** in the handler signature (01 §4.1). Authors who don't
  need it pay nothing for it.

## 5. The source generator (the heart of the AOT story)

Built as an `IIncrementalGenerator`. Responsibilities:

1. **Discover** jobs via `ForAttributeWithMetadataName` for `[Job]` and
   `[MultiJobs]` (fast path; avoids scanning every syntax node).
2. **Emit a registration table** — a generated `partial` that adds every
   `JobDescriptor` to the registry at startup, no reflection.
3. **Emit factory delegates** — `static (IServiceProvider sp) => IJob`
   per job, resolving the declaring class from DI and binding the method (and the
   chosen `JobContext`/`CancellationToken` arg shape). No `Activator.CreateInstance`,
   no `MethodInfo.Invoke`.
4. **Emit `System.Text.Json` source-gen contexts** for every persisted payload
   type, so payload (de)serialization is AOT/trim-safe.
5. **Emit diagnostics** for invalid signatures, duplicate keys, non-serializable
   payloads on persisted jobs.

> **Incremental-pipeline hygiene:** model types flowing through the pipeline must
> be value-equatable (records / `EquatableArray<T>`) or caching breaks and the
> generator reruns constantly. This is the #1 perf pitfall in source generators;
> budget time for it and write generator cache tests.

The user's `roslyn-source-generator` skill and `RoslynMcp` tooling are directly
relevant here and should be used during implementation.

## 6. Scheduling model

### 6.1 Trigger types

- **Fixed time** — "always 10pm" in a named IANA zone.
- **Interval** — "every 5 minutes."
- **Cron** — via **Cronos** (AOT-friendly, handles 5- and 6-field). We pick *one*
  cron dialect and document it; we do not support Quartz's 7-field to avoid
  "which cron is this" confusion.

### 6.2 Timezone (hard rule)

Every schedule stores an explicit **IANA zone id** (e.g. `America/Sao_Paulo`)
plus the computed next-fire **UTC instant**. "10pm", "Sundays", and DST are all
resolved against that zone via `TimeZoneInfo`/`TimeProvider`, **independent of the
host machine's local zone.** Never the OS default.

- **DST policy** must be explicit: for a 02:30 daily job on a spring-forward day
  (time doesn't exist) and a fall-back day (time exists twice), define and
  document the behavior (recommended: skip the nonexistent occurrence, fire once
  on the duplicated hour). Don't discover this in production.

### 6.3 Calendars — include / exclude days

- **Exclusion vs inclusion is mutually exclusive per day** (resolved): a given day
  is governed by one rule, never both, so there's no precedence puzzle.
- **Skip vs defer is per-schedule optional** (resolved): an excluded day either
  *skips* (job simply doesn't run that day) or *defers* (runs at the next valid
  day). Both modes implemented; author chooses per schedule.
- Calendars are timezone-bound (a "day" only means something in a zone).

### 6.4 Schedule override + audit (resolved)

- A code-defined schedule is the **default**. It can be overridden at runtime
  (change the timer like TickerQ) and the override **optionally persisted**.
- When persisted, write a **full append-only audit record** (forever): original
  value, new value, source of change, timestamp. Plus a derived "differs from
  code default" flag for quick filtering.
- Audit retention/archival is a **later** concern, explicitly out of MVP scope.

## 7. Execution pipeline

The ordered path every job execution travels. Each stage is a seam.

```
Trigger fires
  → Store: claim due job (atomic, with lock if clustered)
    → IExecutionPolicy.EvaluateAsync(JobExecutionRequest) → PolicyDecision
        Granted  → proceed
        Denied   → record, do not run
        Deferred(until) → reschedule, record
        Blocked(reason) → record, surface
    → Resolve job via generated factory (no reflection)
    → Build JobContext (id, key, group, tenant, attempt #, TimeProvider clock)
    → Execute handler (honor CancellationToken / ctx.Stopping if observed)
    → On success: mark complete, audit
    → On failure: retry policy (01 §8)
```

### 7.1 The policy contract (the Hub seam)

```csharp
public interface IExecutionPolicy
{
    ValueTask<PolicyDecision> EvaluateAsync(in JobExecutionRequest request, CancellationToken ct);
    // Optional push channel; OpenPolicy/ReportingPolicy return a no-op subscription.
    IDisposable SubscribeToControl(IControlSink sink);
}

public readonly struct PolicyDecision   // struct: hot-path, avoid allocation (NOT a C# 15 union — see 01 §17)
{
    public PolicyOutcome Outcome { get; }            // Granted|Denied|Deferred|Blocked
    public DateTimeOffset? DeferUntil { get; }
    public string? Reason { get; }
}
```

- `OpenPolicy` — always returns `Granted`. The standalone default.
- `ReportingPolicy` — fires a fire-and-forget report to the Hub, returns `Granted`
  immediately (never blocks on the Hub; if the Hub is down, the job still runs).
- `HubPolicy` — does the gRPC round-trip; **fail-open vs fail-closed is per-job**
  (resolved), configured on the job/schedule and passed through the request so
  `HubPolicy` knows what to do when the Hub is unreachable.

`SubscribeToControl` is how the Hub *pushes* a stop/block to an already-running
process. In A it's a no-op; in `HubPolicy` it's the inbound gRPC stream. Jobs that
observe `ctx.Stopping` (or their `CancellationToken`) get cooperatively cancelled;
jobs that don't get the "stop requested but uncancellable" handling —
**configurable per job, default let-it-finish** (resolved).

## 8. Retries, backoff, dead-letter

- **Distinguish failure types:** *offline/transient* (e.g. no network — retry the
  whole job) vs *handler threw* (retry per policy). Different default policies
  allowed.
- **Backoff:** exponential **with jitter** by default; max attempts *and/or* max
  total elapsed; then **dead-letter** terminal state (not silent drop).
- **"Retry until it works" guardrails:** an unbounded retry is opt-in and even
  then capped by a max-elapsed ceiling to prevent storms.
- **Idempotency:** at-least-once means a half-completed job that died will re-run.
  Document this as a hard requirement on authors; provide an `[Idempotent]` marker
  and/or an at-least-once vs at-most-once delivery choice per job.

## 9. Persistence — `IJobStore`

A narrow contract, three adapters. **No `IQueryable`, no EF-isms leak through** —
plain operations only, so Dapper and Redis can implement it honestly.

```csharp
public interface IJobStore
{
    Task<IReadOnlyList<ClaimedJob>> ClaimDueAsync(ClaimRequest req, CancellationToken ct);
    Task UpdateStateAsync(JobStateUpdate update, CancellationToken ct);
    Task<IReadOnlyList<JobView>> QueryAsync(JobSelector selector, CancellationToken ct);
    Task AppendAuditAsync(AuditEntry entry, CancellationToken ct);
    // Clustering primitives (no-op / single-node for stores that can't cluster):
    Task<ILease?> TryAcquireLeaseAsync(LeaseRequest req, CancellationToken ct);
}
```

### 9.1 Clustering capability varies by store (stated explicitly)

| Store | Clustering | Mechanism |
|-------|-----------|-----------|
| Redis | Yes | `SET NX` / Redlock-style lease, heartbeats |
| EF Core / Dapper on SQL Server / Postgres | Yes | `SELECT ... FOR UPDATE SKIP LOCKED` row claim |
| SQLite | **No — single-writer** | documented limitation; single-node only |

We never let a user expect SQLite clustering. The `TryAcquireLeaseAsync` contract
returns a trivially-granted lease for single-node stores.

### 9.2 Selector / addressing model (your filter requirement)

Every persisted job carries fixed dimensions: `Key`, `Group` (**global
namespace** — resolved), `TenantId`, plus `Tags[]`. `JobSelector` supports
filtering by any combination. Because `Group` is global, the *Hub* can later fan
out "run all `billing` jobs everywhere" across processes — A just needs to store
and index the dimension correctly now.

## 10. Time, clock, testing

- Inject `TimeProvider` everywhere. No direct `DateTime.UtcNow`. This makes cron +
  calendars + retries + DST deterministically testable (advance a fake clock).
- Cheap now, painful to retrofit — do it from commit one.

## 11. CLI (UI-independent requirement)

`YFex.Jobs` ships a CLI entry point so everything is operable without any UI:

- `yfexjobs run` — start the scheduler host.
- `yfexjobs run --once <key>` — run a single job now.
- `yfexjobs list [--group g] [--tag t]` — list/filter jobs.
- `yfexjobs status` — show schedule state, last/next fire.
- `yfexjobs override <key> --cron "..." [--persist]` — change a timer, optionally persist (writes audit).

The CLI is a thin client over the same public API the host uses; no logic lives
only in the CLI.

## 12. Observability seam

Define `IJobObserver` / an `ActivitySource` from the start, even before a full
OpenTelemetry package exists (TickerQ ships OTel separately; we mirror that).
Emit activities around claim → policy → execute → complete. A no-op observer is the
default so there's zero cost when unused.

## 13. Build order (phases J-P0–J-P5)

**Phase 0 — Skeleton & contracts.**
`Abstractions` package: `JobDescriptor`, `IExecutionPolicy` + `PolicyDecision`,
`IJobStore`, `JobContext`, attributes, enums. Solution structure, lockstep
versioning, CI. *Deliverable: contracts compile, nothing runs yet.*

**Phase 1 — Source generator + in-memory engine.**
Generator discovers all three job shapes, emits registration + factories + JSON
contexts + diagnostics. Core engine with in-memory store, `OpenPolicy`, fixed/
interval/cron triggers, `TimeProvider`. Generator cache tests.
*Deliverable: standalone scheduling works end-to-end in memory, AOT-clean.*

**Phase 2 — Calendars, timezone, retries, override+audit.**
IANA timezone resolution, DST policy, include/exclude calendars (skip & defer),
retry/backoff/dead-letter, schedule override with append-only audit.
*Deliverable: full scheduling semantics, still in-memory + AOT-clean.*

**Phase 3 — Persistence adapters.**
`IJobStore` over EF Core, then Dapper, then Redis. Claim/lease/clustering per
01 §9.1. Payload serialization via generated JSON contexts. Migration/schema story
per store.
*Deliverable: durable, restart-surviving, cluster-capable (where supported).*

**Phase 4 — CLI + observability + AOT validation.**
CLI surface, `IJobObserver`/`ActivitySource`, a `PublishAot` smoke-test in CI
that fails the build on a trim/AOT warning.
*Deliverable: **YFex.Jobs ships independently.***

**Phase 5 — Hub seam (the port to Product B).**
`ReportingPolicy` (fire-and-forget reporting) and the `YFex.Jobs.Hub.Client`
package with `HubPolicy` (gRPC over YFex messaging, per-job fail-open/closed,
inbound control stream for push-stop). Enrollment client (self-register →
pending; mTLS at host layer / token admission at process layer — though the Hub
*side* of that is Product B's plan).
*Deliverable: A can be governed by the Hub, with A still fully functional without it.*

## 14. Seams that exist *only* to make the Hub possible later

So the Hub port in Phase 5 (and Product B) is a matter of *implementing
interfaces*, not *refactoring A*, these are built into A from the start even
though A's own implementations are no-ops:

| Seam in A | A's default impl | What the Hub provides |
|-----------|-----------------|----------------------|
| `IExecutionPolicy` | `OpenPolicy` | `HubPolicy` (gRPC permission round-trip) |
| `IExecutionPolicy.SubscribeToControl` | no-op subscription | inbound control stream (push-stop / block) |
| `JobExecutionRequest` carries `Tenant/App/Instance/Node`, `Group`, fail-open-or-closed flag | populated locally | consumed by Hub policy engine |
| `IJobStore` audit + selector | local store | Hub aggregates cross-process via global `Group` |
| `IJobObserver` | no-op | Hub ingests for the dashboard |

Every one of these is cheap to ship as a no-op now and impossible to retrofit
cleanly later. That is the whole point of building them into A up front.

## 15. Risks & pitfalls carried forward

1. **Source-gen cache invalidation** — non-equatable pipeline models cause
   constant regeneration. Mitigate with `EquatableArray<T>` + cache tests.
2. **`Abstractions` must be netstandard2.0** or the generator can't reference the
   types its emitted code uses.
3. **AOT veto is cross-cutting**, not a checkbox — it forbids reflection JSON,
   `Activator`, dynamic proxies, runtime `Expression`. CI must fail on AOT
   warnings or the guarantee silently rots.
4. **DST and timezone correctness** — define the spring-forward / fall-back policy
   explicitly; test with a fake clock.
5. **SQLite cannot cluster** — state it, don't let users assume otherwise.
6. **Don't let the policy block the standalone path** — `OpenPolicy`/`ReportingPolicy`
   must never await the network. A job with no Hub must never pay a latency cost.
7. **Idempotency is an author obligation** under at-least-once — make it loud in
   docs and via `[Idempotent]`; never imply exactly-once.
8. **Lockstep versioning** across all packages — avoid the compatibility matrix.
9. **"Worker" naming collision** — `YFex.Jobs.Hub.Worker` is the per-host launcher;
   the launched job-runtime is *not* a "worker" in code. Keep the vocabulary
   disciplined or rename early.
10. **No preview language features in core packages** — C# 15 unions are preview
    until .NET 11 GA (Nov 2026). A core library must not force consumers onto
    `LangVersion=preview`. Adopt unions only post-GA, and only for the cold-path
    outcome type (01 §17) — never for `PolicyDecision`.

## 16. Open minor points

The plan assumed a default for each and proceeded; each is a `taken` row: ⚑J30 (agent liveness tuning), ⚑J31 (cron dialect), ⚑J32 (history retention, superseded by ⚑J8), ⚑J33 (`[Idempotent]` marker).

## 17. C# 15 / .NET 11 unions — where they fit (and don't)

You asked whether .NET 11 type unions are a better fit than enum/interface for the
"check all scenarios" modeling — *only if viable*. Verdict: **viable in exactly
one place, deferred until GA, and explicitly NOT on the hot path.**

**Current status (as of this writing):** unions shipped as a *preview* in .NET 11
(behind `<LangVersion>preview</LangVersion>`), with GA expected November 2026. The
shipped design composes existing types (`union X { A; B; C; }` over types you
already have) and gives compiler-enforced exhaustive `switch` — handle every case
or the build errors. That exhaustiveness is the real prize: it catches "someone
added a new outcome and forgot to handle it" at compile time.

**Why NOT for `PolicyDecision` (the hot path):** the standard union stores its
value as a single `object?`, so any struct case is **boxed on assignment**.
`PolicyDecision` is evaluated on *every* execution; making it a union would box on
every evaluation and defeat the allocation goal (principle #4). It stays a
`readonly struct`.

**Where it IS a good fit:** the **terminal job-outcome type** — "this run ended as
exactly one of: `Completed` / `Failed(exception)` / `Cancelled` /
`DeadLettered(reason)`." This is cold-path (once per run, not allocation-critical)
and benefits most from exhaustive matching across the engine's result handling.

**Decision:**
- Do **not** adopt unions while they are preview — a core library must not force
  every consumer onto `LangVersion=preview`, and the API may still churn.
- Model the job outcome with the existing sealed-type/result approach now.
- **Revisit at .NET 11 GA (Nov 2026):** if GA'd cleanly, migrate the terminal
  outcome type to a `union` for the exhaustiveness guarantee. The migration is
  localized (cold path, one type) and low-risk.
- `PolicyDecision` never becomes a union regardless of GA — boxing rules it out.

This keeps the door open without betting the architecture on a preview feature,
matching your "only if viable, not a requirement" framing.

## 18. Extensions

The engine grew past phase 5 in [02-extensions.md](02-extensions.md) (phases 6–10: triggers, runtime, conditions, system-job engine, KeyValue store, control API, configuration layers, ecosystem integration last) and [04-templates.md](04-templates.md) with [05-templates-surface.md](05-templates-surface.md) (user-defined jobs). Central definitions and status: 06 §17; the launcher as a `yfex-host` module: 07 §17.

## 19. Guardrails

Work that needs the user's decision before it starts (from the repository's phase-status rules):

- Workflow or DAG features beyond 02 §5 (small dependencies and fan-out in phase 9): long flows belong in YFex.Orchestration.
- C# 15 unions anywhere except the cold-path outcome type (01 §17, ⚑J34).
- Any Hub reference inside `YFex.Jobs` (core): the Hub references Jobs, never the reverse (01 §1, 01 §14).
- Any new public type in `YFex.Jobs.Abstractions` that is not netstandard2.0-safe (01 §15).
