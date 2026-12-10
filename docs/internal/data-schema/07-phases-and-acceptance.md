# 07 — Phases and acceptance

What each phase builds and must prove. States, needs and dates are in the README's Phases table; what was built, with
tests and deviations, in [log](log.md) and [log-archive](log-archive.md).

## 1. Gates for every phase

Phases are sized for one session each. DS-P0 is independent and can run in parallel with DS-P1/P2; DS-P4 and DS-P5 are
independent of each other. Every phase ends with `data.slnx` built in **Release** (Debug can fail while RoselYn MCP locks
the generator DLL), and the private-feed workaround applied: restore with `-p:NuGetAudit=false
-p:RestoreIgnoreFailedSources=true`, then `--no-restore`. Every phase also passes the convention gates of
[09 §5](09-library-conventions.md#5-phase-gates-added-by-this-document): no new LINQ, 0 new trim/AOT warnings with the AOT
smoke green, own types on the public API, and benchmarks for any hot path touched (DS-P4, DS-P6).

## 2. Scope

| Phase | Repo(s) | Scope |
|---|---|---|
| DS-P0 | YFex.Data (+ consumers' csproj) | Provider split (⚑DS6): `YFex.Data.Sqlite/Postgres/SqlServer/Oracle` = dialect, bulk writer, driver, (later) schema generator, row-security DDL. `YFex.DataMining.<Engine>` = mining provider, interceptor. `YFex.Sqlite` gains `Microsoft.Data.Sqlite` (needed for `ClassifyError`) |
| DS-P1 | YFex.Data | Model (02), `ISchemaDialect` + `SchemaSqlGenerator` + four generators (03 §1–§4), `SchemaValidator`, `SchemaAssert`, golden tests |
| DS-P2 | YFex.Data | `SchemaModule` versions, `yfex_schema_history`, locks, `ScriptSchema` / `ApplySchemaAsync` / `GetSchemaStatusAsync`, `SchemaRegistry`, `AddYFexSchemaMigration`; delete `ITable` & co. (04) |
| DS-P3 | YFex.Offline, YFex.Authentication, YFex (Rules.Data) | Modules replace `Statements(SqlEngine)` / `CreateTableScript`; enums deleted; registration; validation tests on four dialects; fix the SQL Server key-width finding (06 §1) |
| DS-P4 | YFex.Data | Generator front-end (08 §6): `[DataTable]`/`[DataIndex]`/`[Ascii]`/`[Precision]` + standard and EF attributes by name (⚑DS10); emitted `Schema`, `Columns`, `BulkTable`, `IBulkRowMapper<T>`; compile-time YFSCH diagnostics; `SchemaAssert.InSync` printing missing steps. Pilot: Rules.Data's table |
| DS-P5 | YFex.Data | EF bridge: `ApplyYFexModule`, `CreateYFexSchemaHistory`, `EfSchemaRenderer`, model export, `InstallYFexRowSecurity`, catalog-vs-model check, provider→dialect registry (05) |
| DS-P6 | YFex.Data + consumers | `BuildInsertIfAbsent`, `ClassifyError`; consumers drop catch-all `DbException`; shared connection-per-call helpers (03 §7); `RowSecurityKey.SqlType` derived from modules (03 §6) |
| DS-P7 | YFex.Data | Optional: live verification (`VerifySchemaAsync`: `module.Current` vs introspection; needs the `RelationalProviderBase` TODOs done), a fifth engine (MySQL) as proof of 03 §5 |
| DS-P8 | YFex.Data (+ call sites) | Bulk-write ergonomics (10): `IBulkRow<TSelf>` in the base list of every `[DataTable]` row, `WriteAsync` overloads on `IBulkWriter` (span/array/memory/read-only list + `IAsyncEnumerable` + explicit-table escape hatch), concrete `List<T>` source; call sites and the two user guides updated |
| DS-P9 | YFex.Data (+ `YFex.Data.Filtering`, EF bridge) | Filters request (⚑DS22, 12 §5.4; [11](11-filter-dialect.md)): `IFilterDialect` on the ANSI base and four engines (⚑DS23–⚑DS27), mapping metadata (folded copies with a binary collation, `Money` columns, date and time column types, typed column symbols), the `YFex.Data.Filtering` package and the EF pieces. Built by filters phase FL-P3 in the steps of [filters 07 §3](../filters/07-phases-and-acceptance.md); bitwise *and*, `WITH TIES`, relations and list storage with filters FL-P7 (⚑DS28) |
| DS-P10 | YFex.Data (+ core marker `IPrimitiveValue<TSelf, T>`) | Value-object columns (⚑DS35, requested by [hierarchies ⚑HR44](../hierarchies/decisions.md)): primitive-backed and text-backed struct members in the `[DataTable]` schema and diagnostics, generated row readers, bulk mappers, parameter binding and scalar reads; `IValueObject` empty ↔ NULL. Built by the hierarchies session before hierarchies HR-P2 and before filters FL-P3 step 5 builds `Money` and date columns on the same files |
| DS-P11 | YFex.Data (EF bridge) | Primitive values as EF properties (⚑DS50, requested by [primitive values ⚑VO13](../primitive-values/decisions.md); 05 §8): `PrimitiveValueConverter<TSelf, T>`, the empty-as-NULL converters, `PrimitiveValueConverterSelector`, `PrimitiveValueConvention` and `UseYFexPrimitiveValues`; `IValueObject` empty values as 02 §7.2 (⚑DS49) |

Needs that are not ids: DS-P5 needs DS-P0 for the registry's module initializers; DS-P6 needs DS-P0 for the drivers;
DS-P7 also needs DataMining's introspection (the `RelationalProviderBase` TODOs); DS-P10 also needs the new core marker
`IPrimitiveValue<TSelf, T>` (⚑DS35, a core design of its own). DS-P10 comes before FL-P3 step 5 (part of DS-P9) because
both change the same generator files.

## 3. Acceptance

### 3.1 DS-P0
- `YFex.Offline.Data` / `YFex.Authentication.Data` / a host using PostgreSQL resolve **no** `YFex.DataMining`, MemoryPack
  (beyond YFex.Data's own), YamlDotNet or Microsoft.Extensions.AI assembly. Check with `dotnet list package --include-transitive`.
- All existing tests green: YFex.Data.Tests (145 + 3 skipped), EF (8), Tenancy (13), DataMining (2), Web.Data (30),
  Rules.Data (15), plus the Offline and Authentication suites.
- AOT smoke (`tests/YFex.Data.AotSmoke`) publishes and exits 0.

### 3.2 DS-P1
- Golden files for the test module and for re-modelled copies of the Offline and Authentication tables, on the four
  engines. SQLite and SQL Server output equals today's `Statements(...)` text, apart from whitespace and constraint
  names, **or** each difference is listed in the test with its reason (e.g. the SQL Server key-width fix).
- Each YFSCH001–007 rule has at least one positive and one negative test per engine where it applies.
- Unique-ignoring-NULLs proven by **behaviour** on SQLite (live), and by golden text on SQL Server/Oracle. Live on
  PostgreSQL/SQL Server/Oracle when `YFEX_TEST_*` is set: insert two `(realm, NULL)` rows, both succeed; two
  `(realm, 'A')` rows, the second fails.
- `YFex.Data` stays `IsAotCompatible` with no new IL warnings. The model has no reflection.

### 3.3 DS-P2
- SQLite live: apply v1, apply again (no-op), add v2 (applies only v2), tamper an applied version's steps
  (`SchemaDriftException`), two concurrent `ApplySchemaAsync` (one waits, both end with each version recorded once),
  failing step (nothing committed, no history row).
- Oracle-style non-transactional path covered by a fake `SchemaFeatures(TransactionalDdl: false)` on SQLite: a failing
  step leaves `state = 1`; the next run refuses; `MarkVersionResolvedAsync` unblocks.
- `ScriptSchema` output equals the statements `ApplySchemaAsync` executed (captured with a command interceptor).
- `src/YFex.Data/Schema/{ITable,TableCreator,TableVersionRepository,VersionTable}.cs` deleted; `ARCHITECTURE.md` and
  `README.md` updated; a `docs/SCHEMA.md` user guide added in YFex.Data.

### 3.4 DS-P3
- No `SqlEngine` / `RuleStoreDatabase` type left in any repo (`grep`).
- Offline, Authentication and Rules tests create their databases with `ApplySchemaAsync` on SQLite and pass unchanged
  otherwise; `SchemaAssert.Valid` across the four dialects passes (after the 06 §1 fix).
- AOT smoke apps of Offline and Authentication: 0 warnings, exit 0.
- Doc comments of `AddYFexOfflineData` / `AddYFexAuthenticationData` and the repos' READMEs describe the new path.

### 3.5 DS-P4
- Generator driver tests: every supported CLR type → `ColumnType`; NRT/`Nullable<T>` → nullable; `[Column]` names and
  snake_case default; each compile-time diagnostic fires (unbounded indexed string, missing `[Precision]`, nullable key,
  `[Column(TypeName)]`, identifier > 63) and is suppressible with `#pragma` (real syntax locations, as `DataRowAnalyzer` does).
- The generated `TableSchema` equals the fluent equivalent (structural equality) for the pilot table; its golden DDL is
  unchanged.
- `SchemaAssert.InSync` fails with pasteable step code when a property is added, and passes after the printed step is
  added as a new version.
- Generator stays incremental (`ForAttributeWithMetadataName`, equatable models); AOT smoke still 0 warnings.

### 3.6 DS-P5
- Tests of 05 §7 green. `YFex.Data` has no reference to EF (checked with a `PublicApiTests`-style assertion).

### 3.7 DS-P6
- No `catch (DbException)` without a `ClassifyError` filter in Offline.Data / Authentication.Data.
- A forced non-duplicate failure (table dropped) surfaces as an error, not "duplicate".
- Upsert paths use `BuildUpsert` or `BuildInsertIfAbsent`; round trips measured before/after on SQLite (BenchmarkDotNet
  in `YFex.Offline.Benchmarks`), no regression.

### 3.8 DS-P8
- `data.slnx` Release: 0 errors, no new warnings; AOT smoke publishes with no YFex trim/AOT warning and exits 0.
- Every `[DataTable]` row compiles with `IBulkRow<TSelf>` in its base list, and a row type that declares the interface
  by hand works with the same call.
- The old explicit form (`WriteAsync(Row.BulkTable, BulkRows.From<Row, Row.BulkMapper>(rows), …)`) still compiles: one
  test keeps it, since `BulkMapper` stays public (⚑DS14).
- A `TRow[]` argument binds to the array overload, not the `IReadOnlyList` one (10 §4 trap): asserted by a test that
  reports the source type actually used, not by reading the code.
- Every call site that writes a `[DataTable]` row to its own table uses the one-argument form (⚑DS21);
  `DATA-ACCESS-AND-BULK-WRITE.md` and `SCHEMA.md` updated (10 §7).

### 3.9 DS-P9
- The gates of filters FL-P3 (filters 07 §2): Release 0 warnings, tests, AOT smoke with 0 IL warnings for every AOT-safe
  package (the EF bridge stays isolated and annotated, ⚑DS12), no LINQ outside the IQueryable builder (⚑DS13).
- Every dialect's filter SQL runs on its engine (PostgreSQL, SQL Server, SQLite, Oracle) and returns the rows core
  `Matches` returns over the same rows; no value ever appears in the SQL text.
- Existing dialects, bulk writers and generated rows unchanged for callers that do not use filters (additive request).

### 3.10 DS-P10
- Generator snapshot and diagnostics tests.
- Round trip of `long`/`Guid`-backed ids and `HierarchyPath`/`TenancyPath`/`EmailAddress` text on four engines.
- AOT smoke 0 IL warnings.

### 3.11 DS-P11
- Properties of primitive value types discovered with no configuration; converter, nullability and column size per
  property; SQL Server column types from the model.
- SQLite round trip through `SaveChanges` and LINQ queries, keys and `Find`; empty `TSelf?` stored as NULL and read as
  `null`; empty required values refused naming the property; a table with YFex.Data's NULLs read through `TSelf?`.
- Per-type `HaveConversion` with no extension.

## 4. Risks

| Risk | Mitigation |
|---|---|
| Generators untested on real servers (the same gap the bulk writers have) | env-gated live tests per engine; run them once with real servers before any production use (CI containers for PostgreSQL/SQL Server; Oracle Free container) |
| ⚑DS3 changes PostgreSQL column types relative to today's text | confirm no deployed PostgreSQL database; otherwise version 1 keeps `text` with a `PostgresSchemaOptions.UnboundedStrings` switch |
| Model grows into an ORM | closed step set; anything else is a `SqlStep`; no query generation from the model |
| Consumers' module edits to applied versions | checksum drift error + a unit test per consumer that pins each version's checksum |
