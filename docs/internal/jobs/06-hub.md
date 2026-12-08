# 06 — Hub (Product B)

> The control plane. A separate, always-on service that enrolls processes, governs
> their execution, launches non-resident `.exe`s across machines, audits
> everything, and applies policy — *layered on top of* `YFex.Jobs` (Product A) via
> the seams A already ships. The Hub **consumes** A's interfaces; A never references
> the Hub.
>
> **Read the Product A plan first.** Every integration point here corresponds to a
> seam defined in `YFex.Jobs` 01 §14: `IExecutionPolicy` / `HubPolicy`, the control
> stream (`SubscribeToControl`), the identity/group/fail-mode payload on
> `JobExecutionRequest`, and the audit/selector surface on `IJobStore`.

## 1. Scope

B provides service management across processes: the scheduling itself lives in A,
inside each process; B decides *whether*, *when*, and *in what order* a process's
jobs may run, launches processes that are not currently running, and maintains an
append-only audit of all governance actions.

**Build sequencing constraints:**

1. **A is a prerequisite and an independent deliverable.** B consumes A's seams
   and cannot be tested without them. A ships and functions with no part of B
   present. Nothing in B sits on A's execution critical path.
2. **Contracts target the full feature set; implementation is staged.** The policy
   contract (06 §6.1), grouping (06 §7), and launch orchestration (06 §9) are specified for
   the complete feature set. Implementation proceeds in tiers (06 §6.2, 06 §13): manual
   controls first, declarative rules next, with one mechanism per concern at each
   stage.

**Out of scope (this plan):**
- Workflow/DAG features — job-to-job dependencies, fan-out/fan-in, preemption,
  priorities (policy tier (c), 06 §6.2).
- Secrets management, deployment tooling.
- Hub/Worker process supervision — the Hub commands launching but does not
  guarantee its own or a Worker's liveness; OS-level supervision is required (06 §9.3).
- Web/desktop dashboard UI — B exposes a headless API (06 §12); a UI is a later
  deliverable built on it.

## 2. The three modes, from the Hub's side

A's three-mode ladder, seen from B:

| Mode | A-side policy | B's role |
|------|--------------|----------|
| **Standalone** | `OpenPolicy` | None — the process never contacts B. Invisible to the Hub. |
| **Enrolled + always-run** | `ReportingPolicy` | **Observe & override.** B receives reports, shows the process on the dashboard, audits it, and *can* push a stop/block — but does not gate per-execution. The process runs on its own authority. |
| **Enrolled + gated** | `HubPolicy` | **Govern.** B answers per-execution permission requests: grant / deny / defer / order / cap. |

**Invariant inherited from A:** an always-run process continues running when the
Hub is down, unreachable, or has never been contacted. Hub unavailability affects
governance and visibility only, not an always-run process's execution. Gated jobs
honor their per-job fail-open/fail-closed setting when the Hub is unreachable (A
carries that flag).

## 3. System topology

```
                         ┌─────────────────────────────┐
                         │      YFex.Jobs.Hub           │   (the control plane service)
                         │  - Enrollment / admission    │
                         │  - Policy engine             │
                         │  - Grouping / ordering        │
                         │  - Audit (append-only)        │
                         │  - Liveness aggregation        │
                         │  - Launch orchestration        │
                         │  - Read API for dashboards/CLI │
                         └──────────────┬───────────────┘
                                        │ gRPC over YFex messaging (bidi streams)
        ┌───────────────────────────────┼───────────────────────────────┐
        │                               │                               │
 ┌──────┴───────┐               ┌───────┴────────┐              ┌────────┴───────┐
 │ Host A       │               │ Host B         │              │ Host C         │
 │ ┌──────────┐ │               │ ┌────────────┐ │              │ ┌────────────┐ │
 │ │  Worker  │ │  (one per host: launcher + liveness sensor + mTLS identity) │ │
 │ └────┬─────┘ │               │ └─────┬──────┘ │              │ └─────┬──────┘ │
 │      │ spawns/owns handles   │       │        │              │       │        │
 │ ┌────┴─────┐ ┌──────────┐    │ ┌─────┴──────┐ │              │ ┌─────┴──────┐ │
 │ │ proc(A)  │ │ proc(A)  │    │ │  proc(A)   │ │              │ │  proc(A)   │ │
 │ │ HubPolicy│ │Reporting │    │ │  HubPolicy │ │              │ │ Reporting  │ │
 │ └──────────┘ └──────────┘    │ └────────────┘ │              │ └────────────┘ │
 └──────────────┘               └────────────────┘              └────────────────┘
```

