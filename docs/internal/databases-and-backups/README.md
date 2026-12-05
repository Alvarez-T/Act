# YFex databases and backups — Design

> Status: building 2026-11-12 · prefix ⚑DB1–DB33 · open 3 · next DB-P2
> Kind: infrastructure library · Repos: YFex.Backup, YFex.Data (package YFex.Data.Placement) · Origin: 2026-11-11, while discussing YFex.Cluster "Several databases in the cloud": tenant placement and backups are not Cluster's job

## Now

- next: DB-P2 — off-site through Files, Jobs bridge, restore drills, platform-owned records
- waiting on user: ⚑DB31, ⚑DB32, ⚑DB33
- blocked: DB-P4 by ⚑EG4 (ecosystem-fit review 2026-11-12: Orchestration for the in-place tenant restore)
- todo: ⚑EG12 (policies as `[Validatable]` specs) and ⚑EG2 (the full ecosystem-fit table) in the ecosystem-fit review
- todo: the owners of the requests below have not acknowledged them

## Goal

Tenant placement over several databases and regions (routing, moves, replicas, failover) and backup and restore. Placement: a small
catalog says which database inside its home region each tenant (`TenancyPath`) lives in, a router opens the right connection, a
move copies a tenant to another database without losing writes. Backup: the database or platform takes whole-database backups and
PITR where it can; YFex.Backup schedules what the platform does not, adds one-tenant export and restore, encryption with YFex keys,
off-site copies through YFex.Files, verification by restoring and retention that respects LGPD erasure, and covers on-premises
centrals and shop sites. Full text: [01 §1](01-overview.md).
Not: coordinating server processes (YFex.Cluster), replicating databases and physical backup engines (the platform), failover
decisions (the operator), storage protocols (YFex.Files), key primitives (YFex.Cryptography), erasure rules (YFex.Privacy, YFex.Audit),
tenant registration and residency (YFex.Tenancy.Registry), sharding inside one tenant (nobody): [01 §2](01-overview.md).

## Files

| File | Answers |
|---|---|
| [01-overview.md](01-overview.md) | what it is and is not, packages and their repos, the three places, vocabulary, open questions, related designs |
| [02-current-state-and-inventory.md](02-current-state-and-inventory.md) | what exists today (file:line), gaps, findings F1–F4 |
| [03-model-and-contracts.md](03-model-and-contracts.md) | placement types, router, move states; backup types, sources, destinations, catalog, manifest, tenant export format |
| [04-decision-details.md](04-decision-details.md) | full text of the longer decisions and of the proposals accepted with the 2026-11-11 answers |
| [05-api-and-examples.md](05-api-and-examples.md) | dev-side code first: composition per place, routed query, replica reads, policies, restore one tenant, owner declarations, tests |
| [06-placement-routing-residency.md](06-placement-routing-residency.md) | unit of placement, catalog, router, new tenants, residency, files per region |
| [07-moves-replicas-failover.md](07-moves-replicas-failover.md) | tenant move, read replicas, in-region HA, cross-region failover runbook |
| [08-backup-and-restore.md](08-backup-and-restore.md) | whole-database, per-tenant, PITR, one-tenant restore, storage, verification, encryption, retention, catalog, files in backups |
| [09-three-places.md](09-three-places.md) | scenarios: vendor cloud, on-premises central, shop site |
| [10-platforms-security-privacy-aot.md](10-platforms-security-privacy-aot.md) | Windows/Linux/macOS, threats, LGPD, AOT |
| [11-phases-and-acceptance.md](11-phases-and-acceptance.md) | working rules, dependencies, what each phase builds and its acceptance checks |
| [decisions.md](decisions.md) | every ⚑DB decision |
| [log.md](log.md) | what was built, when, commits, tests |

