# 04 — Calendars: the local calendar, business days, holidays, hours

Part of the [YFex.Time design](README.md): who needs a calendar beyond the UTC clock, how much logic it holds, and the
proposed shape if YFex.Time takes it (⚑T18). Requested by the filters design (⚑FL26).

## 1. Who needs it (survey of 2026-12-04)

| Consumer | Needs | Today |
|---|---|---|
| YFex.Jobs | holiday calendars by name ("br-national"), business-day schedules, time zones of schedules | `IJobHolidayCalendar` + `CalendarService` inside Jobs |
| filters (core types) | "today" in the place's zone, week start, fiscal year start, "last 5 business days", aging in business days | designed: `CalendarContext` (filters 03 §1) |
| YFex.Expressions | an `isHoliday` function, business-day arithmetic in rules | `isHoliday` left for the app to implement |
| YFex.Notifications, Studio Reactions | quiet hours in the scope's time zone (⚑N16) | per design, no shared type |
| logging alerts viewer | schedules: business hours, quiet hours, holidays per time zone | per design |
| YFex.Privacy | legal deadlines in business days (ANPD incident notice: 3 business days) | per design |
| YFex.Payment | due dates (Pix `cobv`, boletos): a due date on a non-business day moves to the next one | `DueDate` without calendar rules |
| YFex.Offline | the site's opening hours (the broker must be on while the store is open) | per design |
| YFex.Audit, Reports | "per business day" in the tenant's local day, not the UTC day | per design |
| YFex.UI | first day of the week, working hours of `YScheduler` (8–18) | culture and fixed defaults |
| YFex.Tenancy | where a scope keeps its zone, week start, fiscal start, holidays, opening hours | request from filters (⚑FL26) |

## 2. How much logic

| Part | Logic |
|---|---|
| `CalendarContext` value (core) | zone, week start, fiscal year start, work week, holidays; `Today(now)`, `IsBusinessDay`, `AddBusinessDays`, `NextBusinessDay`, `BusinessDaysBetween`, `NthBusinessDay(month, n)` ("5th business day") |
| holiday rules | fixed dates, Easter-relative (Carnival, Good Friday, Corpus Christi), n-th weekday of a month, one-off dates, optional days ("ponto facultativo"); a year's list computed once and cached |
| holiday sources | Brazil national, by state (UF), by municipality (IBGE code); a tenant's own closed days (inventory day) |
| opening hours | per weekday, exceptions on holidays; `IsOpen(instant)`, next opening; quiet hours are the same shape |
| composition | the calendar of a scope from Tenancy settings, inherited down the scope tree |

Small to medium: a few value types, one rule engine and data lists; no I/O beyond loading the lists. It is about time,
which is why YFex.Time is proposed, but it is not about trusted time.

## 3. Proposed shape (⚑T18)

- **Core, namespace `YFex.Time`** (types more than one library names): `CalendarContext`, `IHolidayCalendar`, `OpeningHours`.
- **Package `YFex.Time.Calendars`** in the YFex.Time repository, separate from the trusted-clock packages: holiday rules,
  the year cache, building a scope's `CalendarContext` from Tenancy settings. Brazilian holiday lists as a source package
  (national and state built in; municipal by IBGE code, which YFex.Domain owns).
- **Jobs** drops `IJobHolidayCalendar` for core `IHolidayCalendar`; `CalendarSpec` keeps naming a calendar.
- **Expressions** gets `isHoliday`, `isBusinessDay`, `addBusinessDays` backed by the scope's calendar (a bridge, not core).
- Built in T-P6 (the core types) and T-P7 (`YFex.Time.Calendars`); filters FL-P2 needs T-P6 (⚑FL103).
- The Goal's "Not: a time-zone or calendar library" changes to "trusted time, and the calendars of places" if ⚑T18 is
  accepted.

### 3.1 Core types (built in T-P6)

```csharp
var store = new CalendarContext(TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"))
{
    WeekStart = DayOfWeek.Sunday,          // default Monday
    FiscalYearStartMonth = 4,              // default 1
    WorkWeek = WeekdaySet.MondayToFriday,  // the default; filters' WeekdaySet
    Holidays = brazilianHolidays,          // IHolidayCalendar; default IHolidayCalendar.None
};
store.Today(now); store.DayOf(saleInstant); store.StartOfWeek(day); store.StartOfFiscalYear(day);
store.IsBusinessDay(day); store.NextBusinessDay(day);  // the day itself when it is one
store.AddBusinessDays(day, 3); store.BusinessDaysBetween(from, to); store.NthBusinessDay(2026, 9, 5);
store.Map(day, time);        // LocalTimeMapping: Exact | Skipped (first instant after) | Repeated (both), filters ⚑FL102
store.StartOfDay(day); store.DayInstants(day);           // [start, next start): 23, 23.5, 24 or 25 hours

CalendarNow.ForDisplay(store, time);                     // TimeProvider.GetUtcNow
CalendarNow.TryForGuard(store, time, maxUncertainty, out var trusted);   // trusted now, fails closed (⚑T17)
```

- `CalendarContext` is a sealed record shared per scope; "now" is never held in it (filters ⚑FL26). `IsFallback` marks
  one built from the culture and the installation's zone (T-P7's builder).
- `Map` reads the zone's real offsets, so a 30-minute shift (Lord Howe) is right; each caller keeps its policy (Jobs:
  skip a skipped time, ⚑J72). Windows' zone data puts some jumps at 23:59:59.999, so the first instant after a jump is
  rounded up to a whole second.
- `IHolidayCalendar` is `IsHoliday(DateOnly)` only; names of calendars stay with their users (Jobs ⚑J66).