- **Hub** — central service. Stateful (admission, audit, policy state persisted).
- **Worker** — one per host. The Hub's local presence: launches `.exe`s, owns the
  child-process handles (so it detects death from the OS), holds the host's mTLS
  identity, heartbeats, reads the host's local launch-manifest folder.
- **Process** — an A-based app. Talks to the Hub directly for policy/reporting
  (its `HubPolicy`/`ReportingPolicy`), and is *launched* by its host's Worker.

> Note the two distinct channels: **process ↔ Hub** carries job-level
> policy/events; **Worker ↔ Hub** carries host/process-lifecycle. They are
> separate by design (06 §8 liveness layering).

## 4. Transport — gRPC over YFex messaging

All Hub communication rides your **YFex messaging** layer over gRPC. Justification
is in the requirements: it gives bidirectional streaming, so the Hub can **push**
(stop, block, launch commands) rather than only answer pulls.

Three service contracts (proto-defined, but transported via YFex messaging):

1. **`ProcessControl`** (process ↔ Hub, bidi stream)
   - process → Hub: `RequestPermission`, `ReportStarted/Completed/Failed/Cancelled`, `Heartbeat`
   - Hub → process: `Stop(executionId)`, `Block(reason)`, `Unblock`
2. **`HostControl`** (Worker ↔ Hub, bidi stream)
   - Worker → Hub: `Register(host identity)`, `ProcessExited(pid, code)`, `Heartbeat(alivePids)`
   - Hub → Worker: `Launch(manifestRef, args)`, `KillProcess(pid)` (last resort)
3. **`Enrollment`** (process/Worker → Hub)
   - `SelfRegister(identity, token)` → returns admission state (pending/approved)

> The proto definitions are the **stable contract** between A's `Hub.Client`
> package and B. Version them carefully; a breaking proto change is a breaking
> change across every controlled process.

## 5. Identity & enrollment

### 5.1 Composite identity

Every participant is addressed by the full tuple:

```
(TenantId, ApplicationId, InstanceId, NodeId)
```

- **TenantId** — who the work is for (multi-tenant).
- **ApplicationId** — what *kind* of process ("billing-worker"). Stable across
  restarts; the launch manifest key.
- **InstanceId** — this specific running copy (ephemeral, new per launch).
- **NodeId** — which host/machine (so the Hub knows *where* it runs and which
  Worker owns it).

This tuple is what makes cross-process grouping work: "all `billing` group jobs
for tenant X across every node" is expressible because `ApplicationId`/`Group`
live in a **global namespace**, not per-process.

### 5.2 Authentication — the split

- **Worker / host layer → mTLS.** The Worker is long-lived, on a known host, and
  is the security anchor for its machine. Per-host client certificate. gRPC
  supports this first-class.
- **Process layer → token admission.** Processes are ephemeral and
  self-registering; issuing each a cert is impractical. A process presents a
  **short-lived enrollment token**; either the Worker (already mTLS-trusted)
  vouches for processes it launched, or the process exchanges the token for a
  session. The token gets the process *enrolled and pending* — never
  *running* — matching "identify but don't run immediately."

### 5.3 Self-register → pending → admit

```
process starts
  → SelfRegister(identity, token)
  → Hub records it in PENDING (quarantined) state
  → admission decision:
       always-run app + no gating  → may execute Hub-independently (mode 2)
       gated app                    → stays PENDING until approved; then APPROVED
  → admission state is PERSISTED across Hub restart
       (a reboot does NOT re-quarantine everyone)
```

**Pending-process work handling:**
- **Always-run** process: does not depend on the Hub, so a due job **proceeds**
  even while the Hub considers it pending — its authority is local.