Audience: the user first; then the sessions that implement the phases and the owners of Data, Tenancy, Cluster, Jobs, Files,
Cryptography, Installations, Offline, Audit and Privacy.

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| DB-P0 | pushed 2026-12-03 | — | decisions ⚑DB1–DB30; repo `YFex.Backup` from the YFex.Time template; owners acknowledge requests | 11 §4.1 |
| DB-P1 | pushed 2026-12-03 | — | smallest useful backup (on-prem / site, local folder): contracts, runner, sealing, signed manifest, GFS retention, `index.json` catalog, SQLite online and SQL Server native sources, restore | 11 §4.2 acceptance |
| DB-P2 | planned | — | off-site (`YFex.Backup.Files`), `YFex.Backup.Jobs`, two-destination rule, immutability, restore drills, `PlatformOwned` checks, `backup.sets`, gauges, permissions | 11 §4.3 acceptance |
| DB-P3 | planned | [TN-P1](../tenancy/README.md) | `YFex.Data.Placement`: static catalog, router, scoped factory, `ITenantDatabase`, `data.placement` step | 11 §4.4 acceptance |
| DB-P4 | planned | [⚑EG4](../../agent/ecosystem-fit-review-2026-11-12.md) | per-tenant export and restore, tenant-data declarations, scratch and in-place restore, `DataRestored`, portability export | 11 §4.5 acceptance |
| DB-P5 | planned | [TN-P3](../tenancy/README.md) | several databases: `SqlPlacementCatalog`, `IPlacementPolicy`, residency checks, notices | 11 §4.6 acceptance |
| DB-P6 | planned | — | tenant move | 11 §4.7 acceptance |
| DB-P7 | planned | — | read replicas | 11 §4.8 acceptance |
| DB-P8 | planned | — | region failover support: command, runbook, epoch bump | 11 §4.9 acceptance |
| DB-P9 | planned | — | shop-site backups: broker module, upload to central, USB destination, replaced-broker restore | 11 §4.10 acceptance |
| DB-P10 | planned | — | Postgres on-prem PITR (`PgBaseBackupSource`, WAL archive folder) and optional platform restore drivers | 11 §4.11 |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `TenancyPath`, `RegionId`, `ResidencyRule`, `ITenantLocations`, `ReadFreshness` | ⚑DB30 |
| YFex.Data | used | hosts `YFex.Data.Placement`; `YFex.Backup.Data` sources over it | ⚑DB1, ⚑DB4 |
| YFex.Tenancy | used | the registry chooses the region, owns residency, runs the provisioning steps | ⚑DB7, ⚑DB8 |
| YFex.Cryptography | used | `SealedStream`, recipient key rings, key-ring escrow (CR1) | ⚑DB18 |
| YFex.Privacy | used | erasure log and replay after restore (PR1) | ⚑DB21 |
| YFex.Time | used | `TimeProvider` and trusted clock for sets; `YFex.Time.Testing` in the harness | ⚑DB31 |
| YFex.Cluster | fits later | tenant maintenance (⚑CL21), leases, notices, one cluster per region | ⚑DB9, ⚑DB16 |
| YFex.Jobs | fits later | `[Singleton]` scheduling of backups, drills and retention | ⚑DB22 |
| YFex.Files | fits later | destinations, per-region buckets, files in backup sets | ⚑DB17, ⚑DB27, ⚑DB28 |
| YFex.Cqrs | fits later | `ReadFromReplica` / `ReadFromPrimary` in the Aggregate Configuration | ⚑DB29 |
| YFex.Authorization | fits later | permissions, optional approval | ⚑DB25 |
| YFex.Audit | fits later | `backup.*`, `placement.*` events, chain segments after restore | ⚑DB25, ⚑DB33 |
| YFex.Resilience | fits later | retries and timeouts on remote destinations | ⚑DB32 |
| YFex.Orchestration | fits later | restore and tenant moves as orchestrated steps (pending in the review) | ⚑EG4 |
| YFex.Validation | fits later | policies as `[Validatable]` specs (pending in the review) | ⚑EG12 |
| YFex.Installations | fits later | manifest signing keys, site → central upload | ⚑DB24 |
| YFex.Offline | fits later | broker host module, reconciliation after a central restore | ⚑DB24 |
| YFex.Hosting | fits later | backup module in host profiles | ⚑DB22 |
| YFex.Notifications | fits later | outbox declared as tenant data, review after restore | ⚑DB16 |

## Requests

