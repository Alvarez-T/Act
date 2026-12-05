# 12 — Overview: what it is, what it is not, packages, places, vocabulary, open questions

The first sections of the README before the format change (2026-12-04). Every name here is a proposal until its ⚑ row
is decided; names in code blocks marked `// (sketch)` are illustrations only. Names of existing YFex code were checked
against source on 2026-11-10 ([01](01-current-state-and-inventory.md)).

## 1. What it is, in one paragraph

When two or more copies of the same server run behind a load balancer, the app must still behave as **one**: a tenant's outbox is
sent by one process, the Audit chain of a day has one sequencer, a permission change reaches every process, a process that is being
stopped finishes its requests and hands its work over, and a new version does not write a format that older processes still running
cannot read. **YFex.Cluster gives app and library code those guarantees** with a few small contracts — **lease with fencing token,
single worker per key or scope, cross-node notice, node list, health and drain** — and engines per place (in memory, SQL through
YFex.Data, and later the shop site through Offline/Installations).

## 2. What it is not (agreed with the user, ⚑CL2)

| Not | Who does it | Cluster's part |
|---|---|---|
| **Routing traffic** (load balancing, TLS termination, sticky cookies) | the platform: nginx, YARP, cloud balancers, Kubernetes services, IIS ARR | readiness that tells the balancer when to stop sending (06 §1); notes for balancer settings (06 §6) |
| **Scaling servers or storage** (adding pods, scale sets, bigger databases, replicas) | the platform: Kubernetes HPA/KEDA, cloud scale sets, managed database growth | nodes are safe to add/remove (join, leases, drain); health; the **signals** the platform scales on (queue lengths, request rate, latency) as YFex.Logging metrics; **per-tenant, per-hour load history** for scheduled scaling ([07](07-scaling-and-storage.md)) |
| **Storage growth** (old rows, big tables) | each owner's retention, archiving and partitioning (Audit seals, Logging storage, Jobs history) + YFex.Data | none ([07 §4](07-scaling-and-storage.md)) |
| **Dead letters** | their owners: Messaging (offline outbox → `ISyncFailureLog`), Jobs (`JobRunStatus.DeadLettered`, history, observer), Notifications (outbox states) | only that **one node** replays or handles a given item |
| **Retry policy** (delays, budgets, breakers) | YFex.Resilience | none |
| **Consensus among shop terminals** (Raft, Paxos) | nobody: not built (⚑CL23) | the site engine is a coordinator lease from the broker, low-stakes work only ([09](09-site-engine.md)) |
| **Money or fiscal decisions at the shop** | central, or Offline's allowance model | refuses: such work requires a **fenced** lease, which a site cannot grant (⚑CL24) |

## 3. Shape and packages

| Package | Contents | Depends on |
|---|---|---|
| `YFex.Cluster` | contracts (`ClusterNodeId`, `LeaseKey`, `FencingToken`, `Lease`, `IClusterLeases`, `IClusterWorker`, `IClusterNotices`, `IClusterMembership`, `IClusterHealth`), the **engine seam** `IClusterEngine` (public: Offline implements the site engine), the **in-memory engine** (single node: leases granted at once), the worker runner, the drain coordinator, placement (rendezvous hashing), Meter `YFex.Cluster`, `AddYFexCluster` | YFex core, YFex.Resilience (per-tenant limits), `Microsoft.Extensions.Hosting.Abstractions` |
| `YFex.Cluster.Data` | the **SQL engine** over YFex.Data: lease table with fencing, node table with heartbeat, notices (Postgres `LISTEN/NOTIFY`, polling table elsewhere), later counters, duplicate filter, load history; schema through YFex.Data's `SchemaInstaller` | the above + YFex.Data (+ the dialect package the app picks) |
| `YFex.Cluster.Testing` | `ClusterHarness`: several nodes in one process, fake time, a fake database that can be cut from one node, paused nodes, skewed clocks | the above + YFex.Time.Testing |
| tests, AotSmoke, Benchmarks | `.Tests` (Windows and Linux; the Postgres suite in Docker through `linuxKit`), `.AotSmoke` (0 warnings), BenchmarkDotNet | |

**No `.Public` package** (⚑CL1): the main package is small (BCL + abstractions), so adopters and the site engine reference it
directly. **No OS package**: the per-OS parts (stop signals, service hosts) belong to YFex.Hosting and the ASP.NET Core host
([08 §1](08-platforms-security-aot.md)). **No third-party package**: Postgres `LISTEN/NOTIFY` comes through the Npgsql driver that
YFex.Data.Postgres already uses. **No core types** except an optional link from core `NodeIdentity` to an `InstallationId` (⚑CL4).

