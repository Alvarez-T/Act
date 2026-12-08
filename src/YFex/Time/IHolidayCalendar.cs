namespace YFex.Time;

/// <summary>
/// The holidays of a place: the days its business is closed besides the work week (time ⚑T18, 04 §3). Core holds the
/// contract; the rules (fixed dates, Easter-relative, n-th weekday), the sources (national, state, municipal) and the
/// year cache are <c>YFex.Time.Calendars</c>' (T-P7). A <see cref="CalendarContext"/> asks it day by day.
/// </summary>
/// <example><code>
/// var calendar = new CalendarContext(zone) { Holidays = brazilianHolidays };
/// calendar.IsBusinessDay(new DateOnly(2026, 9, 7));   // false: Independence Day
/// </code></example>
public interface IHolidayCalendar
{
    /// <summary>A calendar with no holidays: the default of <see cref="CalendarContext.Holidays"/>.</summary>
    static IHolidayCalendar None { get; } = new NoHolidays();

    /// <summary>Whether <paramref name="day"/> is a holiday. Fast and allocation-free: business-day arithmetic calls it per day.</summary>
    bool IsHoliday(DateOnly day);

    private sealed class NoHolidays : IHolidayCalendar
    {
        public bool IsHoliday(DateOnly day) => false;
    }
}
