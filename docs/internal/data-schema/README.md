# YFex.Data — portable schema model, DDL dialects and migrations — Design

> **Status:** every ⚑DS recommendation approved by the user (2026-10-22). **DS-P1 implemented 2026-10-23** in
> `C:\Dev\YFex\YFex.Data` (model, four generators, validator, LINQ ban; record in [07 §DS-P1 record](07-phases-and-acceptance.md#ds-p1-implementation-record-2026-10-23)).
> **DS-P0 (provider split) implemented 2026-10-23**: `YFex.Data.<Engine>` (no DataMining) + `YFex.DataMining.<Engine>`
> (record in [07 §DS-P0 record](07-phases-and-acceptance.md#ds-p0-implementation-record-2026-10-23)).
> **DS-P2 (versioned modules, `yfex_schema_history`, locks, migrator, `SchemaRegistry`) implemented 2026-10-23**; legacy
> `ITable`/`TableCreator`/`VersionTable` deleted (record in [07 §DS-P2 record](07-phases-and-acceptance.md#ds-p2-implementation-record-2026-10-23);
> user guide `YFex.Data/docs/SCHEMA.md`). **DS-P3 implemented 2026-10-23**: YFex.Offline (`yfex.offline`), YFex.Authentication
> (`yfex.authentication`) and Rules.Data (`yfex.rules`) declare their tables as modules; `SqlEngine`/`RuleStoreDatabase` deleted;
> v1 corrected in place (Oracle reserved `session`, SQL Server key widths); record in
> [07 §DS-P3 record](07-phases-and-acceptance.md#ds-p3-implementation-record-2026-10-23).
> **DS-P4 implemented 2026-10-27**: `[DataTable]` row classes → generated `Schema`/`Columns`/`BulkTable`/`BulkMapper`,
> compile-time YFSCH diagnostics, `SchemaAssert.InSync` printing the next version; pilot `RuleDataRow` in Rules.Data; record in
> [07 §DS-P4 record](07-phases-and-acceptance.md#ds-p4-implementation-record-2026-10-27).
> **DS-P5 implemented 2026-10-27**: EF bridge (`ApplyYFexModule`/`CreateYFexSchemaHistory`/`RevertYFexModule`, `EfSchemaRenderer`,
> EF model → `TableSchema`, `InstallYFexRowSecurity`, catalog-vs-model check, `ProviderDialects` registered by the engine packages);
> record in [07 §DS-P5 record](07-phases-and-acceptance.md#ds-p5-implementation-record-2026-10-27); user guide `YFex.Data/docs/SCHEMA.md` §10.
> **DS-P6 implemented 2026-10-27**: `BuildInsertIfAbsent` and `ClassifyError` (`DataErrorKind`) on the four dialects, `DialectStatement`,
> connection-per-call helpers on `YFexConnectionFactory`, `RowSecurityKey.SqlType` derived from modules; Offline.Data and Authentication.Data
> drop every catch-all `DbException` (upserts in one statement, Oracle `''` review); record in
> [07 §DS-P6 record](07-phases-and-acceptance.md#ds-p6-implementation-record-2026-10-27). Next: DS-P7 (optional: live verification, a fifth engine).
> **DS-P8 implemented 2026-11-13** (⚑DS14–⚑DS21 approved): bulk-write ergonomics — `IBulkRow<TSelf>` emitted into every
> `[DataTable]` row plus `WriteAsync` overloads on `IBulkWriter`, so a bulk write is `BulkWriter.WriteAsync(rows, ct)`
> instead of three derivable arguments; concrete `List<T>` and `IAsyncEnumerable<T>` sources ([10](10-bulk-write-ergonomics.md);
> record in [07 §DS-P8 record](07-phases-and-acceptance.md#ds-p8-implementation-record-2026-11-13)).
> **EF vs own model vs generator:** evaluated in [08](08-evaluation-ef-vs-own-model-vs-generator.md). Verdict: own C# model as
> the core, an optional source-generated front-end over row classes, EF only as a bridge.
> **Why:** the user asked (2026-10-22) to review the Entity Framework integration and the schema (table/column) creation
> path. Today every library that owns tables writes its own DDL strings and picks types with a `switch` on an engine
> enum of its own (`SqlEngine` in YFex.Offline.Data **and** YFex.Authentication.Data, `RuleStoreDatabase` in
> YFex.Rules.Data). Each new engine (MySQL, MariaDB, Firebird, DB2, …) would mean editing every library's schema.
> **Repo:** `C:\Dev\YFex\YFex.Data` (`data.slnx`). Consumers changed in later phases: YFex.Offline, YFex.Authentication,
> YFex (Rules.Data), YFex.Security.
> **Audience:** the user first, then the sessions that implement the phases ([07](07-phases-and-acceptance.md)).
> **Normative vs sketch:** every code block is a proposal until the ⚑DS flags are answered; names are marked `// (sketch)`.

## 1. The one sentence

**A library declares *what* its tables are (columns with portable types, keys, indexes, versions); the dialect of the
connection decides *how* that is written for its engine.** Libraries never name an engine again. Adding an engine means
one schema generator in that engine's package. No consumer changes.

```
   YFex.Offline.Data          YFex.Authentication.Data          YFex.Rules.Data          (any library)
   OfflineSqlSchema.Module    AuthenticationSqlSchema.Module    RuleStoreSchema.Module
          │  SchemaModule: versions of portable operations (CreateTable, AddColumn, CreateIndex, …)
          ▼
   ┌─────────────────────────── YFex.Data (core, AOT) ───────────────────────────┐
   │ ColumnType · ColumnSchema · IndexSchema · TableSchema · SchemaModule           │
   │ SchemaValidator (per-dialect diagnostics) · SchemaMigrator (history + lock)  │
   │ ISchemaDialect ──► SchemaSqlGenerator (ANSI base: CREATE TABLE/INDEX …)      │
   └───────┬───────────────┬───────────────┬───────────────┬───────────────┬─────┘
           ▼               ▼               ▼               ▼               ▼
     YFex.Sqlite     YFex.Postgres   YFex.SqlServer   YFex.Oracle    YFex.Data.EntityFramework
     type map +      type map +      type map +       type map +     (a) EF migrations run YFex modules
     few overrides   few overrides   filtered index   function idx   (b) any EF provider renders DDL
                                                                     (c) EF model → TableSchema/BulkTable
```

## 2. Documents

| # | Document | What it answers |
|---|---|---|
| 01 | [Current state and inventory](01-current-state-and-inventory.md) | Where YFex.Data stands (phases done/open), what EF integration does today, every hand-written DDL site, the bugs in `TableCreator`/`VersionTable` |
| 02 | [Schema model](02-schema-model.md) | `ColumnType`, `ColumnSchema`, `IndexSchema`, `TableSchema`, `SchemaModule`, builder, validation, link to `BulkTable` |
| 03 | [DDL dialects and rendering](03-ddl-dialects-and-rendering.md) | `ISchemaDialect`, the generator base, per-engine type matrix, semantic features (unique-ignoring-nulls), adding an engine, the DML gaps (insert-if-absent, error classification) |
| 04 | [Migrations and versioning](04-migrations-and-versioning.md) | Module versions, `yfex_schema_history`, locking, transactional vs non-transactional DDL, script vs apply, replacing `TableCreator`/`VersionTable` |
| 05 | [Entity Framework integration](05-entity-framework-integration.md) | What the EF bridge lacks and the proposed additions (migration operations, EF-rendered DDL, model export, row-security DDL) |
| 06 | [Consumer migration](06-consumer-migration.md) | Before/after for Offline.Data, Authentication.Data, Rules.Data, YFex.Security; removing `SqlEngine` |
| 07 | [Phases and acceptance](07-phases-and-acceptance.md) | DS-P0…DS-P7, acceptance criteria, test and AOT gates |
| 08 | [Evaluation: EF Core vs FluentMigrator vs own model vs generator](08-evaluation-ef-vs-own-model-vs-generator.md) | Why the core is our own C# model, what a generator adds (and cannot do: migration history), where EF still fits |
| 09 | [Library conventions](09-library-conventions.md) | Own types used and added, LINQ ban and enforcement, the hot paths and their memory techniques, `unsafe` policy, AOT rules and gates |
| 10 | [Bulk-write ergonomics](10-bulk-write-ergonomics.md) | Why the bulk call needed three arguments, `IBulkRow<TSelf>` emitted by the generator, the `WriteAsync` overload set and its two resolution traps (arrays, collection expressions), ⚑DS14–⚑DS21 (approved, built) |
| 11 | [Filter dialect and mapping](11-filter-dialect.md) | The filters request (⚑DS22): `IFilterDialect`, large `IN` lists, local time in a zone, folded-text fallbacks per engine, mapping metadata for `YFex.Data.Filtering`; ⚑DS23–⚑DS28 (DS-P9) |

## 3. Principles

1. **Semantics in the model, syntax in the dialect.** The model says "unique, but rows whose `operator_code` is NULL do not
   collide". SQL Server renders a filtered index, Oracle a function-based index, PostgreSQL and SQLite a plain unique
   index. Today that knowledge sits in `AuthenticationSqlSchema` as `engine == SqlEngine.SqlServer ? … : …`, and the
   Oracle case is wrong because Oracle has no branch at all.
2. **One selector.** The dialect on `YFexConnectionFactory` already picks the parameter prefix, upserts, paging, bulk
   path and row-security DDL. DDL must use the same object. Today a host passes `PostgresDialect` to the stores and
   `SqlEngine.PostgreSql` to the schema separately, and nothing checks that the two agree.
3. **Optional capability interfaces**, like `IRowSecurityDialect` and `IBulkWriteDialect`: `ISchemaDialect` is
   implemented by dialects that can render DDL. `IQueryDialect` stays small.
4. **Domain-neutral core.** YFex.Data owns the model, generator base, validator and migrator. Table definitions stay in
   the owning library. (AGENTS.md: "domain-specific mapping patterns live in configuration, samples, or adapters".)
5. **AOT first.** The model is plain objects built in code (no reflection, no attributes required). The EF bridge is
   the only non-AOT piece, because EF migrations are not supported under Native AOT. It is isolated and annotated (⚑DS12).
6. **Script and apply are the same code.** As `RowSecurityInstaller` does today (`Script…` / `Install…Async`), every
   schema change can be emitted as SQL for a DBA or applied through a connection.
7. **Escape hatch, never silent.** Engine-specific SQL is allowed in a migration step only as an explicit
   `SqlStep.For(provider, sql)` map. A missing engine fails validation; it is never skipped.
8. **YFex library conventions are normative** ([09](09-library-conventions.md)): own value types (`SqlIdentifier`,
   `SqlTableName`, `SchemaModuleName`, `SchemaVersionNumber`, `Hash256`, `ProviderId`) instead of `string`/`int`;
   no LINQ in new code (banned-API analyzer); spans, pooling and measured `unsafe` only on the named hot paths; every
   new file AOT-safe, with the AOT smoke as a gate.

## 4. What this does **not** do

- Generate C# from a database (reverse engineering). DataMining's introspection (`IDataSource.IntrospectAsync`) covers
  discovery, and it is still a TODO ([01 §1](01-current-state-and-inventory.md#1-yfexdata-where-it-stands)).
- Replace EF Core migrations for apps that already use them. [05](05-entity-framework-integration.md) plugs YFex
  modules *into* EF migrations.
- Cover local app-state storage (`YFex.Persistence`, e.g. `SqliteKeyValueStore`). AGENTS.md keeps that out of the
  SQL layer.
- Auto-diff a desired model against a live database in the first phases (⚑DS2). Verification against the live
  database comes later (DS-P7).

## 5. Decisions for the user

| Flag | Question | Recommendation |
|---|---|---|
| ⚑DS1 | Replace `ITable` / `TableCreator` / `VersioningTableCreator` / `TablesProcessor` / `TableVersionRepository` / `VersionTable` with the new model and migrator (breaking; the only caller is `DataAccessTests`)? | **Yes**: delete them in DS-P2; no shim |
| ⚑DS2 | Migration style: ordered versions of portable operations per module (Flyway-like, explicit), or a desired-state model with automatic diff (EF-like)? | **Ordered operations.** The current shape of every table is derived by replaying them in memory. Diff only for *verification* (DS-P7) and for the row-class sync test (08 §6.2) |
| ⚑DS3 | Bounded strings on PostgreSQL: `varchar(n)` (same limit as SQL Server/Oracle) or `text` (today)? | **`varchar(n)`.** Today a 500-character `display_name` fails on SQL Server (`nvarchar(400)`) and succeeds on PostgreSQL. Offline/Authentication data shipped on 2026-10-18/19; confirm no PostgreSQL database is deployed yet |
| ⚑DS4 | History: a new `yfex_schema_history` keyed by (module, version), or extend `TABLE_VERSION`? | **New table**, and drop `TABLE_VERSION` |
| ⚑DS5 | Apps on EF migrations: apply YFex modules from inside EF migrations (`migrationBuilder.ApplyYFexModule`) **and** record them in `yfex_schema_history`, so the YFex migrator never re-applies them? | **Yes, both** |
| ⚑DS6 | Provider split (deferred as Q7 in `DATA-ACCESS-AND-BULK-WRITE.md` §8): `YFex.Data.<Engine>` (dialect, bulk writer, DDL, row-security DDL, driver) and `YFex.DataMining.<Engine>` (mining provider, interceptor)? | **Yes**, as DS-P0, independent of the rest. A host that only stores Offline data in PostgreSQL should not load MemoryPack, YamlDotNet and Microsoft.Extensions.AI |
| ⚑DS7 | Apply migrations at startup? | **Off by default.** `ApplyOnStartup` opt-in for desktop/SQLite and development; servers run `ScriptSchema` or a CLI step |
| ⚑DS8 | Identifiers stored as text (`AsciiString(36)`, as today) or the native GUID type for new tables? | **Keep text** for the existing modules (portable across engines and offline envelopes); native `Guid` is available for new tables |
| ⚑DS9 | Authentication's `authentication_providers.descriptor`: `Json` (PostgreSQL `jsonb`, which normalizes the text) or opaque `String()`? | **`String()`**: nothing queries inside it, and `jsonb` would change the stored bytes |
| ⚑DS10 | Generator attributes: define YFex's own (`[DataTable]`, `[DataIndex]`, `[Ascii]`, `[Precision]`) **and** honour EF's `[Index]`/`[PrimaryKey]`/`[Unicode]`/`[Precision]` by metadata name, or only one set? | **Both**, read by name, so no package reference. YFex's set is the documented one; EF's set lets one class serve an EF model too |
| ⚑DS11 | Should Offline/Authentication stores move from ordinal readers + hand-built parameters to generated row classes (DS-P4), or keep fluent tables only? | **Fluent only in DS-P3.** Decide row classes per library later, when its DML is touched anyway; pilot the generator on Rules.Data and new tables |
| ⚑DS12 | The EF bridge cannot be AOT-safe (EF itself is not). Keep it isolated and annotated (`[RequiresUnreferencedCode]`/`[RequiresDynamicCode]`), or drop it? | **Keep, isolated + annotated** (09 §4.1) |
| ⚑DS13 | Enforce "no LINQ" with `BannedApiAnalyzers` in YFex.Data, marking the existing uses (42 found) with a `#pragma` + reason, or ban only in new projects? | **Ban in YFex.Data too**, so every existing use is visible and new ones fail the build; rewriting the hot ones is a separate measured task |

**Approved 2026-11-13:** ⚑DS14–⚑DS21, bulk-write ergonomics — the `IBulkRow<TSelf>` interface and generator change, the
`WriteAsync` overload set, a `List<T>` source, a streaming overload and the call-site migration; connection-level sugar
(⚑DS17) deferred. Decisions and what shipped differently in
[10 §6](10-bulk-write-ergonomics.md#6-decisions-approved-by-the-user-2026-11-13); phase DS-P8, built.

**Approved 2026-12-09:** ⚑DS22, the filters request (§7): the user approved it with filters ⚑FL46; built as DS-P9 by
filters phase FL-P3 ([11](11-filter-dialect.md), [filters 07 §3](../filters/07-phases-and-acceptance.md)).

**Approved 2026-12-09 (DS-P9):** ⚑DS23–⚑DS28 as recommended (user) — [11](11-filter-dialect.md):

| Flag | Question | Recommendation |
|---|---|---|
| ⚑DS22 | Take the filters request (§7)? | **decided 2026-12-09: yes** (user, with filters ⚑FL46) |
| ⚑DS23 | Where does each engine's filter SQL live? | **decided 2026-12-09:** **A capability interface `IFilterDialect` in YFex.Data**, implemented by `SqlDialect` and the four engine dialects; a dialect without it, or a `null` answer, makes the filter not pushable (11 §1). Rejected: members on `IQueryDialect` (breaking for outside dialects); engine SQL in YFex.Data.Filtering picked by dialect type (a type switch) |
| ⚑DS24 | The members of `IFilterDialect`? | **decided 2026-12-09:** **`MaxParameters`, `MaxInlineValues`, `InList`, `ListParameterValue`, `LocalTimeOfDay`, `TimeOfDayValue`, `LocalDayOfWeek`, `ZoneParameterValue`, `FoldedFallback`** (11 §2); no `LIKE` member (one escape rule on every engine, filters 09 §2). Rejected: one method per term kind on the dialect (the writer's logic copied into four engines) |
| ⚑DS25 | Large `IN` lists? | **decided 2026-12-09:** **Inline parameters up to `MaxInlineValues` (PostgreSQL 0, others 32), then one list parameter: PostgreSQL `= ANY` array, SQL Server `OPENJSON`, SQLite `json_each`, Oracle `JSON_TABLE`** (11 §3). Rejected: Oracle collection types (a `CREATE TYPE` per value type, UDT mapping unchecked under AOT); always a list parameter (worse row estimates on SQL Server); chunks of `IN` joined by `OR` (as many parameters as values: SQL Server's 2 100) |
| ⚑DS26 | Local time of day and weekday of an instant in a zone? | **decided 2026-12-09:** **The zone as a parameter (IANA; Windows id on SQL Server, a zone without one not pushable), the weekday counted from a fixed Sunday so session settings never change it; SQLite not pushable** (11 §4). Rejected: the zone written into the SQL text (a value in the text); converting the column to UTC offsets on the client (wrong across DST) |
| ⚑DS27 | Folded text on a column without a folded copy? | **decided 2026-12-09:** **Engine fallback with no index: SQL Server `COLLATE Latin1_General_100_CI_AI`, Oracle `COLLATE BINARY_AI`, PostgreSQL `unaccent(lower())` only when the dialect is told the extension exists; SQLite not pushable** (11 §5). Rejected: not pushable on every engine (folded search only on mapped folded columns); `LOWER()` only (accents fail) |
| ⚑DS28 | Bitwise *and* and `WITH TIES` from the request? | **decided 2026-12-09:** **Build them in FL-P7 with their consumers (`FlagsMatch`, `TopN`)**: no term kind or type uses them before; SQL Server's `TOP (n) WITH TIES` sits after `SELECT` (11 §6). Rejected: build them now in DS-P9 (members without a caller, their shape guessed) |
| ⚑DS29 | How does `PostgresDialect` learn the database has `unaccent` (⚑DS27)? | **decided 2026-12-09 (user, as recommended):** **an init property, `new PostgresDialect { HasUnaccent = true }`, registered where the host builds its connection factory; `PostgresDialect.Instance` keeps `false`** (11 §5). Rejected: probe `pg_extension` when a connection opens (I/O and a cache in a dialect that has none); create the extension from a schema module (needs superuser or `CREATE` on the database, not every host may); no fallback on PostgreSQL (folded search only on mapped folded copies) |
| ⚑DS30 | SQL Server: the SQL type of decimals in an `OPENJSON` list (FL-P3 step 3)? `InList` sees only the kind, and no `decimal(p, s)` holds every .NET decimal | **decided 2026-12-09 (user, as recommended):** **`decimal(38, 10)`; `ListParameterValue` throws `ArgumentOutOfRangeException` for a value with more than 10 decimal places or 28 integer digits, and the writer (step 6) then writes that list inline** (11 §3). Rejected: no list parameter for decimals on SQL Server (`InList` `null`: a plan per count, at most 2 100 values); `decimal(38, 18)` (20 integer digits: a large amount overflows); decimals as `float` (inexact: 0.1 misses) |
| ⚑DS31 | SQL Server: a database below compatibility level 130 has no `OPENJSON` (FL-P3 step 3)? `InList` answers `OPENJSON` on every SQL Server database, so there a list above 32 values fails when the query runs | **changed 2026-12-09 (user):** **an init property `new SqlServerDialect { HasOpenJson = false }` that makes `InList` `null`, so lists stay inline up to the parameter limit; `SqlServerDialect.Instance` keeps `true`** (the shape of ⚑DS29; 11 §3). Alternatives: no option, `InList` documents that it needs level 130 (proposed); read `compatibility_level` when a connection opens (I/O and a cache in a dialect that has none, as ⚑DS29 rejected) |
| ⚑DS32 | Oracle: a list parameter longer than 32 767 bytes (FL-P3 step 4)? ODP.NET binds a string as `VARCHAR2`, and above 32 767 bytes the query fails with ORA-01460 (checked: about 4 000 GUIDs or 3 000 eight-digit ids) | **decided 2026-12-09 (user, as recommended):** **`OracleDialect.BindParameter` binds a string value over 32 767 UTF-8 bytes as `CLOB`, which `JSON_TABLE` reads (checked with 600 KB); `ListParameterValue` stays a string.** Such a bind fails today for every Oracle statement, so nothing that works changes (11 §3). Alternatives: an internal list value only `BindParameter` knows (narrower; a caller binding it on an `OracleCommand` by hand gets ORA errors); every list as `CLOB` (a temporary LOB per query, also for 33 values); `ListParameterValue` throws above 32 767 bytes and the writer goes inline (at most 65 535 values, one plan per count) |
| ⚑DS33 | Oracle: the weekday before 1582-10-15 (FL-P3 step 4)? Oracle's dates follow the Julian calendar before the Gregorian reform and ODP.NET stores .NET's year, month and day unchanged, so a day before it gets Oracle's weekday, not .NET's (checked: 0001-01-01 is Monday in .NET, Saturday in Oracle; 1582-10-04 Monday and Thursday; equal from 1582-10-15 on) | **decided 2026-12-09 (user, as recommended):** **accept it; `LocalDayOfWeek` and 11 §4 say that Oracle's weekday follows Oracle's calendar before 1582-10-15.** Alternatives: the Gregorian weekday worked out from the date's year, month and day (Sakamoto's rule) in SQL: equal to .NET for every date, three times longer, the zone conversion written three times; not pushable (the writer cannot tell from the filter which dates the rows hold) |
| ⚑DS34 | Oracle: a list of date and times against a `TIMESTAMP WITH TIME ZONE` column (FL-P3 step 4)? `InList` sees only `ValueKind.DateTime`; Oracle converts a `TIMESTAMP` list to the column's type in the session time zone, which ODP.NET sets to the client machine's zone, so UTC values miss (checked; inline `DateTime` parameters miss the same way) | **decided 2026-12-09 (user, as recommended):** **`TIMESTAMP(9)` lists now, which match `TIMESTAMP` columns as inline parameters do; the instant column is decided in step 6 with SQLite's same case (FL-P3 step 1 Gotchas), once the step-5 mapping tells the writer a column holds instants (`SYS_EXTRACT_UTC(column)` against the list matches, checked).** Alternatives: a `TIMESTAMP WITH TIME ZONE` list with UTC values written with `Z` (right for instant columns; a `TIMESTAMP` column is then converted in the session zone: wrong rows, no index); the dialect sets the session zone to UTC on every connection (I/O in a dialect, and it changes `CURRENT_TIMESTAMP` and `SYSDATE` arithmetic for the host's other SQL) |

## 6. Requests from other designs (pending)

| From | Request | Breaking | Blocks |
|---|---|---|---|
| Hierarchies ([hierarchies](../hierarchies/README.md), ⚑HR37, 2026-12-05) | A package **`YFex.Data.Hierarchies`** in this repository: attributes `[Hierarchy]`, `[HierarchyParent]`, `[HierarchyPath]`, `[HierarchyDepth]`, `[HierarchyChildCount]`, `[HierarchyOrder]` on `[DataTable]` rows; generator output (indexes in the schema model, a typed `Tree` accessor: children with keyset paging, descendants by an **ordinal path range** `path >= p+'/' AND path < p+'0'` on a binary-collated column, ancestors from the parsed path, `Below` semi-join for another table, insert, move, delete, sibling order, `Verify(repair)`); `IQueryDialect.BuildRecursiveCte` (depth guard, engine cycle clause) and substring/concat members for subtree moves; the same range replaces `LIKE` in Filtering's scope and hierarchy filters (replaces this table's "later recursive descendants"); MongoDB path range; optional closure table. Design: hierarchies 02 | no (additive) | hierarchies HR-P2, HR-P3 |
| Geography ([geography](../geography/README.md), ⚑GEO40, 2026-12-05) | A **`GeoPoint` column kind** in the portable schema model: two `double` columns (`<name>_lat`, `<name>_lon`, nullable together) with a composite index, optional native column per engine (PostGIS `geography`, SQL Server `geography`, Oracle `SDO_GEOMETRY`, MongoDB GeoJSON) computed from or written beside them; spatial index DDL per dialect and the SQLite R*Tree table with its triggers; `IQueryDialect` members `GeoWithinCircle`, `GeoWithinBox`, `GeoWithinPolygon`, `GeoDistance`, `GeoNearest` with the box-prefilter fallback; the mapper reading two columns into `GeoPoint?`; WKB parameters from `YFex.Geography`; `GeoArea` written by `YFex.Data.Filtering`; EF Core mapping as a complex type without NetTopologySuite. Design: geography 04 | no (additive) | geography GEO-P3 |
| Change feeds ([change-feeds](../change-feeds/README.md), ⚑CF11, ⚑CF12, ⚑CF26, 2026-12-06) | **Change-tracked tables**: `[ChangeTracked]` on a row class adds a position column read only below the engine's safe horizon (PostgreSQL `xid8` below `pg_snapshot_xmin`, SQL Server `rowversion` below `min_active_rowversion()`, SQLite a counter in the write transaction, Oracle `ora_rowscn` with `rowdependencies` after a spike), a `<table>_deleted (key, position, deleted_at)` table written in the same transaction (an EF Core interceptor for EF apps), `yfex_change_feeds (table_name, epoch, oldest_position)`, a purge job, and `ReadChangesAsync<TRow, TKey>(ChangeCursor after, int maximum)` answering core `ChangePage<Change<TKey, TRow>>`; filtered reads return rows that left the filter as key-only tombstones (change-feeds 04 §1, §2) | no (additive) | change-feeds CF-P4 |

## 7. Accepted requests

| From | Request | Decision | Phase |
|---|---|---|---|
| Filter value types ([filters](../filters/README.md), ⚑FL19, ⚑FL46, ⚑FL68, 2026-12-02) | A bridge package **`YFex.Data.Filtering`** in this repository that writes typed filter values (core `YFex.Filters` terms) as **parameterized** SQL through the dialect and `QueryParameterBuilder`, over the generated `Columns` symbols, plus a provider-neutral IQueryable expression builder (EF specifics through YFex.Data.EntityFramework). Dialect additions: a list parameter for large `IN` lists and the engine's parameter limit; `LIKE` with escaping; folded text (a generated folded shadow column with a binary collation, collation/`unaccent` fallbacks); bitwise *and*; local time of day and weekday of an instant in a named zone; `FETCH … WITH TIES`; later recursive descendants (now the hierarchies row of §6). Mapping metadata: `Money` as amount + currency columns, relations for `EXISTS`, storage of list fields. Design: [11](11-filter-dialect.md) | ⚑DS22 approved 2026-12-09 (no breaking change) | DS-P9, built by filters FL-P3 ([filters 07 §3](../filters/07-phases-and-acceptance.md)); relations, list storage, bitwise and `WITH TIES` with filters FL-P7 (⚑DS28) |