- **Gated** process: due work while pending is **held** per a configurable option
  (reject / queue-until-approved / hold-with-deadline). Default: queue-until-approved.

## 6. The policy engine (governance core)

### 6.1 The contract

```csharp
public interface IExecutionPolicyEngine
{
    // Called when a HubPolicy process asks RequestPermission.
    ValueTask<PolicyDecision> EvaluateAsync(PermissionRequest req, CancellationToken ct);
}

// PolicyDecision mirrors A's: Granted | Denied | Deferred(until) | Blocked(reason)
```

`PermissionRequest` carries the full identity tuple, the job key, the global
`Group`, tags, the requested time, and the job's fail-mode hint.

### 6.2 Policy tiers (implementation staging)

- **Tier (a) — Manual. Phase B2.** A per-process / per-group / per-app **hold
  flag**. A held process or group → `Blocked`; everything else → `Granted`. State
  lookup, no rule evaluation.
- **Tier (b) — Declarative rules. Phase B5.** A fixed set of rule types evaluated
  by the engine:
  - **Concurrency cap:** at most *N* of group *G* running anywhere at once.
  - **Time window:** group *G* may only run between *H1*–*H2* in zone *Z*.
  - **Hold:** the tier (a) flag, evaluated as one rule type.
  Rules compose; deny/block/hold takes precedence over grant; conflicting outcomes
  resolve to the most restrictive.
- **Tier (c) — Out of scope.** Arbitrary conditions, job-to-job dependencies,
  preemption, priorities, business-calendar integration. The
  `IExecutionPolicyEngine` contract is shaped so a tier (c) implementation can
  replace the tier (a)/(b) one without changing callers.

### 6.3 Concurrency-cap mechanics

A cap requires an authoritative count of active executions per group. Each
`Granted` decision creates an **active-execution lease** (06 §8) with a TTL; the
per-group count is the number of unreleased leases for that group. A crashed
process's lease must expire and free its slot (06 §8, 06 §10.1), otherwise the cap blocks
further grants indefinitely.

## 7. Grouping & ordering

When the Hub governs a global group across processes:

- **Concurrent cap** — at most *N* of group *G* running anywhere (06 §6.3 mechanism).
- **Manual ordering** — the operator sets an execution order via the Hub API/CLI;
  the process is not aware of its own order. The Hub releases permission requests
  in the configured order: a queued request is held (`Deferred`) until it is at the
  head of its group's order and a slot is free, then `Granted`.

Implementation: a per-group **release queue** in the Hub. Requests enter the
queue; the Hub's release logic (ordered, or unordered-capped) decides which to
`Grant` and which to keep `Deferred`. All coordination is Hub-side; the Worker and
process hold no ordering state.

**Out of scope:** barrier and co-schedule (release-all-together) semantics — only
cap and manual-order are built.

## 8. Liveness — layered detection

Death is detected at the layer that can observe it directly:

| Death type | Detected by | Mechanism |
|-----------|-------------|-----------|
| **Job failed/threw** | the process | catches exception, reports `Failed` over `ProcessControl` |
| **Process crashed / OOM / exited** | its host's **Worker** | Worker owns the OS child-process handle and receives the exit signal; periodic alive-PID heartbeat covers hangs (exited-but-not-reported) |
| **Worker died** | the **Hub** | Worker's missed heartbeat |

- **Process → Hub:** immediate job-level events.
- **Worker → Hub:** immediate process-exit (from the owned handle) + periodic
  alive-PID heartbeat (default 10s interval, 3 misses = dead — 06 §15, tunable).
- **Hub:** the **active-execution lease TTL** is a backstop. A lease is declared
  dead only when the process stream is silent **and** the Worker reports the
  process gone (or the Worker itself is silent). The Hub re-grants / frees a
  concurrency slot only after that.

The Hub does not poll the network for process liveness; it consumes the Worker's
handle-derived signals. Combined with A's at-least-once delivery and idempotency
requirement, a job that is re-granted after a false-positive death remains
correct.

## 9. Launch orchestration — non-resident `.exe`s

