# Filter value types — typed query filters for the whole ecosystem — Design

> Status: proposed 2026-12-02 · prefix ⚑FL1–FL184 · open 2 · next user
> Kind: infrastructure · Repos: YFex, YFex.Data, YFex.Localization, YFex.Expressions, YFex.Validation, YFex.Cqrs, YFex.Actors, YFex.Tenancy, YFex.UI · Origin: 2026-12-01, the user's boundary review asked for typed filter parameters named after result fields, the parameter's type carrying the operator

## Now

- next: FL-P3 — SQL bridge, step 6 of 07 §3 built, not committed; step 7 next (⚑FL179–FL183, data-schema ⚑DS63 decided; ⚑FL181, ⚑FL182 also change step 6's writer); FL-P4 step 5 of 07 §4 committed; FL-P5a (⚑FL176) before FL-P4 step 6 (Validation, ⚑D42); names and gaps asked first
- waiting on user: ⚑FL22, ⚑FL184
- blocked: FL-P6 by ⚑AC19, ⚑AC20 (actors)

## Goal

A filter is a **value**: `ValueRange<Money>` is "≥ 100", "between 100 and 500" or "exactly 100" depending on how it was
built, `ValueSet<StoreId>` is "in" or "not in", `TextMatch` is "contains" or "starts with", `Period` is "this month". A query
declares one parameter per filterable result field, typed by what makes sense for that field; the user picks the operator
at run time; the handler writes one typed line per parameter. Because filters are values with a small algebra (intersect,
union, complement, covers, canonical form, stable hash) and the same projections (in memory, parameterized SQL, JSON,
compact text, localized sentence, expression, `FilterSpec`), the same filter drives a grid, a report, a job, an alert, a
saved view, a deep link and an AI answer, and the extras come for free: facets, buckets, period comparison, live lists,
"why isn't this row shown", cost guards, export audit.
Not: an attribute per parameter or a string-typed filter language (⚑FL42, ⚑FL63); field-vs-field conditions, which stay in
the YFex.Expressions filter dialect (⚑FL39); SQL, sentences and expressions, which live in their libraries (00 §1).

## Files

| File | Answers |
|---|---|
| [00-overview.md](00-overview.md) | type catalog with home, part and phase per type; the design on one screen; what Datasets should take from it |
| [01-model-and-usability.md](01-model-and-usability.md) | the model; call sites (developer, handler, view model, Studio, AI, links); shared contracts; implicit conversions; operators; generic math; extension members; interfaces; empties; validation |
| [02-value-filters.md](02-value-filters.md) | `ValueRange<T>`, `ValueSet<T>`, `TextMatch`, `EmptyMatch`, `RangeSet<T>`, `FlagsMatch<TEnum>`, `SetMatch<T>`; which type for which field |
| [03-time-filters.md](03-time-filters.md) | `CalendarContext`, `Period`, `Aging`, `TimeWindow`, `WeekdaySet`, `ChangedSince`; the `DateFilter` / `InstantFilter` unions |
| [04-context-and-structure.md](04-context-and-structure.md) | `ActorFilter`, `TenancyFilter`, access filters, `HierarchyFilter<T>`, `Related<TFilter>`, filter records and their generator, `TopN`, `Sample`; what is not a filter type; the `IFilteredSource` handler shape |
| [05-algebra-and-projections.md](05-algebra-and-projections.md) | resolve then project, `FilterTerm`; algebra; in memory, SQL bridge, JSON, text, sentences, `FilterSpec`/`ViewSpec` translator, expressions, JSON Schema |
| [06-side-effects.md](06-side-effects.md) | facets, buckets, period comparison, live lists, why not shown, alerts, cost guards, export audit, privacy, UI editors and the self-built form, deep links and saved views |
| [08-in-memory-engine.md](08-in-memory-engine.md) | the `YFex.Filters` engine: examples, YFex.State integration, where it stops (Persistence, Data, Datasets, UI, Search), the saved-filter index |
| [09-p0-spikes.md](09-p0-spikes.md) | FL-P0 spikes: AOT JSON with an open generic converter, folded `LIKE` through EF Core on three engines, per-row `Matches` cost; what each changes |
| [07-phases-and-acceptance.md](07-phases-and-acceptance.md) | what each phase builds, needs from other libraries and must prove; order; gates per phase |
| [decisions.md](decisions.md) | every ⚑FL decision |
| [log.md](log.md) | how the design came about, what was built, when |

## Phases

Order, needs and full acceptance in 07 §1.

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| FL-P0 | building 2026-12-04 | — | decisions; spikes (AOT JSON for generic converters, EF folded `LIKE`, per-row benchmark) | spike notes in this folder; decisions recorded |
| FL-P1 | built 2026-12-07 | FL-P0 | core contracts, `ValueRange`, `ValueSet`, `TextMatch`, `EmptyMatch`, conversions, operators, text, JSON, hash, `FilterSpec` mapping, `TextFolding`/`TextMatcher`/`MatchRange` to core | algebra-law unit tests, golden text/JSON files, `Matches` allocates 0 B, AOT smoke |
| FL-P2 | built 2026-12-09 | FL-P1, ⚑FL99, ⚑FL100, ⚑FL101, ⚑FL102, ⚑FL103, [⚑T17](../time/decisions.md), [⚑T18](../time/decisions.md), [T-P6](../time/README.md) | contracts and unions, `RangeSet`, `Period`, `Aging`, `TimeWindow`, `WeekdaySet`, `DateFilter`, `InstantFilter` | DST, zone, week-start, fiscal-year, month-to-date and `ValidUntil` tests |
| FL-P3 | building 2026-12-10 | FL-P2, ⚑FL46, [⚑DS22](../data-schema/decisions.md) | `YFex.Data.Filtering` and the dialect additions (steps: 07 §3); in parallel with FL-P4 | no value in SQL text; per-engine results equal `Matches` over the same rows |
| FL-P4 | building 2026-12-10 | FL-P1, [⚑D42](../validation/decisions.md), ⚑FL36, ⚑FL43, ⚑FL52, ⚑FL93 | filter records: generator, translator, Validation rules and cost guards (steps: 07 §4) | generator snapshot and diagnostics tests; translator round trip with leftovers reported |
| FL-P5a | planned | FL-P2, ⚑FL176 | `FilterText` chips and sentences; localized `Explain` on `IRowExplainer<TRow>` (before FL-P4 step 6) | texts and `Explain` in pt-BR and English |
| FL-P5b | planned | FL-P4 | expressions, JSON Schema | expression round trip, schema validated |
| FL-P6 | blocked 2026-12-09 by ⚑AC19 | FL-P4, [⚑AC19](../actors/README.md), [⚑AC20](../actors/README.md) | `ActorFilter`, `TenancyFilter`, access filters | "me" = effective actor; missing team source is a violation; intersection never widens; empty intersection makes no database call |
| FL-P7 | planned | FL-P3 | `RangeSet`, `FlagsMatch`, `SetMatch`, `HierarchyFilter`, `Related`, `TopN`, facets and buckets | facet counts equal per-value queries; `EXISTS` results equal in-memory `Matches` |
| FL-P8 | planned | FL-P4, FL-P5a, FL-P5b, FL-P6 | UI editors, self-built form, grid migration | gallery pages, probes, StressKit, both languages |
| FL-P10 | planned | FL-P4 | `YFex.Filters` engine: `RowView`, State adapter, in-memory `IFilteredSource`, `FilterIndex` | views equal `Matches`; change-by-change equals full recompute; `DataViewSource` gallery unchanged |
| FL-P9 | planned | — | `ChangedSince`, `Sample`, `GeoArea` | per feature |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used, better placement | home of the types (⚑FL1); reuses `Limits<T>`, `OptionSet`, `ValidityPeriod`, `FilterSpec`/`ViewSpec`/`PageRequest`/`PagedList`, `TenancyPath`, `FieldPath`, `IValueObject`, `IRawValue`/`RawValue`/`RawValueConvert`, `IAmount<T>`, `StableHash64`, `WhyReport`; gains `TextFolding`, `TextMatcher`, `MatchRange`, `IPartitionedComparable<T>`, five `FilterOperator` members, later `GeoPosition` | ⚑FL1, ⚑FL6, ⚑FL15, ⚑FL16, ⚑FL18, ⚑FL40, ⚑FL45 |
| YFex.Localization | used, lacks `FilterText` | `FilterText` chips and sentences with built-in texts; gives `TextFolding` and `TextMatcher` to core, drops its span `TextMatch` | ⚑FL18, ⚑FL49 |
| YFex.Validation | used, lacks filter-member validation | validates filter-typed members by type, `filter.*` codes and messages, cost-guard verbs, JSON Schema of filter types | ⚑FL51, ⚑FL57, ⚑FL62 |
| YFex.Persistence | used, lacks filter-type snapshots | stores the rows Datasets caches, which the engine filters again; `[Persist]` filter values need serialization (YFPER0001); never filters (08 §4) | ⚑FL65 |
| YFex.Expressions | used, lacks `FilterExpr`, better placement | `ToExpr`/`TryFromExpr`, date functions; field-vs-field comparisons stay in its filter dialect | ⚑FL39, ⚑FL50 |
| YFex.State | used, lacks a read-only observable list | engine views over `StateList<T>` through `IChangedHandler`, `BatchScope`, `StateTimer` (`YFex.Filters.State`) | ⚑FL66 |
| YFex.Rules | fits | rule guards (`Limits`) and `Grant` options (`OptionSet`) intersect with user filters; `Explain` returns its `WhyReport` model | ⚑FL15, ⚑FL16, ⚑FL55 |
| YFex.Cqrs | used, lacks filter metadata | catalog metadata of filter parameters, `FilterByAccess` and `SettableBy` verbs + pipeline intersection, `AllowsNothing` short-circuit, cache keys from the canonical hash with `ValidUntil` expiry, `IFilteredSource`, facet and bucket queries | ⚑FL36, ⚑FL43, ⚑FL52 |
| YFex.Messaging | used | events feed live lists; `EventCursor` vs `ChangedSince` | ⚑FL31, ⚑FL54 |
| YFex.NavigatR | used | no change: route values parsed with `ISpanParsable` | ⚑FL61 |
| YFex.Mvvm | not used | the view-model base is unaffected | — |
| YFex.UI (+ Forms) | used, lacks filter editors | editors per type, self-built parameter form, `ColumnFilter`/`DatePeriod` replaced (replaces an existing type), server mode through the translator, `YSearchHighlight` with `TextMatch` | ⚑FL27, ⚑FL60 |
| YFex.Data | used, lacks `YFex.Data.Filtering` | bridge `YFex.Data.Filtering`; dialect and mapping additions; generated `Columns` symbols; RLS stays the floor | ⚑FL19, ⚑FL36, ⚑FL46 |
| YFex.Backup | not used | backups are not filtered by query parameters | — |
| YFex.Tenancy (+ Registry) | used, lacks scope calendar settings | scope calendar settings, rank symbols, visible scope as a `TenancyFilter` | ⚑FL26, ⚑FL35, ⚑FL36 |
| YFex.CustomLogic | not used | selects implementations, filters no rows | — |
| YFex.Studio (design) | used | parameter forms, Reactions conditions with generated `Matches`, saved filters as JSON | ⚑FL56, ⚑FL60 |
| YFex.Xml | not used | document serialization, no row filtering | — |
| YFex.Documents (design) | not used | renders what Reports gives it | — |
| YFex.Reports (design) | used | report parameters are filter records; headers from sentences; aging columns from `Aging` | ⚑FL29, ⚑FL49 |
| YFex.Barcodes (design) | not used | encoders | — |
| YFex.Interchange (stub) | fits | exports record their filters (audit); an import filter over typed records could reuse `Matches` later | ⚑FL58 |
| YFex.Datasets (stub, parallel) | used | the runner reads typed parameters and pushes what they accept; 00 §3 | — |
| YFex.Authentication | not used | proves identity; "me" comes from Actors | — |
| YFex.Authorization | fits | visible scope and "may see others" become access filters; a source of teams | ⚑FL34, ⚑FL36 |
| YFex.Capabilities | used | AI tools get JSON Schema per filter type | ⚑FL51 |
| YFex.Search | used, better placement | same matcher as `TextMatch.Words`; keeps ranking; gives `MatchRange` to core, drops `TextNormalization.Fold`/`Tokenize` copies | ⚑FL17, ⚑FL18 |
| YFex.Files (design) | not used | file stores | — |
| YFex.Web | not used | an API client may send the compact text, no change | — |
| YFex.Cryptography | not used | filters are hashed (`StableHash64`), never signed | — |
| YFex.Privacy | used | masked fields refuse filters; filter values log through their types' classification | ⚑FL59 |
| YFex.Logging | used | no change: `ILogValue` logs the compact text | ⚑FL2 |
| YFex.Actors | used, lacks `ActorFilter`, better placement | `ActorFilter` lives there; `IActorTeams` | ⚑FL33, ⚑FL34 |
| YFex.Audit | used | export entries with the filters used | ⚑FL58 |
| YFex.Time | used, lacks trusted now for filters | trusted "now" for filters that guard something | ⚑FL26 |
| YFex.Networking | not used | — | — |
| YFex.Installations | not used | the installation's zone is only a fallback read through the calendar source | — |
| YFex.Offline | fits | cached rows filtered again with `Matches`; `ChangedSince` for sync | ⚑FL31, ⚑FL54 |
| YFex.Resilience | not used | — | — |
| YFex.Orchestration | not used | — | — |
| YFex.EventSourcing | fits | projections feeding live lists use `Matches`; no change needed | ⚑FL54 |
| YFex.Jobs | used | scheduled alerts with `ChangedSince`; scheduled runs resolve `Period` in the scope's calendar | ⚑FL56 |
| YFex.Cluster (design) | not used | — | — |
| YFex.Provisioning (design) | not used | — | — |
| YFex.Hosting (design) | not used | — | — |
| YFex.Notifications | used | delivers alerts | ⚑FL56 |
| YFex.Licensing | not used | — | — |
| YFex.Installer (future) | not used | — | — |
| YFex.Automation | not used | AI agents reach queries through Capabilities | — |
| YFex.System, YFex.Profiling, YFex.Security | not used | — | — |
| YFex.Devices | better placement | `GeoPosition` (NMEA) is the core coordinate `GeoArea` needs | ⚑FL40 |
| Outside libraries | not used | dynamic-LINQ string filters and OData parsers were not considered: they are string-typed, the opposite of this design; `OneOf` (third party) only motivated the name `ValueSet` | ⚑FL63 |

## Requests

Each owner's plan holds its request (the Change cell names where), except the last row.

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑FL70 | YFex core | ⚑UN1 | markers `IUnionCases<…>`, `IUnionCasesWithDefault<D, …>`, `NoFilter`, `DefaultCaseClassifier`; analyzer-only `YFex.Unions.Generator` (non-boxing unions, YFU diagnostics) referenced by core at build time; in the [unions design](../unions/README.md) | no | FL-P1 |
| ⚑FL19, ⚑FL46, ⚑FL68 | YFex.Data | [⚑DS22](../data-schema/decisions.md) | package `YFex.Data.Filtering`; dialect: array-parameter `IN` and the parameter limit, `LIKE` escaping, folded text (shadow column convention, collation/`unaccent` fallbacks), bitwise *and*, local time-of-day and weekday in a named zone, `FETCH … WITH TIES`, recursive descendants (later); mapping metadata: `Money` amount + currency columns, relations for `EXISTS`, list storage for `SetMatch`; in [data-schema 12](../data-schema/12-overview.md) §5.4 and [11](../data-schema/11-filter-dialect.md) | no (additive) | FL-P3, FL-P7 |
| ⚑FL18, ⚑FL49 | YFex.Localization | — | `FilterText` chips and sentences + built-in texts; `TextFolding` and `TextMatcher` move to core, the span `TextMatch` becomes core `MatchRange`; in [localization README](../localization/README.md) | yes (namespaces move; `TextMatch` span renamed to `MatchRange`) | FL-P1, FL-P5 |
| ⚑FL39, ⚑FL50 | YFex.Expressions | — | `FilterExpr.ToExpr` / `TryFromExpr`; date functions (`startOfWeek/Month/Quarter/Year`, `addDays/Months`, `today()` in a zone); field-vs-field stays in the filter dialect; in [expressions README](../expressions/README.md) | no | FL-P5 |
| ⚑FL33, ⚑FL34 | YFex.Actors | — | `ActorFilter` (me = effective actor) and `IActorTeams`; in [actors README](../actors/README.md) | no | FL-P6 |
| ⚑FL26, ⚑FL35, ⚑FL36 | YFex.Tenancy | — | scope calendar settings (IANA zone, week start, fiscal year start); rank symbols for `TenancyFilter.UpTo`; the caller's visible scope as a `TenancyFilter`; in [tenancy README](../tenancy/README.md) | no | FL-P2, FL-P6 |
| ⚑FL26 | YFex.Time | ⚑T17, ⚑T18 | trusted "now" for a `CalendarContext` that guards something; `CalendarContext`, holidays and business days in core + `YFex.Time.Calendars`; in [time decisions](../time/decisions.md) | no | FL-P2 |
| ⚑FL51, ⚑FL57, ⚑FL62 | YFex.Validation | ⚑D42 | filter-typed members validated by type; `filter.*` codes + messages; verbs `MaxSpan`, `MaxCount`, `MinTextLength`; JSON Schema per filter type; in [validation README](../validation/README.md) | no | FL-P4, FL-P5 |
| ⚑FL36, ⚑FL43, ⚑FL52, ⚑FL93 | YFex.Cqrs | ⚑CQS3 | catalog metadata of filter parameters; `.FilterByAccess(...)` (per query and per row type) and `.SettableBy(...)` verbs, pipeline intersection and `AllowsNothing` short-circuit; cache key from the canonical hash with `ValidUntil` expiry; `IFilteredSource<TQuery, TRow>`; facet and bucket queries; the deserialization boundary catches `FilterJsonException` (⚑FL85); in [cqrs 02 §3](../cqrs/02-requests.md) | no | FL-P4, FL-P6, FL-P7 |
| ⚑FL92 | YFex.Rules | ⚑D43 | keep the unit of amount inputs through decimal totals (core `RawValueConvert.FromDecimal` with a unit, built in FL-P1), refuse mixed units; in [validation README](../validation/README.md) | no | — |
| ⚑FL27, ⚑FL60 | YFex.UI (data grid plan) | — | editors per filter type; column filter holds a core filter value, `YColumnFilterEditor` picks the editor by type; `DatePeriod` → `Period`; server mode through the generated translator; self-built parameter form; facet counts in the checklist; `YSearchHighlight` with `TextMatch`; in [02-data-grid](../../../../YFex.UI/docs/plans/data-and-logic/02-data-grid.md) | yes (`ColumnFilter`, `DatePeriod` in `YFex.UI.Public`) | FL-P8 |
| ⚑FL59, ⚑FL58, ⚑FL56, ⚑FL60, ⚑FL18, ⚑FL40, ⚑FL61, ⚑FL31 | Privacy, Audit, Studio (Reactions), Notifications, Search, Devices, NavigatR, Messaging/Offline, Domain, Datasets, Persistence, State, UI | — | masked-for-caller check (⚑FL59); export entry (⚑FL58); filter records as Reaction conditions and parameter forms (⚑FL56, ⚑FL60); alert delivery (⚑FL56); `TextNormalization.Fold`/`Tokenize` removed and `MatchRange` moved to core (⚑FL18); `GeoPosition` to core (⚑FL40); deep-link parsing (⚑FL61); cursor alignment (⚑FL31); Domain: name types `LegalName`, `TradeName`, `BusinessName`, `Salutation`, `ISearchableText` (⚑FL69); Datasets: the client pipeline runs on the engine instead of moving into Datasets (⚑FL65 → ⚑DT3); Persistence: snapshots of filter values, YFPER0001 (⚑FL65); State: a read-only observable list (⚑FL66); UI: `DataViewSource` adapts a `RowView` (⚑FL65); listed here only: these owners get the request when the ⚑ is accepted (their part is small or waits for a later phase) | no | FL-P5, FL-P6, FL-P7, FL-P8, FL-P9 |
| ⚑FL104 | YFex.Unions | ⚑UN19 | write a union's JSON classifier from the shape its case types declare (core `[UnionCaseJson]`: keys, fixed words, shared keys, bare kind; names declared once in `[UnionJsonName]` properties with generated `Keys` constants); report cases that cannot be told apart as a YFU error | no | FL-P2 |
| ⚑FL105 | YFex.Jobs | ⚑J72 | move `TimeZoneResolver.ResolveWallClockUtc` onto core's local-time rule (time T-P6, ⚑FL102): exact, in a DST gap or ambiguous from the zone's real offsets, Jobs keeping skip-in-gap and earlier-on-overlap; drops its fixed 1-hour DST shift (wrong for Lord Howe) | no | — |
| ⚑FL127 | YFex.Unions | ⚑UN20 | a union's JSON classifier must be reachable from another assembly's source-generated JSON context: the generator writes the nested `JsonShapeClassifier` `public` (`[EditorBrowsable(Never)]`) when the union is public; today it is `internal`, and an app whose `JsonSerializerContext` lists a record with a core `DateFilter` or `InstantFilter` fails with SYSLIB1220 (checked: with `public` the Filters AOT smoke publishes with 0 warnings and reads both unions) | no | FL-P2 |
| ⚑FL131 | YFex.Messaging | — | MemoryPack formatters for the core filter types and app filter unions in YFex.Messaging.Rpc, writing the compact text (⚑FL48), read with `TryParse`, a `FilterProblem` reported as a violation at the property; in [messaging-internals](../messaging-internals.md) | no | FL-P8 |
| ⚑FL159 | YFex.Unions | ⚑UN21 | YFU0006 also names the case types of a generated union a JSON context reaches and does not list (⚑UN9 asks apps to list them; today a missing case fails at the first read) | no | — |
| ⚑FL177 | YFex.Data | ⚑DS57 | `SqlColumn.Table`, set on generated `Columns.X` (⚑FL170) | no | FL-P3 |
| ⚑FL178 | YFex.Data | ⚑DS59 | `[EmptyAsNull]` text members and `SqlColumn.EmptyIsNull` (⚑FL172) | no | FL-P3 |
