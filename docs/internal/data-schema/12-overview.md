# 12 — Overview, principles and requests

The old README's opening sections, and the full text of the requests other designs made to this one.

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

## 2. Principles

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

## 3. What this does not do

- Generate C# from a database (reverse engineering). DataMining's introspection (`IDataSource.IntrospectAsync`) covers
  discovery, and it is still a TODO ([01 §1](01-current-state-and-inventory.md#1-yfexdata-where-it-stands)).
- Replace EF Core migrations for apps that already use them. [05](05-entity-framework-integration.md) plugs YFex
  modules *into* EF migrations.
- Cover local app-state storage (`YFex.Persistence`, e.g. `SqliteKeyValueStore`). AGENTS.md keeps that out of the
  SQL layer.
- Auto-diff a desired model against a live database in the first phases (⚑DS2). Verification against the live
  database comes later (DS-P7).

## 4. Reading this design

- **Audience:** the user first, then the sessions that implement the phases ([07](07-phases-and-acceptance.md)).
- **Normative vs sketch:** every code block is a proposal until its ⚑DS row is answered; names are marked `// (sketch)`.
- **EF vs own model vs generator:** evaluated in [08](08-evaluation-ef-vs-own-model-vs-generator.md). Verdict: own C# model
  as the core, an optional source-generated front-end over row classes, EF only as a bridge.

## 5. Requests from other designs

### 5.1 Hierarchies (⚑DS45 ← ⚑HR37, 2026-12-05)

From [hierarchies](../hierarchies/README.md), design hierarchies 02; additive; needed by hierarchies HR-P2 and HR-P3. A
package **`YFex.Data.Hierarchies`** in this repository: attributes `[Hierarchy]`, `[HierarchyParent]`, `[HierarchyPath]`,
`[HierarchyDepth]`, `[HierarchyChildCount]`, `[HierarchyOrder]` on `[DataTable]` rows; generator output (indexes in the
schema model, a typed `Tree` accessor: children with keyset paging, descendants by an **ordinal path range**
`path >= p+'/' AND path < p+'0'` on a binary-collated column, ancestors from the parsed path, `Below` semi-join for another
table, insert, move, delete, sibling order, `Verify(repair)`); `IQueryDialect.BuildRecursiveCte` (depth guard, engine
cycle clause) and substring/concat members for subtree moves; the same range replaces `LIKE` in Filtering's scope and
hierarchy filters (replaces the filters request's "later recursive descendants"); MongoDB path range; optional closure
table. Its first gaps are decided: ⚑DS35–DS38 (02 §7, §8).

### 5.2 Geography (⚑DS46 ← ⚑GEO40, 2026-12-05)

From [geography](../geography/README.md), design geography 04; additive; needed by geography GEO-P3. A **`GeoPoint`
column kind** in the portable schema model: two `double` columns (`<name>_lat`, `<name>_lon`, nullable together) with a
composite index, optional native column per engine (PostGIS `geography`, SQL Server `geography`, Oracle `SDO_GEOMETRY`,
MongoDB GeoJSON) computed from or written beside them; spatial index DDL per dialect and the SQLite R*Tree table with its
triggers; `IQueryDialect` members `GeoWithinCircle`, `GeoWithinBox`, `GeoWithinPolygon`, `GeoDistance`, `GeoNearest`
with the box-prefilter fallback; the mapper reading two columns into `GeoPoint?`; WKB parameters from `YFex.Geography`;
`GeoArea` written by `YFex.Data.Filtering`; EF Core mapping as a complex type without NetTopologySuite.

### 5.3 Change feeds (⚑DS47 ← ⚑CF11, ⚑CF12, ⚑CF26, 2026-12-06)

From [change-feeds](../change-feeds/README.md), sections 1 and 2 of its part 04; additive; needed by change-feeds CF-P4.
**Change-tracked tables**: `[ChangeTracked]` on a row class adds a position column read only below the engine's safe
horizon (PostgreSQL `xid8` below `pg_snapshot_xmin`, SQL Server `rowversion` below `min_active_rowversion()`, SQLite a
counter in the write transaction, Oracle `ora_rowscn` with `rowdependencies` after a spike), a
`<table>_deleted (key, position, deleted_at)` table written in the same transaction (an EF Core interceptor for EF apps),
`yfex_change_feeds (table_name, epoch, oldest_position)`, a purge job, and
`ReadChangesAsync<TRow, TKey>(ChangeCursor after, int maximum)` answering core `ChangePage<Change<TKey, TRow>>`; filtered
reads return rows that left the filter as key-only tombstones.

### 5.4 Filter value types (⚑DS22 ← ⚑FL19, ⚑FL46, ⚑FL68, 2026-12-02; accepted)

From [filters](../filters/README.md); no breaking change; built as DS-P9 by filters FL-P3
([filters 07 §3](../filters/07-phases-and-acceptance.md)); relations, list storage, bitwise *and* and `WITH TIES` with
filters FL-P7 (⚑DS28). Design: [11](11-filter-dialect.md). A bridge package **`YFex.Data.Filtering`** in this repository
that writes typed filter values (core `YFex.Filters` terms) as **parameterized** SQL through the dialect and
`QueryParameterBuilder`, over the generated `Columns` symbols, plus a provider-neutral IQueryable expression builder (EF
specifics through YFex.Data.EntityFramework). Dialect additions: a list parameter for large `IN` lists and the engine's
parameter limit; `LIKE` with escaping; folded text (a generated folded shadow column with a binary collation,
collation/`unaccent` fallbacks); bitwise *and*; local time of day and weekday of an instant in a named zone;
`FETCH … WITH TIES`; later recursive descendants (now §5.1). Mapping metadata: `Money` as amount + currency columns,
relations for `EXISTS`, storage of list fields.
