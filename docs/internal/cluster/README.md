# YFex.Cluster — Design

> Status: proposed 2026-11-10 · prefix ⚑CL1–CL33 · open 22 · next CL-P0
> Kind: infrastructure library · Repos: YFex.Cluster (proposed) · Origin: 2026-11-10, while planning Licensing LC-P3/P4 we found no YFex library coordinates several server processes

## Now

- next: CL-P0 — the user answers the open ⚑CL rows; ask Data for DA1
- waiting on user: ⚑CL10–CL12, ⚑CL15–CL33
- blocked: CL-P1 by ⚑CL12
- blocked: CL-P2 by ⚑CL22
- blocked: CL-P3 by ⚑CL19
- blocked: CL-P4 by ⚑CL10
- blocked: CL-P5 by ⚑CL17
- blocked: CL-P6 by ⚑CL20
- blocked: CL-P8, CL-P9 by ⚑CL23
- todo: ecosystem fit rows for the libraries of the infrastructure map the design does not name yet

## Goal

Several server processes behaving as one: when two or more copies of the same server run behind a load balancer, a tenant's
outbox is sent by one process, the Audit chain of a day has one sequencer, a permission change reaches every process, a
stopping process finishes its requests and hands its work over, and a new version does not write a format older processes
cannot read. YFex.Cluster gives app and library code those guarantees with small contracts (lease with fencing token, single
worker per key or scope, cross-node notice, node list, health and drain) and engines per place: in memory, SQL through
YFex.Data, later the shop site through Offline/Installations.
Not: routing traffic, scaling servers or storage, dead letters, retry policy, consensus among shop terminals, money or fiscal
decisions at the shop (12 §2).

## Files

