# Filter value types — typed query filters for the whole ecosystem — Design

> **Status:** PROPOSAL 2026-12-02, design only, no code. Decisions **⚑FL1–FL64**, all pending; prefix `⚑FL` checked unused
> in `C:\Dev\YFex` on 2026-12-02. Compiler facts in [01](01-model-and-usability.md) were checked the same day with the
> .NET 11.0.100 SDK (`LangVersion` preview).
> **Origin:** the user's boundary review of 2026-12-01/02: queries expose **typed filter parameters named after result
> fields, the parameter's type carries the operator**, no attribute per parameter; the user chose `ValueRange<T>` and asked
> for the whole family, with strong usability.
> **Parallel design:** [YFex.Datasets](../datasets/README.md) (another session; not edited here). What Datasets should take
> from this design is in §7.

## 1. In one paragraph

A filter is a **value**: `ValueRange<Money>` is "≥ 100", "between 100 and 500" or "exactly 100" depending on how it was
built, `ValueSet<StoreId>` is "in" or "not in", `TextMatch` is "contains" or "starts with", `Period` is "this month". A query
declares one parameter per filterable result field, typed by what makes sense for that field; the user picks the operator
at run time; the handler writes one typed line per parameter. Because filters are values with a small algebra (intersect,
union, complement, covers, canonical form, stable hash) and the same projections (in memory, parameterized SQL, JSON,
compact text, localized sentence, expression, `FilterSpec`), the same filter drives a grid, a report, a job, an alert, a
saved view, a deep link and an AI answer, and the extras come for free: facets, buckets, period comparison, live lists,
"why isn't this row shown", cost guards, export audit.

## 2. Files

| File | Contents |
|---|---|
| [01-model-and-usability.md](01-model-and-usability.md) | the model; call sites (developer, handler, view model, Studio, AI, links); shared contracts; implicit conversions; operators; generic math; extension members; interfaces; empties; validation |
| [02-value-filters.md](02-value-filters.md) | `ValueRange<T>`, `ValueSet<T>`, `TextMatch`, `Presence`, `RangeSet<T>`, `FlagsMatch<TEnum>`, `SetMatch<T>`; which type for which field |
| [03-time-filters.md](03-time-filters.md) | `CalendarContext`, `Period`, `Aging`, `TimeWindow`, `WeekdaySet`, `ChangedSince`; the `DateFilter` / `InstantFilter` unions |
| [04-context-and-structure.md](04-context-and-structure.md) | `ActorFilter`, `ScopeFilter`, mandatory filters, `HierarchyFilter<T>`, `Related<TFilter>`, filter records and their generator, `TopN`, `Sample`; what is not a filter type |
| [05-algebra-and-projections.md](05-algebra-and-projections.md) | resolve then project, `FilterTerm`; algebra; in memory, SQL bridge, JSON, text, sentences, `FilterSpec`/`ViewSpec` translator, expressions, JSON Schema |
| [06-side-effects.md](06-side-effects.md) | facets, buckets, period comparison, live lists, why not shown, alerts, cost guards, export audit, privacy, UI editors and the self-built form, deep links and saved views |
| [07-phases-and-acceptance.md](07-phases-and-acceptance.md) | FL-P0 … FL-P9 with acceptance |

## 3. Type catalog and placement

Recommended home for everything not marked otherwise: **YFex core, namespace `YFex.Filtering`** (⚑FL1). Query records live
in modules' contracts, the UI may reference only `.Public` packages and foundation libraries, and Datasets, Rules, Studio,
Reports and the AI all name these types, so "a type that more than one library must name goes to YFex core". Behaviour on
the types stays small (matching, algebra, parse/format, JSON); SQL, sentences and expressions live in their libraries.
Alternative: a foundation library `YFex.Filters` once that tier is decided.

