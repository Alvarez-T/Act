# 13 — Decision details

The text of ⚑CL rows that did not fit a 600-character row, as proposed on 2026-11-10 and 2026-11-11 and as answered by the
user on 2026-11-11. The row in [decisions.md](decisions.md) holds the state.

## 1. Fencing (⚑CL6)

Proposal: every lease carries a **`FencingToken`** that grows on every change of holder. Writes that must be exclusive call
`lease.FenceAsync(connection)` inside their own transaction (one `UPDATE … WHERE token = @t AND holder = @me` on the lease row):
0 rows → `LeaseLostException`, the transaction rolls back. External side effects (an SMS, a marketplace call) cannot be fenced:
they rely on idempotency keys.

User, 2026-11-11: **opt-in**, plus guidance for AI agents and docs (rule/skill text: "exclusive database write under a lease →
evaluate `FenceAsync`; external side effect → idempotency key"), so it is not forgotten.

## 2. Single worker and Jobs (⚑CL8)

Proposal: `IClusterWorker.RunAsync(ClusterWorkContext, CancellationToken)`; registered in one line: `cluster.Worker<T>(key)`
(one in the cluster) or `cluster.WorkerPerScope<T>(key, scopes)` (one per tenant). The token fires on stop, drain **or lease
lost**. No attribute or generator in v1. Alternatives: `[ClusterWorker]` + generator (one line of registration does not need
one); wrapping `BackgroundService` (cannot stop the loop when the lease is lost).

User, 2026-11-11: **option C**: Cluster workers for always-on loops; Jobs adopts Cluster leases for its scheduler/claims; a Jobs
`[Singleton]` attribute on Cluster comes later. The worker contract above ([02 §4](02-model-and-contracts.md)) is how the
always-on loops run; what Jobs adopts is in [10 §2.2](10-phases-and-acceptance.md).

## 3. Work classes (⚑CL27)

Added 2026-11-11 at the user's request: "the domain defines the work, the cluster groups and controls". The domain declares a
class id and default `WorkPriority` (Background…Critical) on workers, jobs and endpoints; Cluster carries the label and knows
no domain names; at most 32 classes per cluster. Design in [11](11-work-classes-priority-and-control.md).

## 4. Runtime control (⚑CL32)

User: "configurable at runtime by my vendor API/orchestrator". Layers: code defaults < app config < **versioned cluster
policy** (`cluster.work_policy`) < scope overrides < **temporary overrides with expiry**. Changed by audited Cqrs commands
(`SetWorkPolicy`, `SetNodeRoles`, `PreviewWorkPolicy`, `RevertWorkPolicy`; permission `cluster.operate`), validated, spread by
notice + version re-read; last good version kept. On-premises: the policy arrives **signed** on the existing vendor → central
channel (which channel: open; HO4 or Licensing, decided in CL-P6).

## 5. Creating machines (⚑CL33)

**Not Cluster**: nodes never hold credentials that create machines. A separate control-plane component owned by the vendor
(proposed **`YFex.Provisioning`**: Kubernetes operator/API first, Pulumi or cloud SDKs later, Hosting profiles on premises)
gets its own design plan and reads Cluster's metrics and capacity hints. Plan written 2026-11-11:
[provisioning](../provisioning/README.md) (⚑PV1–PV27).

## 6. Clauses shortened in other rows

- ⚑CL3: an IIS overlapped recycle or two services on one machine are two nodes.
- ⚑CL5: dialect locks are `pg_advisory_xact_lock` and `sp_getapplock`.
- ⚑CL7: the user approved it "with timings configurable (default and per key)".
- ⚑CL9: Tenancy has no tenant enumeration (`ITenantStore` looks up by id only).
- ⚑CL12: engines are in-memory; Postgres `LISTEN/NOTIFY`; a polling table (SQL Server, SQLite, fallback); later the Messaging
  bus.
- ⚑CL14: the user approved it "with heartbeat interval and gone-timeout configurable".
- ⚑CL15: on-premises evidence keys are the Installations `Central` role's.
- ⚑CL16: liveness = process responsive; the wait for the balancer is a configurable delay; finishing requests has a budget.
- ⚑CL17: a block is, for example, 100 SMS; block mode never over-spends.
- ⚑CL20: a feature tag looks like `audit.seal.v2`.
- ⚑CL22: the 5 s limit is the lease margin.
