# 04 — Decision details

Full text of the decisions whose rows in [decisions.md](decisions.md) are shortened to fit a row, and the proposals the user
accepted with the answers of 2026-11-11 (the user's own words are in the log entry of that day). Each subsection holds what holds
now; the row keeps the id, state and alternatives.

## 1. Placement, routing, residency, moves, replicas, failover

### 1.1 ⚑DB1 Where placement lives

**Split by level:** region and residency in **YFex.Tenancy.Registry** + core types (⚑TN1, ⚑TN3); tenant → **database inside the
region** in new package **`YFex.Data.Placement`** in the YFex.Data repo (+ bridge `YFex.Data.Placement.Cluster`); tenant → **bucket
inside the region** in YFex.Files (⚑DB27).

Alternatives (cost): everything in `YFex.Data.Placement` (Files and Backup would reference Data to learn a region); a new repo
`YFex.Regions` (a second catalog that must agree with the tenant registry). Details: 03 §1, 06, [tenancy](../tenancy/README.md).

### 1.2 ⚑DB3 Catalog storage

One **`placement.tenants`** table in the **global catalog database** (the same database as the tenant registry, ⚑TN15; small,
replicated by the platform, readable from every region), cached per node, versioned; refresh on a Cluster notice and every 60 s.
On-prem: **static catalog** from configuration (one database, no table).

Accepted with the answer of 2026-11-11 ("without leaking anything"): the catalog holds no secrets (DB5) and no tenant personal data:
`TenancyPath`, database id, version, state only; read access by a read-only role; changes are audited commands; per-node cache in
memory only.

### 1.3 ⚑DB4 API for app code

App code **never passes router + scope**: (1) commands and most handlers keep injecting a scoped **`YFexConnectionFactory`**, already
routed to the current tenant (primary, or a replica when the query is configured for it, ⚑DB29); (2) explicit choice inside a
method: **`ITenantDatabase`** (`Write()`, `Read(maxLag)`) for the current tenant. **`IDatabaseRouter.RouteAsync(TenancyPath,
DataIntent)`** stays for infrastructure code working on *another* tenant (backup, moves, registry). Row security keeps working:
factories still carry `RowSecurity`.

Accepted with the answer of 2026-11-11 (extend `YFexConnectionFactory`/`YFexConnection` or add `ITenantDatabase`?): **keep
`YFexConnectionFactory` unchanged** (it already takes a `Func<DbConnection>`): Placement registers it **scoped**, with the delegate
resolved by the router for the current tenant — app code changes nothing. **No tenant on `YFexConnection`**: a connection is already
bound to one database, switching tenant on it would bypass routing and row security. `ITenantDatabase` stays a small optional service
only for an explicit `Write()` / `Read(maxLag)` choice inside one method.

Alternatives (cost): `IDatabaseRouter` + `ITenancyAccessor` in every handler (noise; easy to pass the wrong scope); a connection
string in `ITenantInfo` (mixes secrets into tenant records). Details: 06 §3, 05 §2.

### 1.4 ⚑DB6 Sharding model

**Tenant-per-database-server pool**: many tenants per database (row security), a big tenant may get its own database (`Dedicated`).
No sharding inside one tenant.

Accepted with the answer of 2026-11-11 (configurable through rules, automatic, or fixed by dev/registry): three layers, highest wins:
(1) **operator / tenant registry pin**; (2) **rules in `IPlacementPolicy`** (e.g. plan = Enterprise → `Dedicated`; size > N GB or
load > N → *suggest* `Dedicated`); (3) dev default. New tenants are placed automatically; **moving an existing tenant is only
suggested** (alert + one-click move command), never automatic, because a move pauses writes.

### 1.5 ⚑DB9 Moving a tenant

**Copy → catch up → short write pause → switch → verify → retire**: logical copy of the tenant's rows (same code as the per-tenant
backup), catch-up by change tracking, then Cluster **maintenance mode for that tenant** (⚑CL21) for seconds, final delta, placement
version +1, notice, old rows kept read-only for N days then deleted. Fencing: the placement version is checked when a connection is
opened for writes.