| Type | What | Replaces / relates to | Home | Part | Phase |
|---|---|---|---|---|---|
| `IFilter<TValue>`, `IFilter<TSelf, TValue>`, `IContextualFilter<…>`, `FilterProblem`, `FilterTerm` | shared contracts, validation problems, the untyped twin | — | core | 01 §3, 05 §1 | P1 |
| `ValueRange<T>` | two ends, each open / included / excluded | `FilterOperator` comparisons and `Between`; relates to `Bounds<T>` (kept), `ValidityPeriod` | core | 02 §1 | P1 |
| `ValueSet<T>` | in / not in | `FilterOperator.OneOf`, `NotEquals`; relates to `OptionSet` (kept) | core | 02 §2 | P1 |
| `TextMatch` | contains / starts / ends / equals / words, folded | `FilterOperator.Contains`, `StartsWith`, text `Equals` | core (+ `TextFolding` moved to core, ⚑FL18) | 02 §3 | P1 |
| `Presence` (+ empties bit on every type) | empty or not | `FilterOperator.IsEmpty`, `IsNotEmpty` | core | 01 §9, 02 §4 | P1 |
| `RangeSet<T>` | several bands, outside, buckets | — | core | 02 §5 | P7 |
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
| `ScopeFilter` | this scope, my region, and below | — | core (resolution with YFex.Tenancy) | 04 §2 | P6 |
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

## 4. In one screen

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

## 5. Ecosystem fit

