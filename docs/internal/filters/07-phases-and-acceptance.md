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
