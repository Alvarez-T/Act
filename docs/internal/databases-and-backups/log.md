# YFex databases and backups — Log

## 2026-12-03 · docs · built

- Built: converted to the yfex-doc-format layout. README holds the Status line, Now, Goal, Files, Phases, Ecosystem fit and
  Requests; decisions.md holds ⚑DB1–DB33 in one header, ordered by number; this log holds the old phases file's implementation log and
  the old README status notes. The old README's sections 1–5 and its open questions moved to 01 (overview); the full text of the
  decisions too long for a row and the proposals the user accepted on 2026-11-11 moved to 04 (decision details); the requests
  table of the phases file moved to the README Requests; the phases file keeps working rules, dependencies and phases (its old
  requests and log sections are left as removed stubs). Parts renumbered for reading order: overview 01, current state 02,
  model 03, decision details 04, API 05, placement 06, moves 07, backup 08, places 09, platforms 10, phases 11 (old numbers
  01–09 became 02, 03, 05, 06, 07, 08, 09, 10, 11); references inside and outside the design re-pointed. The
  ecosystem-fit table is built from the libraries the old text names (packages, requests, ⚑DB31–DB33, ⚑EG4, ⚑EG12).
- Decisions: ⚑DB25 recorded as `changed` (the user's answer replaced the mandatory two-person approval with an optional policy)
- Deviations: request labels kept as written (TN1, CQ1, FI2, DA1–DA3, TE1, CL1r, JO1r, FI1, CR1, IN1, OF1, AU1, PR1, NO1, HO1,
  AZ1, ALL); the ⚑ column is filled from the old Why column where it named ⚑DB ids, else `—` with the old reason kept in Change;
  Breaking is `not stated` (the old table had no such column)

## 2026-12-03 · DB-P1 · pushed

- Built: found in YFex.Backup origin/main while converting
- Commits: YFex.Backup 7f8ed46
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked

## 2026-12-03 · DB-P0 · pushed

- Built: found in origin/main of YFex.Backup, YFex, YFex.Cryptography and YFex.Privacy while converting
- Commits: YFex.Backup a049352, YFex 11db902, YFex.Cryptography a8ee2ad, YFex.Privacy 4d41610
- Deviations: the push date was not recorded; this entry and the Phases table use the date it was checked. YFex.Backup `a049352`
  ("DB-P0: YFex.Backup repository skeleton") is not named in the DB-P0 entry below.

## 2026-11-12 · DB-P1 · committed

- Built: DB-P1 in repo `YFex.Backup`.
  **`YFex.Backup`** (→ core, Cryptography, **Privacy**): `BackupContracts.cs` (`BackupSetId` v7, `BackupKind`, `BackupScope`,
  `RetentionRule`, `BackupSetState`, `RestoreTarget`); `BackupSources.cs` (`IBackupSource`, `IBackupPartWriter`, `IBackupPartReader`,
  `BackupSnapshot`, `RestoreRequest`, `RestoredDatabase`, `BackupIntegrityException`); `BackupDestinations.cs` (`IBackupDestination`,
  `LocalFolderDestination`: temp → flush to disk → rename, 0700/0600 on Unix); `BackupCatalog.cs` (`IBackupCatalog`,
  `JsonIndexCatalog` = `index.json` format 1); `BackupManifest.cs` + `ManifestFormat.cs` (manifest format 1, signature file format 1,
  domains `yfex.backup.manifest.v1` / `yfex.backup.part.v1`, registered in
  [cryptography 05 §9](../cryptography/05-formats-and-canonical-encoding.md)); `PartPipeline.cs` (Brotli → `SealedStream`
  to 1–8 recipients with context `[set id, part]`, through `System.IO.Pipelines`; reverse writes a file only when every chunk
  authenticated and the length matches); `BackupRunner.cs` (run → read-back check of every destination → `Checked`; failed runs
  recorded `Failed` and their files removed; warning under two destinations; `ApplyRetentionAsync`); `GfsRetention.cs` (newest set per
  day / ISO week / month / year in the policy's time zone); `BackupVerifier.cs` (`VerifyResult`: signature, part presence, length,
  SHA-256); `BackupRestorer.cs` (verify → unseal → source restore → row-count comparison → `ErasureReplayer` from the set's start
  minus clock skew; `RestoreWithoutErasureReplayAsync` only for throwaway databases).
  **`YFex.Backup.Data`** (→ YFex.Data, YFex.Data.Sqlite, YFex.Data.SqlServer; one package for every dialect, user decision
  2026-11-12): `SqliteOnlineSource` (`BackupDatabase` to staging, `journal_mode=DELETE` in the copy, exact row counts; restore to a new
  file or online over the live database); `SqlServerNativeSource` + `SqlServerStaging` (server/local view of one folder;
  `BACKUP DATABASE … WITH COPY_ONLY, CHECKSUM`; `RESTORE … WITH CHECKSUM` + `MOVE` to the instance's default folders for a new
  database, `REPLACE` under `SINGLE_USER` in place; all names and paths as parameters).
  **`YFex.Backup.Testing`**: `BackupHarness` (fake clock, rings, staging), `InMemoryBackupDestination` (`CorruptByte`), `InMemoryBackupCatalog`.
  **Acceptance:** all items met (SQLite and SQL Server backed up; byte flip detected; restore into an empty database with equal row
  counts; erasure after the backup re-applied; GFS over a simulated year; Windows + Linux; AOT 0 warnings).
- Commits: YFex.Backup 7f8ed46
- Decisions: followed ⚑DB1–DB30; user decided one `YFex.Backup.Data` package for every dialect (no ⚑ id); proposed ⚑DB31, ⚑DB32,
  ⚑DB33 while building (ecosystem fit, open; DB-P1 is built on the recommended option of each, 04 §3); ⚑EG4 (Orchestration for
  restore) and ⚑EG12 (Validation for policies) of the ecosystem-fit review touch DB-P1 and are pending too
- Deviations: changed from the 03 sketch: a source writes parts through `IBackupPartWriter` instead of returning
  `IAsyncEnumerable<BackupStream>` (the runner owns sealing and staging); `BackupScope.Database` is a logical name `string` until
  `YFex.Data.Placement`'s `DatabaseId` exists (DB-P3); the manifest's `ErasureLedgerPosition` became `ErasureReplayFrom` (a time:
  Privacy's log is read by time) and gained `Policy`, `Source`, `Dialect`, `Tables`, `RowCountsExact`; each part has its own data key
  (one `SealedStream` per part) rather than one per set; `RetentionRule` counts only (schedule = DB-P2 Jobs, ⚑DB13).
- Gotchas: seen, not ours: YFex.Data pins `Microsoft.Data.Sqlite` 9.0.1 → `SQLitePCLRaw.lib.e_sqlite3` 2.1.10, which NuGet flags
  NU1903 (high-severity advisory GHSA-2m69-gcr7-jv3q); for YFex.Data's owner. In WSL, Docker containers stop when the VM idles
  between `linuxKit` calls: start the SQL Server container and run the tests in one `linuxKit run`.
- Tests: `YFex.Backup.Tests`, 40: runner/verify/restore (13, incl. byte flip, edited manifest, part moved into another set,
  foreign ring, failed run, two recipients), retention (5, incl. a simulated year with `Daily(3).Weekly(4).Monthly(1)` = exactly 6 sets
  and `7/4/12/1` = the month ends, held/failed sets, time zone), stored formats (10 golden/negative), SQLite (6: restore into a new
  file with equal counts, byte flip, erasure after the backup re-applied, in-place, local folder + `index.json` + Unix modes, no
  overwrite), SQL Server (1, env-gated), architecture (5). Windows 39 + SQL Server 1 (separate run); Linux (WSL) 40/40 with SQL
  Server 2022 Developer in Docker (container `mcr.microsoft.com/mssql/server:2022-latest`, staging bind-mounted at
  `/var/opt/mssql/staging`; env `YFEX_TEST_SQLSERVER`, `…_STAGING`, `…_STAGING_LOCAL`). AOT smoke (SQLite backup to a local folder,
  verify, restore with erasure replay, byte flip): win-x64 and linux-x64 0 IL warnings, exit 0.
- Not verified: not in DB-P1 / open: the erasure **ledger table** stays Privacy's (`YFex.Privacy.Data`, PR1) — restores take any
  `IErasureLog` (file log on-prem/site); no `AddYFexBackup` DI yet (no new package; with the Jobs bridge in DB-P2); the
  schema-version check of 08 §4 step 2 is not done (sources report no versions yet); SQL Server row counts are taken from the live
  database right after the backup (`RowCountsExact = false`); SQL Server **in-place** restore and log backups are untested/not built;
  no directory fsync after rename (same as Cryptography's protected files); Windows folder ACLs are inherited, not set.
- Next: DB-P2

## 2026-11-12 · DB-P0 · committed

- Built: ⚑DB1–⚑DB30 decided (decisions.md). Repo `C:\Dev\YFex\YFex.Backup` created (git `main`, from the YFex.Time template):
  `backup.slnx`; `src/YFex.Backup` (→ core, Cryptography), `src/YFex.Backup.Data` (→ YFex.Backup, YFex.Data),
  `src/YFex.Backup.Testing` (→ YFex.Backup, YFex.Time.Testing), all empty and `IsAotCompatible`; `tests/YFex.Backup.Tests` with
  `ArchitectureTests` (main package never references Data/Files/Jobs/Cluster, the Data bridge references only YFex.Backup + YFex.Data,
  every source project is AOT-compatible; the repo path is stamped into the test assembly so it works with `--artifacts-path`);
  `tests/YFex.Backup.AotSmoke`. `.Files` and `.Jobs` bridges wait for DB-P2. CR1, PR1 and this design committed.
- Commits: YFex.Cryptography a8ee2ad, YFex.Privacy 4d41610, YFex 11db902
- Tests: Windows 4/4, Linux (WSL) 4/4; AOT smoke win-x64 and linux-x64 0 IL warnings, exit 0 (an empty package proves only that the
  projects link).
- Not verified: the owners of the requests (README Requests) have not acknowledged them yet; each is picked up in that owner's own
  session. DB-P0 is done except owner acknowledgements.
- Next: DB-P1

## 2026-11-11 · DB-P0 · built

- Built: prerequisites CR1 + PR1 (no DB phase started); committed 2026-11-12 (see the DB-P0 entry of that day).
  CR1, YFex.Cryptography: `Sealing/SealedStream.cs` (chunked STREAM sealing to 1–8 recipients, golden), `Keys/KeyRingEscrow.cs`
  (escrow export/import, golden plaintext), `KeyRingProvider.RestoreAsync` (store an imported ring, never overwrite); tests
  `SealedStreamTests` (14) + `KeyRingEscrowTests` (6, incl. hybrid ML-KEM); AOT smoke check; procedure in
  [cryptography 06 §8](../cryptography/06-keys-rings-rotation-and-storage.md).
  PR1, YFex.Privacy: `Erasure/ErasureLog.cs` (`ErasureRecord`, `IErasureLog`, `IErasureReplayTarget`, `ErasureReplayer`,
  `ErasureRecordRules`, `InMemoryErasureLog`), `Erasure/FileErasureLog.cs` (JSON lines, fsync per entry, 0600, torn-line tolerant,
  strict otherwise); `ErasureLogTests` (5); AOT smoke check.
- Tests: CR1: Windows 264/265, Linux (WSL, OpenSSL 3.5) 264/265 — the one failure is `ArchitectureTests` flagging
  YFex.Automation's DPAPI store (not this work); AOT 0 IL warnings. PR1: Windows erasure tests 5/5 (two TextScrubber timeout tests
  flake under parallel load, pass alone), Linux 97/97; AOT 0 IL warnings.

## 2026-11-11 · docs · decided

- Decisions: user decided as recommended ⚑DB1, ⚑DB5, ⚑DB7, ⚑DB8, ⚑DB9, ⚑DB11, ⚑DB12, ⚑DB14, ⚑DB18–DB23, ⚑DB26–DB30; user decided
  with additions ⚑DB2, ⚑DB3, ⚑DB4, ⚑DB6, ⚑DB10, ⚑DB13, ⚑DB15, ⚑DB16, ⚑DB17, ⚑DB24, ⚑DB25, whose proposals the user accepted the
  same day (the accepted text is in the rows and in 04; ⚑DB25 is `changed`)

### The user's answers

| Decision | User answer |
|---|---|
| ⚑DB2 | OK, but configurable (e.g. a database for multi-tenant) |
| ⚑DB3 | OK, without leaking anything |
| ⚑DB4 | Extend `YFexConnectionFactory`/`YFexConnection` or add `ITenantDatabase`? |
| ⚑DB6 | Configurable through rules, automatic, or fixed by dev/registry |
| ⚑DB10 | Default? |
| ⚑DB13 | Configurable counts and intervals (e.g. 1 last month, 1 per week, last 3 days) |
| ⚑DB15 | Needs a special column in every table? |
| ⚑DB16 | While paused, can replica reads, jobs, or async commands continue? |
| ⚑DB17 | Configurable; options for cloud providers |
| ⚑DB24 | OK, respect the broker rules |
| ⚑DB25 | User doubts it |

## 2026-11-11 · docs · changed

- Built: revision after user feedback: tenants are keyed by **`TenancyPath`**, never a string; **regions, residency and new-tenant
  registration moved to [YFex.Tenancy.Registry](../tenancy/README.md)** (⚑TN), with the shared types in core (`RegionId`,
  `ResidencyRule`, `ITenantLocations`); **Files** resolves one bucket per region; **backups cover database and files**; replica reads
  are chosen in the **Cqrs Aggregate Configuration** (`ReadFromReplica`), not by a generator; code reads through **`ITenantDatabase`**
  instead of passing router + scope.
- Decisions: rows changed ⚑DB1, ⚑DB3, ⚑DB4, ⚑DB7, ⚑DB8, ⚑DB10, ⚑DB14, ⚑DB17 (before the user's answers; the earlier wording was not
  kept); new ⚑DB27–DB30

## 2026-11-11 · docs · built

- Built: design written (state: DESIGN). Origin: 2026-11-11, while discussing YFex.Cluster ([cluster README](../cluster/README.md),
  section "Several databases in the cloud"). The user agreed: **several regions = one cluster per region**, each with its own
  coordination database; **which database/region a tenant lives in is not Cluster's job** (YFex.Data / Tenancy), and **backups are
  not Cluster's job** (database/platform), though Cluster can make one node run a backup job (lease) and maintenance mode (⚑CL21)
  can pause a tenant during a restore. Jobs will use Cluster leases for single-node scheduled work (⚑CL8 option C, a later
  `[Singleton]`). This plan names the owners of the rest.
  Repos (proposed): a new package **`YFex.Data.Placement`** inside `C:\Dev\YFex\YFex.Data` (⚑DB1) and a new sibling repo
  **`C:\Dev\YFex\YFex.Backup`** (⚑DB12). Everything else is requests to existing owners (README Requests).
  Decision prefix ⚑DB checked 2026-11-11: unused (⚑DS exists — data-schema). Every name was a proposal until the user approved the
  decisions; names of existing YFex code were checked against source on 2026-11-11 (02).
- Next: the user confirms ⚑DB1–DB30 (DB-P0)