| Library | Outcome | Role or reason | ⚑ |
|---|---|---|---|
| YFex core | **used + better placement** | home of the types (⚑FL1); reuses `Bounds<T>`, `OptionSet`, `ValidityPeriod`, `FilterSpec`/`ViewSpec`/`PageRequest`/`PagedList`, `TenancyPath`, `FieldPath`, `IValueObject`, `IRawValue`/`RawValue`/`RawValueConvert`, `IAmount<T>`, `StableHash64`, `WhyReport`; gains `TextFolding`, `IPartitionedComparable<T>`, five `FilterOperator` members, later `GeoPosition` | FL1, FL6, FL15, FL16, FL18, FL40, FL45 |
| YFex.Localization | **used; lacks a feature** | `FilterText` chips and sentences with built-in texts; gives `TextFolding` to core | FL18, FL49 |
| YFex.Validation | **used; lacks a feature** | validates filter-typed members by type, `filter.*` codes and messages, cost-guard verbs, JSON Schema of filter types, likely generator home | FL41, FL51, FL57, FL62 |
| YFex.Persistence | not a fit | filters are values; where an app keeps saved views is its own storage (Datasets ⚑DT12 caches snapshots) | — |
| YFex.Expressions | **used; lacks a feature; better placement** | `ToExpr`/`TryFromExpr`, date functions; field-vs-field comparisons stay in its filter dialect | FL39, FL50 |
| YFex.State | used, no change | view-model state holds filter values like any struct | — |
| YFex.Rules | fits | rule guards (`Bounds`) and `Grant` options (`OptionSet`) intersect with user filters; `Explain` returns its `WhyReport` model | FL15, FL16, FL55 |
| YFex.Cqrs | **used; lacks a feature** | catalog metadata of filter parameters, `Mandatory` verb + pipeline intersection, `AllowsNothing` short-circuit, cache keys from the canonical hash with `ValidUntil` expiry, `IFilteredSource`, facet and bucket queries | FL36, FL43, FL52 |
| YFex.Messaging | used | events feed live lists; `EventCursor` vs `ChangedSince` | FL31, FL54 |
| YFex.NavigatR | used, no change | route values parsed with `ISpanParsable` | FL61 |
| YFex.Mvvm | not a fit | the view-model base is unaffected | — |
| YFex.UI (+ Forms) | **used; lacks a feature; replaces an existing type** | editors per type, self-built parameter form, `ColumnFilter`/`DatePeriod` replaced, server mode through the translator, `YSearchHighlight` with `TextMatch` | FL27, FL60 |
| YFex.Data | **used; lacks a feature** | bridge `YFex.Data.Filtering`; dialect and mapping additions; generated `Columns` symbols; RLS stays the floor | FL19, FL36, FL46 |
| YFex.Backup | not a fit | backups are not filtered by query parameters | — |
| YFex.Tenancy (+ Registry) | **used; lacks a feature** | scope calendar settings, rank symbols, visible scope as a `ScopeFilter` | FL26, FL35, FL36 |
| YFex.CustomLogic | not a fit | selects implementations, filters no rows | — |
| YFex.Studio (design) | used | parameter forms, Reactions conditions with generated `Matches`, saved filters as JSON | FL56, FL60 |
| YFex.Xml | not a fit | document serialization, no row filtering | — |
| YFex.Documents (design) | not a fit | renders what Reports gives it | — |
| YFex.Reports (design) | used | report parameters are filter records; headers from sentences; aging columns from `Aging` | FL29, FL49 |
| YFex.Barcodes (design) | not a fit | encoders | — |
| YFex.Interchange (stub) | fits | exports record their filters (audit); an import filter over typed records could reuse `Matches` later | FL58 |
| YFex.Datasets (stub, parallel) | **used** | the runner reads typed parameters and pushes what they accept; §7 | — |
| YFex.Authentication | not a fit | proves identity; "me" comes from Actors | — |
| YFex.Authorization | fits | visible scope and "may see others" become mandatory filters; a source of teams | FL34, FL36 |
| YFex.Capabilities | used | AI tools get JSON Schema per filter type | FL51 |
| YFex.Search | **fits; possible duplicate** | `TextNormalization` vs `TextFolding`; the search box becomes `TextMatch.Words` | FL17, FL18 |
| YFex.Files (design) | not a fit | file stores | — |
| YFex.Web | not a fit | an API client may send the compact text, no change | — |
| YFex.Cryptography | not a fit | filters are hashed (`StableHash64`), never signed | — |
| YFex.Privacy | used | masked fields refuse filters; filter values log through their types' classification | FL59 |
| YFex.Logging | used, no change | `ILogValue` logs the compact text | FL2 |
| YFex.Actors | **used; lacks a feature; better placement** | `ActorFilter` lives there; `IActorTeams` | FL33, FL34 |
| YFex.Audit | used | export entries with the filters used | FL58 |
| YFex.Time | **used; lacks a feature** | trusted "now" for filters that guard something | FL26 |
| YFex.Networking | not a fit | — | — |
| YFex.Installations | not a fit | the installation's zone is only a fallback read through the calendar source | — |
| YFex.Offline | fits | cached rows filtered again with `Matches`; `ChangedSince` for sync | FL31, FL54 |
| YFex.Resilience | not a fit | — | — |
| YFex.Orchestration | not a fit | — | — |
| YFex.EventSourcing | fits | projections feeding live lists use `Matches`; no change needed | FL54 |
| YFex.Jobs | used | scheduled alerts with `ChangedSince`; scheduled runs resolve `Period` in the scope's calendar | FL56 |
| YFex.Cluster (design) | not a fit | — | — |
| YFex.Provisioning (design) | not a fit | — | — |
| YFex.Hosting (design) | not a fit | — | — |
| YFex.Notifications | used | delivers alerts | FL56 |
| YFex.Licensing | not a fit | — | — |
| YFex.Installer (future) | not a fit | — | — |
| YFex.Automation | not a fit | AI agents reach queries through Capabilities | — |
| YFex.System, YFex.Profiling, YFex.Security | not a fit | — | — |
| YFex.Devices | **better placement** | `GeoPosition` (NMEA) is the core coordinate `GeoArea` needs | FL40 |
| Outside libraries | none | dynamic-LINQ string filters and OData parsers were not considered: they are string-typed, the opposite of this design; `OneOf` (third party) only motivated the name `ValueSet` | FL63 |

## 6. Requests to other libraries

Recorded in each owner's plan on 2026-12-02 (pending there), except the last row.