| File | Answers |
|---|---|
| [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | what exists today (file:line), per library; defects found while checking |
| [02-model-and-contracts.md](02-model-and-contracts.md) | node, node list, lease, fencing token, keys, single worker, notice, health, features, engine seam, metrics |
| [03-api-and-examples.md](03-api-and-examples.md) | dev-side code first: composition roots per place, delivery poller and Audit sequencer before/after, notices, drain, tests |
| [04-three-places.md](04-three-places.md) | main design: vendor cloud (spread, fairness), on-premises central (one node free, failover, dialects, identity), shop site |
| [05-leases-fencing-and-engines.md](05-leases-fencing-and-engines.md) | lease algorithm, fencing, timing and clocks, node table, notices, counters, duplicate filter, engines per dialect |
| [06-health-drain-upgrades-operations.md](06-health-drain-upgrades-operations.md) | health, drain, rolling upgrades, maintenance mode, clock check, sticky sessions, admin view |
| [07-scaling-and-storage.md](07-scaling-and-storage.md) | the split between the platform and YFex: what scales what, metrics, per-tenant hourly history, storage growth |
| [08-platforms-security-aot.md](08-platforms-security-aot.md) | per-OS / per-host differences, threats, node trust, privacy, AOT |
| [09-site-engine.md](09-site-engine.md) | the shop: contracts, the site engine by Offline/Installations, low-stakes rule, scenarios |
| [10-phases-and-acceptance.md](10-phases-and-acceptance.md) | working rules, requests to other libraries (§2, §6), dependencies, what each phase builds and its acceptance |
| [11-work-classes-priority-and-control.md](11-work-classes-priority-and-control.md) | work classes, priority shares, load shedding, node roles/pools, per-class metrics, runtime policy, provisioning kept outside |
| [12-overview.md](12-overview.md) | what it is and is not, packages, the three places, vocabulary, open questions, related designs |
| [13-decision-details.md](13-decision-details.md) | full text of the ⚑CL rows too long for a row, and the user's words on them |
| [decisions.md](decisions.md) | every ⚑CL decision |
| [log.md](log.md) | what was decided and built, when |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| CL-P0 | planned | — | the user answers the open ⚑CL rows; Data asked for DA1 (unblocks Installations' durable registry) | 10 §4 CL-P0 |
| CL-P1 | blocked 2026-12-04 by ⚑CL12 | CL-P0, ⚑CL12, ⚑CL16, ⚑CL24, ⚑CL26, ⚑CL27 | repo `YFex.Cluster`, contracts, in-memory engine, worker runner, drain coordinator, `ClusterHarness`, work-class metadata | 10 §4 CL-P1 acceptance |
| CL-P2 | blocked 2026-12-04 by ⚑CL22 | CL-P1, ⚑CL22 | `YFex.Cluster.Data` on Postgres: schema, leases, `FenceAsync`, heartbeat, `LISTEN/NOTIFY` with polling fallback, sweeps | 10 §4 CL-P2 acceptance |
| CL-P3 | blocked 2026-12-04 by ⚑CL19 | CL-P2, ⚑CL19 | host integration (Web WE1/WE2, Messaging ME3, Hosting HO1–HO3) and first adopters through their owners (Licensing, Authorization, Notifications, Persistence) | 10 §4 CL-P3 acceptance |
| CL-P4 | blocked 2026-12-04 by ⚑CL10 | CL-P3, ⚑CL10, ⚑CL11, ⚑CL28, ⚑CL30, ⚑CL31 | per-tenant spread, fairness, metrics, hourly load history; work-class shares, roles, per-class metrics | 10 §4 CL-P4 acceptance |
| CL-P5 | blocked 2026-12-04 by ⚑CL17 | CL-P4, ⚑CL17, ⚑CL18 | shared counters (exact, block) and duplicate filter; owners' bridges | 10 §4 CL-P5 acceptance |
| CL-P6 | blocked 2026-12-04 by ⚑CL20 | CL-P5, ⚑CL20, ⚑CL21, ⚑CL25, ⚑CL29, ⚑CL32 | runtime work policy, load shedding, feature tags and latch, minimum version, maintenance, clock check, admin view | 10 §4 CL-P6 acceptance |
| CL-P7 | planned | CL-P6 | SQL Server and SQLite engines (on-premises), two-node failover on Windows services | 10 §4 CL-P7 acceptance |
| CL-P8 | blocked 2026-12-04 by ⚑CL23 | CL-P7, ⚑CL23 | site engine by Offline/Installations (OF1, OF2, IN4): peer channel, coordinator table, ranking fallback | 10 §4 CL-P8 acceptance |
| CL-P9 | blocked 2026-12-04 by ⚑CL23 | CL-P8 | site scenarios end to end with `InstallationHarness` + `ClusterHarness` | 10 §4 CL-P9 acceptance |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `NodeIdentity` (+ optional `Installation`, LO1), `TenancyPath` scopes, `ITrustedClock` | ⚑CL3, ⚑CL4 |
| YFex.Data | used | SQL engine (`YFex.Cluster.Data`), schema through `SchemaInstaller`, migration lock, dialect primitives (DA1–DA4) | ⚑CL5, ⚑CL20 |
| YFex.Resilience | used | bulkhead `PerScope` for per-tenant fairness; quota on Cluster counters; runtime limits and admission gate (RE1–RE4) | ⚑CL11, ⚑CL17, ⚑CL29 |
| YFex.Time | used | trusted time for the clock check; `YFex.Time.Testing` fake time in the harness | ⚑CL22 |
| YFex.Jobs | fits | scheduler and claims on Cluster leases, one-node maintenance as workers, work classes on jobs (JO1–JO6) | ⚑CL8, ⚑CL27 |
| YFex.Audit | fits | chain sequencer as `WorkerPerScope` with fencing (AU1–AU4) | ⚑CL6 |
| YFex.Notifications | fits | dispatcher as a single worker per tenant, durable claims, quotas (NO1–NO5) | ⚑CL9, ⚑CL17 |
| YFex.Authorization | fits | shared permission versions, signals relayed by notice, `cluster.view` / `cluster.operate` (AZ1–AZ3) | ⚑CL12, ⚑CL25 |
| YFex.Licensing | fits | one activation sender per tenant, `licensing.changed` notice, duplicate filter, exact meters (LI1–LI4) | ⚑CL17, ⚑CL18 |
| YFex.Installations | fits | last-seat race in its own transaction, registry event consumers under leases, node link, site engine pieces (IN1–IN4) | ⚑CL4, ⚑CL15, ⚑CL23 |
| YFex.Messaging | fits | shared idempotency store, Fusion invalidation notices, WebSocket drain, queues per work class (ME1–ME6) | ⚑CL18, ⚑CL19 |
| YFex.Persistence | fits | FusionCache backplane over notices (PE1) | ⚑CL13 |
| YFex.Logging | used | metrics through BCL `Meter`s, `NodeIdentity` in the `.ylog` header (LO1, LO2) | ⚑CL31 |
| YFex.Offline | fits later | site engine with the broker as coordinator (OF1–OF4) | ⚑CL23, ⚑CL24 |
| YFex.Hosting | fits | drain on stop, stop-time extension per host, roles from module profiles (HO1–HO4) | ⚑CL16, ⚑CL30 |
| YFex.Web | fits | health endpoints, HTTP drain, per-scope maintenance, work class on endpoints (WE1–WE5) | ⚑CL16, ⚑CL21, ⚑CL29 |
| YFex.Tenancy | used | scopes as `TenancyPath`; no tenant enumeration (work owners list scopes) | ⚑CL9 |
| YFex.Capabilities | fits | admin view queries | ⚑CL25 |
| YFex.Provisioning | not used | creates machines from Cluster's metrics and capacity hints, outside Cluster | ⚑CL33 |

## Requests

Each owner decides the shape. The first words of Change are the request labels of [10 §2](10-phases-and-acceptance.md) and
§6; they are this design's labels, not the owners' decisions.

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑CL6 | YFex.Audit | — | AU1–AU4: chain sequencer as `WorkerPerScope` with `RequireGuarantee(Fenced)` instead of `pg_try_advisory_lock`, `FenceAsync` per seal batch, `OpenChains` scopes + `audit.inbox` notice, unsealed gauges | no | CL-P3, CL-P4 |
| ⚑CL8 | YFex.Jobs | — | JO1–JO6: atomic `ClaimDueAsync`, `IJobStore` lease replaced by `IClusterLeases` (bridge) or deleted, one-node maintenance as workers, optional no-overlap lease, backlog gauges, work classes on jobs | yes (`IJobStore.TryAcquireLeaseAsync` / `ILease` replaced or deleted) | CL-P4 |
| ⚑CL9 | YFex.Notifications | — | NO1–NO5: dispatcher as `WorkerPerScope`, claimer + claim expiry on `Sending`, `OutboxScopes` + notice, quotas on Cluster counters, outbox gauges | no | CL-P3 |
| ⚑CL12 | YFex.Authorization | — | AZ1–AZ3: shared `IPermissionVersions`, `IAuthorizationSignals` relayed by notice, `ClusterPermissions` in the normal catalogs | no | CL-P3 |
| ⚑CL17 | YFex.Resilience | — | RE1, RE3, RE4: quota on Cluster counters (bridge), limits that change at runtime, priority-aware admission gate; RE2 exists | no | CL-P5, CL-P6 |
| ⚑CL18 | YFex.Licensing | — | LI1–LI4: one activation sender per tenant, `licensing.changed` notice with a durable version, duplicate filter for check-in nonces, exact meters | no | CL-P3, CL-P5 |
| ⚑CL4 | YFex.Installations | — | IN1–IN4: last-seat race under a transaction-scoped lock (not a lease), registry event consumers under leases, `NodeIdentity.Installation` on central nodes, site engine pieces | no | CL-P3, CL-P8 |
| ⚑CL18 | YFex.Messaging | — | ME1–ME6: shared `IIdempotencyStore`, `messaging.fusion.invalidate` notices, WebSocket drain participant, no-sticky docs, queues per work class | no | CL-P3, CL-P5 |
| ⚑CL13 | YFex.Persistence | — | PE1: FusionCache backplane over `IClusterNotices` (bridge package) | no | CL-P3 |
| ⚑CL5 | YFex.Data | — | DA1–DA4: transaction-scoped named lock per dialect, "schema at version N", statements on the caller's connection, database clock function per dialect | no | CL-P2, CL-P6 |
| ⚑CL4 | YFex.Logging / core | — | LO1, LO2: `NodeIdentity.Installation` written in the `.ylog` header; meter guidance (no per-tenant dimensions) | no | CL-P2 |
| ⚑CL23 | YFex.Offline + YFex.Installations | — | OF1–OF4: `SiteClusterEngine` (BestEffort) with the Active broker as coordinator, away policies, overlap detection at central | no | CL-P8, CL-P9 |
| ⚑CL16 | YFex.Hosting | — | HO1–HO4: drain on stop, stop-time extension per host, drain per module generation, roles and signed work policy from the profile | no | CL-P3, CL-P6 |
| ⚑CL16 | YFex.Web | — | WE1–WE5: `MapYFexHealth`, HTTP drain participant, per-scope maintenance middleware, per-tenant request counting, `WithWorkClass` | no | CL-P3, CL-P6 |
