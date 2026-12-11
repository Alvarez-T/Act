# YFex.Data — portable schema model, DDL dialects and migrations — Design

> Status: building 2026-10-23 · prefix ⚑DS1–DS56 · open 7 · next DS-P9
> Kind: infrastructure library · Repos: YFex.Data, YFex.Offline, YFex.Authentication, YFex.Rules · Origin: 2026-10-22, the user asked to review the EF integration and the schema creation path

## Now

- next: DS-P9 — filter dialect and mapping metadata, built by filters FL-P3 (steps 1–5 committed)
- waiting on user: ⚑DS52–DS56
- incoming: ⚑DS45 ← ⚑HR37, ⚑DS46 ← ⚑GEO40, ⚑DS47 ← ⚑CF11, ⚑DS50 ← ⚑VO13
- todo: ecosystem fit for the libraries not named yet

## Goal

A library declares *what* its tables are (columns with portable types, keys, indexes, versions); the dialect of the
connection decides *how* that is written for its engine. Libraries never name an engine again, and adding an engine means
one schema generator in that engine's package, with no consumer change. Versioned modules, a history table and a migrator
replace hand-written DDL strings and per-library engine enums; a generator derives schemas from row classes; an EF bridge
runs the same modules inside EF migrations.
Not: reverse engineering a database (DataMining), replacing EF Core migrations, local app-state storage
(YFex.Persistence), an automatic diff against a live database before DS-P7 (12 §3).

## Files

| File | Answers |
|---|---|
| [01-current-state-and-inventory.md](01-current-state-and-inventory.md) | where YFex.Data stood on 2026-10-22, EF integration then, every hand-written DDL site, the `TableCreator`/`VersionTable` bugs |
| [02-schema-model.md](02-schema-model.md) | `ColumnType`, `ColumnSchema`, `IndexSchema`, `TableSchema`, `SchemaModule`, builder, validation; value-object columns; the hierarchies pieces |
| [03-ddl-dialects-and-rendering.md](03-ddl-dialects-and-rendering.md) | `ISchemaDialect`, the generator base, per-engine type matrix, semantic features, adding an engine, the DML gaps |
| [04-migrations-and-versioning.md](04-migrations-and-versioning.md) | module versions, `yfex_schema_history`, locking, transactional vs non-transactional DDL, script vs apply |
| [05-entity-framework-integration.md](05-entity-framework-integration.md) | the EF bridge: migration operations, EF-rendered DDL, model export, row-security DDL |
| [06-consumer-migration.md](06-consumer-migration.md) | before and after for Offline.Data, Authentication.Data, Rules.Data, YFex.Security; removing `SqlEngine` |
| [07-phases-and-acceptance.md](07-phases-and-acceptance.md) | gates, what each phase builds, its acceptance checks, risks |
| [08-evaluation-ef-vs-own-model-vs-generator.md](08-evaluation-ef-vs-own-model-vs-generator.md) | why the core is our own C# model, what a generator adds and cannot do, where EF still fits |
| [09-library-conventions.md](09-library-conventions.md) | own types, LINQ ban, hot paths and their memory techniques, `unsafe` policy, AOT rules and gates |
| [10-bulk-write-ergonomics.md](10-bulk-write-ergonomics.md) | `IBulkRow<TSelf>`, the `WriteAsync` overload set and its two resolution traps |
| [11-filter-dialect.md](11-filter-dialect.md) | `IFilterDialect`, large `IN` lists, local time in a zone, folded-text fallbacks, mapping metadata for `YFex.Data.Filtering` |
| [12-overview.md](12-overview.md) | the one sentence and diagram, principles, what this does not do, the full text of other designs' requests |
| [decisions.md](decisions.md) | every ⚑DS decision |
| [log.md](log.md) | what was decided and built, when, commits, tests; older build records in [log-archive.md](log-archive.md) |