| Library | Change | Breaking | ⚑ | Phase that needs it | Recorded in |
|---|---|---|---|---|---|
| YFex.Data | package `YFex.Data.Filtering`; dialect: array-parameter `IN` and the parameter limit, `LIKE` escaping, folded text (shadow column convention, collation/`unaccent` fallbacks), bitwise *and*, local time-of-day and weekday in a named zone, `FETCH … WITH TIES`, recursive descendants (later); mapping metadata: `Money` amount + currency columns, relations for `EXISTS`, list storage for `SetMatch` | no (additive) | FL19, FL46 | FL-P3, FL-P7 | [data-schema README](../data-schema/README.md) |
| YFex.Localization | `FilterText` chips and sentences + built-in texts; `TextFolding` moves to core | `TextFolding` namespace moves (callers change a `using`) | FL18, FL49 | FL-P1, FL-P5 | [localization README](../localization/README.md) |
| YFex.Expressions | `FilterExpr.ToExpr` / `TryFromExpr`; date functions (`startOfWeek/Month/Quarter/Year`, `addDays/Months`, `today()` in a zone); field-vs-field stays in the filter dialect | no | FL39, FL50 | FL-P5 | [expressions README](../expressions/README.md) |
| YFex.Actors | `ActorFilter` (me = effective actor) and `IActorTeams` | no | FL33, FL34 | FL-P6 | [actors README](../actors/README.md) |
| YFex.Tenancy | scope calendar settings (IANA zone, week start, fiscal year start); rank symbols for `ScopeFilter.UpTo`; the caller's visible scope as a `ScopeFilter` | no | FL26, FL35, FL36 | FL-P2, FL-P6 | [tenancy README](../tenancy/README.md) |
| YFex.Time | trusted "now" for a `CalendarContext` that guards something | no | FL26 | FL-P2 | [time README](../time/README.md) |
| YFex.Validation | filter-typed members validated by type; `filter.*` codes + messages; verbs `MaxSpan`, `MaxCount`, `MinTextLength`; JSON Schema per filter type; filter-record generator (if ⚑FL41 picks it) | no | FL41, FL51, FL57, FL62 | FL-P4, FL-P5 | [validation README](../validation/README.md) |
| YFex.Cqrs | catalog metadata of filter parameters; `.Mandatory(...)` verb, pipeline intersection and `AllowsNothing` short-circuit; cache key from the canonical hash with `ValidUntil` expiry; `IFilteredSource<TQuery, TRow>`; facet and bucket queries | no | FL36, FL43, FL52 | FL-P4, FL-P6, FL-P7 | [cqrs-internals](../cqrs-internals.md) |
| YFex.UI (data grid plan) | editors per filter type; column filter holds a core filter value, `YColumnFilterEditor` picks the editor by type; `DatePeriod` → `Period`; server mode through the generated translator; self-built parameter form; facet counts in the checklist; `YSearchHighlight` with `TextMatch` | **yes** (`ColumnFilter`, `DatePeriod` in `YFex.UI.Public`) | FL27, FL60 | FL-P8 | [02-data-grid](../../../../YFex.UI/docs/plans/data-and-logic/02-data-grid.md) |
| Privacy, Audit, Studio (Reactions), Notifications, Search, Devices, NavigatR, Messaging/Offline | masked-for-caller check (FL59); export entry (FL58); filter records as Reaction conditions and parameter forms (FL56, FL60); alert delivery (FL56); `TextNormalization` duplicate check (FL18); `GeoPosition` to core (FL40); deep-link parsing (FL61); cursor alignment (FL31) | no | as listed | P5–P9 | **listed here only**: these owners get the request when the ⚑ is accepted (their part is small or waits for a later phase) |

## 7. Requests to Datasets

For the session that owns [`../datasets`](../datasets/README.md); nothing there was edited.

1. **What a query accepts (⚑DT4).** Read it from the record's generated `FilterShape` (04 §6): parameter, field, filter
   type. A dataset step is pushable when the parameter's type can carry it (a range step → a `ValueRange` parameter; a
   "this month" step → a `DateFilter` or `Period` parameter). No attributes.
2. **Definitions as data (⚑DT7).** Use the filter JSON of 05 §4 for source arguments and for in-memory filter steps; it
   is already the shape in the stub (`{ "this": "month" }`, `{ "in": [...] }`). A dataset's own parameters (`SalesPeriod`)
   are filter records too.
