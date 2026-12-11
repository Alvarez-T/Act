# 03 — Time filters: periods, aging, time windows, changed since

Part of the [filter value types design](README.md). Recommended home: core, namespace `YFex.Filters` (⚑FL32): the types
need only the BCL (`TimeZoneInfo` with IANA ids, `DateOnly`, `TimeOnly`), and the UI, Datasets and every query must name
them. YFex.Time keeps trusted time; it supplies "now" only where a filter guards something (§1).

## 1. The calendar a relative filter needs (⚑FL26)

"This month", "last 7 days", "overdue more than 10 business days" need **now** and the place's calendar (zone, week
start, fiscal year start, work week, holidays). The calendar is core `CalendarContext` (namespace `YFex.Time`), owned by
the time design: shape, builder (`YFex.Time.Calendars`, from Tenancy scope settings, flagged fallback) and holidays in
[time 04 §3](../time/04-calendars.md), ⚑T18 (built in time T-P6, with ⚑FL102's local times); trusted "now" for
filters that guard in ⚑T17.

What filters rely on:

```csharp
// now travels apart from the calendar (⚑FL26), in the pair every time filter resolves with (⚑FL99)
ResolvedPeriod shown = Period.Last(5, PeriodUnit.BusinessDay).Resolve(CalendarNow.ForDisplay(store, time));

if (!CalendarNow.TryForGuard(store, time, TimeSpan.FromMinutes(5), out var trusted)) return Denied("no trusted time");
ResolvedPeriod allowed = Period.Last(30, PeriodUnit.Day).Resolve(trusted);
```

- Today the grid uses the machine zone and UI culture (`YDataGrid.Filters.cs`); a sale at 23:30 in São Paulo seen from
  Lisbon falls on the wrong day. Resolving in the store's `CalendarContext` fixes it.
- A period that only shows rows uses `TimeProvider` (`CalendarNow.ForDisplay`); one that **guards** (permission, cost
  guard, retention) uses the trusted now (⚑T17, `CalendarNow.TryForGuard`), which fails closed on a clock it cannot
  trust: guarding filters need YFex.Time's `AddYFexTime`.

## 2. `Period` — relative, resolved at run time (⚑FL27, ⚑FL28, ⚑FL108–FL111)

**What.** A period counted from today, stored as the rule, never as dates, so a saved view, a deep link, a scheduled report
and a subscription stay correct tomorrow. Replaces YFex.UI.Public's `DatePeriod` enum (⚑DG96), which has the same
purpose and eleven fixed members **(built: FL-P2 step 4, core `Filters/Period*.cs`, `PeriodUnit.cs`, `ResolvedPeriod.cs`)**.

One compact model covers the presets and their generalizations:

```csharp
public readonly partial struct Period : IContextualFilter<Period, CalendarNow, ResolvedPeriod>   // ⚑FL99
{
    public PeriodUnit Unit { get; }     // Day, Week, Month, Quarter, Year, FiscalYear, BusinessDay (⚑FL103)
    public int Offset { get; }          // the first unit: 0 = the current one, -1 = the previous one, +1 = the next
    public int Length { get; }          // how many units; 0 = no filter (default)
    public bool IsToDate { get; }       // the last unit is cut at today's place in it ("month to date")
    public int YearOffset { get; }      // ShiftYears on day, week and business-day units; month-based units fold it into Offset
    public bool AcceptsEmpty { get; }   // OrEmpty(), WithoutEmpty(): the empties bit of every filter, carried into both ranges

    public static Period Today, Yesterday, ThisWeek, LastWeek, ThisMonth, LastMonth, ThisQuarter, ThisYear, LastYear,
        MonthToDate, YearToDate { get; }
    public static Period This(PeriodUnit unit);                 // ToDate(unit): from the unit's start to today
    public static Period Last(int count, PeriodUnit unit);      // the current unit and count−1 before, whole (⚑FL108)
    public static Period Next(int count, PeriodUnit unit);      // the current unit and count−1 after, whole
    public static Period Previous(int count, PeriodUnit unit);  // the count complete units before the current one
    public static Period Create(PeriodUnit unit, int offset, int length, bool toDate = false);   // + TryCreate

    public ResolvedPeriod Resolve(in CalendarNow now);
    public Period Shift(int periods);            // whole periods, as a range moves by its length (⚑FL109; 06 §3)
    public Period ShiftYears(int years);         // same period last year
}

public readonly record struct ResolvedPeriod       // built only by Resolve
{
    public ValueRange<DateOnly> Days { get; }       // first..last, both included
    public ValueRange<DateTimeOffset> Instants { get; }   // [start of the first day, start of the day after the last)
    public DateTimeOffset ValidUntil { get; }       // the next midnight in the zone: caches and live lists re-resolve then
}
```

- **Units are whole** and counted from the current one (⚑FL108): on Wednesday 18 November 2026 (Monday weeks)
  `Last(30, Day)` is 20 October–18 November, `Last(3, Month)` 1 September–30 November, `Previous(3, Month)` August to
  October, `Next(15, Day)` 18 November–2 December. A window ending today is `Last(90, Day)` or a to-date form
  (`Create(Month, -2, 3, toDate: true)`: 1 September–18 November).
- **To-date stays aligned** when shifted: the cut keeps today's day, clamped to the month's end (month to date on 31 March
  shifted by −1 is 1–28 February).
- **Weeks** start on the calendar's `WeekStart`, **fiscal years** on its `FiscalYearStartMonth`; quarters are calendar
  quarters. **Business days** (⚑FL110) resolve to the span from the first to the last business day counted, the days off
  between them inside; on a day off, a period that includes today keeps its count (`Last(5, BusinessDay)` on a Saturday
  is Monday–Friday; `Next(5, …)` starts on Monday).
- **Instants** start each day at the first instant the place's clock shows it (⚑FL102): São Paulo's 4 November 2018
  starts at 01:00; Lisbon's 25 October 2026 has 25 hours; Adelaide and Lord Howe shift by half hours.
- **Limits**: offset and length within 100 years of the unit (2,500 business days), years within ±100; factories throw
  `ArgumentOutOfRangeException`, readers report `Malformed`.
- **No algebra and no `Matches`** on the rule (⚑FL99): `&`, `Covers` and matching run on the resolved ranges (05 §1).

| UI `DatePeriod` (today) | `Period` |
|---|---|
| `Today`, `Yesterday` | `Period.Today`, `Period.Yesterday` |
| `ThisWeek`, `LastWeek` | `Period.ThisWeek`, `Period.LastWeek` (week start from the calendar, not the UI culture) |
| `Last7Days`, `Last30Days` | `Period.Last(7, Day)`, `Period.Last(30, Day)` |
| `ThisMonth`, `LastMonth`, `ThisQuarter`, `ThisYear`, `LastYear` | same names |
| — | `MonthToDate`, `YearToDate`, `Previous(3, Month)`, `Next(15, Day)`, fiscal years, business days |

**Before → after.**

```csharp
// before: the view model computes dates; a saved view stores them; tomorrow it is wrong
var start = new DateOnly(today.Year, today.Month, 1);
var page = await SalesQueries.Search(new(From: start, To: start.AddMonths(1).AddDays(-1))).Send(ct);

// after: the rule travels; the server resolves it in the store's calendar
var page = await SalesQueries.Search(new() { Date = Period.ThisMonth }).Send(ct);
```

**Text** (⚑FL28, ⚑FL111). `today`, `yesterday`, `tomorrow`, `this-week`, `last-week`, `next-week`, `this-month`,
`last-month`, `month-to-date`, `last-30-days`, `previous-3-months`, `next-15-days`, `last-3-months-to-date`,
`this-fiscal-year`, `last-5-business-days`; a shift in units `this-month@-2`, in years `last-30-days@-1y`; `|empty` at the
end; `""` no filter. Case and other spellings read (`this-month@-1y` is written `this-month@-12`). **JSON** mirrors the text
(the Datasets stub's form): `"today"`, `{ "this": "month" }`, `{ "last": "month" }`, `{ "toDate": "month" }`,
`{ "last": { "days": 30 } }`, `{ "previous": { "months": 3 } }`, `{ "toDate": { "months": 3 } }`, with `"shift"`,
`"shiftYears"` and `"empty": true` beside them; its union shape: keys `this`, `last`, `next`, `previous`, `toDate`,
`shift`, `shiftYears`, words `today`, `yesterday`, `tomorrow`. **Spec**: `Rule` with the text (⚑FL45). **Hash**: type tag 7
and the rule. **Sentence**: "this month", "the last 30 days" (Localization, 05 §5).

**In memory and SQL.** Resolve once per query (or once per `ValidUntil` for live lists), then it is a `ValueRange`.
**UI.** `YPeriodPicker`: presets, *Last N [unit]*, *Custom range* (switches the union to `ValueRange<DateOnly>`, §6).
**Validation.** `filter.period.unknown` (text/JSON, `FilterProblem.Malformed`), `filter.period.too-long` (cost guard,
06 §7).

## 3. `Aging` — how old, in bands (⚑FL29, ⚑FL112–FL114)

**What.** Age of a date relative to today, in day bands: receivables (current, 1–30, 31–60, 61–90, over 90 days overdue),
stock age, ticket age, "due in 1–7 days". A filter ("over 90 days"); the edges are also a bucket definition ("group by
aging band", 06 §2) once FL-P7 builds buckets **(built: FL-P2 step 5, core `Filters/Aging*.cs`, `AgingDirection.cs`,
`ResolvedDays.cs`)**.

```csharp
public readonly partial struct Aging : IContextualFilter<Aging, CalendarNow, ResolvedDays>   // ⚑FL99
{
    public const int MaxEdges = 31;                               // 32 bands
    public static Aging Standard { get; }                         // edges 0, 30, 60, 90 days, past, every band
    public static Aging Bands(AgingDirection direction, params ReadOnlySpan<int> edgesInDays);   // every band
    public static Aging OlderThan(int days);                      // Bands(Past, days).Select(1): before today − days
    public static bool TryCreate(AgingDirection direction, ReadOnlySpan<int> edgesInDays, ReadOnlySpan<int> bandIndexes,
        out Aging aging, out FilterProblem problem);              // no band index: every band
    public Aging Select(params ReadOnlySpan<int> bandIndexes);    // the filter: which bands (replaces the selection)

    public AgingDirection Direction { get; }                      // Past (today − date), Future (date − today)
    public ReadOnlySpan<int> Edges { get; }
    public int BandCount { get; }
    public bool IsSelected(int bandIndex);
    public bool AcceptsEmpty { get; }                             // OrEmpty(), WithoutEmpty(), as every filter
    public ResolvedDays Resolve(in CalendarNow now);
}

public readonly record struct ResolvedDays                        // ⚑FL112; DateFilter.Resolve returns it too (§6)
{
    public RangeSet<DateOnly> Days { get; }
    public DateTimeOffset ValidUntil { get; }                     // the next midnight in the zone; MaxValue for no filter
}

new ReceivableSearch { DueDate = Aging.OlderThan(90) };           // DueDate < today − 90
new ReceivableSearch { DueDate = Aging.Standard.Select(2, 3) };   // 31–90 days overdue
new PayableSearch { DueDate = Aging.Bands(AgingDirection.Future, 0, 7, 30).Select(1) };   // due in 1–7 days
```

- **Bands.** Edges are whole calendar days (⚑FL113), strictly increasing, 0 to 36,600; n edges make n + 1 bands. Band 0
  is an age up to the first edge (edge 0: "current", today and every later date), band i from the edge before + 1 to its
  own edge (day 30 is in 1–30), the last every age above the last edge. On Wednesday 18 November 2026 `Standard` is
  ≥ 18 Nov, 19 Oct–17 Nov, 19 Sep–18 Oct, 20 Aug–18 Sep, ≤ 19 Aug; selected neighbours merge into one band.
- **Every band** (no `Select`) passes every dated row and, unless `OrEmpty`, no empty one: `Standard` as a filter is not
  no filter. `default` is no filter.
- **Resolution** in the place's calendar: today is its date at now, `ValidUntil` the first instant of tomorrow in its zone
  (São Paulo's 4 November 2018 starts at 01:00). A guarding use passes `CalendarNow.TryForGuard` (⚑T17). A band end beyond
  `DateOnly`'s range is left open; a band wholly beyond it passes nothing.
- **Rule, not meaning.** Equality and the hash are the rule's: `Standard.Select(4)` and `OlderThan(90)` pass the same days
  but are different rules (their band chips differ); compare `Resolve(…).Days` for the meaning. No `Matches`, `&`, `|`, `!`
  or `Covers` on the rule (⚑FL99, 05 §2): they run on the resolved `RangeSet<DateOnly>`, whose term is `AnyOf` or `Range`.
- **Problems.** Factories throw (`ArgumentOutOfRangeException`: no edge, more than 31, an edge out of 0–36,600, a band index
  out of range; `ArgumentException`: edges not strictly increasing, `Select()` empty or on no filter); readers report
  `Malformed` for the same and an empty band list, `TooManyValues` for more than 31 edges. Unsorted edges are refused, not
  sorted: sorting would move the band numbers a selection names.

**Text** (⚑FL114) `age>90`, `aging:0,30,60,90` (every band), `aging:0,30,60,90:2,3`, `aging-future:0,7,30:1`, `|empty` at
the end, `""` no filter; `aging:90:1` is written `age>90`. **JSON** `{ "olderThan": { "days": 90 } }`, `{ "aging": {
"edges": [0,30,60,90], "bands": [2,3] } }`, `"direction": "future"` inside (past never written), `"empty": true` beside;
union shape keys `olderThan`, `aging`. **Spec** `Rule` with the text. **Hash** type tag 8, direction, flags, edges, band
mask. SQL after resolution (date ranges). UI: band chips on the date editor. Band labels ("31–60 days", Reports' column
headers) are sentences (FL-P5a); a date's band, `GROUP BY CASE` and the `Buckets` query come with FL-P7 (⚑FL100).
Business-day aging is a later added form (⚑FL113).

## 4. `TimeWindow` and `WeekdaySet` — when in the day and the week (⚑FL30, ⚑FL115–FL118)

**What.** A local time-of-day window that may wrap midnight (22:00–06:00) and a set of weekdays (7-bit mask). Applied to an
instant field, they read the local time **in the calendar's zone**.

```csharp
new SalesSearch(At: TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0)));           // night sales
new SalesSearch(At: WeekdaySet.Weekend);                                                    // Saturday and Sunday
new ShiftSearch(Start: [DayOfWeek.Monday, DayOfWeek.Friday]);                               // collection expression
```

`TimeWindow` is built (FL-P2 step 6, core `Filters/TimeWindow*.cs`): a plain `IFilter<TimeWindow, TimeOnly>` over a
local time of day, with no `Resolve` (⚑FL115):

```csharp
public readonly partial struct TimeWindow : IFilter<TimeWindow, TimeOnly>
{
    public static TimeWindow Between(TimeOnly start, TimeOnly end);   // start included, end excluded; equal ends throw
    public TimeOnly Start { get; }
    public TimeOnly End { get; }                                       // 00:00: to the end of the day
    public bool HasWindow { get; }                                     // false for no filter, !empty, empty, nothing
    public bool WrapsMidnight { get; }                                 // 22:00..06:00; 22:00..00:00 does not
    public TimeWindow OrEmpty();
    public TimeWindow WithoutEmpty();
    public static TimeWindow operator !(TimeWindow a);                 // 22:00..06:00 → 06:00..22:00, empties bit flipped
}
```

- **Ends** (⚑FL116): `[start, end)`, so shifts tile (`06:00..14:00`, `14:00..22:00`) and `!` is a window again. Equal
  ends are refused; the whole day is no filter or `!empty`.
- **Algebra** as 05 §2.1: `TryIntersect` is false only when the times of both are two separate windows
  (`22:00..06:00` and `04:00..23:00`), so the caller keeps both; no `&` or `|`; `Covers` is arc containment.
- **Text** (⚑FL118) `22:00..06:00`, `08:00..18:00|empty`, `empty`, `!empty`, `nothing`, `""`; times `HH:mm`, `HH:mm:ss`
  when seconds are set, a trimmed fraction when ticks are; one-digit hours read. **JSON** `{ "timeOfDay": ["22:00",
  "06:00"] }`, `"empty": true` beside, the empties shortcuts; union shape key `timeOfDay`. **Term** (⚑FL117) `Range` of
  `TimeOnly` (an end at midnight left open), a wrapping window `AnyOf` of `[00:00, end)` and `[start, …)`: equal to
  the terms of `ValueRange<TimeOnly>` and `RangeSet<TimeOnly>`. **Spec** `Rule` with the text. **Hash** type tag 9,
  flags, start and end ticks.

`WeekdaySet` is built (FL-P2 step 2, with time T-P6, whose `CalendarContext.WorkWeek` it types): days and the empties
bit in one byte; text `sat,sun`, `mon,fri|empty`, `empty`, `!empty`, `nothing` (Monday first); its term and
`FilterSpec` are those of a `ValueSet<DayOfWeek>`; hash tag 5. Applying it and `TimeWindow` to an instant field in the
zone comes with `InstantFilter`.

`WeekdaySet` has `&`, `|`, `!` (closed). Text `sat,sun`; JSON `{ "weekdays": ["sat", "sun"] }`. On an instant field, SQL needs the local time of a timestamp in a named zone: PostgreSQL and SQL Server
`AT TIME ZONE`, Oracle `FROM_TZ`; SQLite cannot, so the filter is not pushed there (the translator reports it as not
accepted by that query, and the leftover rule of 05 §6 applies). Request to Data (README#requests). UI: a 24-hour band slider and
seven day toggles.

## 5. `ChangedSince` — what changed since a cursor (⚑FL31)

**What.** "Rows changed after my last look": an exclusive commit-ordered cursor (change-feeds `ChangeCursor`), plus whether
deleted rows (tombstones) come back. Different from a range: it continues without gaps or duplicates when many rows share
one instant.

```csharp
var changes = await ProductQueries.Changed(new() { Changed = ChangedSince.After(lastCursor), IncludeDeleted = true }).Send(ct);
lastCursor = changes.Cursor;          // the result carries the next cursor
```

Uses: offline sync, a live list catching up after a reconnect, a scheduled alert that sends "new since the last run"
(06 §6). The survey of every change position in YFex is done in the change-feeds design (its 01): the position is a core `ChangeCursor` (commit-ordered, with an epoch, `Reset` when too old) and rows that leave the filter come back as key-only tombstones; `(instant, tie-break id)` is not offered, because it skips rows committed late with an earlier stamp. ⚑FL31 records the choice (requested by change-feeds ⚑CF4). Later phase.

## 6. Union fields: `DateFilter` and `InstantFilter` (⚑FL11, ⚑FL119–FL122)

A date field usually accepts a fixed range **or** a relative period **or** an aging band. One parameter, several kinds:
a union. Filters are matched per row, but a union is **resolved once per query** into plain ranges (or a window read in
the zone), so the per-row path never touches the union **(built: FL-P2 step 6b, core `Filters/DateFilter.cs`,
`ResolvedInstants.cs`; text, hash, spec and `IContextualFilter` in step 7, `DateFilter.Text.cs`)**.

```csharp
/// <summary>A date field: a fixed range, a period counted from today, or an aging band.</summary>
public readonly partial struct DateFilter : IFilterUnion<ValueRange<DateOnly>, Period, Aging>   // default: NoFilter
{
    public ResolvedDays Resolve(in CalendarNow now);            // the calendar-and-now pair (⚑FL99, time T-P6); days and ValidUntil (⚑FL112)
    public DateFilter Shift(int periods);                     // ⚑FL121, below
    public static implicit operator DateFilter(DateOnly day);  // union conversions do not chain through ValueRange
}

public readonly partial struct InstantFilter : IFilterUnion<ValueRange<DateTimeOffset>, Period, TimeWindow, WeekdaySet>
{
    public ResolvedInstants Resolve(in CalendarNow now);        // ⚑FL119 (ChangedSince joins in FL-P9)
}

public readonly record struct ResolvedInstants : IFilter<DateTimeOffset>
{
    public bool Matches(in DateTimeOffset instant);           // 0 B, never throws
    public DateTimeOffset ValidUntil { get; }                 // a period: the next midnight; else MaxValue
    public FilterTerm ToTerm();                               // ranges, or FilterTerm.Local (⚑FL120)
}
// the union generator writes storage, constructors, TryGetValue, equality and the JSON classifier;
// core writes Resolve, Shift, text and hash by hand (FL-P4's filter generator does it for app unions)
```
```csharp
new SalesSearch(Date: Period.ThisMonth);
new SalesSearch(Date: ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));
new SalesSearch(Date: Aging.OlderThan(90));
new SalesSearch(At: TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0)));

// handler: one line, whatever the user picked (⚑FL122; DateOnly, DateTimeOffset and their nullable forms)
sales = sales.Where(q.Date, s => s.Date, now).Where(q.At, s => s.At, now);
```

- **Resolution.** A fixed range resolves to itself, valid for ever; a period or an aging from the place's today, valid
  until its next midnight. On an instant field a period gives its instants in the zone; a `TimeWindow` or `WeekdaySet`
  cannot become ranges (it repeats every day and its UTC time moves with daylight saving), so `ResolvedInstants` reads
  each instant's local time or day in the zone (⚑FL119). A window or weekday set that leaves no time out needs no zone.
- **Term** of a window or weekdays on an instant field: `FilterTerm.Local(ZoneId, LocalPart, Term)`, the zone's IANA id
  (a Windows id is converted) and the filter's own term (⚑FL120, 05 §1).
- **Shift** (⚑FL121): a range with both ends by its own length in days (1–31 January by -1 is 1–31 December, 10–20
  March by -1 is 27 February–9 March); a period by whole periods, each resolved to its own days (⚑FL109); an open-ended
  range, an `Aging` and no filter stay. A range picked by hand that covers a whole month still shifts by days: compare
  by months with a `Period` (FL-Q37).
- **Text, hash, spec** (⚑FL124–FL126): both unions are `IContextualFilter`s. Text is the active case's; reading tries
  `""` (no filter), `empty`/`!empty`/`nothing` (the range), then `DateFilter`: period, aging, range; `InstantFilter`:
  weekdays, window, period, range; text no case reads reports the range's problem. The hash is the canonical case's
  (05 §2.4). The spec is the case's; a window or weekdays writes `Rule` (⚑FL126), so it reads back; `Rule` reads as
  the union's text, other operators as the range.
- **Core ships `DateFilter` and `InstantFilter`** as generated unions (⚑FL11, ⚑FL70), dates being everywhere.
- **Apps declare their own unions** (⚑FL11, 03 §6.1).
- **JSON of a union** is untagged: the case is picked from the JSON shape each filter type declares (⚑FL101, unions
  ⚑UN19): `"this"` → `Period`, `">="` → range, `"olderThan"` → `Aging`, the word `"today"` → `Period`, a bare date
  string → the range, `null` → `NoFilter`. The union generator writes the classifier from those shapes, with no
  reflection, and two cases that read the same key, word or bare kind are a compile-time error (YFU0008).
- Rejected: one catch-all `AnyFilter` type (loses the operator-in-the-type guarantee); boxing unions in core.

### 6.1 Writing an app's filter union (⚑FL11)

A field that accepts several filter kinds: "Seller" filtered by "me / my team" (`ActorFilter`) or by chosen people
(`ValueSet<UserId>`). Two separate parameters could contradict each other; one parameter whose type is a union cannot.
The goal: the app writes as little as possible, "no filter" is a real case the compiler makes every switch handle, and
nothing is nullable.

**Recommended: the developer declares the union in one line, `YFex.Filters.Generator` writes its body.** The declaration
goes where the query records are (the module's contracts or `.Public` package), next to the records that use it. The case
list is a core marker interface, as `IFilterOf<TRow>` marks a filter record; the generated part adds `[Union]`, the
`NoFilter` case at tag 0, one constructor and `TryGetValue` per case, `HasValue`, conversions from each case and from
`Filter.Empty`/`Filter.NotEmpty`, `Matches`, `Resolve`, `Covers`, text and JSON **(checked: the `[Union]` attribute and
constructors from a second partial part make a working union, CS8509 names a missing `NoFilter` or case arm)**:

```csharp
/// <summary>Who sold: "me / my team", or chosen people.</summary>
public readonly partial struct SellerFilter : IFilterUnion<ActorFilter, ValueSet<UserId>>
{
    public static SellerFilter MeOrMyTeam => ActorFilter.MeOrMyTeam;     // the app's own members, if any
}

public sealed partial record SalesSearch : IQuery<PagedList<SaleRow>>
{
    public SellerFilter Seller { get; init; }                         // default: NoFilter
}
new SalesSearch { Seller = ActorFilter.MyTeam };
new SalesSearch { Seller = ValueSet.In(u1, u2) };

var rows = q.Seller switch                                         // only when a handler switches at all
{
    NoFilter => sales,                                             // CS8509 when missing
    ActorFilter who => sales.Where(who.Resolve(actors), s => s.SellerRef),
    ValueSet<UserId> people => sales.Where(people, s => s.SellerId),   // CS8509 when a case is missing
};
```

- Two generators read the same declaration (⚑FL70): core's union generator writes the union itself (`IFilterUnion<A, B>`
  is `IUnionCasesWithDefault<NoFilter, A, B>`: storage, `[Union]`, constructors, `TryGetValue`, equality, JSON), and
  `YFex.Filters.Generator` writes the filter members (`Matches`, `Resolve`, `Covers`, text) and no `[JsonUnion]`.
  Core's `DateFilter` and `InstantFilter` use the union generator too.
- JSON: `NoFilter` writes `null` and the union's classifier reads `null` back as `NoFilter`, so a default round-trips;
  filter records also leave defaults out (`WhenWritingDefault`). A source-generated JSON context needs the union
  generator's `GeneratedUnions` resolver first (unions ⚑UN9) **(built: FL-P2 step 1, by reflection and through the
  resolver)**.
- A named type, not an alias: it keeps its name across assemblies, in errors, IntelliSense, docs, JSON Schema and the AI's
  tool schema; it can carry members and XML docs; `SellerFilter` and `BuyerFilter` with the same cases stay different
  types, so one cannot be passed for the other.
- JSON goes through System.Text.Json's own union support (every `IUnion` is a union contract). Each filter type
  declares its JSON shape once (`[UnionCaseJson]`: keys, fixed words, shared keys, bare kind; names from a
  `[UnionJsonNames]` class, ⚑FL101), and the union generator writes each union's classifier from the shapes of its
  cases ([unions 01](../unions/01-generated-unions.md) §6.1): no converter per union, no classifier type to name on
  `IFilterUnion`, no metadata engine of our own. A JsonUnion-style engine (case list + `(Type, object)`
  deconstructor + one generic implementation) boxes on every call, 24 B against 0 B for the generated members
  **(checked)**, and still needs a generated union type for `switch` and the `NoFilter` default.
- Generator diagnostics: not `partial`; a case that is not a filter type (YFex.Filters.Generator); two cases that
  read the same JSON key, word or bare kind (YFU0008, the union generator).
- Alternatives considered: (A) a C# `partial union` declaration, whose default has no case ("no filter" becomes a `null`
  arm the compiler does not require with non-nullable cases, and it boxes). Listing `NoFilter` as a case does not help:
  `default` still has no case and the switch throws; a generator cannot add storage to it (CS9373), so it cannot remove the
  boxing either (checked 2026-12-04); (B) a core generic `FilterUnion<T1, T2>` named
  by a `global using` alias (no generator, but the alias is per project and the type shows as
  `FilterUnion<ActorFilter, ValueSet<UserId>>` everywhere else).
