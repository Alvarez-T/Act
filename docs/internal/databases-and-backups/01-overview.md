# 01 — Overview: scope, shape, places, vocabulary

The old README's first five sections and its open questions. Code marked `// (sketch)` is illustration; names of existing YFex code
were checked against source on 2026-11-11 ([02](02-current-state-and-inventory.md)).

## 1. What it is, in one paragraph

A YFex app in the vendor cloud will outgrow one Postgres server, and some customers must keep their data in a given country (LGPD,
contracts). On-premises centrals and shop sites need backups that someone can actually restore. **This plan splits the problem into
two parts with different owners.** (1) **Placement:** a small catalog says *which database each tenant lives in* (and so which region),
a router opens the right connection for the current tenant, and a move procedure copies a tenant to another database without losing
writes. (2) **Backup:** the **database or platform** takes whole-database backups and point-in-time recovery where it can (managed
Postgres, WAL archiving, SQL Server native backup, SQLite online backup); **YFex.Backup** schedules what the platform does not,
adds what only the app can do (**one tenant's** export and restore, encryption with YFex keys, off-site copies through YFex.Files,
**verification by restoring**, retention that respects LGPD erasure) and covers on-premises centrals and shop sites where no platform
exists.

## 2. What it is not

| Not | Who does it | Our part |
|---|---|---|
| **Coordinating server processes** (leases, single worker, drain) | YFex.Cluster | Backup and move steps run as Cluster single workers / Jobs `[Singleton]`; one cluster **per region** |
| **Replicating a database** (streaming replication, Always On, logical replication setup) | the database / platform (managed Postgres, Patroni, SQL Server AG) | the router **uses** replicas for reads and knows their lag (07 §2); never configures them |
| **Deciding a failover between regions** | a person (the operator), with the platform | the catalog flips a region's role; apps see a new primary; a runbook + checks (07 §4) |
| **Physical backup engines** (pgBackRest, WAL-G, `pg_basebackup`, Azure/AWS PITR) | the database/platform | YFex.Backup **registers** them as "platform-owned" in the catalog, checks they ran, and runs **restore drills** (08 §5) |
| **File storage protocols** (S3, Azure Blob, SFTP, shares) | YFex.Files | Backup writes through `IFileStore` (bridge `YFex.Backup.Files`) |
| **Keys and encryption primitives** | YFex.Cryptography | Backup seals archives to a recipient key ring (08 §6) |
| **Deciding what personal data must be erased or kept** | YFex.Privacy (classification, erasure), YFex.Audit (evidence retention) | backups keep an **erasure ledger** applied after every restore, and prefer crypto-shredding (10 §3) |
| **Tenant identity, registration, home region, residency** | YFex.Tenancy (`ITenantStore`, `ScopeIdentity`) and the new **YFex.Tenancy.Registry** ([tenancy](../tenancy/README.md)); shared types in core (`ITenantLocations`) | placement is keyed by `TenancyPath` and works **inside** the tenant's home region; Tenancy does not learn about databases |
| **Sharding *inside* one tenant** (one tenant's rows across servers) | nobody: not built (⚑DB6) | a tenant always lives in exactly one database |

## 3. Shape and packages

| Package | Repo | Contents | Depends on |
|---|---|---|---|
| `YFex.Data.Placement` | YFex.Data | `DatabaseId`, `DatabaseRole`, `TenantPlacement`, `IPlacementCatalog` (read), `IDatabaseRouter` (tenant → `YFexConnectionFactory`, primary or replica; for infrastructure code), **`ITenantDatabase`** (current tenant, `Read`/`Write`; for app code), scoped `YFexConnectionFactory` that honours core `ReadFreshness`, static (config) catalog, SQL catalog table, the **move** state machine (`TenantMove`), the `data.placement` provisioning step, Meter `YFex.Data.Placement`. Region and residency come from core `ITenantLocations` | YFex.Data, YFex core (`TenancyPath`, `RegionId`, `ITenantLocations`, `ReadFreshness`) |
| `YFex.Data.Placement.Cluster` (bridge) | YFex.Data | runs move steps and catalog refresh as Cluster workers; catalog changes as notices | the above + YFex.Cluster |
| `YFex.Backup` | YFex.Backup (new) | contracts (`BackupPolicy`, `BackupSet`, `BackupManifest`, `IBackupSource`, `IBackupDestination`, `IBackupCatalog`, `RestorePlan`), runner, retention (GFS), verification, **erasure ledger**, local-folder destination, encryption through Cryptography sealing, Meter `YFex.Backup`, `AddYFexBackup` | YFex core, YFex.Cryptography, Microsoft.Extensions.Hosting.Abstractions |
| `YFex.Backup.Data` | YFex.Backup | sources over YFex.Data: **SQLite online backup**, **SQL Server native `BACKUP`**, **Postgres `pg_dump`/`pg_basebackup`** (external tool, on-prem only), **logical tenant export/import** (row-secured tables of one tenant) | the above + YFex.Data (+ dialect package the app picks) |
| `YFex.Backup.Files` (bridge) | YFex.Backup | `IBackupDestination` over YFex.Files `IFileStore` (S3, Blob, SFTP, share) with object lock / immutability where the store has it, **and** `FileStoreSource`: the tenant's files (its prefix in each regional store) as a backup source (⚑DB28) | the above + YFex.Files |
| `YFex.Backup.Jobs` (bridge) | YFex.Backup | policy → scheduled job (`[Singleton]` when Jobs has it, else a Cluster worker) | the above + YFex.Jobs (+ Cluster) |
| `YFex.Backup.Testing` | YFex.Backup | `BackupHarness`: in-memory destination, fake clock, corrupt-byte injection, restore into a throwaway SQLite/Postgres | the above + YFex.Time.Testing |
| tests, AotSmoke, Benchmarks | both | Windows + Linux (`linuxKit`; Postgres/SQL Server in Docker) | |

**Why two homes?** Placement is about *opening connections*, which YFex.Data owns, and must stay tiny on the hot path (one lookup
per connection). Backup has its own lifecycle, storage, keys and schedules and is not on any hot path; putting it in Data would pull
Cryptography and Files into every Data user. **No `YFex.<Engine>` names** (reserved for Data providers): dialect sources live in
`YFex.Backup.Data`.

## 4. The three places

Main design: [09](09-three-places.md).

| | **Vendor cloud** | **On-premises central** | **Shop site** |
|---|---|---|---|
| Databases | many Postgres servers in 1+ regions; managed | usually **one** (Postgres, SQL Server or SQLite) | broker store + terminal stores (SQLite) |
| Placement | catalog + router; moves between servers and regions; replicas | **static one-database catalog** (zero cost) | none (each device has its own store) |
| Whole-database backup / PITR | **platform** (managed PITR); YFex checks and drills | **YFex.Backup.Data** drives native tools; PITR only where WAL/log archiving is set up | SQLite online backup of the broker store |
| Per-tenant backup | YFex.Backup logical export (restore one tenant, give a tenant its data) | rarely needed (one tenant) | n/a |
| Off-site | other region bucket (Files) | Files: vendor cloud bucket, customer's S3, a USB/NAS share | upload to central through Offline/Installations, or a local USB |
| Who runs it | Jobs `[Singleton]` / Cluster worker, one per region | the one host (YFex.Hosting) | the broker's host module |

## 5. Vocabulary

| Term | Meaning | Example |
|---|---|---|
| **Database** (`DatabaseId`) | one logical database the app can connect to: server + database name + credentials reference | `br-sp-03` |
| **Tenant key** | the tenant's `TenancyPath` (depth 1); `scope.Current.Root` gives it from any deeper path | `farmaviva` |
| **Region** (`RegionId`, core) | a named location with its own cluster, coordination database, databases and buckets; recorded in the [tenant registry](../tenancy/04-regions-and-residency.md) | `br-south`, `eu-west`, `on-prem` |
| **Home region** | the region of a tenant's data, chosen at registration by YFex.Tenancy.Registry | FarmaViva → `br-south` |
| **Placement** | the record "tenant T lives in database D" **inside its home region** (+ version, state) | FarmaViva → `br-sp-03`, version 7 |
| **Residency** (`ResidencyRule`, core) | where a tenant's data **may** live, owned by the registry, checked by every library | FarmaViva: `br-*` only |
| **Home database** | the database holding a tenant's primary data; exactly one | |
| **Replica** | a read-only copy kept by the platform; has **lag** | `br-sp-03-r1`, lag 300 ms |
| **Move** | copy a tenant to another database and switch its placement, with a short write pause | FarmaViva `br-sp-03` → `br-sp-07` |
| **Backup set** | one finished backup: manifest + encrypted parts + checksums, of a whole database or one tenant | `full/br-sp-03/2026-11-11T03:00Z` |
| **PITR** | point-in-time restore: base backup + log/WAL replay to a moment | "the database as at 14:32:10" |
| **Restore drill** | a scheduled restore into a throwaway database that proves a backup set is usable | weekly, results in the catalog |
| **Erasure ledger** | the list of LGPD erasures done since a backup, re-applied after a restore | subject 81… erased 2026-11-02 |

Pharmacy words (FarmaViva, Loja Centro) appear only in examples.

## 6. Open questions (not blocking the decisions)

- **Global catalog availability:** if the catalog database's region is down, other regions run on their cached catalog (read-only
  catalog; no new tenants, no moves). Is a per-region copy of the catalog (logical replication) needed from day one?
- **Event-sourced stores** (YFex.EventSourcing) and **Audit archives**: do they get their own backup sources (append-only, cheap
  incremental) or ride the database backup? Proposed: ride the database until measured.
- **Search indexes and caches** are rebuilt, never backed up — confirm per owner (Search, Persistence).
- **Billing for off-site storage** per tenant (Licensing meters?) — out of scope here.
- **Customer-held keys** (BYOK) for cloud backups — later, with Cryptography.

## 7. Related designs

[tenancy](../tenancy/README.md) (registry, regions, residency, provisioning steps — ⚑TN), [cluster](../cluster/README.md) (⚑CL8,
⚑CL21, one cluster per region), [files](../files/README.md), [data-schema](../data-schema/README.md),
[audit 08](../audit/08-privacy-retention-and-access.md) (crypto-shredding), [hosting](../hosting/README.md),
[offline](../offline/README.md), [installations](../installations/README.md), [privacy](../privacy/README.md).