## 4. The three places (main design: 04)

| | **Vendor cloud** (primary user) | **On-premises central** | **Shop site** (last phases) |
|---|---|---|---|
| Processes | many, short-lived, behind a balancer, added/removed by the platform | usually **one**, sometimes two for failover | the broker + terminals of one store |
| Shared state | managed Postgres | Postgres, SQL Server or SQLite | **none**: no shared database; splits are normal |
| Engine | `YFex.Cluster.Data` (Postgres) | in-memory (one node, costs nothing); `.Data` per dialect for two | **site engine implemented by Offline/Installations**, broker as coordinator |
| Node identity | per process; **not** enrolled as installations | per process, optionally linked to the `Central` installation | the installation itself (evidence key, mTLS) |
| Guarantee | **fenced** | **fenced** | **best effort** (a split can run work twice): low-stakes work only |
| Extra | per-tenant spread of background work, per-tenant fairness (noisy neighbour) | failover in seconds, no extra infrastructure | same contracts as central, so app code does not change |

## 5. Vocabulary

| Term | Meaning | Example |
|---|---|---|
| **Node** | one running server process that joined the cluster; a new process start is a new node | `central-7f9c` pod, started 10:02 |
| **Lease** | the right of one node to own a **key** for a short time, renewed while held | `audit.sequencer:0=farmaviva/2026-11-10/standard` |
| **Fencing token** | a number that grows every time a key changes holder; stores refuse writes carrying an older one | token 42 → node crashes → new holder has 43 |
| **Single worker** | a long-running loop that runs on exactly one node per key or per scope, taken over when its node goes | the delivery-orders poller of FarmaViva |
| **Notice** | a small best-effort message to every node ("permissions of everyone changed"); a hint, never data | `authorization.all-changed` |
| **Drain** | the steps a stopping node takes: not ready → finish requests → hand over leases and workers → close WebSockets → leave | rolling deploy, scale-in, Windows service stop |
| **Placement** | which node *should* own a per-scope key (rendezvous hashing over ready nodes); the lease decides who *does* | FarmaViva's outbox prefers node B |
| **Engine** | the implementation behind the contracts in one place | in-memory, SQL (`.Data`), site (Offline) |
| **Guarantee** | what an engine promises: **Fenced** (exclusive, checked by the store) or **BestEffort** (may overlap during a split) | central = Fenced, shop = BestEffort |

Pharmacy words (FarmaViva, Loja Centro, SNGPC, iFood) appear **only in examples**. The library knows nodes, keys, scopes
(`TenancyPath`), workers and notices.

## 6. Open questions (not blocking the decisions)

- **Redis as an optional engine** for very large clouds (leases and notices without database load). Not needed while one Postgres
  serves the cloud; would be an optional package (third-party client) if measured.
- **Several databases in the cloud** (tenants sharded across Postgres servers): leases of a tenant would live in the tenant's
  database. v1 assumes one coordination database per cluster; sharding is a later design with YFex.Data.
  **2026-11-11:** one cluster per region (agreed). Tenant placement, routing, residency, moves, replicas, region failover and
  backups/restore are designed in [databases-and-backups](../databases-and-backups/README.md) (⚑DB1–⚑DB30); tenant
  registration, home region and residency in [tenancy](../tenancy/README.md) (⚑TN1–⚑TN18).
- **Kubernetes Lease objects** (`coordination.k8s.io`) as an engine: avoided (cluster API credentials in the app, not portable to
  on-premises).
- **Who decides the scaled-in node?** Kubernetes picks the pod; Cluster only drains whatever is stopped. A "prefer to stop nodes
  holding few leases" hint (pod-deletion-cost annotation) could come with the metrics phase.

## 7. Related designs

Related: [licensing 10](../licensing/10-phases-and-acceptance.md) (LC-P3/P4 decisions 2026-11-10), [audit 06 §4](../audit/06-tamper-evidence.md)
(sequencer), [notifications README ⚑N9](../notifications/README.md), [installations 06](../installations/06-site-mesh.md) (site mesh),
[offline 11 Phase 4](../offline/11-phases-and-acceptance.md) (broker choice 4f), [hosting](../hosting/README.md) (⚑H1, one host per
machine), [data-schema 04](../data-schema/04-migrations-and-versioning.md) (migrations).