Controlled `.exe`s that are not run as services are launched on demand when a due
job requires them. The Hub orchestrates launching; the **Worker** performs the
spawn. The Worker is present on every host, so the launch path is uniform — there
is no co-located vs remote special case.

### 9.1 Launch manifests (local to each Worker)

Each host's Worker reads a local folder of JSON manifests, one per `ApplicationId`
it can launch, describing how to run it. Manifests are local to the Worker so the
Worker describes only what is installed on its host and can resolve a launch
without reaching the Hub.

```jsonc
// e.g. C:\YFex\manifests\billing-worker.json
{
  "applicationId": "billing-worker",
  "executablePath": "C:\\apps\\billing\\Billing.exe",
  "workingDirectory": "C:\\apps\\billing",
  "arguments": ["--mode", "jobs"],
  "environment": { "ASPNETCORE_ENVIRONMENT": "Production" },
  "keepAlive": false,          // default: exit after due jobs. true = stay resident
  "resourceLimits": { "maxMemoryMB": 1024 }   // optional, Worker-enforced if set
}
```

### 9.2 Launch flow

```
Hub: a gated/scheduled job is due for app "billing-worker" on node N, but no live
     instance exists
  → Hub → Worker(N): Launch("billing-worker")
  → Worker reads local manifest, spawns the process, retains the handle
  → Worker → Hub: "launched, pid=…, startup OK / failed"
  → spawned process self-registers (06 §5.3), runs its due job(s)
  → keepAlive=false → process exits → Worker reports exit → slot freed
```

### 9.3 Launch boundary and process supervision

The Hub launches a *known* app — one with a manifest on the target Worker — when a
job is due and no instance is live. The Hub and Worker do not supervise their own
processes; that is delegated to the OS:

- **Worker** runs as a Windows Service / `systemd` unit with `Restart=always`. It
  is the always-on anchor on each host.
- **Hub** runs under OS supervision (service / orchestrator / container restart
  policy).

Self-supervision is not provided by the library and is a documented requirement,
not an implemented feature.

## 10. Persistence (Hub-side state)

The Hub is **stateful** and must survive restart. Distinct from A's `IJobStore`
(which persists *jobs/schedules* inside each process), the Hub persists *control
state*:

| Store area | Contents | Survives restart? |
|-----------|----------|-------------------|
| **Admission registry** | enrolled processes/apps, pending/approved state | Yes |
| **Policy state** | holds, caps, time windows, group orderings | Yes |
| **Active-execution leases** | current grants + TTLs (the concurrency-count source) | Yes, but reconciled on restart (06 §10.1) |
| **Audit log** | append-only, forever | Yes |
| **Host/Worker registry** | known Workers, their nodes, last heartbeat | Yes |

Backing store: an `IHubStore` contract with **EF Core / Dapper / Redis** adapters,
matching A's persistence structure. Clustering capability varies by store: Redis
and SQL Server / Postgres cluster; SQLite is single-node only.

### 10.1 Restart reconciliation

On Hub restart, persisted active-execution leases are treated as a recovery hint,
not authority. The Hub reconciles: re-establish Worker streams, query each Worker
for its live PIDs, and rebuild the active-lease set from the Workers' reported
state. The Workers' OS handles are the authority for what is actually running.

## 11. Audit (append-only)

Every governance decision is recorded immutably:

- permission requests and their outcome (granted/denied/deferred/blocked + reason)
- admission changes (pending → approved, holds applied/lifted)
- schedule overrides reported from A (original → new, source, timestamp — A audits
  these locally; the Hub aggregates them)
- launches, exits, kills, lease expirations, declared-dead events

Append-only, retained indefinitely. A retention/archival policy is out of scope
for the initial build; the schema is designed so cold-storage rollover by date can
be added without a migration.

## 12. Read surface — API for dashboards & CLI

B ships no UI. It exposes a read/query and control API that any front-end (web,
CLI, desktop) consumes:

- live view: enrolled processes, their mode, current state, active executions
- group views: queue depth, current concurrency vs cap, manual ordering
- audit query (filter by tenant/app/group/node/time/outcome)
- control actions: hold/unhold, approve pending, set group order, set caps,
  request stop, command launch

