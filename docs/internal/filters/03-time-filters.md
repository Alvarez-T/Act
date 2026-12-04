# 03 — Time filters: periods, aging, time windows, changed since

Part of the [filter value types design](README.md). Recommended home: core, namespace `YFex.Filters` (⚑FL32): the types
need only the BCL (`TimeZoneInfo` with IANA ids, `DateOnly`, `TimeOnly`), and the UI, Datasets and every query must name
them. YFex.Time keeps trusted time; it supplies "now" only where a filter guards something (§1).

## 1. The calendar a relative filter needs (⚑FL26)

"This month", "last 7 days", "overdue more than 10 business days" depend on **now**, the **time zone** of the place that
asks, the **first day of the week**, the **month the fiscal year starts** and, for business days, the **working week and
holidays**. "Now" comes from the clock; the rest is the place's calendar, one core value (namespace `YFex.Time`, built by
`YFex.Time.Calendars`, ⚑T18 in the [time design](../time/README.md)):

```csharp
public readonly record struct CalendarContext(
    string TimeZoneId,              // IANA ("America/Sao_Paulo"); TimeZoneInfo resolves IANA ids on every OS
    DayOfWeek WeekStart = DayOfWeek.Monday,
    int FiscalYearStartMonth = 1,
    WeekdaySet WorkWeek = default,  // default Monday–Friday
    IHolidayCalendar? Holidays = null)
{
    public DateOnly Today(DateTimeOffset now);                  // now in the zone
    public bool IsBusinessDay(DateOnly day);
    public DateOnly AddBusinessDays(DateOnly day, int count);
}

ResolvedPeriod days = Period.LastBusinessDays(5).Resolve(calendar, now);
```

- **Who builds it.** Per request, `YFex.Time.Calendars` from the scope's calendar settings (zone, week start, fiscal year
  start, holiday sources); "now" from the injected `TimeProvider` (never the machine clock). Those settings are a request to YFex.Tenancy (README#requests); until a scope
  has them, the culture's `FirstDayOfWeek` and the installation's zone are the fallback, and the fallback is visible in
  the context (`IsFallback`) so a report can say "times in the server's zone".
- **Today the grid uses the machine's local zone and the UI culture** (`YDataGrid.Filters.cs`: `TimeProvider.GetLocalNow()`
  and `CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek`). A sale at 23:30 in São Paulo seen by a head office in
  Lisbon falls on the wrong day. With `CalendarContext` both sides resolve "today" in the store's zone.