Each owner decides the shape. The first word of Change is the request's label in this design; labels with other designs'
prefixes are not those designs' decisions.

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑DB1, ⚑DB7, ⚑DB8, ⚑DB30 | YFex.Tenancy (Registry) + core | — | TN1: [tenancy plan](../tenancy/README.md): registry, regions, residency, provisioning steps; core `TenancyPath.Root`, `RegionId`, `ResidencyRule`, `ITenantLocations`, `ReadFreshness` | not stated | TN-P1 before DB-P3 |
| ⚑DB29 | YFex.Cqrs | — | CQ1: `QueryConfigurationBuilder.ReadFromReplica(maxLag)` / `ReadFromPrimary()` (distinct from the cache's `StaleAfter`); the pipeline sets core `ReadFreshness` while a query runs | not stated | DB-P7 |
| ⚑DB27, ⚑DB28 | YFex.Files | — | FI2: one logical store → one bucket **per region** + tenant prefix; `files.prefix` provisioning step with `MoveAsync`; object versions readable by time | not stated | DB-P2 / DB-P5 |
| ⚑DB1, ⚑DB4 | YFex.Data | — | DA1: host `YFex.Data.Placement` (+ `.Cluster` bridge); a scoped `YFexConnectionFactory` registration fed by the router | not stated | DB-P3 |
| — | YFex.Data | — | DA2: expose the row-security catalog's table → tenant column map read-only; snapshot transactions per dialect (why: tenant export) | not stated | DB-P4 |
| — | YFex.Data | — | DA3: a "read-only for scope" row-security flag (source after a move; why: 06 §3) | not stated | DB-P6 |
| — | YFex.Tenancy | — | TE1: nothing in contracts; optionally a `ResidencyRule` slot on the app's tenant record (app-defined) (why: Tenancy stays database-free) | not stated | — |
| — | YFex.Cluster | — | CL1r: tenant maintenance (⚑CL21) usable by moves/restores; notice `placement.changed`; **fencing-token bump on `DataRestored`**; one cluster per region (why: 07 §1, 08 §4) | not stated | DB-P4/P6 |
| ⚑DB22 | YFex.Jobs | — | JO1r: `[Singleton]` (⚑CL8 C) for backup/drill/retention jobs; on `DataRestored` recompute next fires, don't repeat recorded fires | not stated | DB-P1 uses one-node host; DB-P2 |
| ⚑DB17 | YFex.Files | — | FI1: `IFileStore` with write-only credentials and immutability capability (S3 Object Lock, Azure immutable policy) | not stated | DB-P2 |
| ⚑DB18 | YFex.Cryptography | — | CR1: sealing of large streams in chunks (or a documented pattern on `RecipientKeyRing`); **key-ring backup/escrow procedure**; built: `SealedStream` (0x82), `KeyRingEscrow`, `KeyRingProvider.RestoreAsync`, procedure [cryptography 06 §8](../cryptography/06-keys-rings-rotation-and-storage.md) (log 2026-11-11 DB-P0) | not stated | DB-P1 |
| ⚑DB24 | YFex.Installations | — | IN1: signing key for site/central manifests; site → central upload channel (resumable) | not stated | DB-P9 |
| — | YFex.Offline | — | OF1: broker host module runs the site policy; reconciliation after a central restore (sites resend what central lost) (why: 09 §2–§3) | not stated | DB-P9 |
| — | YFex.Audit | — | AU1: on `DataRestored`/`TenantMoved`: new chain segment linking to the archived head; events `backup.*`, `placement.*` (why: 08 §4) | not stated | DB-P4 |
| ⚑DB21 | YFex.Privacy | — | PR1: **erasure ledger** writer (subject key id, scope, time) called by every erasure; subject-key crypto-shredding stays Privacy/Audit; file + in-memory log and replay built (`YFex.Privacy.Erasure`, log 2026-11-11 DB-P0); the SQL log waits for `YFex.Privacy.Data` | not stated | DB-P1 (ledger table), DB-P4 |
| — | YFex.Notifications | — | NO1: declare the outbox as tenant data (`backup.TenantData(...)` in its module configuration) with `OnRestore = Review`; no blind resend after restore (why: 05 §6) | not stated | DB-P4 |
| ⚑DB22 | YFex.Hosting | — | HO1: backup module in host profiles (central, broker) | not stated | DB-P1/P9 |
| ⚑DB25 | YFex.Authorization | — | AZ1: permissions `backup.view/run/restore/hold`, `placement.view/move/failover`; inline approval for whole-database restore and failover | not stated | DB-P2 |
| — | every owner with tenant data outside row security | — | ALL: tenant-data declarations in module configuration (`backup.TenantData(...)`; attribute optional later) (why: 02 F2) | not stated | DB-P4 |
