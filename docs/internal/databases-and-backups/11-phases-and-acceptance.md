# 11 — Phases and acceptance

Phase states are in the [README](README.md#phases) Phases table; what was built, commits and test counts are in [log.md](log.md).

## 1. Working rules (every phase)

- **No code before the user confirms ⚑DB1–⚑DB30** ([decisions.md](decisions.md); the answers are in log 2026-11-11 docs). Each phase
  re-reads current source of the libraries it touches.
- `C:\Dev\YFex` is not a git repository; each `YFex.*` sibling is its own Git root. Commit on `main` of the changed repo only when
  the user asks. Before touching an existing file in another repo, copy it to `C:\Temp\dbbackup-backup\<phase>\` (same relative path).
- Requests ([README](README.md#requests)) are done **by their owners**, who decide the shape.
- RoslynMcp for exploration, `dry_run_compile` before non-trivial edits, the `yfex-csharp` skill. No new NuGet package without asking.
- Build `--artifacts-path C:/Temp/dbbackup-artifacts`; AOT smoke 0 IL warnings; tests on Windows **and** Linux (`linuxKit`), Postgres
  and SQL Server suites in Docker.
- Record test counts in [log.md](log.md); keep a memory file (`yfex-databases-backups.md`) current.

## 2. (removed, see README#requests)

## 3. Dependencies

- DB-P1 needs Cryptography (built) and Data (built) only. DB-P3 needs tenancy TN-P1 (core types); DB-P5 needs TN-P3 (regions, residency). DB-P2 needs Files F-P1 (planned) and ideally Jobs `[Singleton]`
  (needs Cluster CL-P2). DB-P6/P8 need Cluster tenant maintenance (CL21 phase). DB-P9 needs Offline 4f and Hosting H0.

## 4. Phases

### 4.1 DB-P0 — Decisions

User confirms ⚑DB1–⚑DB30; repo `YFex.Backup` created from the YFex.Time template; owners acknowledge requests.

### 4.2 DB-P1 — Smallest useful backup (on-prem / site, local folder)

- `YFex.Backup` contracts, runner, local-folder destination, sealing, signed manifest, GFS retention, `index.json` catalog, erasure
  ledger table; `YFex.Backup.Data` with **SQLite online** and **SQL Server native** sources; restore to `NewDatabase`/`InPlaceDatabase`.
- **Acceptance:** a SQLite and a SQL Server (Docker) database are backed up, a byte flip is detected, the set restores into an empty
  database with equal row counts; an erasure done after the backup is re-applied after restore; retention keeps exactly the GFS
  sets over a simulated year (fake clock); Windows + Linux; AOT 0 warnings.

### 4.3 DB-P2 — Off-site, drills, platform-owned records

- `YFex.Backup.Files`, `YFex.Backup.Jobs`, two-destination rule, immutability, restore drills, `PlatformOwned` freshness checks,
  `backup.sets` table, gauges, permissions.
- **Acceptance:** off-site copy to S3-compatible storage (MinIO in Docker) with object lock; delete refused before lock expiry;
  weekly drill result visible; stale platform backup raises the alert.

### 4.4 DB-P3 — Placement catalog + router, one database

- `YFex.Data.Placement` with static catalog and router; scoped factory registration; `ITenantDatabase`; `data.placement` provisioning step.
- **Acceptance:** existing apps run unchanged with the static catalog; 0 B allocated per route on a warm cache (benchmark).

### 4.5 DB-P4 — Per-tenant export and restore

- logical export/import, tenant-data declarations, scratch restore, in-place tenant restore under maintenance, `DataRestored`
  event, portability export.
- **Acceptance:** two tenants in one Postgres; tenant A restored to an earlier export while B keeps writing; B unchanged; A's
  outbox rows marked for review; Audit chain continues with a new segment.

### 4.6 DB-P5 — Several databases

- `SqlPlacementCatalog`, `IPlacementPolicy`, residency checks, notices, `TenantInOtherRegionException`.
- **Acceptance:** 3 databases, 2 regions in Docker; a residency-restricted tenant cannot be placed or backed up outside its region.

### 4.7 DB-P6 — Tenant move

- **Acceptance:** move under write load; pause ≤ 5 s at p95 for a 1 GB tenant; no lost or duplicated rows; stale node write fails.

### 4.8 DB-P7 — Read replicas

- **Acceptance:** lag above max falls back to primary; read-your-writes holds within the window.

### 4.9 DB-P8 — Region failover support

- failover command, runbook, epoch bump, tenants without an allowed region stay paused.
- **Acceptance:** harness: region A cut, failover to B, fencing tokens above pre-failure values, no outbox resend without review.

### 4.10 DB-P9 — Shop-site backups

- broker module, upload to central, USB destination, restore of a replaced broker.
- **Acceptance (with Offline/Installations):** broker replaced from the latest set and resynced; site sets unreadable by other sites.

### 4.11 DB-P10 — Postgres on-prem PITR and platform restore drivers

- `PgBaseBackupSource` + WAL archive folder, PITR to scratch on-prem; optional cloud restore drivers if the user wants them.

## 5. (removed, see log.md)
