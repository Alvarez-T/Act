# 07 — Phases and acceptance

Part of the [filter value types design](README.md); phase states are in README#phases. Each phase builds on its own; tests, AOT smoke calls
and benchmarks come at the end of each phase (rules: build-and-test). Phases that need another library's change list it;
that change is a request in the owner's plan (README#requests) and the phase waits for it, without a stop-gap.

## 1. What each phase builds, needs and proves

| Phase | Builds | Needs | Acceptance |
|---|---|---|---|
| **FL-P0** decisions and spikes | answers to ⚑FL1–FL64; spikes: (1) STJ source-generated JSON with an open generic converter on `ValueRange<T>` under Native AOT; (2) EF translation of folded `LIKE` on PostgreSQL, SQL Server, SQLite; (3) per-row `Matches` benchmark vs a hand-written lambda (target: within 10 %, 0 B allocated) | — | spike notes in this folder; decisions recorded |
| **FL-P1** core value filters | core `YFex.Filters`: `IFilter<…>`, `FilterProblem`, `FilterTerm`; `ValueRange<T>`, `ValueSet<T>`, `TextMatch`, `EmptyMatch`; `TextFolding` moved to core (⚑FL18); conversions and operators of 01 §4–5 (no `T? & T?`, ⚑FL90); empties; canonical form + `StableHash64`; text and UTF-8 parse/format; JSON converters; `IEnumerable.Where`; `Limits`/`OptionSet`/`ValidityPeriod` relations; `FilterSpec` ↔ typed mapping; `IPartitionedComparable<T>` on `Money` | `TextFolding`, `TextMatcher`, `MatchRange` in core (⚑FL18); core union generator (⚑FL70) | unit tests per type (algebra laws: `a & a == a`, `a & !a` allows nothing, `Covers` ⇔ `a & b == b`), golden text/JSON files, allocation tests (`Matches` 0 B), AOT smoke, `dry_run_compile` of the 01 examples |
| **FL-P2** time | `IContextualFilter<…>`, `NoFilter`, `IFilterUnion<…>`, JSON shapes of the filter types (unions UN-P3, ⚑FL101); `RangeSet<T>` as a filter (⚑FL100), `Period` (+ `ResolvedPeriod`, `Shift`), `Aging`, `TimeWindow`, `WeekdaySet`, `DateFilter`, `InstantFilter` | core calendar types: [time T-P6](../time/README.md) (⚑FL103) | DST and zone tests (São Paulo, Lisbon, a zone with a 30-minute offset), week start Sunday/Monday, fiscal year April, month-to-date alignment, `ValidUntil` at midnight in the zone |
| **FL-P3** SQL bridge | `YFex.Data.Filtering`: `SqlFilterWriter`, `SqlQueryBuilder.Filter`, IQueryable builder; dialect additions | Data requests (array `IN`, `LIKE` escape, folded columns, bitwise, local time, `WITH TIES`) | parameterization test (no value ever appears in SQL text), per-engine integration tests (PostgreSQL, SQL Server, SQLite, Oracle) comparing SQL results with `Matches` over the same rows |
| **FL-P4** filter records | generator (home ⚑FL41): `Matches(in TRow)`, `Explain`, `AllowsNothing`, `Covers`, `Intersect`, hash, `FromView`/`ToView`, `FilterShape`, diagnostics; Validation rules and messages `filter.*`, cost-guard verbs | Validation and Cqrs requests | generator snapshot tests, diagnostics tests, translator round trip (`ToView(FromView(v)) == v` for supported filters, leftovers reported) |
| **FL-P5** projections | `FilterText` sentences and chips (Localization), `FilterExpr` (Expressions), JSON Schema writers (Validation) | Localization, Expressions, Validation requests | texts in pt-BR and English via `yfex-texts`, expression round trip, schema validated with a model-written sample set |
| **FL-P6** context-relative | `ActorFilter` (YFex.Actors) + `IActorTeams`; `TenancyFilter` + Tenancy resolution; access filters in the Cqrs pipeline | Actors, Tenancy, Cqrs requests | impersonation test ("me" = effective actor), team source missing → violation, permission ∩ user filter never widens, empty intersection makes no database call |
| **FL-P7** structure and shaping | `RangeSet<T>` buckets (the filter in FL-P2, ⚑FL100), `FlagsMatch<TEnum>`, `SetMatch<T>`, `HierarchyFilter<T>`, `Related<TFilter>`, `TopN`; facets and buckets over the filtered source (04 §10, 06 §1–2) | Data (relations, recursive), Cqrs (`IFilteredSource`) | facet counts equal per-value queries; `EXISTS` results equal in-memory `Matches` |
| **FL-P8** UI | editors per type, self-built parameter form, grid moves from `ColumnFilter`/`DatePeriod` to filter values | data grid plan request (breaking `YFex.UI.Public`) | gallery pages, probes, StressKit, both languages |
| **FL-P10** engine | `YFex.Filters`: `RowView` (filter, search, sort, group, facets, indexes, live changes), `YFex.Filters.State`, in-memory `IFilteredSource`, `FilterIndex` | FL-P4 records; State read-only list (request); UI `DataViewSource` adapter | view results equal `Matches` over the same rows; applying changes one by one equals a full recompute (property tests); index candidates always include every match; `DataViewSource` gallery pages unchanged |
| **FL-P9** later | `ChangedSince`, `Sample`, `GeoArea` (+ `GeoPosition` in core), `TimeWindow` push-down on more engines | Devices / core move for `GeoPosition` | per feature |

