# 00 — Overview: type catalog, one screen, what Datasets takes

Part of the [filter value types design](README.md): where each type lives and which phase builds it, the whole design on
one screen, and what the parallel [Datasets design](../datasets/README.md) should take from it.

## 1. Type catalog and placement

Recommended home for everything not marked otherwise: **YFex core, namespace `YFex.Filters`** (⚑FL1). Query records live
in modules' contracts, the UI may reference only `.Public` packages and foundation libraries, and Datasets, Rules, Studio,
Reports and the AI all name these types, so "a type that more than one library must name goes to YFex core". Behaviour on
the types stays small (matching, algebra, parse/format, JSON); SQL, sentences and expressions live in their libraries.
Alternative: a foundation library `YFex.Filters` once that tier is decided.

| Type | What | Replaces / relates to | Home | Part | Phase |
|---|---|---|---|---|---|
| `IFilter<TValue>`, `IFilter<TSelf, TValue>`, `IContextualFilter<…>`, `FilterProblem`, `FilterTerm` | shared contracts, validation problems, the untyped twin | — | core | 01 §3, 05 §1 | P1 |
| `ValueRange<T>` | two ends, each open / included / excluded | `FilterOperator` comparisons and `Between`; relates to `Limits<T>` (kept), `ValidityPeriod` | core | 02 §1 | P1 |
| `ValueSet<T>` | in / not in | `FilterOperator.OneOf`, `NotEquals`; relates to `OptionSet` (kept) | core | 02 §2 | P1 |
| `TextMatch` | contains / starts / ends / equals / words, folded | `FilterOperator.Contains`, `StartsWith`, text `Equals` | core (+ `TextFolding`, `TextMatcher`, `MatchRange` moved to core, ⚑FL18) | 02 §3 | P1 |
| `EmptyMatch` (+ empties bit on every type) | empty or not | `FilterOperator.IsEmpty`, `IsNotEmpty` | core | 01 §9, 02 §4 | P1 |
| `RangeSet<T>` | several bands, outside, buckets | — | core | 02 §5 | P2 (filter, ⚑FL100), P7 (buckets) |
| `FlagsMatch<TEnum>` | all / any / none of `[Flags]` | — | core | 02 §6 | P7 |
| `SetMatch<T>` | list-valued fields: contains any / all / none, count | — | core | 02 §7 | P7 |
| `TopN` | first N by a field, with ties | — | core (next to `PageRequest`) | 04 §7 | P7 |
| `Sample` | reproducible subset | — | core, or Datasets | 04 §8 | P9 |
| `CalendarContext` | now, IANA zone, week start, fiscal year start | the grid's local-zone/culture resolution | core | 03 §1 | P2 |
| `Period` (+ `ResolvedPeriod`) | relative period resolved at run time | YFex.UI.Public `DatePeriod` (⚑DG96) | core | 03 §2 | P2 |
| `Aging` | age bands from today | — | core | 03 §3 | P2 |
| `TimeWindow`, `WeekdaySet` | time of day (wraps midnight), weekdays | — | core | 03 §4 | P2 |
| `ChangedSince` | exclusive change cursor | relates to Messaging's `EventCursor` | core | 03 §5 | P9 |
| `DateFilter`, `InstantFilter` | non-boxing `[Union]` fields | — | core | 03 §6 | P2 |
| `ActorFilter` (+ `IActorTeams`) | me, my team, anyone, these people | hand-filled "current user id" parameters | **YFex.Actors** | 04 §1 | P6 |
| `TenancyFilter` | this scope, my region, and below | — | core (resolution with YFex.Tenancy) | 04 §2 | P6 |
| `HierarchyFilter<T>` (+ `IHierarchyKey<T>`, `IHierarchySource<T>`) | node with or without descendants | — | core | 04 §4 | P7 |
| `Related<TFilter>` | `EXISTS` over child rows | — | core | 04 §5 | P7 |
| `IFilterOf<TRow>` + generator | filter records: `Matches`, `Explain`, `Covers`, translator, shape | — | core marker; generator ⚑FL41 | 04 §6 | P4 |
| `IPartitionedComparable<TSelf>` | "comparable only within a currency" | `Money.CompareTo` throwing per row | core (on `Money`) | 01 §6 | P1 |
| `GeoArea` (+ `GeoPosition` moved to core) | circle / box / polygon | `GeoPosition` in YFex.Devices NMEA | core, later | 04 §9 | P9 |
| ~~`FieldComparison`~~ | field vs field | — | **YFex.Expressions** filter dialect, not a filter type | 04 §9 | — |
| SQL writer, IQueryable builder | parameterized SQL over dialects | — | **YFex.Data.Filtering** (bridge) | 05 §3.2 | P3 |
| `FilterText` | chips and sentences | — | **YFex.Localization** | 05 §5.2 | P5 |
| `FilterExpr` | to / from `Expr` | — | **YFex.Expressions** | 05 §7 | P5 |
| editors, parameter form | one editor per type | YFex.UI.Public `ColumnFilter` | **YFex.UI** | 06 §10 | P8 |

### 1.1 Would a library of its own hold anything? (⚑FL1)

What a separate `YFex.Filters` would contain, part by part:

