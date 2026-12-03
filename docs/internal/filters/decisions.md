# Filter value types — Decisions

While a row is open, Decision holds the recommended option and Alternatives the options considered and rejected.

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑FL1 | open | Home of the types | core, namespace `YFex.Filtering`, folder `Filtering/`; libraries hold the projections | a foundation library `YFex.Filters` (tier pending); YFex.Validation (UI and core types would depend on it) | 00 §1 |
| ⚑FL2 | open | Shared contracts | `IFilter<TValue>` + `IFilter<TSelf, TValue>` (static `Unrestricted`, `Nothing`, `TryIntersect`; `Covers`, `Canonical`, `AppendTo`, `ToTerm`) + `IContextualFilter`; every type also `IValueObject`, `IEquatable`, span and UTF-8 parse/format, `ILogValue`, a `[JsonConverter]` | abstract base class; BCL `IBitwiseOperators` | 01 §3, §8 |
| ⚑FL3 | open | "No filter" | `null` and `default` both mean no filter; parameters stay nullable as agreed; every `&` also declared as `T? & T? → T` so `null & permission == permission` | lifted operators (null swallows the permission); non-nullable parameters only | 01 §5 |
| ⚑FL4 | open | Empties | constraint on present values + one "empty passes" bit on every type; restricting filters exclude empties by default; `.OrEmpty()`, `.Empty`, `.HasValue`; standalone `Presence` | `IsEmpty`/`IsNotEmpty` as separate filter values only | 01 §9 |
| ⚑FL5 | open | Comparison constraint | `T : IComparable<T>`; generic-math features as extension blocks with `INumber<T>` / `IAmount<T>` constraints | `IComparisonOperators<T,T,bool>` (dates don't implement it, checked) | 01 §6 |
| ⚑FL6 | open | Values comparable only within a partition | core `IPartitionedComparable<TSelf>` on `Money`; mixed-currency ranges are violations; other-currency rows don't match; SQL adds the currency condition | let `CompareTo` throw per row; convert currencies | 01 §6 |
| ⚑FL7 | open | Implicit conversions | the table in 01 §4 (value, tuple, collection, string, `Bounds`, `ValidityPeriod`, cases → unions); never from text; no `System.Range`; explicit range → `Bounds` | implicit text parsing; implicit everything | 01 §4 |
| ⚑FL8 | open | Tuples on instants | tuples always mean "both included"; analyzer warns for `DateTime`/`DateTimeOffset` and offers `From(a).Until(b)` | half-open tuples only for instants | 01 §4 |
| ⚑FL9 | open | Operators | `&`, `\|`, `!` where meaningful (range union/complement give `RangeSet`), `==`; no comparison operators; no placeholder DSL | `Its >= 100 & Its < 500` (not generic, too clever) | 01 §5 |
| ⚑FL10 | open | Extension members | for types we don't own and stronger constraints (`Where`, `Matches(T?)`, generic-math helpers, `Bounds &`, projections in their libraries); own behaviour stays on the types; no extension conversions (CS9282) | helper static classes | 01 §7 |
| ⚑FL11 | open | Union fields | core hand-written non-boxing `DateFilter` and `InstantFilter` with direct tuple conversions; apps use C# `union` declarations (resolved once per query); JSON dispatched by operator keys each type owns | one catch-all `AnyFilter`; boxing unions in core | 03 §6 |
| ⚑FL12 | open | Projection input | resolve, then lower to the core `FilterTerm` (untyped twin, `RawValue` ends); projections written once per term kind | every projection × every filter type | 05 §1 |
| ⚑FL13 | open | `ValueRange<T>` semantics | ends open/included/excluded; instants half-open (`From().Until()`), `DateOnly` inclusive; `ToInstants(calendar)` for day ranges on timestamps; inverted and empty input are violations | separate min/max parameters | 02 §1 |
| ⚑FL14 | open | Ranges over text | not offered (culture vs collation); `TextMatch` for text, value objects for ordered codes | ordinal `ValueRange<string>` | 01 §6 |
| ⚑FL15 | open | `Bounds<T>` | kept as the rule guard; implicit to `ValueRange`, explicit back, `TryGetBounds`, extension `&` | merge the two | 02 §1 |
| ⚑FL16 | open | `ValueSet<T>` | in/not in, enum mask ≤ 64, sorted array, frozen set > 16; closed algebra; `OptionSet` conversion; array parameters for large lists; `NOT IN` null-safe; default max 1 000 | `IReadOnlyList<T>` parameters | 02 §2 |
| ⚑FL17 | open | `TextMatch` modes | contains, starts, ends, equals, words; negation; fold folded/ignore-case/exact; `string` → contains folded; no regex | regex; `string` → words | 02 §3 |
| ⚑FL18 | open | Folding owner | move `TextFolding` to core (`YFex.Text`); check Search's `TextNormalization` for duplication | type in core + folded `Matches` as a Localization extension (instance-member trap, incomplete `IFilter` in core); `TextMatch` in Localization | 02 §3 |
| ⚑FL19 | open | Folded text in SQL | generated folded shadow column (portable, indexable); collation/`unaccent` fallbacks per dialect | `LOWER()` only (accents fail); client-side only | 02 §3 |
| ⚑FL20 | open | `RangeSet<T>` | sorted disjoint bands, closed algebra, bucket definition, `EqualWidth` for `IAmount<T>` | separate `Buckets<T>` type | 02 §5 |
| ⚑FL21 | open | `FlagsMatch<TEnum>` | all/any/none/exactly masks; SQL bitwise per dialect | `ValueSet` over flag combinations | 02 §6 |
| ⚑FL22 | open | `SetMatch<T>` | list-valued scalar fields; SQL by storage (child table, array, JSON) | reuse `Related` for scalars | 02 §7 |
| ⚑FL23 | open | `Presence` | standalone type for fields with no richer filter | `bool? HasX` parameters per field | 02 §4 |
| ⚑FL24 | open | `TopN` | core record next to `PageRequest`; `By` is a core `FieldPath` from the row's generated field symbol; `WithTies`; reserved name `Top` | string field names | 04 §7 |
| ⚑FL25 | open | `Sample` | hash-based, reproducible; later phase; may move to Datasets | `TABLESAMPLE` (not reproducible per row) | 04 §8 |
| ⚑FL26 | open | `CalendarContext` | core record (now, IANA zone, week start, fiscal start); built per request from `TimeProvider` + Tenancy scope settings, flagged fallback to culture and installation zone; trusted now when a filter guards | machine local zone and UI culture (today's grid) | 03 §1 |
| ⚑FL27 | open | `Period` | (unit, offset, length, to-date) with presets; `ResolvedPeriod` with `ValidUntil`; replaces YFex.UI.Public `DatePeriod` | keep the eleven-member enum | 03 §2 |
| ⚑FL28 | open | `Period` text/JSON | `this-month`, `last-30-days`…; `{ "this": "month" }`, `{ "last": { "days": 30 } }` (the Datasets stub's shape) | ISO 8601 durations only | 03 §2 |
| ⚑FL29 | open | `Aging` | day-band edges from today, direction, selected bands; also a bucket definition | ranges computed by each screen | 03 §3 |
| ⚑FL30 | open | `TimeWindow`, `WeekdaySet` | local time in the calendar's zone, wrapping windows, 7-bit set; pushed only where the dialect has zone conversion | UTC time of day | 03 §4 |
| ⚑FL31 | open | `ChangedSince` | exclusive (instant, tie-break) or row-version cursor with tombstones; align with Messaging's `EventCursor` and Offline's reconciliation cursor (one core cursor type both adopt) | a `ValueRange` over timestamps (gaps, duplicates) | 03 §5 |
| ⚑FL32 | open | Home of time filters | core (BCL only; UI and queries must name them) | YFex.Time (UI would reference an engine) | 03 |
| ⚑FL33 | open | `ActorFilter` | in YFex.Actors; "me" = effective actor; resolution reads `ActorContext` in its owner | core (cannot name actor types); app-filled user ids | 04 §1 |
| ⚑FL34 | open | "My team" | `IActorTeams` contract in YFex.Actors with sources in Authorization or the app; missing source = violation | "my team" as "everyone"; a team concept in core | 04 §1 |
| ⚑FL35 | open | `ScopeFilter` | core type over `TenancyPath` (mine, mine and below, up to a rank, specific); rank symbols and visible scope from Tenancy | scope strings per app | 04 §2 |
| ⚑FL36 | open | Mandatory filters | Cqrs `.Mandatory(q => q.X, access => …)` verb; the pipeline intersects before the handler and short-circuits `AllowsNothing`; RLS stays the floor | a `Where` in each handler | 04 §3 |
| ⚑FL37 | open | `HierarchyFilter<T>` | path prefix when `T : IHierarchyKey<T>`; else `IHierarchySource<T>` expansion; recursive CTE later | always recursive SQL | 04 §4 |
| ⚑FL38 | open | `Related<TFilter>` | Any/None/All/Count over a child filter record; `EXISTS` from mapped relations | joins with `DISTINCT` | 04 §5 |
| ⚑FL39 | open | Field vs field | not a filter type: the Expressions filter dialect, or a computed `bool?` parameter | `FieldComparison` with two field strings | 04 §9 |
| ⚑FL40 | open | Geography | `GeoArea` later; move `GeoPosition` from YFex.Devices to core first | a second coordinate type | 04 §9 |
| ⚑FL41 | open | Filter records | `IFilterOf<TRow>` marker (once on the type) + generator emitting `Matches`, `Explain`, `AllowsNothing`, `Covers`, `Intersect`, hash, `FromView`/`ToView`, `FilterShape`, diagnostics; generator in YFex.Validation | Cqrs generator only (misses child records); a new generator; an attribute per parameter | 04 §6 |
| ⚑FL42 | open | Naming | parameter = row field name; reserved `Search`, `Top`, `Sample`; non-filter parameters unchecked | `[Filters("Field")]` links (rejected by the user) | 04 §6 |
| ⚑FL43 | open | Handler shape | optional `IFilteredSource<TQuery, TRow>` (filters once; paging, facets, buckets, totals, top N, export generic) beside plain handlers | filters re-written per feature | 04 §10 |
| ⚑FL44 | open | `ViewSpec` translator | generated `FromView`/`ToView`; leftovers reported; a leftover never filters a single server page | hand-written translation per query | 05 §6 |
| ⚑FL45 | open | `FilterSpec` | add `InPeriod`, `NotOneOf`, `NotContains`, `EndsWith`, `Words` to `FilterOperator` (additive) | `FilterSpec` carrying compact filter text (breaking) | 05 §6 |
| ⚑FL46 | open | SQL bridge | `YFex.Data.Filtering` in the YFex.Data repo: `SqlFilterWriter`, `SqlQueryBuilder.Filter`, IQueryable builder; EF specifics via YFex.Data.EntityFramework; parameterized only | SQL inside core; inlined literals | 05 §3.2 |
| ⚑FL47 | open | JSON | field-implicit operator objects with `ExprJson` keys; shorthands; empties key; converters on the types; AOT spike for generic converters (fallback: generated closed converters) | tagged `{ "kind": … }` objects | 05 §4 |
| ⚑FL48 | open | Compact text | per-type grammar (`100..500`, `>=100`, `12,15`, `!3`, `=silva`, `silva*`, `this-month`, `me`, `\|empty`) with `%` escaping | JSON in URLs | 05 §5.1 |
| ⚑FL49 | open | Sentences and chips | `FilterText` in YFex.Localization, two lengths, texts in language files, field labels from the row's display names | texts per screen | 05 §5.2 |
| ⚑FL50 | open | Expressions | `ToExpr`/`TryFromExpr` in YFex.Expressions; date functions added there | filters and conditions kept apart | 05 §7 |
| ⚑FL51 | open | AI and Studio schema | each filter type writes its JSON Schema; Validation's `JsonSchemaWriter` and Capabilities use it | `object` in schemas | 05 §8 |
| ⚑FL52 | open | Facets | generated facet queries (own parameter cleared, group count) over the filtered source | per-screen count queries | 06 §1 |
| ⚑FL53 | open | Period comparison | `Shift`, `ShiftYears`, to-date alignment; ranges shift by their length | comparison dates computed by callers | 06 §3 |
| ⚑FL54 | open | Live lists | generated `Matches` per event, re-resolve at `ValidUntil`, `Covers` for narrowing | reload on every event | 06 §4 |
| ⚑FL55 | open | Why not shown | generated `Explain` returning core `WhyReport`; mandatory filters explained without details | none | 06 §5 |
| ⚑FL56 | open | Alerts | saved filter records as Reaction conditions (events) and as job queries with `ChangedSince` (schedules); Notifications delivers | alert-specific condition models | 06 §6 |
| ⚑FL57 | open | Cost guards | Validation verbs in the query configuration: `Required`, `MaxSpan`, `MaxCount`, `MinTextLength` | attributes per parameter | 06 §7 |
| ⚑FL58 | open | Export audit | canonical JSON, hash, resolved ranges, sentence, row count through YFex.Audit by the exporter | log lines | 06 §8 |
| ⚑FL59 | open | Privacy | filters on fields the caller sees masked are refused (presence allowed) | allow equality on masked fields | 06 §9 |
| ⚑FL60 | open | UI | one editor per type; self-built parameter form; `ColumnFilter`/`DatePeriod` replaced by core filter values (breaking `YFex.UI.Public`) | keep `ColumnFilter` beside the new types | 06 §10 |
| ⚑FL61 | open | Saved views and links | `ViewSpec` + filter JSON + version tag; links carry compact text | saving resolved dates | 06 §11 |
| ⚑FL62 | open | Validating filters | core `FilterProblem` + `TryCreate`/`Check`; Validation validates filter members by type with `filter.*` codes | exceptions for user input; attributes per member | 01 §10 |
| ⚑FL63 | open | Names | `ValueRange`, `ValueSet`, `TextMatch`, `Presence`, `RangeSet`, `FlagsMatch`, `SetMatch`, `TopN`, `Sample`, `Period`, `Aging`, `TimeWindow`, `WeekdaySet`, `ChangedSince`, `ActorFilter`, `ScopeFilter`, `HierarchyFilter`, `Related`, namespace `YFex.Filtering` | `OneOf` (third-party library), `Range` (`System.Range`), `Interval` | 00 §1 |
| ⚑FL64 | open | Phases | FL-P0 … FL-P9 in the order of 07; Datasets needs P1, P2, P4 and `IFilteredSource` | one big phase | 07 §1 |