- **Trusted time.** A period that only shows rows uses `TimeProvider`. A period that **guards** something (a permission
  "last 30 days only", a cost guard, a retention cut) takes `Now` from YFex.Time's trusted clock, so a rolled-back clock
  cannot widen it (request to YFex.Time, README#requests).
- "Now" is passed apart, not held in the value: the same `CalendarContext` serves Jobs, Notifications and Expressions
  (⚑T18), which ask about many instants.

## 2. `Period` — relative, resolved at run time (⚑FL27, ⚑FL28)

**What.** A period counted from today, stored as the rule, never as dates, so a saved view, a deep link, a scheduled report
and a subscription stay correct tomorrow. Replaces YFex.UI.Public's `DatePeriod` enum (⚑DG96), which has the same
purpose and eleven fixed members.

One compact model covers the presets and their generalizations:

```csharp
public readonly struct Period : IContextualFilter<Period, ResolvedPeriod>
{
    public PeriodUnit Unit { get; }     // Day, Week, Month, Quarter, Year, FiscalYear
    public int Offset { get; }          // 0 = the current unit, -1 = the previous one, +1 = the next
    public int Length { get; }          // how many units
    public bool ToDate { get; }         // cut at today ("month to date")

    public static Period Today { get; }          public static Period Yesterday { get; }
    public static Period ThisWeek { get; }       public static Period LastWeek { get; }
    public static Period ThisMonth { get; }      public static Period LastMonth { get; }
    public static Period MonthToDate { get; }    public static Period YearToDate { get; }
    public static Period Last(int count, PeriodUnit unit);    // rolling: Last(30, Day) = today and the 29 days before
    public static Period Next(int count, PeriodUnit unit);
    public static Period Previous(int count, PeriodUnit unit); // complete units: Previous(3, Month) = the 3 months before this one

    public ResolvedPeriod Resolve(in CalendarContext calendar);
    public Period Shift(int units);              // period comparison (06 §3)
    public Period ShiftYears(int years);         // same period last year
}

public readonly record struct ResolvedPeriod(ValueRange<DateOnly> Days, ValueRange<DateTimeOffset> Instants,
    DateTimeOffset ValidUntil);                  // when "today" rolls over: caches and live lists re-resolve then
```

| UI `DatePeriod` (today) | `Period` |
|---|---|
| `Today`, `Yesterday` | `Period.Today`, `Period.Yesterday` |
| `ThisWeek`, `LastWeek` | `Period.ThisWeek`, `Period.LastWeek` (week start from the calendar, not the UI culture) |
| `Last7Days`, `Last30Days` | `Period.Last(7, Day)`, `Period.Last(30, Day)` |
| `ThisMonth`, `LastMonth`, `ThisQuarter`, `ThisYear`, `LastYear` | same names |
| — | `MonthToDate`, `YearToDate`, `Previous(3, Month)`, `Next(15, Day)`, fiscal years |

**Before → after.**

```csharp
// before: the view model computes dates; a saved view stores them; tomorrow it is wrong
var start = new DateOnly(today.Year, today.Month, 1);
var page = await SalesQueries.Search(new(From: start, To: start.AddMonths(1).AddDays(-1))).Send(ct);

// after: the rule travels; the server resolves it in the store's calendar
var page = await SalesQueries.Search(new() { Date = Period.ThisMonth }).Send(ct);
```

**Text.** `today`, `yesterday`, `this-week`, `last-week`, `this-month`, `last-month`, `month-to-date`, `last-30-days`,
`previous-3-months`, `next-15-days`, `this-fiscal-year`. **JSON** (the form the Datasets stub already uses):
`{ "this": "month" }`, `{ "last": { "days": 30 } }`, `{ "previous": { "months": 3 } }`, `{ "toDate": "month" }`,
`"today"`. **Sentence**: "this month", "the last 30 days" (Localization, 05 §5).

**In memory and SQL.** Resolve once per query (or once per `ValidUntil` for live lists), then it is a `ValueRange`.
**UI.** `YPeriodPicker`: presets, *Last N [unit]*, *Custom range* (switches the union to `ValueRange<DateOnly>`, §6).
**Validation.** `filter.period.unknown` (text/JSON), `filter.period.too-long` (cost guard, 06 §7).

## 3. `Aging` — how old, in bands (⚑FL29)

**What.** Age of a date relative to today, in day bands: receivables (current, 1–30, 31–60, 61–90, over 90 days overdue),
stock age, ticket age. A filter ("over 90 days") and a bucket definition ("group by aging band", 06 §2).

```csharp
public readonly struct Aging : IContextualFilter<Aging, RangeSet<DateOnly>>
{
    public static Aging Standard { get; }                         // edges 0, 30, 60, 90 days, past
    public static Aging Bands(AgingDirection direction, params ReadOnlySpan<int> edgesInDays);
    public Aging Select(params ReadOnlySpan<int> bandIndexes);    // the filter: which bands
    public static Aging OlderThan(int days);                      // one band
    public RangeSet<DateOnly> Resolve(in CalendarContext calendar);
}

new ReceivableSearch(DueDate: Aging.OlderThan(90));               // DueDate < today − 90
var buckets = Aging.Standard;                                     // Datasets groups by band, Reports prints the columns
```

Text `age>90`, `aging:0,30,60,90:2,3`; JSON `{ "olderThan": { "days": 90 } }`, `{ "aging": { "edges": [0,30,60,90],
"bands": [2,3] } }`. SQL after resolution (date ranges). UI: band chips on the date editor; Reports' aging column headers
come from the bucket labels.

## 4. `TimeWindow` and `WeekdaySet` — when in the day and the week (⚑FL30)

**What.** A local time-of-day window that may wrap midnight (22:00–06:00) and a set of weekdays (7-bit mask). Applied to an
instant field, they read the local time **in the calendar's zone**.

```csharp
new SalesSearch(At: TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0)));           // night sales
new SalesSearch(At: WeekdaySet.Weekend);                                                    // Saturday and Sunday
new ShiftSearch(Start: [DayOfWeek.Monday, DayOfWeek.Friday]);                               // collection expression
```

`WeekdaySet` has `&`, `|`, `!` (closed). Text `22:00..06:00`, `sat,sun`; JSON `{ "timeOfDay": ["22:00", "06:00"] }`,
`{ "weekdays": ["sat", "sun"] }`. SQL needs the local time of a timestamp in a named zone: PostgreSQL and SQL Server
`AT TIME ZONE`, Oracle `FROM_TZ`; SQLite cannot, so the filter is not pushed there (the translator reports it as not
accepted by that query, and the leftover rule of 05 §6 applies). Request to Data (README#requests). UI: a 24-hour band slider and
seven day toggles.

## 5. `ChangedSince` — what changed since a cursor (⚑FL31)

**What.** "Rows changed after my last look": an exclusive cursor of (instant, tie-break id) or a row version, plus whether
deleted rows (tombstones) come back. Different from a range: it continues without gaps or duplicates when many rows share
one instant.

```csharp
var changes = await ProductQueries.Changed(new() { Changed = ChangedSince.After(lastCursor), IncludeDeleted = true }).Send(ct);
lastCursor = changes.Cursor;          // the result carries the next cursor
```

Uses: offline sync, a live list catching up after a reconnect, a scheduled alert that sends "new since the last run"
(06 §6). Existing approach to check first: YFex.Messaging.Rpc's `EventCursor<TEvent>(long Sequence, …)` is a sequence
cursor for event channels; Offline's reconciliation has its own. ⚑FL31 records the choice (one core cursor type that both
adopt, or `ChangedSince` over their cursors). Later phase.

## 6. Union fields: `DateFilter` and `InstantFilter` (⚑FL11)

A date field usually accepts a fixed range **or** a relative period **or** an aging band. One parameter, several kinds:
a union. Filters are matched per row, but a union is **resolved once per query** into a plain `ValueRange` or `RangeSet`,
so the per-row path never touches the union.

```csharp
[Union]
public readonly struct DateFilter : IUnion, IEquatable<DateFilter>   // NoFilter | ValueRange<DateOnly> | Period | Aging
{
    public DateFilter(ValueRange<DateOnly> range); public DateFilter(Period period); public DateFilter(Aging aging);
    public bool HasValue => true;                             // default is the NoFilter case (01 §5.1)
    public bool TryGetValue(out NoFilter none);
    public bool TryGetValue(out ValueRange<DateOnly> range); public bool TryGetValue(out Period period);
    public bool TryGetValue(out Aging aging);
    public RangeSet<DateOnly> Resolve(in CalendarContext calendar);
    public DateFilter Shift(int units);                       // a range shifts by its own length; a period by its unit

    public static implicit operator DateFilter(ValueRange<DateOnly> range);
    public static implicit operator DateFilter(Period period);
    public static implicit operator DateFilter(Aging aging);
    public static implicit operator DateFilter(DateOnly day);
}

// InstantFilter: NoFilter | ValueRange<DateTimeOffset> | Period (resolved to instants) | TimeWindow | WeekdaySet | ChangedSince
```

```csharp
new SalesSearch(Date: Period.ThisMonth);
new SalesSearch(Date: ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));
new SalesSearch(Date: Aging.OlderThan(90));

// handler: one line, whatever the user picked
sales = sales.Where(q.Date, s => s.Date, calendar);
```

- **Core ships `DateFilter` and `InstantFilter`** as hand-written non-boxing `[Union]` structs (dates are everywhere).
- **Apps declare their own unions** (⚑FL11, 03 §6.1).
- **JSON of a union** is untagged and dispatched by the operator key: each filter type declares the keys it owns
  (`static abstract bool OwnsJsonKey(ReadOnlySpan<byte> key)`): `"this"` → `Period`, `">="` → range, `"olderThan"` →
  `Aging`. A key two cases own is a compile-time diagnostic (⚑FL11). System.Text.Json 11 treats every `IUnion` as a
  union and picks the case by JSON value kind, which cannot tell two object-shaped filters apart; a custom
  `JsonTypeClassifierFactory` that reads the first key picks the case **(checked)**, so one `FilterKeyClassifier` could
  serve every filter union instead of a converter per union. Not yet checked: AOT, and writing the `NoFilter` default
  (omitted, not `{}`).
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
  is `IUnionCasesWithDefault<NoFilter, A, B>`: storage, `[Union]`, constructors, `TryGetValue`, equality), and
  `YFex.Filters.Generator` writes the filter members (`Matches`, `Resolve`, `Covers`, text, `[JsonUnion]` with
  `FilterKeyClassifier`). Core's `DateFilter` and `InstantFilter` use the union generator too.