Order: P1 → P2 → P4 can start once P1 lands; P3 in parallel with P4; P5 and P6 after P4; P7 after P3; P8 after P4–P6; P10 after P4, before the
DataViewSource move in P8.
Datasets (⚑DT14, built with Reports RP-P0) needs P1, P2, P4 and the `IFilteredSource` shape at least.

## 2. Gates per phase

Release build, tests, AOT smoke publish with zero IL warnings, allocation tests for every `Matches`, and for P3 the
per-engine integration runs (Linux engines through `linuxKit`). A persisted format (text, JSON, hash input) changes only
with a version tag and a golden test.

## 3. FL-P3 steps

The Data side of each step is designed in [data-schema 11](../data-schema/11-filter-dialect.md) (DS-P9). Before each step's
code its new public names and the gaps against the design are put to the user as ⚑ rows (⚑FL here, ⚑DS for the Data
design); the step waits for them. Each step: Release build with 0 warnings, its tests, one commit per repository touched
and the log-hash commit. No LINQ outside the IQueryable builder (⚑DS13).

| Step | Repo | Builds | Waits for | Proves |
|---|---|---|---|---|
| 1 | YFex.Data | `IFilterDialect` contract; the ANSI base (`SqlDialect`) and SQLite answers | ⚑DS23, ⚑DS24, ⚑DS25, ⚑DS26, ⚑DS27, ⚑DS28 | SQL text per member; SQLite runs every member it answers; a `null` answer for zones and the folded fallback |
| 2 | YFex.Data | PostgreSQL dialect answers (`= ANY` array, `AT TIME ZONE`, `unaccent` when told the extension exists) | step 1 | SQL text; runs on PostgreSQL (WSL, `linuxKit`) |
| 3 | YFex.Data | SQL Server dialect answers (`OPENJSON`, `AT TIME ZONE` with the Windows zone id, `CI_AI` collation) | step 1 | SQL text; runs on SQL Server (LocalDB, and Linux through `linuxKit`) |
| 4 | YFex.Data | Oracle dialect answers (`JSON_TABLE`, `AT TIME ZONE`, `BINARY_AI`) | step 1 | SQL text; runs on Oracle (container through `linuxKit`) |
| 5 | YFex.Data (+ generator) | mapping metadata: column collation, the folded copy `<column>_folded` (binary collation, written on insert and update), `Money` amount + currency columns, date and time column types, typed column symbols | names and gaps of this step (asked before it) | generator snapshot and diagnostics tests; schema DDL golden tests on four dialects; bulk and upsert write the folded copy |
| 6 | YFex.Data.Filtering (new) | `SqlFilterWriter` over every term kind core has (`All`, `Nothing`, `Range`, `In`, `Text`, `AnyOf`, `Local`), `RawValue` → parameter values, `SqlCondition`, `FilterSql.Condition`, not-pushable report; `Money` partition condition | steps 1, 5; names and gaps of this step | unit tests per term kind; the parameterization test (no value in SQL text, crafted values: `'`, `%`, `_`, `\`, `[`, `--`) |
| 7 | YFex.Data.Filtering | `SqlQueryBuilder.Filter` for one filter and a column, with `CalendarNow` for `DateFilter` and `InstantFilter` (the record-level form: ⚑FL128) | step 6; names of this step | SQL and parameters per filter type |
| 8 | YFex.Data.Filtering | the IQueryable builder (`Where(filter, Expression<Func<TRow, T>>)` from the term, provider neutral); core `FilterEnumerable` stops throwing for `IQueryable` (05 §3.1) | step 6; names and AOT placement of this step | expression trees per term kind; LINQ to Objects equals `Matches` |
| 9 | YFex.Data.EntityFramework | EF pieces: folded shadow property, `EF.Functions.Like` with the escape, collation fallbacks; isolated and annotated (⚑DS12) | step 8; names of this step | EF SQL per engine (09 §2 cases) |
| 10 | YFex.Data | gates: per-engine integration tests (PostgreSQL, SQL Server, SQLite, Oracle) comparing SQL results with `Matches` over the same rows (09 §2's crafted names, money in two currencies, instants across DST in São Paulo and Lisbon); AOT smoke for `YFex.Data.Filtering` | steps 1–9 | 07 §1's FL-P3 acceptance and §2's gates |

Recursive descendants left this phase: the hierarchies request replaces them (⚑FL71). Bitwise *and*, `WITH TIES`,
relations for `EXISTS` and list storage come with FL-P7 (⚑DS28).