A reference **CLI** ships with B — a thin client over the read/control API with no
logic exclusive to the CLI:

```
yfexhub processes [--tenant t] [--group g] [--node n]
yfexhub approve <appId|instanceId>
yfexhub hold <process|group|app>   /  yfexhub unhold ...
yfexhub order <group> --sequence app1,app2,app3
yfexhub cap <group> --max 3
yfexhub stop <executionId>
yfexhub launch <appId> --node <node>
yfexhub audit [--since ...] [--outcome denied]
```

The web/desktop dashboard is a later deliverable built on this API; out of scope
here.

## 13. Build order (phases JH-P0–JH-P6)

> **Prerequisite:** Product A through Phase 5 (the `Hub.Client` package with
> `HubPolicy`, `ReportingPolicy`, enrollment client, control stream). B's
> integration tests require A's seams to be live.

**Phase B0 — Contracts & proto.**
`IExecutionPolicyEngine`, `IHubStore`, the three gRPC service protos
(`ProcessControl`, `HostControl`, `Enrollment`), identity tuple types,
`PermissionRequest`/`PolicyDecision` wire types. *Deliverable: the contract A's
`Hub.Client` compiles against is frozen.*

**Phase B1 — Enrollment & admission (manual).**
Self-register → pending → approve, persisted admission registry, token admission +
mTLS Worker identity. Always-run vs gated branching. *Deliverable: processes can
enroll; the Hub knows who exists; always-run runs Hub-independently.*

**Phase B2 — Policy tier (a) + reporting.**
`ReportingPolicy` ingestion (observe/audit/push-stop) and manual-hold policy
engine. Audit log (append-only). Push `Stop`/`Block` over the control stream.
*Deliverable: the Hub observes all enrolled processes and can manually hold and
stop them.*

**Phase B3 — Liveness & the Worker.**
The per-host Worker: mTLS identity, heartbeat, OS child-handle ownership,
process-exit reporting. Hub-side liveness aggregation + active-execution leases +
restart reconciliation. *Deliverable: the Hub reliably knows what's alive; leases
free correctly on death.*

**Phase B4 — Launch orchestration.**
Worker reads local manifests, `Launch`/exit flow, keep-alive vs exit, optional
resource limits. *Deliverable: the Hub can start non-resident `.exe`s on demand
across hosts.*

**Phase B5 — Policy tier (b): declarative caps.**
Concurrency caps (using B3 leases), time windows, group manual-ordering release
queue. *Deliverable: cross-process governance — caps and ordering.*

**Phase B6 — Read API & reference CLI.**
The query/control surface (06 §12) and the CLI. *Deliverable: B is operable headless;
the read API is available for a dashboard to be built on later.*

## 14. Risks & pitfalls specific to B

1. **The Hub on the critical path.** Gated execution depends on Hub reachability.
   Mitigate with per-job fail-open/closed (inherited from A) and by keeping
   `EvaluateAsync` fast and the gRPC path resilient. Never let an always-run
   process's execution depend on the Hub.
2. **Distributed lease correctness.** Lease liveness must be verifiable. The 06 §8
   layering and 06 §10.1 reconciliation maintain an accurate active-execution count.
   An incorrect count causes concurrency caps to either block indefinitely (slots
   never freed) or over-admit (double counting).
3. **No self-supervision.** The Hub and Worker do not guarantee their own liveness.
   OS supervision (service / systemd / restart policy) is a required deployment
   step (06 §9.3).
4. **Proto is a public, cross-process contract.** A breaking proto change breaks
   every controlled process simultaneously. Version additively where possible.
5. **Security surface.** The Hub can launch and kill processes — a remote-code-
   execution surface. mTLS (Worker layer) and token admission (process layer) are
   required, not optional. An unauthenticated Hub must not be deployed.
6. **Restart re-quarantine.** Persisting admission state prevents a Hub restart
   from quarantining every process and halting gated work.
7. **Clock skew across hosts.** Time windows and zoned times ("10pm in zone Z") are
   evaluated Hub-side. Resolve all governance time against the Hub's clock with
   explicit IANA zones, not host-local time.
