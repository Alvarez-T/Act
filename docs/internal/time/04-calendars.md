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