| Part | Needs | Where it goes either way |
|---|---|---|
| filter types, algebra, `Matches`, parse/format, JSON converters, `Period` resolution | BCL only (`TimeZoneInfo`, `System.Text.Json`); no services, storage, I/O or DI | the types' home |
| filter-record generator (`IFilterOf<TRow>`) | a Roslyn generator; core ships none today (`YFex.csproj` references no analyzer) | `YFex.Filters.Generator` (⚑FL41) |
| SQL, IQueryable, sentences, `Expr`, `ActorFilter`, editors, access filters, `IFilteredSource` | dialects, language files, actors, Avalonia, the Cqrs pipeline | Data.Filtering, Localization, Expressions, Actors, UI, Cqrs (table above) |

- **Datasets has no generator** and needs none: it reads the members the filter-record generator emits (`FilterShape`,
  `Matches`, `FromViewSpec`) through the query record (§3).
- A library would therefore hold the first row only: base types with their own value behaviour, as `Money` carries its
  arithmetic. No logic of its own is reusable apart from the types, so by the rule "base types go to core" the home stays
  core; the generator's home is decided by ⚑FL41.

## 2. In one screen

```csharp
public sealed partial record SalesSearch(
    DateFilter? Date = null, ValueSet<StoreId>? StoreId = null, ValueSet<SaleStatus>? Status = null,
    ValueRange<Money>? Total = null, TextMatch? CustomerName = null, ActorFilter? Seller = null, bool? IsInvoiced = null)
    : IQuery<PagedList<SaleRow>>, IFilterOf<SaleRow>;

// a view model
await SalesQueries.Search(new() { Date = Period.ThisMonth, StoreId = [store], Total = ValueRange.AtLeast(new Money(100)),
                                  CustomerName = "silva", Seller = ActorFilter.Me }).Send(ct);
// a handler
sales = sales.Where(q.Date, s => s.Date, calendar).Where(q.StoreId, s => s.StoreId).Where(q.Total, s => s.Total)
             .Where(q.CustomerName, s => s.CustomerName).Where(q.Seller, s => s.SellerRef, caller);
// the AI, Studio, a saved view
{ "Date": { "this": "month" }, "StoreId": [7], "Total": { ">=": 100 }, "CustomerName": "silva", "Seller": "me" }
// a deep link
app://sales?Date=this-month&StoreId=7&Total=100..&CustomerName=silva&Seller=me
// a chip
Date: this month · Store: Loja 7 · Total ≥ R$ 100,00 · Customer contains "silva" · Seller: me
```

## 3. What Datasets should take from this design

For the design that owns [`../datasets`](../datasets/README.md).

1. **What a query accepts (⚑DT4).** Read it from the record's generated `FilterShape` (04 §6): parameter, field, filter
   type. A dataset step is pushable when the parameter's type can carry it (a range step → a `ValueRange` parameter; a
   "this month" step → a `DateFilter` or `Period` parameter). No attributes.
2. **Definitions as data (⚑DT7).** Use the filter JSON of 05 §4 for source arguments and for in-memory filter steps; it
   is already the shape in the stub (`{ "this": "month" }`, `{ "in": [...] }`). A dataset's own parameters (`SalesPeriod`)
   are filter records too.
3. **`ViewSpec` (⚑DT5).** `Dataset.FromView` uses the generated `FromViewSpec(view, out leftovers)` and the leftover rule:
   never apply a leftover to one server page; load the complete result under a declared row limit, or refuse.
4. **In-memory steps.** With a known row type, the generated `Matches(in TRow)`; with a JSON-defined dataset over a
   `[Readable]` row, `FilterTerm` matching over `RawValue`. Computed-field filters and field-vs-field conditions are
   Expressions steps (⚑FL39).
5. **Facets, buckets, comparison (⚑DT9).** Facet counts (06 §1), `RangeSet`/`Aging` as group-by bucket definitions
   (06 §2), `Shift`/`ShiftYears` with to-date alignment (06 §3).
6. **Live and narrowing (⚑DT10).** `Matches` on events, `Covers` for narrowing a complete loaded result, re-resolution at
   `ValidUntil`.
7. **Cost guards (⚑DT11).** The query's own validation verbs (06 §7); the runner validates the arguments before sending.
8. **Audit (⚑DT13).** Record canonical JSON + stable hash + resolved ranges + sentence of the filters used (06 §8).
9. **Caching.** Result cache key = definition hash + the filter record's canonical hash of the **resolved** filters;
   expiry at the earliest `ValidUntil`.
10. **Pushing more than filters.** The `IFilteredSource<TQuery, TRow>` handler shape (04 §10, ⚑FL43) is where a runner
    could push paging, grouping, totals and top N into the query; decide jointly with ⚑DT4.
11. **Context.** The runner builds one `FilterContext` per run (calendar of the scope, caller); scheduled runs use the job's
    actor (Actors) and the scope's calendar, never the server's local zone.
12. **The client pipeline (⚑DT3).** Runs on the `YFex.Filters` engine (08 §1, ⚑FL65) instead of moving into Datasets;
    the neutral half of `DataViewSource` filters with these types, not with
    `ColumnFilter`.
13. **Shaping types.** "Top N per group" and samples reuse `TopN` and `Sample` (04 §7–8); if no query accepts `Sample`,
    it may live in Datasets instead (⚑FL25).

