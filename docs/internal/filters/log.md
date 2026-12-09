# Filter value types — Log

## 2026-12-09 · FL-P3 · building

- Built: docs only: the step plan (07 §3) and the Data-side design (data-schema 11, DS-P9); no code yet
- Decisions: user 2026-12-09: ⚑FL46 decided as recommended; the filters request to YFex.Data approved, recorded as data-schema ⚑DS22 (its accepted requests, phase DS-P9); asked before step 1: ⚑FL128, data-schema ⚑DS23–DS28
- Deviations: Oracle large IN lists by JSON_TABLE instead of the request's collections (⚑DS25, open); bitwise and and WITH TIES proposed for FL-P7 (⚑DS28, open); the record-level SqlQueryBuilder.Filter(q, now) proposed for FL-P4 (⚑FL128, open)
- Gotchas: the README's Now was stale (next FL-P0, FL-P6 blocked twice by the decided ⚑FL36; it waits on actors ⚑AC19, ⚑AC20); YFex.Data's generated Columns are bare SqlIdentifier and BulkColumnType has no date or time kind: step 5 adds the mapping the writer needs; core has no ISearchableText yet, so ⚑FL68's folded copy by type waits for ⚑FL69's types
- Not verified: the engine SQL of data-schema file 11 is from the engines' documentation and the 09 §2 spike, not run yet (steps 1–4 run it)
- Next: the user answers ⚑FL128, ⚑DS23–DS28; then step 1 (IFilterDialect, ANSI base and SQLite)

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑FL46; the filters request to YFex.Data approved by the user (data-schema ⚑DS22)

## 2026-12-09 · FL-P2 · built

- Built: FL-P2 complete (steps 1–8, the building entries below): contracts and unions (`IContextualFilter`, `NoFilter`, `IFilterUnion`, JSON shapes), `WeekdaySet` and core calendars (time T-P6), `RangeSet<T>`, `Period`, `Aging`, `TimeWindow`, `DateFilter`, `InstantFilter`, `ResolvedInstants`, `FilterTerm.Local`, union text, hash and spec, strict ISO instants, Native AOT smoke
- Decisions: ⚑FL99–FL127 of this phase, all decided (⚑FL126 taken); unions ⚑UN20 for the AOT gap
- Tests: YFex.Tests Release 1489/1489 (DST and zone: São Paulo, Lisbon, Adelaide, Lord Howe; week start Sunday/Monday; fiscal year April; month-to-date alignment; ValidUntil at the zone's midnight; 07's FL-P2 acceptance); Filters AOT smoke win-x64 0 warnings, ok; core Release 0 warnings
- Not verified: zone data and the AOT smoke on Linux and macOS; YFex.Tests in Debug (4 Filters allocation tests fail there; Release passes)
- Next: FL-P4 (filter records) or FL-P3 (SQL bridge, waits on ⚑FL46)

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑FL115–FL118, ⚑FL119–FL122, ⚑FL124, ⚑FL125, ⚑FL123, ⚑FL127

## 2026-12-09 · FL-P2 · building

