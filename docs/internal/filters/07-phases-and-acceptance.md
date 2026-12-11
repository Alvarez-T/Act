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
| **FL-P4** filter records | generator (home ⚑FL41): `Matches(in TRow)`, `Explain`, `AllowsNothing`, `Covers`, `Intersect`, hash, `FromViewSpec`/`ToViewSpec`, `FilterShape`, diagnostics; Validation rules and messages `filter.*`, cost-guard verbs | Validation and Cqrs requests | generator snapshot tests, diagnostics tests, translator round trip (`ToViewSpec(FromViewSpec(v)) == v` for supported filters, leftovers reported) |
| **FL-P5a** texts (⚑FL176) | `FilterText` sentences and chips (Localization); `Explain(in TRow, IMessageCatalog, CultureInfo)` on core `IRowExplainer<TRow>` and the generated records, field labels from the row's display names | Localization request | texts and `Explain` reports in pt-BR and English via `yfex-texts` |
| **FL-P5b** projections | `FilterExpr` (Expressions), JSON Schema writers (Validation) | Expressions, Validation requests | expression round trip, schema validated with a model-written sample set |
| **FL-P6** context-relative | `ActorFilter` (YFex.Actors) + `IActorTeams`; `TenancyFilter` + Tenancy resolution; access filters in the Cqrs pipeline | Actors, Tenancy, Cqrs requests | impersonation test ("me" = effective actor), team source missing → violation, permission ∩ user filter never widens, empty intersection makes no database call |
| **FL-P7** structure and shaping | `RangeSet<T>` buckets (the filter in FL-P2, ⚑FL100), `FlagsMatch<TEnum>`, `SetMatch<T>`, `HierarchyFilter<T>`, `Related<TFilter>`, `TopN`; facets and buckets over the filtered source (04 §10, 06 §1–2) | Data (relations, recursive), Cqrs (`IFilteredSource`) | facet counts equal per-value queries; `EXISTS` results equal in-memory `Matches` |
| **FL-P8** UI | editors per type, self-built parameter form, grid moves from `ColumnFilter`/`DatePeriod` to filter values | data grid plan request (breaking `YFex.UI.Public`) | gallery pages, probes, StressKit, both languages |
| **FL-P10** engine | `YFex.Filters`: `RowView` (filter, search, sort, group, facets, indexes, live changes), `YFex.Filters.State`, in-memory `IFilteredSource`, `FilterIndex` | FL-P4 records; State read-only list (request); UI `DataViewSource` adapter | view results equal `Matches` over the same rows; applying changes one by one equals a full recompute (property tests); index candidates always include every match; `DataViewSource` gallery pages unchanged |
| **FL-P9** later | `ChangedSince`, `Sample`, `GeoArea` (+ `GeoPosition` in core), `TimeWindow` push-down on more engines | Devices / core move for `GeoPosition` | per feature |