## Phases

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| DS-P0 | pushed 2026-12-09 | ⚑DS6 | provider split: `YFex.Data.<Engine>` and `YFex.DataMining.<Engine>` | 07 §3.1 |
| DS-P1 | pushed 2026-12-09 | ⚑DS3, ⚑DS13 | schema model, `ISchemaDialect`, four generators, `SchemaValidator`, `SchemaAssert`, LINQ ban | 07 §3.2 |
| DS-P2 | pushed 2026-12-09 | DS-P1, ⚑DS1, ⚑DS2, ⚑DS4, ⚑DS7 | versioned modules, `yfex_schema_history`, locks, migrator, `SchemaRegistry`; legacy table types deleted | 07 §3.3 |
| DS-P3 | pushed 2026-12-09 | DS-P2, ⚑DS9, ⚑DS11 | Offline, Authentication and Rules.Data declare modules; `SqlEngine` and `RuleStoreDatabase` deleted | 07 §3.4 |
| DS-P4 | pushed 2026-12-09 | DS-P1, DS-P2, ⚑DS10 | `[DataTable]` generator, YFSCH diagnostics, `SchemaAssert.InSync`; pilot in Rules.Data | 07 §3.5 |
| DS-P5 | pushed 2026-12-09 | DS-P0, DS-P2, ⚑DS5, ⚑DS12 | EF bridge: `ApplyYFexModule`, `EfSchemaRenderer`, model export, row security, provider registry | 07 §3.6 |
| DS-P6 | pushed 2026-12-09 | DS-P0, DS-P3 | `BuildInsertIfAbsent`, `ClassifyError`, connection-per-call helpers, key types from modules; consumers drop catch-all `DbException` | 07 §3.7 |
| DS-P7 | planned | DS-P2 | optional: live verification (`VerifySchemaAsync`), a fifth engine (MySQL) | 07 §2 scope built and run on live servers |
| DS-P8 | pushed 2026-12-09 | DS-P4, ⚑DS14, ⚑DS15, ⚑DS16, ⚑DS18, ⚑DS19, ⚑DS20, ⚑DS21 | bulk-write ergonomics: `IBulkRow<TSelf>`, `WriteAsync` overloads, `List` and async sources | 07 §3.8 |
| DS-P9 | building 2026-12-09 | DS-P4, DS-P5, DS-P10, ⚑DS22, ⚑DS39, ⚑DS40, ⚑DS41, ⚑DS42, ⚑DS43, ⚑DS44, [FL-P2](../filters/README.md) | `IFilterDialect` on the ANSI base and four engines, mapping metadata, `YFex.Data.Filtering`, EF pieces; built by filters FL-P3 | 07 §3.9 |
| DS-P10 | committed 2026-12-10 | DS-P4, DS-P8, ⚑DS35, ⚑DS48, ⚑DS49 | value-object columns: schema, diagnostics, readers, bulk mappers, parameters, scalar reads | 07 §3.10 |
| DS-P11 | pushed 2026-12-10 | DS-P5, ⚑DS49, ⚑DS50 | primitive values as EF properties: converters, selector, convention, `UseYFexPrimitiveValues` | 07 §3.11 |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `Hash256`, `ICanonicalValue`, filter terms and raw values; the `IPrimitiveValue` marker for value-object columns | ⚑DS35 |
| YFex.Offline | used | first consumer: `yfex.offline` module, stores on the connection-per-call helpers | ⚑DS11 |
| YFex.Authentication | used | `yfex.authentication` module, stores on the helpers | ⚑DS9 |
| YFex.Rules | used | `yfex.rules` module; pilot row class of the generator | ⚑DS11 |
| YFex.Security | fits later | its tables move to YFex.Data with its deferred move (06 §4) | — |
| YFex.Persistence | not used | local app-state storage stays outside the SQL layer (12 §3) | — |
| YFex.DataMining | used | mining providers split from the engine packages; introspection for DS-P7 | ⚑DS6 |
| YFex.AgentTelemetry | used | a bulk-write call site on the one-argument form | ⚑DS21 |
| filters (`YFex.Data.Filtering`) | used | the filter dialect and mapping metadata of DS-P9 | ⚑DS22 |
| hierarchies (`YFex.Data.Hierarchies`) | fits | package in this repository; value-object columns, ordinal text, generator hooks | ⚑DS45 |
| YFex.Geography | fits | `GeoPoint` columns, spatial DDL and query members | ⚑DS46 |
| change feeds | fits | change-tracked tables and `ReadChangesAsync` | ⚑DS47 |

## Requests

None.