3. **`ViewSpec` (⚑DT5).** `Dataset.FromView` uses the generated `FromView(view, out leftovers)` and the leftover rule:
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
10. **Pushing more than filters.** The `IFilteredSource<TQuery, TRow>` handler shape (06 §0, ⚑FL43) is where a runner
    could push paging, grouping, totals and top N into the query; decide jointly with ⚑DT4.
11. **Context.** The runner builds one `FilterContext` per run (calendar of the scope, caller); scheduled runs use the job's
    actor (Actors) and the scope's calendar, never the server's local zone.
12. **The client pipeline (⚑DT3).** The neutral half of `DataViewSource` filters with these types, not with
    `ColumnFilter`.
13. **Shaping types.** "Top N per group" and samples reuse `TopN` and `Sample` (04 §7–8); if no query accepts `Sample`,
    it may live in Datasets instead (⚑FL25).

## 8. Decisions (all pending)

Recommended option first. "Rejected" lists the alternatives considered.

| ⚑ | Topic | Proposal | Rejected | Where |
|---|---|---|---|---|
| FL1 | Home of the types | core, namespace `YFex.Filtering`, folder `Filtering/`; libraries hold the projections | a foundation library `YFex.Filters` (tier pending); YFex.Validation (UI and core types would depend on it) | §3 |
| FL2 | Shared contracts | `IFilter<TValue>` + `IFilter<TSelf, TValue>` (static `Unrestricted`, `Nothing`, `TryIntersect`; `Covers`, `Canonical`, `AppendTo`, `ToTerm`) + `IContextualFilter`; every type also `IValueObject`, `IEquatable`, span and UTF-8 parse/format, `ILogValue`, a `[JsonConverter]` | abstract base class; BCL `IBitwiseOperators` | 01 §3, §8 |
| FL3 | "No filter" | `null` and `default` both mean no filter; parameters stay nullable as agreed; every `&` also declared as `T? & T? → T` so `null & permission == permission` | lifted operators (null swallows the permission); non-nullable parameters only | 01 §5 |
| FL4 | Empties | constraint on present values + one "empty passes" bit on every type; restricting filters exclude empties by default; `.OrEmpty()`, `.Empty`, `.HasValue`; standalone `Presence` | `IsEmpty`/`IsNotEmpty` as separate filter values only | 01 §9 |
| FL5 | Comparison constraint | `T : IComparable<T>`; generic-math features as extension blocks with `INumber<T>` / `IAmount<T>` constraints | `IComparisonOperators<T,T,bool>` (dates don't implement it, checked) | 01 §6 |
| FL6 | Values comparable only within a partition | core `IPartitionedComparable<TSelf>` on `Money`; mixed-currency ranges are violations; other-currency rows don't match; SQL adds the currency condition | let `CompareTo` throw per row; convert currencies | 01 §6 |
| FL7 | Implicit conversions | the table in 01 §4 (value, tuple, collection, string, `Bounds`, `ValidityPeriod`, cases → unions); never from text; no `System.Range`; explicit range → `Bounds` | implicit text parsing; implicit everything | 01 §4 |
| FL8 | Tuples on instants | tuples always mean "both included"; analyzer warns for `DateTime`/`DateTimeOffset` and offers `From(a).Until(b)` | half-open tuples only for instants | 01 §4 |
| FL9 | Operators | `&`, `\|`, `!` where meaningful (range union/complement give `RangeSet`), `==`; no comparison operators; no placeholder DSL | `Its >= 100 & Its < 500` (not generic, too clever) | 01 §5 |
| FL10 | Extension members | for types we don't own and stronger constraints (`Where`, `Matches(T?)`, generic-math helpers, `Bounds &`, projections in their libraries); own behaviour stays on the types; no extension conversions (CS9282) | helper static classes | 01 §7 |
| FL11 | Union fields | core hand-written non-boxing `DateFilter` and `InstantFilter` with direct tuple conversions; apps use C# `union` declarations (resolved once per query); JSON dispatched by operator keys each type owns | one catch-all `AnyFilter`; boxing unions in core | 03 §6 |
| FL12 | Projection input | resolve, then lower to the core `FilterTerm` (untyped twin, `RawValue` ends); projections written once per term kind | every projection × every filter type | 05 §1 |
| FL13 | `ValueRange<T>` semantics | ends open/included/excluded; instants half-open (`From().Until()`), `DateOnly` inclusive; `ToInstants(calendar)` for day ranges on timestamps; inverted and empty input are violations | separate min/max parameters | 02 §1 |
| FL14 | Ranges over text | not offered (culture vs collation); `TextMatch` for text, value objects for ordered codes | ordinal `ValueRange<string>` | 01 §6 |
| FL15 | `Bounds<T>` | kept as the rule guard; implicit to `ValueRange`, explicit back, `TryGetBounds`, extension `&` | merge the two | 02 §1 |
| FL16 | `ValueSet<T>` | in/not in, enum mask ≤ 64, sorted array, frozen set > 16; closed algebra; `OptionSet` conversion; array parameters for large lists; `NOT IN` null-safe; default max 1 000 | `IReadOnlyList<T>` parameters | 02 §2 |
| FL17 | `TextMatch` modes | contains, starts, ends, equals, words; negation; fold folded/ignore-case/exact; `string` → contains folded; no regex | regex; `string` → words | 02 §3 |
| FL18 | Folding owner | move `TextFolding` to core (`YFex.Text`); check Search's `TextNormalization` for duplication | type in core + folded `Matches` as a Localization extension (instance-member trap, incomplete `IFilter` in core); `TextMatch` in Localization | 02 §3 |
| FL19 | Folded text in SQL | generated folded shadow column (portable, indexable); collation/`unaccent` fallbacks per dialect | `LOWER()` only (accents fail); client-side only | 02 §3 |
| FL20 | `RangeSet<T>` | sorted disjoint bands, closed algebra, bucket definition, `EqualWidth` for `IAmount<T>` | separate `Buckets<T>` type | 02 §5 |
| FL21 | `FlagsMatch<TEnum>` | all/any/none/exactly masks; SQL bitwise per dialect | `ValueSet` over flag combinations | 02 §6 |
| FL22 | `SetMatch<T>` | list-valued scalar fields; SQL by storage (child table, array, JSON) | reuse `Related` for scalars | 02 §7 |
| FL23 | `Presence` | standalone type for fields with no richer filter | `bool? HasX` parameters per field | 02 §4 |
| FL24 | `TopN` | core record next to `PageRequest`; `By` is a core `FieldPath` from the row's generated field symbol; `WithTies`; reserved name `Top` | string field names | 04 §7 |
| FL25 | `Sample` | hash-based, reproducible; later phase; may move to Datasets | `TABLESAMPLE` (not reproducible per row) | 04 §8 |
| FL26 | `CalendarContext` | core record (now, IANA zone, week start, fiscal start); built per request from `TimeProvider` + Tenancy scope settings, flagged fallback to culture and installation zone; trusted now when a filter guards | machine local zone and UI culture (today's grid) | 03 §1 |
| FL27 | `Period` | (unit, offset, length, to-date) with presets; `ResolvedPeriod` with `ValidUntil`; replaces YFex.UI.Public `DatePeriod` | keep the eleven-member enum | 03 §2 |
| FL28 | `Period` text/JSON | `this-month`, `last-30-days`…; `{ "this": "month" }`, `{ "last": { "days": 30 } }` (the Datasets stub's shape) | ISO 8601 durations only | 03 §2 |
| FL29 | `Aging` | day-band edges from today, direction, selected bands; also a bucket definition | ranges computed by each screen | 03 §3 |
| FL30 | `TimeWindow`, `WeekdaySet` | local time in the calendar's zone, wrapping windows, 7-bit set; pushed only where the dialect has zone conversion | UTC time of day | 03 §4 |
| FL31 | `ChangedSince` | exclusive (instant, tie-break) or row-version cursor with tombstones; align with Messaging's `EventCursor` and Offline's reconciliation cursor (one core cursor type both adopt) | a `ValueRange` over timestamps (gaps, duplicates) | 03 §5 |
| FL32 | Home of time filters | core (BCL only; UI and queries must name them) | YFex.Time (UI would reference an engine) | 03 |
| FL33 | `ActorFilter` | in YFex.Actors; "me" = effective actor; resolution reads `ActorContext` in its owner | core (cannot name actor types); app-filled user ids | 04 §1 |
| FL34 | "My team" | `IActorTeams` contract in YFex.Actors with sources in Authorization or the app; missing source = violation | "my team" as "everyone"; a team concept in core | 04 §1 |
| FL35 | `ScopeFilter` | core type over `TenancyPath` (mine, mine and below, up to a rank, specific); rank symbols and visible scope from Tenancy | scope strings per app | 04 §2 |
| FL36 | Mandatory filters | Cqrs `.Mandatory(q => q.X, access => …)` verb; the pipeline intersects before the handler and short-circuits `AllowsNothing`; RLS stays the floor | a `Where` in each handler | 04 §3 |
| FL37 | `HierarchyFilter<T>` | path prefix when `T : IHierarchyKey<T>`; else `IHierarchySource<T>` expansion; recursive CTE later | always recursive SQL | 04 §4 |
| FL38 | `Related<TFilter>` | Any/None/All/Count over a child filter record; `EXISTS` from mapped relations | joins with `DISTINCT` | 04 §5 |
| FL39 | Field vs field | not a filter type: the Expressions filter dialect, or a computed `bool?` parameter | `FieldComparison` with two field strings | 04 §9 |
| FL40 | Geography | `GeoArea` later; move `GeoPosition` from YFex.Devices to core first | a second coordinate type | 04 §9 |
| FL41 | Filter records | `IFilterOf<TRow>` marker (once on the type) + generator emitting `Matches`, `Explain`, `AllowsNothing`, `Covers`, `Intersect`, hash, `FromView`/`ToView`, `FilterShape`, diagnostics; generator in YFex.Validation | Cqrs generator only (misses child records); a new generator; an attribute per parameter | 04 §6 |
| FL42 | Naming | parameter = row field name; reserved `Search`, `Top`, `Sample`; non-filter parameters unchecked | `[Filters("Field")]` links (rejected by the user) | 04 §6 |
| FL43 | Handler shape | optional `IFilteredSource<TQuery, TRow>` (filters once; paging, facets, buckets, totals, top N, export generic) beside plain handlers | filters re-written per feature | 06 §0 |
| FL44 | `ViewSpec` translator | generated `FromView`/`ToView`; leftovers reported; a leftover never filters a single server page | hand-written translation per query | 05 §6 |
| FL45 | `FilterSpec` | add `InPeriod`, `NotOneOf`, `NotContains`, `EndsWith`, `Words` to `FilterOperator` (additive) | `FilterSpec` carrying compact filter text (breaking) | 05 §6 |
| FL46 | SQL bridge | `YFex.Data.Filtering` in the YFex.Data repo: `SqlFilterWriter`, `SqlQueryBuilder.Filter`, IQueryable builder; EF specifics via YFex.Data.EntityFramework; parameterized only | SQL inside core; inlined literals | 05 §3.2 |
| FL47 | JSON | field-implicit operator objects with `ExprJson` keys; shorthands; empties key; converters on the types; AOT spike for generic converters (fallback: generated closed converters) | tagged `{ "kind": … }` objects | 05 §4 |
| FL48 | Compact text | per-type grammar (`100..500`, `>=100`, `12,15`, `!3`, `=silva`, `silva*`, `this-month`, `me`, `\|empty`) with `%` escaping | JSON in URLs | 05 §5.1 |
| FL49 | Sentences and chips | `FilterText` in YFex.Localization, two lengths, texts in language files, field labels from the row's display names | texts per screen | 05 §5.2 |
| FL50 | Expressions | `ToExpr`/`TryFromExpr` in YFex.Expressions; date functions added there | filters and conditions kept apart | 05 §7 |
| FL51 | AI and Studio schema | each filter type writes its JSON Schema; Validation's `JsonSchemaWriter` and Capabilities use it | `object` in schemas | 05 §8 |
| FL52 | Facets | generated facet queries (own parameter cleared, group count) over the filtered source | per-screen count queries | 06 §1 |
| FL53 | Period comparison | `Shift`, `ShiftYears`, to-date alignment; ranges shift by their length | comparison dates computed by callers | 06 §3 |
| FL54 | Live lists | generated `Matches` per event, re-resolve at `ValidUntil`, `Covers` for narrowing | reload on every event | 06 §4 |
| FL55 | Why not shown | generated `Explain` returning core `WhyReport`; mandatory filters explained without details | none | 06 §5 |
| FL56 | Alerts | saved filter records as Reaction conditions (events) and as job queries with `ChangedSince` (schedules); Notifications delivers | alert-specific condition models | 06 §6 |
| FL57 | Cost guards | Validation verbs in the query configuration: `Required`, `MaxSpan`, `MaxCount`, `MinTextLength` | attributes per parameter | 06 §7 |
| FL58 | Export audit | canonical JSON, hash, resolved ranges, sentence, row count through YFex.Audit by the exporter | log lines | 06 §8 |
| FL59 | Privacy | filters on fields the caller sees masked are refused (presence allowed) | allow equality on masked fields | 06 §9 |
| FL60 | UI | one editor per type; self-built parameter form; `ColumnFilter`/`DatePeriod` replaced by core filter values (breaking `YFex.UI.Public`) | keep `ColumnFilter` beside the new types | 06 §10 |
| FL61 | Saved views and links | `ViewSpec` + filter JSON + version tag; links carry compact text | saving resolved dates | 06 §11 |
| FL62 | Validating filters | core `FilterProblem` + `TryCreate`/`Check`; Validation validates filter members by type with `filter.*` codes | exceptions for user input; attributes per member | 01 §10 |
| FL63 | Names | `ValueRange`, `ValueSet`, `TextMatch`, `Presence`, `RangeSet`, `FlagsMatch`, `SetMatch`, `TopN`, `Sample`, `Period`, `Aging`, `TimeWindow`, `WeekdaySet`, `ChangedSince`, `ActorFilter`, `ScopeFilter`, `HierarchyFilter`, `Related`, namespace `YFex.Filtering` | `OneOf` (third-party library), `Range` (`System.Range`), `Interval` | §3 |
| FL64 | Phases | FL-P0 … FL-P9 in the order of 07; Datasets needs P1, P2, P4 and `IFilteredSource` | one big phase | 07 |

## 9. Phases (details and acceptance in [07](07-phases-and-acceptance.md))

| Phase | Builds |
|---|---|
| FL-P0 | decisions; spikes (AOT JSON for generic converters, EF folded `LIKE`, per-row benchmark) |
| FL-P1 | core contracts, `ValueRange`, `ValueSet`, `TextMatch`, `Presence`, conversions, operators, text, JSON, hash, `FilterSpec` mapping, `TextFolding` to core |
| FL-P2 | `CalendarContext`, `Period`, `Aging`, `TimeWindow`, `WeekdaySet`, `DateFilter`, `InstantFilter` |
| FL-P3 | `YFex.Data.Filtering` and the dialect additions |
| FL-P4 | filter records: generator, translator, Validation rules and cost guards |
| FL-P5 | sentences, expressions, JSON Schema |
| FL-P6 | `ActorFilter`, `ScopeFilter`, mandatory filters |
| FL-P7 | `RangeSet`, `FlagsMatch`, `SetMatch`, `HierarchyFilter`, `Related`, `TopN`, facets and buckets |
| FL-P8 | UI editors, self-built form, grid migration |
| FL-P9 | `ChangedSince`, `Sample`, `GeoArea` |