- Built: step 6 (the entry below holds steps 1–5 and is near the 12 KB section limit): core `TimeWindow` (`TimeWindow.cs`, `.Text.cs`, `TimeWindowJsonConverter.cs`): a plain `IFilter<TimeWindow, TimeOnly>` (⚑FL115) with start, end and a flags byte (window, no times, empties); `Between` (start included, end excluded, equal ends refused, ⚑FL116), `Start`, `End`, `HasWindow`, `WrapsMidnight`, `OrEmpty`/`WithoutEmpty`, `Matches`, `TryIntersect` (false for two separate pieces), `Covers` (arc containment), `!`, implicit from `EmptyMatch`; text and UTF-8 (⚑FL118), JSON `timeOfDay` with its union shape, term `Range` / `AnyOf` of `TimeOnly` and `FilterSpec` `Rule` (⚑FL117), hash (tag 9); name `TimeOfDay` in `FilterJsonNames`; tests `Filters/TimeWindowTests.cs`, seven golden cases (lines added, none changed); 03 §4, 05 §4 updated Step 6b: core `DateFilter : IFilterUnion<ValueRange<DateOnly>, Period, Aging>` (`DateFilter.cs`) with `Resolve(in CalendarNow)` → `ResolvedDays`, `Shift(int)` (⚑FL121) and the conversion from `DateOnly`; `InstantFilter : IFilterUnion<ValueRange<DateTimeOffset>, Period, TimeWindow, WeekdaySet>` with `Resolve(in CalendarNow)` → `ResolvedInstants` (`ResolvedInstants.cs`, ⚑FL119: ranges, or a window or weekdays read in the zone; `Matches`, `AcceptsEmpty`, `ValidUntil`, `ToTerm`; an `IFilter<DateTimeOffset>`); term kind `FilterTerm.Local` and `LocalPart` (⚑FL120); `FilterEnumerable.Where(filter, field, in CalendarNow)` for `DateOnly`, `DateTimeOffset` and their nullable forms (⚑FL122); tests `Filters/DateAndInstantFilterTests.cs`; 03 §6, 05 §1, §3.1 updated Step 7: `DateFilter` and `InstantFilter` are `IContextualFilter`s with `ILogValue` (`DateFilter.Text.cs`): `Unrestricted`, `IsUnrestricted`, `Canonical` (⚑FL124), `AppendTo` (the canonical case's hash), text and UTF-8 (⚑FL125), `ToFilterSpec`/`TryFromFilterSpec` (⚑FL125, ⚑FL126); internal `FilterUnionCases` (one call per case type); `NoFilter.AppendTo` (tag 10); instants in range text read only ISO 8601 date and time, with an offset for `DateTimeOffset` (⚑FL123, `ValueRange.Text.cs`); tests `Filters/FilterUnionTextTests.cs`, ten golden cases (lines added, none changed); 02 §1, 03 §6, 05 §2.4 updated Step 8: the Filters AOT smoke covers every FL-P2 type (`src/YFex.Filters.AotSmoke`): resolution of `Period`, `Aging`, `DateFilter` and `InstantFilter` in São Paulo's zone with ICU data, `RangeSet`, `TimeWindow`, `WeekdaySet`, `FilterTerm.Local`, `Where` with a calendar, strict ISO instants; text and UTF-8 of each type and both unions; golden hashes; both unions' JSON through core's `GeneratedUnions` and a source-generated `TimeJson` context listing the case types; union `FilterSpec`
- Commits: step 6 YFex 66eeaba; step 6b YFex fe3a3ee; step 7 YFex 6df00d2; step 8 YFex fc5c66d
- Decisions: user 2026-12-09: ⚑FL115, ⚑FL116, ⚑FL117, ⚑FL118 (gaps found in this step); the step's names as listed Step 6b: user 2026-12-09: ⚑FL119, ⚑FL120, ⚑FL121 (a hand-picked whole month still shifts by days, FL-Q37), ⚑FL122 (gaps found in this step); the step's names as listed Step 7: user 2026-12-09: ⚑FL123, ⚑FL124, ⚑FL125 (gaps found in this step); ⚑FL126 taken while building (a weekday case's `OneOf` spec would not read back inside a union); the step's names as listed Step 8: user 2026-12-09: ⚑FL127 → unions ⚑UN20 (a gap found in this step: the generated classifier was internal), built in a separate session as YFex 0f506bf
- Deviations: the brief's `Resolve(in CalendarNow)` is not built: `TimeWindow` needs no now (⚑FL115), instants in the zone come with `InstantFilter`; `Start`, `End`, `HasWindow`, `WrapsMidnight`, `OrEmpty`/`WithoutEmpty` are names beyond 03 §4's sketch (listed and approved); no `&` or `|` operators (05 §2.1: not closed) Step 6b: the unions do not implement `IContextualFilter` yet: it needs their text and hash (step 7); `ResolvedInstants` also implements `IFilter<DateTimeOffset>` (`IsUnrestricted`, `AllowsNothing`), so `FilterEnumerable` reuses its generic overloads Step 7: none beyond ⚑FL126; `NoFilter` gained only `AppendTo` (no parse or format of its own: the unions handle `""`) Step 8: none
- Gotchas: `FilterTerm.Unrestricted` is internal: tests build `new FilterTerm.All(true)`; an end at midnight is written as an open end in the term, so the terms equal those of `ValueRange.Below`/`AtLeast` and `RangeSet.AnyOf` of `TimeOnly`; the JSON golden file's old last line gains a comma again Step 6b: `DateTimeOffset.ToOffset` throws for `MinValue` in a zone west of UTC (an unset field): the local time and weekday are worked out from ticks, rounded down, so `Matches` never throws (caught by a test); `EmptyMatchTests`' exhaustive `FilterTerm` switch gained a `Local` arm; a switch over a generated union stays 0 B, so `Resolve` and `Shift` switch exhaustively Step 7: in a switch arm, `x.IsUnrestricted ? default : x.Canonical()` types `default` as the case, so the union held an unrestricted range instead of `NoFilter` (caught by a test; arms now write `default(DateFilter)`); `Period` writes `last-30-days@-1` as `previous-30-days`; a union's JSON writes an instant as System.Text.Json does (`2026-01-05T10:00:00-03:00`), its text as `O`; no existing test relied on the loose instant reading Step 8: the first publish failed with SYSLIB1220 (message names `JsonConverterAttribute`; cause: the union's `internal` classifier, unreachable from the app's source-generated context) and the old smoke exe still printed ok: check the exe's time after every publish; `Last(30, Day).Shift(-1)` writes `last-30-days@-30`
- Tests: YFex.Tests 1396/1396 (TimeWindowTests 115: 64 values on a 4-hour grid, equality ⇔ same meaning over half-hour samples; `!`, `!!a`, `a ∩ !a`, commutative `TryIntersect` equal to the meaning's intersection or refused only for two separate pieces, `Covers` ⇔ subset on every pair; matching against a clock model, starts every 45 and ends every 50 minutes; tiling shifts; equal ends refused in code, text and JSON; text read loosely, 66 forms through text, UTF-8, JSON and spec; wrong JSON; terms equal to `ValueRange<TimeOnly>` and `RangeSet<TimeOnly>`; hash layout against XXH64 of the captured bytes; 0 B matching, intersecting and covering; a union with `WeekdaySet`); Filters AOT smoke win-x64 0 warnings, ok; core Release 0 warnings Step 6b: YFex.Tests 1430/1430 (DateAndInstantFilterTests 34: default resolves to every day and instant; each case resolves as its own type; a day converts to exactly it; ranges shift by their length (six cases), excluded ends and the empties bit kept, open ranges, agings and no filter stay, overflow refused; a period shifted to February resolves to 1–28; windows and weekdays in São Paulo, Lisbon, Adelaide and Lord Howe match the zone's local time every 37 and 53 minutes over 2026; Lisbon's summer moves a window in UTC; Friday UTC is Saturday in Adelaide; the ends of `DateTimeOffset` never throw; a window with no time left out needs no zone; terms name the IANA id, also from a Windows id; the handler line with plain and nullable fields; 0 B matching; both unions read their case from the JSON shape and round-trip); Filters AOT smoke win-x64 0 warnings, ok; core Release 0 warnings Step 7: YFex.Tests 1489/1489 (FilterUnionTextTests 59: instants read only strict ISO, ten loose forms refused, `DateTime` kind kept; `NoFilter` hash bytes; a union hashes as its canonical case, unrestricted cases as `NoFilter`; presence-only windows and weekdays become the range; every case's text read back as that case in both unions; unread text reports the range's problem; 19 forms through text, UTF-8 and spec; weekdays travel as `Rule`; classic operators read by the range; generic `IContextualFilter` resolution); ten golden cases; Filters AOT smoke win-x64 0 warnings, ok; core Release 0 warnings Step 8: Filters AOT smoke win-x64 0 warnings, ok (exe of this publish); YFex.Tests Release 1489/1489; core Release 0 warnings; the Unions AOT smoke and generator tests ran in the ⚑UN20 session (unions log)
- Not verified: `TimeWindow` under Native AOT (not in the smoke yet, step 8); a window applied to an instant field in a zone (`InstantFilter`); callers outside core not rebuilt (no change to an existing public type) Step 6b: the unions and `ResolvedInstants` under Native AOT and through core's `GeneratedUnions` in a source-generated context (step 8; tests read JSON by reflection); zone data on Linux and macOS; the unions' text, hash and `FilterSpec` (step 7); callers outside core not rebuilt (`FilterTerm` gained `Local`; no switch over it outside core) Step 7: the unions' text, hash and spec under Native AOT (step 8); callers outside core not rebuilt (the stricter instant reading: no sibling source names `ValueRange<DateTimeOffset>` or `ValueRange<DateTime>`, checked by grep) Step 8: the AOT smoke on Linux and macOS (zone data from ICU there); YFex.Tests in Debug: 4 Filters allocation tests fail there, before and after ⚑UN20 (reported by that session; Release, the gate, passes)
- Next: FL-P2 built; then FL-P4 (filter records) or FL-P3 (SQL bridge, waits on ⚑FL46)

## 2026-12-08 · docs · decided

- Decisions: user decided ⚑FL102, ⚑FL105, ⚑FL106, ⚑FL107, ⚑FL108–FL111, ⚑FL112–FL114

## 2026-12-08 · FL-P2 · building

- Built: step 1 (contracts and unions): core `Filters/NoFilter.cs` (`NoFilter`, `NoFilterJsonConverter`), `IContextualFilter.cs` (⚑FL99), `IFilterUnion.cs` (2–6 cases over `IUnionCasesWithDefault<NoFilter, …>`), `FilterJsonNames.cs` (every JSON name once, ⚑FL101); `[UnionCaseJson]` shapes on `ValueRange`, `ValueSet`, `TextMatch`; their converters and `FilterJson` read `Keys` constants and write the `JsonEncodedText` names; the classifier comes from unions UN-P3; tests `Filters/FilterUnionTests.cs`; 01 §3, 03 §6–6.1, 04 §1–2, 05 §4, 07 updated Step 2 (time T-P6, logged there): core `Time/CalendarContext.cs`, `LocalTimeMapping.cs`, `IHolidayCalendar.cs`, `CalendarNow.cs`; filters `WeekdaySet` (`WeekdaySet.cs`: filter, text, JSON with its shape, `FilterSpec` and term of a `ValueSet<DayOfWeek>`, hash tag 5) and its names in `FilterJsonNames`; tests `Filters/WeekdaySetTests.cs`, `Time/CalendarContextTests.cs`, six golden cases (lines added, none changed); 03 §1, §4, §6 updated Step 3: core `RangeSet<T>` (`RangeSet.cs`, `.Text.cs`, `.Spec.cs`, `RangeSetJsonConverter.cs`): sorted, merged, non-touching bands in a `ValueRange<T>[]` plus the empties bit; closed `&`, `|`, `!`, exact `Covers`, binary-search `Matches`; `RangeSet.AnyOf`, `Create` (collection builder), `MaxBands` (100); text, UTF-8, JSON (`anyOf`, `not`; shape keys `anyOf`, `not`), `FilterSpec`, term `FilterTerm.AnyOf`, hash (tag 6); `ValueRange<T>` `|` and `!` (⚑FL9); tests `Filters/RangeSetTests.cs`, 13 golden cases (lines added, none changed); 00, 02 §1, §5, 05 §1, §4, §6.1 updated Step 4: core `Period` (`Period.cs`, `.Text.cs`, `.Spec.cs`, `PeriodJsonConverter.cs`): the rule (unit, offset, length, to-date, year offset, empties bit) with the presets, `This`, `ToDate`, `Last`, `Next`, `Previous`, `Create`/`TryCreate`, `Shift` by whole periods, `ShiftYears`, `Resolve(in CalendarNow)`; `PeriodUnit` (with `BusinessDay`); `ResolvedPeriod` (days, instants, `ValidUntil`); text with `@` shifts, JSON mirroring it (shape: keys `this`, `last`, `next`, `previous`, `toDate`, `shift`, `shiftYears`; words `today`, `yesterday`, `tomorrow`), `FilterSpec` `Rule`, hash (tag 7); names in `FilterJsonNames`; tests `Filters/PeriodTests.cs`, nine golden cases (lines added, none changed); 03 §2, §6, 05 §4, 06 §3 updated Step 5: core `Aging` (`Aging.cs`, `.Text.cs`, `.Spec.cs`, `AgingJsonConverter.cs`): edges in calendar days, `AgingDirection` (`Past`, `Future`), a band mask and the empties bit; `Standard`, `Bands`, `OlderThan`, `TryCreate`, `Select`, `MaxEdges` (31); `Resolve(in CalendarNow)` → `ResolvedDays` (`Days` as `RangeSet<DateOnly>`, `ValidUntil`); text, UTF-8, JSON (shape keys `olderThan`, `aging`), `FilterSpec` `Rule`, hash (tag 8); seven names in `FilterJsonNames`; tests `Filters/AgingTests.cs`, six golden cases (lines added, none changed); 03 §3, §6, 05 §4 updated
- Commits: step 1 YFex c35fb12; step 2 YFex aa13515; step 3 YFex 0e37f73; step 4 YFex 3f679ad; step 5 YFex 31828b4
- Decisions: user 2026-12-08: ⚑FL99 (option 1), ⚑FL101 changed (names declared once), ⚑FL104/⚑UN19, ⚑UN18; step 1 names as listed Step 2, user 2026-12-08: ⚑FL102, ⚑FL105 (→ jobs ⚑J72); the step's names as listed, `WeekdaySet` moved from step 6 into step 2 Step 3, user 2026-12-08: ⚑FL106, ⚑FL107 (gaps found in this step); the step's names and choices as listed Step 4, user 2026-12-08: ⚑FL108, ⚑FL109, ⚑FL110, ⚑FL111 (gaps found in this step); the step's names and choices as listed Step 5, user 2026-12-08: ⚑FL112, ⚑FL113, ⚑FL114 (gaps found in this step); the step's names and choices as listed
- Deviations: `FilterKeyClassifier` dropped: the union generator writes each union's classifier from the cases' shapes (07 named it); `IFilterUnion` names no classifier; an object no key decides goes to the first case that reads objects, so that case's converter reports the problem (`FilterJsonException`), while a JSON kind no case reads is a `JsonException` from the classifier; `EmptyMatch` declares no shape (not a union case today) Step 2: `WeekdaySet` reads only the object JSON of 03 §4 (no bare array: `ValueSet` owns that in a union); `Count` and an `Enumerator` are public names beyond the list; a jump's first instant is rounded to a whole second (Windows zone data) Step 3: 02 §5 said inverted bands are normalized: refused (⚑FL107); `GetEnumerator` (the span's, needed by the collection builder) is a public name beyond the list; a one-band set with empties writes `Rule` with the set's text, so ends with `,` or `!` read back; bare and fixed money bands in one text are `IncomparableEnds` (⚑FL106), not the bare band taking the other's currency Step 4: 03 §2's `bool ToDate` is `IsToDate` (the static `ToDate(unit)` takes the name); `YearOffset`, `AcceptsEmpty`, `OrEmpty`/`WithoutEmpty`, `This`, `ToDate`, `Create`/`TryCreate`, `MaxYears` and `ThisQuarter`/`ThisYear`/`LastYear` are public names beyond 03 §2's sketch (listed and approved); 06 §3 said `Shift` moves by its unit: by whole periods (⚑FL109); `ResolvedPeriod` has get-only properties and an internal constructor, not a positional record; no resolution leaves `ValidUntil` later than the next midnight, also for month periods Step 5: 03 §3's `Resolve(in CalendarContext)` returning `RangeSet<DateOnly>` is `Resolve(in CalendarNow)` returning `ResolvedDays` (⚑FL99, ⚑FL112; 03 §6's `DateFilter.Resolve` text follows); `TryCreate`, `MaxEdges`, `Direction`, `Edges`, `BandCount`, `IsSelected`, `AcceptsEmpty`, `OrEmpty`/`WithoutEmpty` are names beyond the sketch (listed and approved); no `NewerThan`/`Between`; no band labels or bucketing (FL-P5, FL-P7)
- Gotchas: the JSON golden files are unchanged: `JsonEncodedText` names write as the literals did Step 2: Windows puts São Paulo's 2018 DST start at 23:59:59.999 local; the `ValueSet<DayOfWeek>` term of all seven days is `In`, so `WeekdaySet` writes `All`/`Nothing` itself Step 3: xUnit compares an `ImmutableArray` as a struct, not element by element; the new term kind made `EmptyMatchTests`' exhaustive switch warn CS8509 (arm added); the JSON reader looks for `anyOf`/`not` on a copy of the `Utf8JsonReader` before choosing the band reader (a converter gets the whole value buffered) Step 4: `ShiftYears` on a month-based unit folds into the offset, so `this-month@-1y` writes back as `this-month@-12`; one `AddMonths` from today (not years then months) keeps the to-date cut equal for both spellings; the old last line of the JSON golden file gains a comma when lines follow it; an unknown unit reached a non-exhaustive switch while building the error message (caught by a test) Step 5: span parameters read beside a `ref Utf8JsonReader` need `scoped` (CS8350); the JSON golden file's old last line gains a comma again
- Tests: YFex.Tests 892/892 (FilterUnionTests 36: every case read by reflection and through GeneratedUnions, round trips, escaped keys, 0 B construction and switch, a contextual filter resolved through the interface); YFex.Unions.Generator.Tests 81/81; Filters and Unions AOT smokes publish win-x64 0 warnings, ok; core Release build 0 warnings Step 2: YFex.Tests 945/945 (WeekdaySetTests: the laws over all 256 values, text, UTF-8, JSON and spec round trips, XXH64 of the captured hash bytes, 0 B matching, a union with a range; CalendarContextTests in the time log); generator 81/81; Filters and Unions AOT smokes ok; core Release 0 warnings Step 3: YFex.Tests 1023/1023 (RangeSetTests 78: 48 int band sets checked value by value over -2..12; equality ⇔ same meaning and hash; idempotence, `a & !a`, `a | !a`, `!!a`, De Morgan, commutativity, associativity and distributivity over 16³, `Covers ⇔ a & b == b`; merging incl. touching `double` ends; text, UTF-8, JSON and spec round trips; problems with the JSON path; escapes; terms; Money partitions; hash layout against XXH64 of the captured bytes; 0 B `Matches` for int and Money; a union with a range and a set); Filters AOT smoke win-x64 0 warnings, ok; core Release 0 warnings Step 4: YFex.Tests 1166/1166 (PeriodTests 153: 29 periods resolved on one day; every `DatePeriod` member against the grid's formula on every day of 2026–2028; shifted whole periods tile the calendar; week start Sunday/Monday; fiscal year from April; to-date alignment incl. 29 February; business days with a holiday and on a Saturday; São Paulo's skipped midnight, Lisbon's 25-hour day and month, Adelaide and Lord Howe half hours; `ValidUntil` at midnight in the zone; 34 forms through text, UTF-8, JSON and spec; other spellings; problems with the JSON path; hash layout against XXH64 of the captured bytes; 0 B matching of a resolved period; a union with a range of days); Filters AOT smoke win-x64 0 warnings, ok; core Release 0 warnings Step 5: YFex.Tests 1281/1281 (AgingTests 115: 14 agings checked date by date against the age, ±120 days around every day of 2024–2028; bands partition the dates and every selection resolves to the union of its bands, its complement to the rest, on month ends and leap days; the place's today in São Paulo, Lisbon and Adelaide; `ValidUntil` at midnight and on DST days in São Paulo 2018, Lisbon and Adelaide; the ends of `DateOnly`; 15 forms through text, UTF-8, JSON and spec; other spellings; problems with the JSON path; hash layout against XXH64 of the captured bytes; 0 B matching of a resolved aging; a union with a range and a period); Filters AOT smoke win-x64 0 warnings, ok; core Release 0 warnings
- Not verified: filter unions under Native AOT (step 8); `NoFilter` hash and text parsing (step 7, with the union's hash) Step 2: zone data on Linux and macOS; `WeekdaySet` and `CalendarContext` under Native AOT (step 8) Step 3: `RangeSet<T>` under Native AOT (not in the smoke yet, step 8); the Unions AOT smoke and generator tests (no generator change); callers outside core not rebuilt (`FilterTerm` gained `AnyOf`; no switch over it outside core) Step 4: `Period` under Native AOT (not in the smoke yet, step 8); zone data on Linux and macOS; a guarding resolution with a trusted clock (only `CalendarNow`'s constructor used; `TryForGuard` is step 2's); callers outside core not rebuilt (no change to an existing public type) Step 5: `Aging` under Native AOT (not in the smoke yet, step 8); zone data on Linux and macOS; callers outside core not rebuilt (no change to an existing public type)
- Next: step 6 (`TimeWindow`)

## 2026-12-08 · docs · decided

- Decisions: user decided ⚑FL99, ⚑FL104; changed ⚑FL101 (as recommended, with every key and word declared once Localization-style: [Unio…)

## 2026-12-07 · ⚑FL101 · built

- Built: spike (scratchpad, not kept): a union classifier generic over the cases (`[JsonUnion(TypeClassifier =
  typeof(ShapeClassifier<NoCase, Range, Period, Aging>))]` on a generated union) reads each case's static abstract
  shape (keys, fixed words, kind of the bare value): `"today"` and `{ "this": … }` read as the period, `"2026-01-05"`
  and `{ ">=": … }` as the range, `null` and a missing property as the default case, an unknown key is refused; two
  cases that both read a bare string are refused when the union's JSON is first built
- Decisions: none; ⚑FL101 re-recommended: the union generator writes the classifier from shapes the cases declare
- Tests: Release under JIT and Native AOT publish win-x64 with reflection JSON off: 0 warnings, all checks pass
- Not verified: a union generator that closes an open generic classifier or writes the table (both need unions
  work); compile-time clash detection

## 2026-12-07 · docs · decided

- Decisions: user decided ⚑FL100, ⚑FL103

## 2026-12-07 · FL-P1 · built

- Built: step 7, acceptance: `FilterMatching.Matches(T?)` for nullable struct fields (05 §3.1); `RawValueConvert.FromDecimal(decimal, RawType, string? unit)` (⚑FL92); golden files `src/YFex.Tests/Filters/Golden/filters-v1.txt` (compact text + StableHash64, 59 cases) and `filters-v1.json`, rewritten only with `YFEX_UPDATE_GOLDEN=1`; `DesignExampleTests` (the FL-P1 examples of 01 §2.1, §2.2, §4, §5, §5.1, §6, §9); AOT smoke `src/YFex.Filters.AotSmoke`; benchmark project `benchmark/YFex.Benchmarks` (built, not run, ⚑FL98); `MoneyJsonConverter` reads every decimal place (⚑FL96); enum values of a `ValueSet` are codes in JSON (⚑FL97); requests ⚑FL92 (Rules, in validation README) and ⚑FL93 (Cqrs, in cqrs-internals)
- Commits: step 7 YFex b70b1aa
- Decisions: user 2026-12-07: ⚑FL92–FL97 as recommended (gaps found in this step); ⚑FL98 deferred: the speed gate runs at the end of the design (the user, relayed by the phase session); `Matches(T?)` in core `FilterMatching`, struct fields only (text has `TextMatch.Matches(string?)`); the 01 examples compile as a test class because RoslynMcp was not connected; the 01 examples that must not compile were checked once in a scratch project: CS0029 (`100m` to `ValueRange<Money>`, a tuple, `1..5`, a filter to `int`), CS0619 (string range), CS0311 (`ValueRange<string>`), CS0315 (enum range), CS0019 (`<` on ranges), CS0266 (the lifted `T? & T?` gives `T?`, ⚑FL90)
- Deviations: `!ValueSet.In(x)` is `NotIn(x).OrEmpty()` (⚑FL83), not `NotIn(x)`; 01 §6 `Around` used a tuple (⚑FL8) and `HasBothEnds`, 01 §7 `Limits &`/`ToRange()`, 01 §9 `AtLeast(10)` for a `Percentual`: 01, 02 §2, 05 §3.1, §4 and 09 §1 updated
- Gotchas: a field-currency range writes its ends without a currency (`{">=":100,"fieldPartition":true}`, ⚑FL81); a `Money` built by `new Money(decimal)` is rounded when made, so ⚑FL96 changes only exact amounts (filter ends, wire text)
- Tests: core YFex.Tests Release 856/856 (+15: 5 `FilterGoldenTests`, 10 `DesignExampleTests`; `ValueSetTests` enum JSON now codes); existing golden hashes unchanged, hash format version 1; AOT smoke win-x64: 0 warnings, exe of the build, prints ok (matching, [EnumCode] codes and terms, text, UTF-8, JSON through a source-generated context, refused JSON with problem and path, missing end type, hashes equal to the golden file, FilterSpec, Where, Matches(T?), FromDecimal with a unit); YFex.Search 56/56; YFex.Logging 82/82; YFex.Rules 267/267; YFex.Avalonia.Tests 1692/1693 (288 opt-in stress skipped): `ChatComposerTests.Shift_Enter_adds_a_line_and_Enter_sends_the_draft_with_its_spans` failed while three other suites ran beside it and passes alone (its class 23/23); it uses no filter type
- Not verified: the `Matches` speed gate (⚑FL98, deferred to the end of the design; 0 B is proven by the allocation tests); linux-x64 AOT; Rules carrying the unit (⚑FL92 request); a boundary that catches `FilterJsonException` (⚑FL93, FL-P4); the gallery driven by the probe and StressKit (step 1, to FL-P8); SQL of the folds (FL-P3, ⚑FL84); YFex.Payment does not build (its own missing types)
- Next: FL-P2 (needs ⚑T17, ⚑T18); FL-P3 and FL-P4 can start

## 2026-12-07 · docs · decided

- Decisions: user decided ⚑FL77, ⚑FL78, ⚑FL80, ⚑FL81, ⚑FL82, ⚑FL83, ⚑FL84, ⚑FL86–FL89, ⚑FL85, ⚑FL90, ⚑FL91, ⚑FL92–FL95, ⚑FL96, ⚑FL97; changed ⚑FL79 (money text with no currency means the field's currency: such a range compares a…); deferred ⚑FL98

## 2026-12-07 · FL-P1 · building

- Built: step 6b (the entry below holds steps 1–6a and is at the 12 KB section limit): `RawValue.Typed(RawType, decimal, string? unit)` and `RawValue.Unit`, seen by equality, hash (appended only when set), compare; `Money.ToRaw` with its currency (⚑FL86); `Money` wire text, format `W` (`USD 100.00`), read by `Money.TryParse`; `IPartitionedComparable<T>.TryFormatInvariant`/`TryParseInvariant` (⚑FL87); range text, JSON `"fieldPartition"`, `FilterSpec` and set values with the currency or the field's; set raw values ordered by unit first; core `LogWriter.WriteRaw` writes a decimal with a unit as text (⚑FL91)
- Commits: step 6b YFex 2a2b611
- Decisions: user 2026-12-07: ⚑FL91 (text entry); the wire text and filter amounts keep every decimal place (`BRL 5.899`), a bare `Money.Parse` still rounds to cents
- Deviations: `TryParseInvariant` is an instance member called on `default(T)`, not static (`ValueRange<T>` cannot name the interface as a constraint, 09 §3); ⚑FL86 said the log writer and reader carry the unit: not buildable without a format change (raw entries take their length from the kind), so ⚑FL91; 01 §6, 02 §1–2, 05 §2.4, §4 updated
- Gotchas: `Money.Parse("5.899")` without a culture reads pt-BR (5899), unchanged; a USD `Money` logged before this step threw from `ToRaw`
- Tests: core YFex.Tests Release 841/841 (18 `MoneyFilterTests`: wire text, raw unit, range text with and without currency, `fieldPartition` JSON, `FilterSpec` from the grid, golden USD hash against XXH64, sets in several currencies, decimal places, `Where`; `LogWriterTests` +1), existing goldens unchanged (no `FormatVersion` change); 0 warnings; Rules 267, Validation 127, Expressions 27, Logging 82, Audit 34, Fiscal 29, Messaging tests 357 (+2 skipped) pass; YFex.Payment does not build (its own missing types)
- Not verified: AOT smoke (step 7); YFex.Logging's portable reader with a text money field; Rules arithmetic on a USD raw value (computes in decimal, `FromDecimal` returns BRL)
- Next: FL-P1 step 7

## 2026-12-07 · FL-P1 · building

- Built: step 1 of FL-P1 (⚑FL18): `TextFolding`, `TextMatcher`, `MatchRange` in core `YFex.Text` (`src/YFex/Text`); new `TextFolding.FoldKeepingPositions(ReadOnlySpan<char>, Span<char>)` and `TextMatcher.Matches(tokens, candidateFolded)`, both 0 B; removed from YFex.Localization (with Localization's span `TextMatch`), Search's `MatchRange` and `TextNormalization.Fold`/`Tokenize`; callers moved in YFex.Search, YFex.Domain (`CodeTable`), YFex.UI (`SuggestionEngine`, `YSearchHighlight`, `YPalette`, gallery); the UI test `Find_reaches_text_with_emoji` runs again. Step 2: core `YFex.Filters` (`src/YFex/Filters`): `IFilter<TValue>`, `IFilter<TSelf, TValue>` (⚑FL2), `FilterTerm` as a `closed record` with `All` and `Nothing` (05 §1), `FilterProblem`, `EmptyMatch` with `Filter.Empty`/`Filter.NotEmpty` (algebra, text, UTF-8, JSON, hash, log, terms; 02 §4), the internal hash header (format version 1, type tag); core builds with CS8509 and CS8655 as errors (⚑FL3) Step 3: `ValueRange<T>` (`src/YFex/Filters/ValueRange.cs`, `.Text.cs`, `ValueRangeJsonConverter.cs`): ends open/included/excluded, empties bit, field partition; factories `Exactly`/`AtLeast`/`Above`/`AtMost`/`Below`/`Between`/`From().Until/To`, `TryCreate` with `RangeEnd<T>`, `[Obsolete(error: true)]` string overloads (⚑FL14); `Matches` in the threshold form (09 §3); `&`, `Covers`, `Canonical` (integers and `DateOnly` neighbours), `IsExactly`, `TryGetLimits`, `Check`; conversions from `T`, `Limits<T>`, `EmptyMatch`, `ValidityPeriod` and explicit to `Limits<T>`; text and UTF-8 (02 §1), JSON (05 §4), log value, term `FilterTerm.Range`, hash (type tag 2); core `IPartitionedComparable<T>` (`CanCompare`, `CompareIgnoringPartition`, `WithPartitionOf`) on `Money`; `RawValueConvert` reads and writes `DateTimeOffset` as its UTC `DateTime`; `FilterTermUnavailableException` Step 4: `ValueSet<T>` (`src/YFex/Filters/ValueSet.cs`, `.Text.cs`, `ValueSetJsonConverter.cs`, `SetValue.cs`): in / not in with the empties bit, `T : notnull`; distinct values, sorted when ordered, enum mask 0..63, scan up to 16 then binary search or `FrozenSet`; factories `In`/`NotIn`/`Create`, `MaxValues` (1 000), `OrEmpty`/`WithoutEmpty`/`Check`; closed `&`, `|`, `!` (⚑FL83), exact `Covers`; conversions from `T`, `T[]`, `EmptyMatch`, collection expressions; values' text and raw form per `T` (⚑FL82: BCL, `[EnumCode]`, `IRawValue<T>`); text and UTF-8, JSON, log value, term `FilterTerm.In`, hash (type tag 3); `OptionSet.ToValueSet<T>()` Step 5: `TextMatch` (`TextMatch.cs`, `.Text.cs`, `TextMatchJsonConverter.cs`), `TextMatchMode`, `TextFold`: five modes, three folds, negation, empties bit; `Contains`/`StartsWith`/`EndsWith`/`EqualTo`/`Words`/`Create`, `MaxLength`, `OrEmpty`/`WithoutEmpty`/`Check`; `Matches` (string and span) 0 B; `!`, `TryIntersect`, `Covers`, `Canonical`; from `string` and `EmptyMatch`; text, UTF-8, JSON, log, term `FilterTerm.Text`, hash (tag 4); `FilterProblem.TextTooLong`; `FoldChar` built from `Fold`; internal `TextFolding.FoldForMatching` Step 6a: `FilterJsonException` (⚑FL85), `FilterProblem.NotSupported`, one empties JSON (⚑FL89), unescaped keys; `IFilter` gains `TryParse(…, out FilterProblem)`, `ToFilterSpec`, `TryFromFilterSpec` (⚑FL88); `FilterOperator.Rule`; `FilterEnumerable.Where` (05 §3.1)
- Commits: step 1 YFex c500896, YFex.Localization 6930f51, YFex.Search 766550b, YFex.Domain 243c97a, YFex.UI 5f9ef02, step 2 YFex 27ebbf4, step 3 YFex 27b7a24, step 4 YFex b5217ae, step 5 YFex b394a9b, step 6a YFex bbe1e9e
- Decisions: user 2026-12-07: fold decomposes before lowercasing (İ, 09 §2); `ø ł đ ħ ı` fold to one letter, `ß æ œ` and ligatures stay (02 §3); surrogates stay (⚑LZ71 as recommended); no compatibility shims left in Localization or Search. Step 2: `EmptyMatch` is not an `IFilter<TSelf, TValue>` (no value type) and has `Matches(bool hasValue)`; no `EmptyMatch` term kind, the empties bit on `All`/`Nothing` covers it; `TextTooShort` stays out of core (a Validation cost guard); `IContextualFilter`, `NoFilter`, `IFilterUnion`, `FilterKeyClassifier` move to FL-P2 (07) Step 3, user 2026-12-07: ⚑FL77 (constraint), ⚑FL78 (raw forms, the exception), ⚑FL79 changed (no currency = the field's currency), ⚑FL80 (field partition bit, spelling in step 6), ⚑FL81 (`WithPartitionOf`, field ends stored in `default(T)`'s partition); `.AtMost`/`.Below` throw when the range already has a high end; `TryCreate` takes `RangeEnd<T>`; rule 00-start-here §3: a gap found while building becomes an open ⚑ row first Step 4, user 2026-12-07: ⚑FL82, ⚑FL83 as recommended; `[]` is no filter while `In()` and an empty `T[]` allow nothing; a `null` `T[]` is no filter; values are never empty fields (`null`, `""`, an empty value object throw); `string` is ordinal and exact; `IsNegated` is true for no filter; no `IEnumerable<T>` factory (`In("a")` would bind `In<char>`); `FilterTerm.In` holds an `ImmutableArray<RawValue>` with element-wise equality; `ToOptionSet` waits for a caller Step 5, user 2026-12-07, as recommended: trimmed text, none is no filter; `EqualTo` (a static `Equals(string)` collides with instance `Equals`); `Matches(null or "")` = `AcceptsEmpty`; `!` flips the empties bit, text `!x` and JSON `"not"` do not; equality, hash and term by meaning, `Text` as typed; no `&`, `|`; `:case` = ignore case; ⚑FL84 added open for FL-P3 Step 6, user 2026-12-07: ⚑FL84–FL90 as recommended, the step's names as listed; split 6a (filters), 6b (`Money`)
- Deviations: 02 §3 and 07 said type forwards: a forward cannot change a namespace, so the move is plain and callers change their `using`; Search, Search.Capabilities, Lookups.Public and YFex.UI now reference core directly instead of through Localization. Step 2: text `nothing` and JSON `"nothing"` for `EmptyMatch.Nothing`, which 02 §4 did not spell; JSON readers still throw `JsonException` instead of reporting a `FilterProblem` with the path (05 §4): step 6 decides how, across types Step 3: no extension `&` on `Limits<T>` (⚑FL15): `range & limits` and `limits & range` compile through the implicit conversion (tested); JSON adds `"=="` with empties and `{ "nothing": true }`, which 05 §4 did not spell; `Low`/`High` throw without their end instead of returning `default`; `IsInFieldPartition` is a public name not shown before building; `var x = ValueRange.AtLeast("a")` reports CS0815 beside CS0619 (the overloads return `void`); 01 §6 and 02 §1 updated to the build Step 4: text also escapes `|`, a leading `!`, edge white space and keyword values (02 §2 named `,` and `%`); the 02 §2 and 05 §5.2 examples `!ValueSet.In(Canceled)` became `ValueSet.NotIn(Canceled)` (⚑FL83); `Create`, `MaxValues`, `Count`, `Enumerator` are public names beyond 02 §2's sketch; JSON reads `{ "in": [] }` as nothing and a bare `[]` as no filter; 01 §4–5, 02 §2, 05 §1, §2.1, §4 updated to the build Step 5: `EqualTo` for 02 §3's `Equals`; `Matches` takes a span and answers for empties; text `*x*` and `%XX` escapes, JSON `"empty"` beside `"not"`; `TryIntersect` wider than 05 §2.1 said (words from two contains, nothing from differing starts/ends, equals with a same-fold test); `Covers` crosses folds; `FoldChar` changed for characters `Fold` composes (Hangul, Sinhala U+0DDD); 02 §3, 05 §1, §2.1, §4 updated Step 6a: `Where` refuses an `IQueryable` (not listed); a field-currency range maps to `Rule` until 6b; 01 §5, 02 §4, 05 §3.1, §4, §6.1, 07 updated
- Gotchas: the namespace `YFex.Text` hides a `using static` member named `Text` inside any `YFex.*` namespace (CS0118): the gallery's `NotificationCenterPageViewModel` now calls `GalleryLanguage.Text`; a workspace scan found no other case Step 3: tier-0 code boxes the `IPartitionedComparable` casts, so the allocation test retries in rounds with a pause until the optimized code is installed (as `PhoneRegionTests` does); a `DateTimeOffset` passed to `RawValueConvert` used to give `RawValue.None` and now gives its UTC instant: message arguments, rule parameters and violation arguments now carry it (YFex.Logging writes `DateTimeOffset` before the raw path, unchanged) Step 4: core's `EnumCache<TEnum>` needs `where TEnum : Enum`, which an unconstrained `T` cannot name, so `EnumCodes<T>` reads `[EnumCode]` with `typeof(T).GetField` and suppresses IL2090 (enum fields are never trimmed); a sealed record's own `Equals(In?)` replaces the synthesized one, so `FilterTerm.In` compares `AcceptsEmpty` itself; `Money` sets are unordered (its `CompareTo` throws across currencies) Step 5: `FoldChar` and `Fold` threw on the U+FF00 page (`Normalize` refuses U+FFFE/U+FFFF); `FoldKeepingPositions` keeps combining marks, so decomposed text matched the SQL folded column but not memory until `FoldForMatching`; `Encoding.UTF8.TryGetChars` turns invalid UTF-8 into U+FFFD, `Utf8.ToUtf16(…, replaceInvalidSequences: false)` refuses it Step 6a: a file-based `dotnet run` probe needs `PublishAot=false` for reflection JSON
- Tests: core YFex.Tests 431/431 (29 text); Localization 55/55 + generator 33/33, Release 0 warnings, AOT smoke OK; Search 56/56; Lookups.Public 7/7; YFex.Avalonia.Tests 1693/1693 (288 opt-in stress skipped). Step 2: core YFex.Tests Release 462/462 (31 `EmptyMatchTests`: algebra laws over every pair, text and UTF-8 round trips, JSON with null and a missing property, golden hashes checked against XXH64 of the header bytes, 0 B `Matches`); core Release build 0 warnings Step 3: core YFex.Tests Release 539/539 (77 `ValueRangeTests`: every end shape at its ends, algebra laws and `Covers ⇔ a & b == b` over 18 int ranges with brute-force matching, Money partitions and the field currency, `Limits`/`ValidityPeriod` relations, text, UTF-8 and JSON round trips, problems reported, terms, golden hashes checked against XXH64 of the captured bytes, 0 B `Matches` for int, Money and field-currency Money); core Release build 0 warnings Step 4: core YFex.Tests Release 611/611 (72 `ValueSetTests`: in / not in over int, string, enums by mask and by list, unordered Money through a lookup; algebra laws over 15 int sets with brute-force matching (commutative, associative, distributive, De Morgan, `!!a`, `a & !a`, `a | !a`), `Covers ⇔ a & b == b`, text, UTF-8 and JSON round trips, escapes, problems and the 1 000 limit, enum codes, terms, values without a raw form, `OptionSet` bridge, golden hashes checked against XXH64 of the captured bytes, 0 B `Matches`); core Release build 0 warnings Step 5: core YFex.Tests Release 738/738 (124 `TextMatchTests`: modes against accents, İ, ø, ß, emoji, Hangul, decomposed text, empties; brute force over 41 filters × 46 texts: complement, canonical, intersections, `Covers` soundness; round trips, escapes, problems, terms, golden hashes against XXH64 of captured bytes, log, 0 B `Matches`; `FoldChar` = `Fold` on every character); Release build 0 warnings Step 6a: core YFex.Tests Release 823/823 (79 `FilterConsistencyTests`: round trips of the four types, refused JSON with problem and path, `FilterSpec` per type and grid specs, `Where`); 0 warnings; YFex.Avalonia builds
- Not verified: the gallery driven by the probe (the change renames types; the emoji find test covers the behaviour); StressKit runs; AOT smoke of the filter types (step 7) Step 3: AOT smoke and the 10 % speed gate of `Matches` (step 7); field-currency text and JSON (step 6, ⚑FL80); callers outside core were not rebuilt (`FilterTerm` gained a case only in core and tests; `Money` and `RawValueConvert` changes are additive) Step 4: AOT smoke of `ValueSet<T>` and of the `[EnumCode]` read under Native AOT (step 7); callers outside core were not rebuilt (`FilterTerm` gained a case only in core and tests; `OptionSet` gained a method) Step 5: AOT smoke (step 7); YFex.UI and Search tests after the `FoldChar` change; SQL of the folds (FL-P3, ⚑FL84) Step 6a: YFex.UI tests; no boundary catches `FilterJsonException` yet
- Next: FL-P1 step 6b (⚑FL86, ⚑FL87), then step 7; `Matches(T?)` (05 §3.1) not built

## 2026-12-06 · docs · decided

- Decisions: user decided ⚑FL25, ⚑FL36, ⚑FL44, ⚑FL48, ⚑FL49, ⚑FL53, ⚑FL56, ⚑FL57, ⚑FL60–FL64, ⚑FL67, ⚑FL68, ⚑FL73, ⚑FL74, ⚑FL47, ⚑FL51, ⚑FL54, ⚑FL58, ⚑FL66, ⚑FL43, ⚑FL55, ⚑FL75; changed ⚑FL50 (ToExpression/TryFromExpression in YFex.Expressions (no 'Expr' abbreviation in n…), ⚑FL59 (filters on fields the caller sees masked are refused (presence allowed), ⚑FL24 (generic TopN<TRow> holding a typed FieldPath<TRow> (field symbol from ⚑FL73), c…), ⚑FL52 (generated facet queries (own parameter cleared, group count) over the filtered …), ⚑FL45 (add one additive FilterOperator.Rule whose Value is the filter's compact text (…); config…); deferred ⚑FL31, ⚑FL71, ⚑FL72; rejected ⚑FL76

## 2026-12-05 · docs · decided

- Decisions: user decided ⚑FL27–FL30, ⚑FL26, ⚑FL32–FL34, ⚑FL37–FL39, ⚑FL42; changed ⚑FL35 (`TenancyFilter` (core, over `TenancyPath`: mine, mine and below, up to a rank, …); deferred ⚑FL40

## 2026-12-04 · FL-P0 · building

- Built: the three FL-P0 spikes, notes in 09 (throwaway code in `C:\Dev\YFex\_ignore\filters-p0-spikes`): AOT JSON
  with an open generic converter works (09 §1); folded `LIKE` through EF Core equals in-memory matching on SQLite,
  SQL Server and PostgreSQL once the folded column has a binary collation (09 §2); `Matches` 3–6 % over hand-written
  code with thresholds, 0 B (09 §3). FL-P0 stays open for the decisions; 09 §4 lists what the spikes add to them.
- Deviations: EF Core 11.0.0 instead of YFex.Data's pinned 11.0.0-preview.4; a `SpikeMoney` stand-in instead of core
  `Money` in the benchmark (core `Money` has no `IPartitionedComparable` yet); a copy of `TextFolding.Fold` instead of a
  reference to YFex.Localization.
- Gotchas: `TextFolding.Fold("İstanbul")` is `"Istanbul"` (lowercases before decomposing; `FoldChar` is right); SQL
  Server's default collation and SQLite's `LIKE` compare more loosely than ordinal matching; a source-generated JSON
  context that misses an end type fails only at run time; BenchmarkDotNet 0.15.8's disassembler fails on .NET 11;
  `linuxKit.bat` started from a folder holding a project runs that project (`dotnet run file.cs` picks the project);
  a container started by `linuxKit run` stops when the command ends.
- Tests: spike 1 AOT publish win-x64 0 warnings, round trips equal; spike 2 20 cases × 2 forms on 3 engines, all equal
  with binary collation (SQL Server 8 differ and SQLite 1 differs without it); spike 3 two BenchmarkDotNet runs, 12
  benchmarks each.
- Not verified: Oracle (07 §1 lists it for FL-P3); `varchar` columns with `_BIN2_UTF8`; machine code of `Matches`.
- Next: FL-P0 decisions (09 §4 first)

## 2026-12-04 · docs · changed

- Built: 03 §6.1 follows unions ⚑UN14: `IFilterUnion` names `FilterKeyClassifier` with core's `[UnionJsonClassifier]`,
  the union generator writes `[JsonUnion]` and uses the classifier in `GeneratedUnions`, and `YFex.Filters.Generator`
  writes no `[JsonUnion]`
- Decisions: followed unions ⚑UN14

## 2026-12-04 · ⚑FL70 · built

- Built: the user chose generated unions for the whole ecosystem (⚑FL70: core markers `IUnionCases<…>`,
  `IUnionCasesWithDefault<D, …>`, `YFex.Unions.Generator` in the YFex repo) and decided ⚑FL11 on top of it. Rules for
  telling generated unions from C# unions written in the yfex-csharp skill (§ Generated unions) and all-projects.
- Decisions: ⚑FL11, ⚑FL70
- Tests: System.Text.Json 11 with a hand-written union of the generated shape, reflection and source-generated context,
  and Native AOT (`dotnet publish -r win-x64`, 0 trim/AOT warnings): every `IUnion` serializes with no code; a default
  case is written `{}` and does not read back unless it writes `null` and a classifier maps `null` to it; a case type with
  its own converter makes the built-in classifier ambiguous (SYSLIB1227); `WhenWritingDefault` omits unset properties.

## 2026-12-04 · ⚑FL12 · built

- Built: the user decided ⚑FL12 (`FilterTerm`, the SQL builder's verb `Filter`) and ⚑FL69 (name types, `NameMatch`).
- Decisions: ⚑FL12, ⚑FL69

## 2026-12-04 · ⚑FL15 · built

- Built: ⚑FL15 decided: core `Bounds<T>` renamed `Limits<T>` in code (`YFex/src/YFex/Values/Limits.cs`,
  `LimitsExtensions`, its test, YFex.Rules `RuleParameter<T>.Guard`) and in the filters, validation and studio designs.
  ⚑FL19 decided; ⚑FL68 (folded copies chosen by type, `ISearchableText`) and ⚑FL69 (name types, `NameMatch`) new (02 §3.2).
  ⚑FL11 re-recommended: the app declares `partial struct X : IFilterUnion<A, B>` and the generator writes the union
  (03 §6.1). ⚑FL12: the SQL builder's verb is `Filter` (05 §3.2). `CalendarContext` kept as the name at the user's
  request ("now" still passed apart).
- Decisions: ⚑FL15, ⚑FL19
- Tests: core `LimitsTests` passed (1); YFex.Rules solution built (0 errors) and its 267 tests passed. Spike with the .NET
  11.0.100 SDK: a `partial struct` whose second part adds `[Union]`, the constructors and `TryGetValue` is a working union
  with CS8509 on a missing `NoFilter` or case arm.
- Not verified: other repositories were searched for `Bounds<` (none outside core and Rules), not built.

## 2026-12-04 · ⚑FL1 · built

- Built: the user decided ⚑FL1 (types in core, repository `YFex.Filters` for the engine, generator and integrations;
  namespace `YFex.Filters` in both), ⚑FL4, ⚑FL16, ⚑FL17, ⚑FL20, ⚑FL21, ⚑FL23; ⚑FL41 changed (generator in
  `YFex.Filters.Generator`), ⚑FL65 decided with ⚑FL1. Repository `C:\Dev\YFex\YFex.Filters` created like YFex.Actors
  (`filters.slnx`, `YFex.Filters`, `YFex.Filters.Generator`, two test projects, empty), infrastructure map row added.
  ⚑FL11 re-recommended: core generic `FilterUnion<…>` with a `NoFilter` case, named by an alias (03 §6.1); the union
  case type renamed `NoFilter`. ⚑FL26: `CalendarContext` renamed `LocalCalendar` without "now", calendars proposed to
  YFex.Time as ⚑T18 (time 04).
- Decisions: ⚑FL1, ⚑FL4, ⚑FL16, ⚑FL17, ⚑FL20, ⚑FL21, ⚑FL23, ⚑FL41, ⚑FL65
- Tests: `dotnet build filters.slnx -c Release`: 0 warnings, 0 errors; `dotnet test`: no tests yet. Spike with the .NET
  11.0.100 SDK: a generic `[Union]` struct `FilterUnion<T1, T2>` with a `NoFilter` case, used through a `using` alias,
  converts from each case and gives CS8509 for a missing `NoFilter` or case arm.
- Not verified: repository not committed (git initialised only).

## 2026-12-04 · docs · built

- Built: ⚑FL11 re-recommended after reading the C# 15 union docs: apps write `partial union` declarations completed by the
  generator, "no filter" is the `null` arm enforced by a YFex analyzer (03 §6.1), against the generated
  `[FilterUnion<…>]` with an `Unrestricted` case; accepting it amends ⚑FL3's union clause. ⚑FL4/⚑FL23: `Filter.Empty` /
  `Filter.NotEmpty` without a generic argument, `Presence` renamed `EmptyMatch` (01 §9, 02 §4). The yfex-csharp skill's
  union section corrected and extended (null arm, `partial union`, generated members, case rules, `[JsonUnion]` classifier).
- Tests: spike with the .NET 11.0.100 SDK: a `partial union` with a second part holding methods and a conversion operator
  compiles; a union declaration generates only constructors and `Value`; a nullable case gives CS8655 without `null =>`;
  `Filter.NotEmpty` converts target-typed into `ValueRange<T>`; System.Text.Json exposes `JsonUnionAttribute.TypeClassifier`.

## 2026-12-03 · docs · built

- Built: the user decided ⚑FL3 (with per-parameter defaults, 01 §5.1), ⚑FL5–FL7, ⚑FL9, ⚑FL10, ⚑FL13, ⚑FL14 (with a
  compile-time guard), and changed ⚑FL8: no tuples anywhere, recorded as an ecosystem rule in all-projects § Types. New:
  ⚑FL65 the `YFex.Filtering` engine and ⚑FL66 its State integration (08), ⚑FL67 `TextPattern` for regular expressions
  (02 §3.1), phase FL-P10. The user asked for explanations of ⚑FL4, ⚑FL11, ⚑FL12 before deciding them.
- Decisions: ⚑FL3, ⚑FL5, ⚑FL6, ⚑FL7, ⚑FL8, ⚑FL9, ⚑FL10, ⚑FL13, ⚑FL14
- Tests: spike with the .NET 11.0.100 SDK: an `init` property initializer survives `new()` and JSON without the property;
  an `[Obsolete(error: true)]` `AtLeast(string)` overload beside the generic factory gives CS0619 with its message.

## 2026-12-03 · ⚑FL18 · built

- Built: ⚑FL18 decided by the user: one matcher for filters, search, suggestions and the grid; `TextFolding`, `TextMatcher`,
  `MatchRange` to core, duplicates removed (02 §3). Found while checking YFex.Search: the algorithm is Localization's
  `TextMatcher`, Search only wraps it; Localization's span type was also named `TextMatch`.

## 2026-12-03 · ⚑FL41 · built

- Built: ⚑FL41 re-recommended: row type inferred from row-list query results, marker only otherwise, generator in YFex.Validation
  (04 §6.1). ⚑FL3 gained the query-builder comparison and the warnings-as-errors rule (01 §5.1). The yfex-csharp skill's
  union trap corrected (empty default needs no `null` arm, a case type can be the default, cases are the one-parameter
  constructors).
- Tests: query-builder spike with the .NET 11.0.100 SDK over `IQueryable`, a case added after the builder was written; core
  builds with 0 warnings.

## 2026-12-03 · docs · built

- Built: the user answered ⚑FL2 (decided) and asked for an evaluation of ⚑FL1 and a cleaner "no filter" for ⚑FL3.
  ⚑FL1 keeps core, with the library-or-core evaluation in 00 §1.1 (Datasets has no generator; the generator is ⚑FL41).
  ⚑FL3 now recommends non-nullable parameters with `default` = `Unrestricted` and an `Unrestricted` case 0 in every filter
  union (01 §5.1); ⚑FL11 follows with generated `[FilterUnion<…>]` structs instead of C# `union` declarations (03 §6).
  ⚑FL60 gained the editor composition and styled properties of 06 §10.1, from the user's remark that filter editors
  should build on the value inputs.
- Deviations: the yfex-csharp skill says a custom union exposing `HasValue` needs a `null =>` arm or CS8655; on 11.0.100
  that holds only for a nullable union.
- Tests: union-switch spike with the .NET 11.0.100 SDK, `LangVersion` preview, in a throwaway project: a non-nullable
  union with an empty default needs no `null` arm and throws `SwitchExpressionException`; `T?` gives CS8655; an
  `Unrestricted` case 0 gives CS8509 when its arm is missing.

## 2026-12-03 · docs · built

- Built: converted to the yfex-doc-format layout. README holds the Status line, Now, Goal, Files, Phases, Ecosystem fit and
  Requests; decisions.md holds ⚑FL1–FL64 in one header, all `open`; this log holds the old README status notes. The old
  README's type catalog, "in one screen" and "Requests to Datasets" sections moved to the new part 00 (overview); its
  one-paragraph summary became the Goal. 06's handler-shape section, numbered 0, moved to 04 §10 so that 06 keeps its
  section numbers (06 §1–§11 are cited from the Datasets design). 07 got numbered sections; its phase table keeps needs and
  acceptance, the README Phases table holds the states and the order as "after" clauses.
- Deviations: the Ecosystem fit outcomes were rewritten in the fixed words ("not a fit" → `not used`, "used; lacks a feature"
  → `used, lacks <feature>` named from the Role cell, "used, no change" → `used` with "no change" in Role). The Requests
  table keeps one row per old row, with several ⚑ ids in the key cell; Owner ⚑ is ⚑T17 for YFex.Time (its migration issued
  it for ⚑FL26) and `—` elsewhere (the owners' plans recorded the requests without ids). The Localization row's Breaking
  cell reads `yes` for the namespace move the old cell described without a yes or no. The Goal's `Not:` line is assembled
  from ⚑FL39, ⚑FL42, ⚑FL63 and the old catalog's placement paragraph.

## 2026-12-03 · docs · pushed

- Commits: YFex f878792
- Next: FL-P0

## 2026-12-02 · docs · built

- Built: the design written as a proposal, design only, no code: README plus parts 01–07; decisions ⚑FL1–FL64 issued, all
  pending; phases FL-P0 … FL-P9 planned (nothing built). Prefix `⚑FL` checked unused in `C:\Dev\YFex` on 2026-12-02.
  Origin: the user's boundary review of 2026-12-01/02: queries expose typed filter parameters named after result fields,
  the parameter's type carries the operator, no attribute per parameter; the user chose `ValueRange<T>` and asked for the
  whole family, with strong usability. The parallel design [YFex.Datasets](../datasets/README.md) was written by another
  session and not edited here; what Datasets should take from this design is 00 §3. The requests to other libraries were
  recorded in each owner's plan on 2026-12-02 (pending there), except the last Requests row, which is listed here only.
- Tests: compiler facts in 01 marked (checked) were compiled with the .NET 11.0.100 SDK, `LangVersion` preview, in a
  throwaway project