Order: P1 → P2 → P4 can start once P1 lands; P3 in parallel with P4; P5a after P4's step 5 and before its step 6; P5b and P6 after P4; P7 after P3; P8 after P4–P6; P10 after P4, before the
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
| 5 | YFex.Data (+ generator) | mapping metadata: column collation, the folded copy `<column>_folded` (binary collation, written on insert and update), `Money` amount + currency columns, date and time column types, typed column symbols | [DS-P10](../data-schema/07-phases-and-acceptance.md) (value-object columns, same generator files); ⚑FL145, ⚑FL146 and data-schema ⚑DS39–DS44, ⚑DS51 | generator snapshot and diagnostics tests; schema DDL golden tests on four dialects; bulk and upsert write the folded copy |
| 6 | YFex.Data.Filtering (new) | `SqlFilterWriter` over every term kind core has (`All`, `Nothing`, `Range`, `In`, `Text`, `AnyOf`, `Local`), `RawValue` → parameter values, `SqlCondition`, `FilterSql.Condition`, not-pushable report; `Money` partition condition | steps 1, 5; names and gaps of this step | unit tests per term kind; the parameterization test (no value in SQL text, crafted values: `'`, `%`, `_`, `\`, `[`, `--`) |
| 7 | YFex.Data.Filtering | `SqlQueryBuilder.Filter` for one filter and a column, with `CalendarNow` for `DateFilter` and `InstantFilter` (the record-level form: ⚑FL128) | step 6; ⚑FL179–FL183, data-schema [⚑DS63](../data-schema/decisions.md) | SQL and parameters per filter type |
| 8 | YFex.Data.Filtering | the IQueryable builder (`Where(filter, Expression<Func<TRow, T>>)` from the term, provider neutral); core `FilterEnumerable` stops throwing for `IQueryable` (05 §3.1) | step 6; names and AOT placement of this step | expression trees per term kind; LINQ to Objects equals `Matches` |
| 9 | YFex.Data.EntityFramework | EF pieces: folded shadow property, `EF.Functions.Like` with the escape, collation fallbacks; isolated and annotated (⚑DS12) | step 8; names of this step | EF SQL per engine (09 §2 cases) |
| 10 | YFex.Data | gates: per-engine integration tests (PostgreSQL, SQL Server, SQLite, Oracle) comparing SQL results with `Matches` over the same rows (09 §2's crafted names, money in two currencies, instants across DST in São Paulo and Lisbon); AOT smoke for `YFex.Data.Filtering` | steps 1–9 | 07 §1's FL-P3 acceptance and §2's gates |

Recursive descendants left this phase: the hierarchies request replaces them (⚑FL71). Bitwise *and*, `WITH TIES`,
relations for `EXISTS` and list storage come with FL-P7 (⚑DS28).

## 4. FL-P4 steps

The generator is `YFex.Filters.Generator` (⚑FL41), tests in `YFex.Filters.Generator.Tests` (snapshot files of the
generated code, diagnostics by id). The Validation side is ⚑D42 ([validation D-P7](../validation/README.md)); the Cqrs
side is [⚑CQS3](../cqrs/decisions.md) ([cqrs 02 §3](../cqrs/02-requests.md)). Before each step's code its public names and
the gaps against the design are put to the user (⚑FL here, ⚑D for Validation, ⚑CQS for Cqrs, ⚑FL130); the step waits for them. Each step: Release
build with 0 warnings, its tests, one commit per repository touched and the log-hash commit.

| Step | Repo | Builds | Waits for | Proves |
|---|---|---|---|---|
| 1 | YFex, YFex.Filters | core `IFilterOf<TRow>` and `IRowFilter<TRow>`; the generator finds filter records (row inferred from `IQuery<…>` by metadata name, or the marker), maps parameters to row members and writes `Matches(in TRow)` for records whose fields need no context; diagnostics YFF0001–YFF0006; the snapshot harness | ⚑FL132–FL137 and the names of §4.2 | snapshot and diagnostics tests; `Matches` equals the parameters' own `Matches` over the same rows; 0 B per row |
| 2 | YFex.Filters | `Resolve(in CalendarNow)` on records with `DateFilter`, `InstantFilter`, `Period` or `Aging` fields (⚑FL99) and the resolved form with `Matches(in TRow)` | step 1; names of this step | results equal core's per-filter resolution (DST in São Paulo and Lisbon); `ValidUntil` is the earliest of the fields |
| 3 | YFex.Filters | algebra: `IsUnrestricted`, `AllowsNothing`, `Covers`, `Intersect` (and what a parameter that cannot intersect does, 05 §2.2), `Canonical`, `AppendTo(ref StableHash64)` | step 1; names and gaps of this step | the algebra laws of 07 §1 per record; hash golden values |
| 4 | YFex, YFex.Filters | core `FilterShape` and the `FromViewSpec`/`ToViewSpec` translator (05 §6.2), leftovers reported, `ViewSpec.Search`; the JSON-context diagnostic of ⚑FL95 | step 3; names and gaps of this step | `ToViewSpec(FromViewSpec(v)) == v` for supported filters; every unsupported path, operator and value a leftover |
| 5 | YFex, YFex.Filters | `Explain(in TRow)` → core `WhyReport` (06 §5) on plain records and `Resolved`, core `IRowExplainer<TRow>`, `ResolvedInstants` compact text | step 2; ⚑FL160–FL166 (§5.2) | one item per parameter the user set; each `Passed` or `Failed`, `Search` `Unknown`; resolved items read "rule → resolved" |
| 6 | YFex.Validation | filter-typed members validated by type, `filter.*` codes and built-in messages, verbs `MaxSpan`, `MaxCount`, `MinTextLength` and `Required` on filter members (01 §10, 06 §7) | ⚑D42; names and gaps of this step (⚑D) | Validation generator and run-time tests per code and verb |
| 7 | YFex.Cqrs | per ⚑FL129: the deserialization boundary of ⚑FL93; `IFilteredSource<TQuery, TRow>`, `RowSource<TRow>` (LINQ, in memory) and the adapter that registers it as the query handler with paging (04 §10, §10.3) | ⚑FL129, ⚑FL130; names and gaps of this step | a filtered source answers `PagedList<TRow>` through every dispatcher stage; a bad filter JSON is a violation at its path |
| 8 | YFex.Filters | the filter members of app filter unions (⚑FL11, 03 §6.1; the union itself comes from YFex.Unions.Generator) | step 3; names of this step | snapshot tests; a union field matches, covers and hashes as its active case |
| 9 | YFex.Data, YFex.Filters | the record-level `SqlQueryBuilder.Filter(q, now)` as calls into FL-P3's writer (⚑FL128) | FL-P3 step 7; names of this step | SQL equals the per-field `.Filter` calls |
| 10 | YFex.Filters | gates: an AOT smoke app (`app/YFex.Filters.AotSmoke`), allocation tests of every generated `Matches`, Release 0 warnings in every repository touched | steps 1–9 | 07 §1's FL-P4 acceptance and §2's gates |

### 4.1 Phase-level gaps

- **Cqrs parts** (⚑FL129). Of the six parts of the accepted request, FL-P4's own acceptance needs none, but Datasets DT-P1
  and FL-P10 need the `IFilteredSource` shape, and ⚑FL93 names FL-P4 for the boundary. Cqrs has no query catalog today
  (only internal registration metadata), and the catalog's readers (the AI schema, the Datasets catalog) come with FL-P5b
  and DT-P5; access filters need Actors and Tenancy (FL-P6); cache keys and facets need the whole algebra and FL-P7's
  queries. The raw-SQL row source needs FL-P3's writer.
- **Cqrs decisions** (⚑FL130). The names and gaps of the Cqrs parts are ⚑CQS rows in [cqrs decisions](../cqrs/decisions.md),
  as the Data request's are ⚑DS rows in `data-schema`.
- **RPC** (⚑FL131). Queries cross Fusion RPC as MemoryPack: YFex.Messaging's generator reports YFRPC0001 for a
  cross-boundary type without `[MemoryPackable]`, and results get hand-registered formatters (`RpcResultFormatters`).
  No core filter type has a formatter, so a filtered query record fails at its first RPC call; ⚑FL93's boundary covers
  JSON only (HTTP, Datasets, Studio, the AI).
- **Field symbols** (⚑FL132). ⚑FL73 (core `Row.Fields`, `FieldId`, `TypeShape`) is decided but not built: `TypeShape`,
  `FieldId` and `[Readable]` are still in YFex.Validation.

### 4.2 Step 1: names and gaps

Names (new public API):

| Name | Where | What |
|---|---|---|
| `IFilterOf<TRow>` | core `YFex.Filters` | empty marker of 04 §6: written by the app when the row is not inferable, added by the generator otherwise |
| `IRowFilter<TRow>` | core `YFex.Filters` | `bool Matches(in TRow row)`, `bool IsUnrestricted`, `bool AllowsNothing` (⚑FL133) |
| `Matches(in TRow row)` | generated on the record | every field parameter's `Matches` over the row member, `&&` in declaration order, no `RawValue`, no boxing |
| YFF0001 | generator | a filter parameter names no member of `TRow` (error) |
| YFF0002 | generator | the filter type does not apply to the member's type (error, ⚑FL134) |
| YFF0003 | generator | a filter record, or a type containing it, is not `partial` (error) |
| YFF0004 | generator | a query whose result is not a row list declares filter parameters and no `IFilterOf<TRow>` (warning) |
| YFF0005 | generator | `IFilterOf<TRow>` declared twice with different rows (error) |
| YFF0006 | generator | a reserved name (`Search`, `Top`, `Sample`) with the wrong type (error, ⚑FL136) |

Gaps: ⚑FL133 (generic access), ⚑FL134 (field types), ⚑FL135 (row members), ⚑FL136 (reserved names), ⚑FL137 (which
records). A row list is `PagedList<TRow>`, `IReadOnlyList<TRow>`, `TRow[]` or `IAsyncEnumerable<TRow>` (04 §6.1); a
filter parameter is a public instance property whose type implements core `IFilter<TValue>`; a record with a field that
needs a context (`DateFilter`, `InstantFilter`, `Period`, `Aging`) gets no `Matches(in TRow)` in step 1.

### 4.3 Step 2: names and gaps

```csharp
public sealed partial record SalesSearch(DateFilter Date = default, InstantFilter PaidAt = default,
    ValueRange<Money> Total = default) : IQuery<PagedList<SaleRow>>;

// generated
partial record SalesSearch : IFilterOf<SaleRow>
{
    public Resolved Resolve(in CalendarNow calendarNow) => new(Date.Resolve(calendarNow), PaidAt.Resolve(calendarNow), Total);

    public readonly struct Resolved : IRowFilter<SaleRow>
    {
        public ResolvedDays Date { get; }              // contextual fields as resolved
        public ResolvedInstants PaidAt { get; }
        public ValueRange<Money> Total { get; }        // plain fields as declared
        public DateTimeOffset ValidUntil { get; }      // the earliest of the fields: resolve again from it
        public bool IsUnrestricted { get; } … public bool AllowsNothing { get; } …
        public bool Matches(in SaleRow row) => Date.Days.Matches(row.Date) && PaidAt.Matches(row.PaidAt) && Total.Matches(row.Total);
    }
}

var resolved = search.Resolve(CalendarNow.ForDisplay(store, time));
rows.Where(r => resolved.Matches(in r));
```

Names (new public API, all generated): `Resolve(in CalendarNow calendarNow)` and the nested `Resolved` struct with one
property per field, `ValidUntil` and the `IRowFilter<TRow>` members (⚑FL139); YFF0007 (error) when the record already
has a member named `Resolve` or `Resolved`.

Gaps:

- **Matching a resolved field** (⚑FL138). Core's resolved types differ: `ResolvedInstants` is itself an
  `IFilter<DateTimeOffset>`, `ResolvedDays` holds `Days` (`RangeSet<DateOnly>`), `ResolvedPeriod` holds both `Days`
  (`ValueRange<DateOnly>`) and `Instants` (`ValueRange<DateTimeOffset>`). A rule over the resolved type's shape covers
  them and an app's contextual filters (`ActorFilter`, FL-P6) without a list of core types in the generator.
- **The resolved form** (⚑FL139). ⚑FL99 asks for one `Resolve` taking exactly the contexts the fields need; today every
  contextual filter takes `CalendarNow`. Every resolved type has `ValidUntil`; a record's is the earliest.
- **Generic resolution** (⚑FL140). Generic code would need an interface naming the context; with only `CalendarNow`
  known, one now would have to change when `ActorFilter` adds its context.

### 4.4 Step 3: names and gaps

```csharp
public sealed partial record SalesSearch(ValueRange<Money> Total = default, ValueSet<StoreId> StoreId = default,
    TextMatch CustomerName = default, TextMatch Search = default, int Page = 1) : IQuery<PagedList<SaleRow>>;

// generated (plain record)
partial record SalesSearch : IFilterRecord<SalesSearch>
{
    public SalesSearch Canonical() => this with { Total = Total.Canonical(), StoreId = StoreId.Canonical(), … };
    public void AppendTo(ref StableHash64 hash) { … }                    // version 1, fields by name
    public bool Covers(in SalesSearch other) => Total.Covers(other.Total) && … ;
    public static bool TryIntersect(in SalesSearch a, in SalesSearch b, out SalesSearch result) { … }
}

var allowed = SalesSearch.TryIntersect(userFilter, permission, out var both) ? both : …;   // FL-P6 uses it
if (loaded.Covers(next)) rows.Where(r => next.Matches(in r));                           // narrowing, 05 §2.3
```

Names (new public API): core `IFilterRecord<TSelf>` (⚑FL144); generated `Canonical()`, `AppendTo(ref StableHash64)` on
every filter record; `Covers(in TSelf)` and `static TryIntersect(in TSelf, in TSelf, out TSelf)` on records whose fields
need no context (⚑FL141); `Resolved.Covers(in Resolved)` and `Resolved.AppendTo(ref StableHash64)` on records that resolve
(⚑FL142, ⚑FL143). `Search` takes part in all four (it is a filter; only `Matches` leaves it out, ⚑FL136); `Page` and
other non-filter parameters take part in none.

Gaps:

- **Intersection** (⚑FL141). 04 §6 lists `TSelf Intersect(in TSelf other)`, but `TextMatch` is not closed under
  intersection (05 §2.1): two different searches are two filters. Generic code then keeps both (05 §2.2), which a single
  record cannot hold.
- **Records that resolve** (⚑FL142). Core's contextual types have `Canonical` and `AppendTo` but no `Covers` or
  `TryIntersect` (05 §2.1: "after resolution"), and `ResolvedDays`, `ResolvedPeriod` and `ResolvedInstants` have internal
  constructors, so generated code cannot build an intersected resolution.
- **Hash** (⚑FL143). The hash input is a persisted format (07 §2): a version tag and golden values. Field names keep two
  fields of the same filter type apart; sorting them keeps a reordered record's hash.
- **Generic access** (⚑FL144). Cqrs cache keys (FL-P7) and saved views need `Canonical` and `AppendTo` for any record;
  `Covers` and `TryIntersect` exist only on records that need no context.
- **Defaulted fields in the hash** (⚑FL147). Hashing every filter field changes every saved hash of a record when a
  parameter with a default is added; equal filters must hash equal whatever fields the record declares.
- **Resolved instants** (⚑FL148). `ResolvedInstants` had neither `Covers` nor `AppendTo` and keeps its fields private, so
  `Resolved` could not cover or hash an `InstantFilter` field.

## 5. FL-P4 names and gaps, from step 4

Steps 1–3: §4.2–§4.4 (07 §4 reached its size limit).

### 5.1 Step 4

```csharp
public sealed partial record SalesSearch(ValueRange<Money> Total = default, ValueSet<StoreId> StoreId = default,
    TextMatch Search = default, int Page = 1) : IQuery<PagedList<SaleRow>>;

// generated
partial record SalesSearch
{
    public static FilterShape Shape { get; } = …;          // Total → SaleRow.Total, ValueRange<Money>; StoreId …; Search
    public SalesSearch WithViewSpec(ViewSpec view, out ViewSpec leftovers) { … }   // filters from the view, Page kept
    public static SalesSearch FromViewSpec(ViewSpec view, out ViewSpec leftovers) => new SalesSearch().WithViewSpec(view, out leftovers);
    public ViewSpec ToViewSpec() { … }                          // chips for a grid
}

var query = SalesSearch.FromViewSpec(grid.CurrentView, out var leftovers) with { Page = 1 };
if (leftovers.Filters.Count > 0) …                          // load everything and filter in memory, or refuse (05 §6.2)
grid.CurrentView = query.ToViewSpec();                          // a server query shown as chips
```

Names (new public API): core `FilterShape`, `FilterShapeField` (⚑FL149); generated `static FilterShape Shape`,
`WithViewSpec(ViewSpec, out ViewSpec)`, `static FromViewSpec(ViewSpec, out ViewSpec)` where the record builds without arguments,
`ToViewSpec()` (⚑FL150); `IFilterRecord<TSelf>` gains `Shape`, `WithViewSpec`, `ToViewSpec` (⚑FL154); YFF0011 (⚑FL155).

Gaps:

- **Shape** (⚑FL149). 04 §6 names `static FilterShape Shape` ("which parameter filters which field with which filter
  type") without its members; its readers are the catalog (FL-P5b), the self-built form (FL-P8) and the AI schema (FL-P5b).
- **Building a record** (⚑FL150). Since step 3 every filter property has `init` (YFF0009), so `with` sets it; a static
  `FromViewSpec` also needs the record to build without arguments, which a query with a required non-filter parameter cannot.
- **Leftovers** (⚑FL151). 05 §6.2 says what a caller does with a leftover, not which specs are leftovers. Each filter type
  already reads a spec through `TryFromFilterSpec` and says `NotSupported` or `Malformed` (⚑FL88); a grid can send two specs
  on one path (`≥ 100` and `≤ 500`). Sorting maps to the query's sort parameter, outside this design (05 §6.2).
- **Quick search** (⚑FL152, ⚑FL156). `ViewSpec.Search` is a plain string; the record's `Search` is a `TextMatch` (⚑FL42,
  ⚑FL136). The grid already searches loaded rows word by word across its searched fields, case and accents ignored
  (`DataViewSource.MatchesSearch`), so the server must mean the same; 04 §6 says only "the fields the handler marks
  searchable", and no step writes a search over several columns.
- **Round trip** (⚑FL153). The acceptance `ToViewSpec(FromViewSpec(v)) == v` (07 §1) cannot hold for `ViewSpec`'s `==`
  (`IReadOnlyList` compares by reference) or for any spelling (`"100"` reads back as `"100.00"` for `Money`).
- **Generic access** (⚑FL154). The grid's server mode (FL-P8) and Datasets translate views for any record type.
- **JSON contexts** (⚑FL95, ⚑FL155). Only `ValueRange<T>` and `ValueSet<T>` ask the options for `T` (`GetTypeInfo`), and
  `DateFilter`, `InstantFilter` reach `DateOnly` and `DateTimeOffset` through their `ValueRange` cases. ⚑FL95 allows adding
  the `[JsonSerializable]` lines, but a source generator cannot add attributes the JSON generator sees (09 §1).
- **Union fields** (⚑FL157). A record with an app filter union field stays marker-only until step 8: no `IFilterRecord`,
  `Shape` or translator, since the union has no spec mapping before then.
- **Union case types** (⚑FL158). A JSON context also needs each union's case types (unions ⚑UN9); YFF0011 checks end
  types only, and the case types go to YFex.Unions' YFU0006 (⚑FL159).

### 5.2 Step 5

```csharp
public sealed partial record SalesSearch(Period Date = default, ValueRange<Money> Total = default,
    TextMatch CustomerName = default, TextMatch Search = default, int Page = 1) : IQuery<PagedList<SaleRow>>;

// a toast after a save that the current list hides: "Why?"
WhyReport report = query.Resolve(calendarNow).Explain(in savedRow);   // a record without context: query.Explain(in row)
// "SalesSearch":
//   Date          Passed   this-month → 2026-12-01..2026-12-31   actual 2026-12-10
//   Total         Failed   100..                                 actual 80.00
//   CustomerName  Passed   silva                                 actual Ana Silva
//   Search        Unknown  the list's handler checks it
```

Names (new public API): core `IRowExplainer<TRow> : IRowFilter<TRow>` with `WhyReport Explain(in TRow row)` (⚑FL165);
generated `Explain(in TRow)` on plain records and on `Resolved` (⚑FL164), `virtual`/`override` on derived records as in
steps 1–3; core compact text on `ResolvedInstants` (⚑FL164); YFF0007 also covers a member named `Explain`.

Gaps:

- **Report shape** (⚑FL160). 06 §5 says "one `WhyItem` per parameter" with a `WhyCheck`, but core puts `WhyCheck` on
  `WhyCondition`, the checklist of an item; YFex.Rules writes one item per rule with its conditions. One item per
  parameter keeps `WhyItem.Field`, so a UI can point at the filter chip; one item per record reads like a Rules answer but
  loses it. `WhyKind` has no value for "a filter": the closest is `Limit`.
- **States** (⚑FL161). 06 §5 names `Holds`, `Fails`, `NotEvaluated`, `WouldHold`; core has `Passed`, `Failed`,
  `NotChecked`, `WouldPass`, `WouldFail`, `Unknown`. Its example stops at the first failure as the generated `Matches`
  does, but a filter is pure and one row is cheap, so nothing is unsafe to evaluate; 07 §4's "failed, passed and not
  checked" follows this row.
- **Which parameters** (⚑FL162). An unrestricted parameter is not something the user set. `Search` is never in `Matches`
  (⚑FL136): the handler decides its columns (04 §6), so the record cannot tell whether a row matches it.
- **Texts** (⚑FL163, ⚑FL176). Sentences, chips and field labels are FL-P5a's `FilterText` in YFex.Localization
  (05 §5.2). Each filter has an invariant compact text now (05 §5.1); row values are `Money`, dates, `string`, value
  objects, `T?` and presence (`EmptyMatch`), with no shared formatter.
- **Localized texts now** (⚑FL176). Core's other "why" producers (`IWhySource`) already take `IMessageCatalog` and
  `CultureInfo`; left to the end of FL-P4, that form would be a new `IRowExplainer<TRow>` member its implementers and
  callers pick up later. Nothing calls it yet, so FL-P5a builds it before FL-P4 step 6 (00-start-here §3).
- **Resolved fields** (⚑FL164). `Resolved` holds the resolved filters only, so it cannot show the rule ("this-month");
  `ResolvedDays` and `ResolvedPeriod` print through their `RangeSet`/`ValueRange` members, `ResolvedInstants` has no text.
  The record itself is not an `IRowFilter` (step 2), so a record-level `Explain` would need the `CalendarNow` again.
- **Generic access** (⚑FL165). The toast, the AI and FL-P10's `RowView` explain rows for any record type. Adding
  `Explain` to `IRowFilter<TRow>` makes every hand-written row filter write one.
- **Explaining on the server** (⚑FL166). A thin client that saved a row has the row and the query, so it explains
  locally. A row the client cannot load, or one hidden by an access filter (06 §5: "outside what you may see"), needs a
  server query like Cqrs `IExplainQuery`, which today explains a field of a situation, not a row of a list.
- **Union fields** follow ⚑FL157: no `Explain` until step 8.