Alternatives (cost): dump/restore with the tenant offline for minutes–hours; logical replication per tenant (Postgres-only,
publication per tenant does not scale). Details: 07 §1.

### 1.6 ⚑DB10 Read replicas

**Opt-in per query**, declared in the Aggregate Configuration (⚑DB29) or `ITenantDatabase.Read(maxLag)`; the router measures lag
(platform metric or `pg_last_xact_replay_timestamp()`) and falls back to the primary when lag > max; a request that just wrote reads
its own writes from the primary (session stickiness window, default 5 s).

Accepted with the answer of 2026-11-11 (default?): **Primary** (`ReadFromPrimary`) for every query unless it opts in; the global
default in Placement options can be changed per app.

## 2. Backup and restore

### 2.1 ⚑DB13 Whole-database backups

**Platform first**: managed PITR in the cloud, pgBackRest/WAL-G or SQL Server Agent on-prem when the customer has them; YFex.Backup
**records** them as `PlatformOwned` sources and checks they are fresh. YFex.Backup **drives** native tools only where nothing else
exists (small on-prem, SQLite, sites).

Accepted with the answer of 2026-11-11 (configurable counts and intervals, e.g. 1 last month, 1 per week, last 3 days): yes, the
schedule (how often) is separate from keep rules (how many). Example `Schedule.Daily(02:00)` + `Keep.Daily(3).Weekly(4).Monthly(1).Yearly(0)`
= the last 3 daily, 4 weekly, 1 monthly set. Per policy, per scope (database, tenant, site).

### 2.2 ⚑DB15 Point-in-time restore

**Whole database only**, by the platform/native tooling. "Restore one tenant to 14:32" = PITR into a **scratch database**, then
per-tenant export from the scratch, then import (⚑DB16). YFex never replays WAL itself.

Accepted with the answer of 2026-11-11 (does it need a special column in every table?): **no.** PITR is whole-database from the
database's own log (WAL / SQL Server log backups): no column. The tenant is then cut out of the scratch database by the **tenant
column row security already uses** (`RowSecurityCatalog`, request DA2); tables without one are declared by their owner
(`ITenantDataSet`).

### 2.3 ⚑DB16 Restoring one tenant into a live shared database

Under **tenant maintenance mode** (⚑CL21): export current rows (safety copy) → delete tenant rows → import → re-apply erasure ledger →
bump placement version + Cluster epoch for that tenant → resume. Audit chains of the tenant are **not rewound**: the restore is an
audited event, and audit rows come back only from the Audit archive.