- JSON: `NoFilter` writes `null` and `FilterKeyClassifier` reads `null` back as `NoFilter`, so a default round-trips;
  filter records also leave defaults out (`WhenWritingDefault`) **(checked, also under Native AOT)**.
- A named type, not an alias: it keeps its name across assemblies, in errors, IntelliSense, docs, JSON Schema and the AI's
  tool schema; it can carry members and XML docs; `SellerFilter` and `BuyerFilter` with the same cases stay different
  types, so one cannot be passed for the other.
- JSON goes through System.Text.Json's own union support (every `IUnion` is a union contract): the generated part only
  adds `[JsonUnion(TypeClassifier = typeof(FilterKeyClassifier))]`, one core classifier that picks the case by the keys
  each case owns. No converter per union and no metadata engine of our own: a JsonUnion-style engine (case list +
  `(Type, object)` deconstructor + one generic implementation) boxes on every call, 24 B against 0 B for the generated
  members **(checked)**, and still needs a generated union type for `switch` and the `NoFilter` default.
- Generator diagnostics: not `partial`; a case that is not a filter type; two cases owning the same JSON key.
- Alternatives considered: (A) a C# `partial union` declaration, whose default has no case ("no filter" becomes a `null`
  arm the compiler does not require with non-nullable cases, and it boxes). Listing `NoFilter` as a case does not help:
  `default` still has no case and the switch throws; a generator cannot add storage to it (CS9373), so it cannot remove the
  boxing either (checked 2026-12-04); (B) a core generic `FilterUnion<T1, T2>` named
  by a `global using` alias (no generator, but the alias is per project and the type shows as
  `FilterUnion<ActorFilter, ValueSet<UserId>>` everywhere else).