8. **Workflow-engine scope creep.** Job-to-job dependencies, DAGs, and preemption
   (tier c) are out of scope (06 §1, 06 §6.2). Build them only after tiers (a)/(b) are
   in production.

## 15. Default decisions

Set unless overridden; each is a `taken` row: ⚑J35 (Worker heartbeat), ⚑J36 (pending-gated work), ⚑J37 (`IHubStore` adapter order), ⚑J38 (Hub topology), ⚑J39 (grouping), ⚑J40 (dashboard).

## 16. Decisions affecting B0/B1 structure

Two settings change the shape of the contracts (B0) and the admission state
machine (B1). The defaults below apply unless changed; changing them later is more
costly than setting them now.

1. **Hub topology — single instance vs HA.** Default: a single OS-supervised Hub
   instance. A single Hub is a single point of governance failure; gated work
   stalls during a Hub outage (always-run work is unaffected, 06 §2). An HA Hub
   requires leader election among Hub replicas over a shared store and must shape
   `IHubStore` from B0. *Default: single instance; HA out of scope.*

2. **Pending-gated work handling.** When a gated process has due work while still
   pending approval: queue-until-approved (default), reject outright, or
   hold-with-deadline. This sets the admission state machine in B1. *Default:
   queue-until-approved.*

---

Both defaults are rows: topology ⚑J38, pending-gated work ⚑J36.

## 17. Central definitions and status for the host

[Extensions Plan A2](02-extensions.md) adds two engine hooks the Hub is the natural central side for:
**D6** `IJobDefinitionSource` (schedules, overrides and user-job instances delivered as data, applied atomically) and
**G5** a per-job status summary (last outcome, next fire, late flag). In YFex.Hosting the same data travels inside the
signed host profile and the host status relay
([`YFex/docs/internal/hosting`](../hosting/README.md)); when B is designed, decide whether the Hub
becomes the jobs part of that central profile rather than a second control channel.

Open as ⚑J53.

## 18. Contract layering as built (JH-P0)

Load-bearing: read before touching Hub contracts.

- **`Hub.Contracts`** = standalone frozen wire types (MemoryPack, no YFex.* / no
  A deps). net8.0;net11.0 so A's net8.0 `Hub.Client` can reference it. Owns:
  `ProcessIdentity`, `PermissionRequest`, `HubPolicyDecision`, enrollment +
  control + host payloads. Enums (`DecisionOutcome`, `HubUnreachableMode`,
  `AdmissionState`) deliberately **mirror** A's enum integer values so casts
  round-trip — keep them in sync if either changes.
- **`Hub.Abstractions`** = Hub-side service contracts (net11.0). Cross-repo
  ProjectReferences into the sibling `C:\Dev\YFex\YFex` repo for `YFex.Cqrs` +
  `YFex.Messaging.Rpc` (those libs aren't published yet; flip to PackageRef when
  they are). Push channels use `IEventChannel<TPush>` with MemoryPack
  `[MemoryPackUnion]` roots (`ProcessControlPush`, `HostControlPush`) for AOT-safe
  polymorphism. Wire payloads live in Hub.Contracts; Hub.Abstractions adds the
  `IEvent`-implementing union wrappers around them.
- **Hub.Client** maps A's structs ↔ wire via `HubContractMapper`. The real
  transport impl (B1) will be net11.0-only (YFex.Messaging is net11.0). A on
  net8.0 still compiles and runs (OpenPolicy/ReportingPolicy) — it just has no
  live Hub transport until B1.

> **Additive extension (driven by the Worker):** `Hub.Contracts/Control/LaunchAcknowledgement.cs`
> adds a `ProcessLaunched` wire type + `LaunchOutcomeKind`, and `Hub.Abstractions`
> adds `ReportProcessLaunchedCommand`. This is the Worker's launch ack (07 §7.1:
> "report to Hub: Launched(pid) | LaunchFailed(reason)") — absent from the original
> B0 `HostControlMessages`. Additive only (06 §14 #4 permits); the frozen
> `HostControlMessages.cs` is untouched.