Accepted with the answer of 2026-11-11 (while paused, can replica reads, jobs, or async commands continue?): **async commands**:
accepted and **queued** (outbox/messaging), run after resume. **Jobs** for that tenant: deferred, run after resume (no lost fires,
⚑DB22 rule). **Sync commands**: refused with "tenant in maintenance" + Retry-After. **Reads**: off by default (the replica replays the
restore's deletes/imports, so it would show half-restored data); optional `ReadDuringRestore = SafetyCopy` serving reads from the
safety export in a scratch database for long restores.

### 2.4 ⚑DB17 Backup storage locations

`IBackupDestination`; built-in **local folder**; others through **`YFex.Backup.Files`** (S3, Blob, SFTP, SMB share). Policy names
**≥ 2 destinations** for production (3-2-1: one off-site / other region), with **immutable** (object lock / WORM) where the store
supports it.

Accepted with the answer of 2026-11-11 (configurable; options for cloud providers): built-in local folder / UNC share / USB; via
`YFex.Backup.Files`: **S3 API with Object Lock** (best default: one driver covers AWS S3, MinIO, Wasabi, Backblaze B2, Cloudflare R2),
**Azure Blob** with immutability policy, **Google Cloud Storage** with bucket lock, **SFTP**, SMB/NFS. Recommended pair: local +
S3-compatible with Object Lock in another region/site.

### 2.5 ⚑DB24 Shop-site backups

Broker store: SQLite online backup nightly + **upload to central** through Offline/Installations (sealed to central's ring) + optional
local USB; terminals: none by default (they resync from broker/central), opt-in for terminals holding unsent sales.

Accepted with the answer of 2026-11-11 (respect the broker rules), checked against Offline ⚑O20/⚑O2: the broker stays **generic** (no
app code, no central secrets); what it backs up is **its own broker store** (roster, custody envelopes, budgets, site time), never a
business database; sealed to **central's** ring, so the broker cannot read old sets; it is a module of the generic broker host (HO1),
not app code; only the active broker (⚑O2) runs it; a replaced broker restores from central's copy then resyncs.

### 2.6 ⚑DB25 Restore permissions and audit

**Keep** permissions (`backup.restore`, `placement.move`, …) and Audit events: a restore changes or brings back personal data (LGPD
evidence) and is cheap with Authorization already built; every backup/restore/move/delete is an Audit event. **Drop the mandatory
two-person approval**: make it an optional policy (`RequireApproval`), off by default, suggested for cloud whole-database restore and
failover.

The proposal before the answer: restore and move are **commands** with permissions `backup.restore`, `placement.move` (two-person
approval for whole-database restore in the cloud, Authorization inline approvals); every backup/restore/move/delete is an Audit event.

### 2.7 ⚑DB26 Phase order ("start small")

P1 **on-prem/site SQLite + SQL Server native backup to a local folder, encrypted, checked, retained, restorable**; P2 off-site via
Files + restore drills + platform-owned records; P3 static placement catalog + router (one database, zero behaviour change); P4
per-tenant export/restore; P5 multi-database catalog + new-tenant policy + residency; P6 tenant move; P7 replicas; P8 region failover;
P9 site upload; P10 Postgres native on-prem + PITR orchestration.

Alternative (cost): placement first (cloud's need, but nobody restores anything until P5). Details: 11 §4.

### 2.8 ⚑DB29 Who decides replica reads

The **query declares** its tolerance in the **Cqrs Aggregate Configuration**: `b.Query<Q,R>().ReadFromReplica(maxLag)` /
`.ReadFromPrimary()`; commands always primary; a global default in Placement options. The Cqrs pipeline sets core **`ReadFreshness`**
for the query; the scoped factory reads it (Cqrs does not reference Data). Placement owns *which* replica and the fallback; Cluster
only runs the lag probe on one node. An attribute (`[Stale]`) + generator is an optional shortcut later. Name chosen to avoid the
existing cache method `StaleAfter`.

Alternatives (cost): a generator/attribute as the main way; Cluster or an orchestrator deciding (they cannot know if a query tolerates
old data). Details: 07 §2, 05 §3.

## 3. Ecosystem fit found while building DB-P1

⚑DB31–DB33 were written under the ecosystem-fit rule (`docs/agent/rules/ecosystem-fit.md`, added 2026-11-12), which postdates this
design; DB-P1 is built on the recommended option of each. The full per-library fit table this design still lacks is ⚑EG2 of the
[ecosystem-fit review](../../agent/ecosystem-fit-review-2026-11-12.md); two integrations DB-P1 touched are already decisions there:

- **⚑EG4 (Orchestration for restore and tenant moves).** Interim in DB-P1: restore is **one call**. `NewDatabase`/`ScratchDatabase`
  serve nobody until the operator switches to them and `InPlaceDatabase` is an on-prem disaster step, so a failure (also during
  erasure replay) is re-run from the start. The in-place tenant restore of DB-P4 is the step that needs EG4's answer.
- **⚑EG12 (policies as `[Validatable]` specs).** Interim in DB-P1: constructor checks in `BackupPolicy` and `RetentionRule`; nothing
  is read from configuration yet.

Scheduling of runs and retention passes is already decided (⚑DB22: `YFex.Backup.Jobs`, DB-P2).
