using YFex.Filters;

namespace YFex.Time;

/// <summary>
/// The calendar of a place (time ⚑T18, 04 §2–3; filters ⚑FL26): its zone, week start, fiscal year start, work week and
/// holidays. "Today", "this week", "the last 5 business days" and a sale's day are read in it, never in the machine's zone
/// or the UI culture. "Now" is never held here (⚑FL26): it travels apart, in <see cref="CalendarNow"/>.
/// </summary>
/// <remarks>
/// Built once per scope and shared: <c>YFex.Time.Calendars</c> (T-P7) builds it from the Tenancy scope's settings, or from
/// the culture and the installation's zone as a flagged fallback (<see cref="IsFallback"/>). Local times turn into instants
/// through <see cref="Map"/>, which says when the clock skipped or repeated a time (⚑FL102).
/// </remarks>
/// <example><code>
/// var store = new CalendarContext(TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"))
/// {
///     WeekStart = DayOfWeek.Sunday,
///     FiscalYearStartMonth = 4,
///     Holidays = brazilianHolidays,
/// };
/// var today = store.Today(time.GetUtcNow());
/// var due = store.NextBusinessDay(new DateOnly(2026, 9, 7));   // 2026-09-08: the 7th is a holiday
/// </code></example>
public sealed record CalendarContext
{
    // Business-day searches stop after ten years: a calendar without a single business day is a setup error.
    private const int MaxSearchDays = 3660;

    // The offsets either side of a skipped time are read this far away from it.
    private const int GapWindowHours = 6;

    /// <summary>The calendar of <paramref name="zone"/>, with the defaults of the other members.</summary>
    public CalendarContext(TimeZoneInfo zone) => Zone = zone;

    /// <summary>The place's time zone (an IANA zone on every OS).</summary>
    public TimeZoneInfo Zone
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>The first day of a week: "this week" starts on it. Default Monday (ISO 8601).</summary>
    public DayOfWeek WeekStart
    {
        get;
        init => field = (uint)value <= 6 ? value : throw new ArgumentOutOfRangeException(nameof(value), value, "Not a day of the week.");
    } = DayOfWeek.Monday;

    /// <summary>The month the fiscal year starts on its 1st, 1 to 12. Default 1 (January).</summary>
    public int FiscalYearStartMonth
    {
        get;
        init => field = value is >= 1 and <= 12 ? value : throw new ArgumentOutOfRangeException(nameof(value), value, "A month is 1 to 12.");
    } = 1;

    /// <summary>The days the place works. Default Monday to Friday. Only the days count; the empties bit is ignored.</summary>
    public WeekdaySet WorkWeek { get; init; } = WeekdaySet.MondayToFriday;

    /// <summary>The place's holidays. Default <see cref="IHolidayCalendar.None"/>.</summary>
    public IHolidayCalendar Holidays
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    } = IHolidayCalendar.None;

    /// <summary>
    /// Built from the culture and the installation's zone because the scope has no calendar settings (⚑FL26): screens
    /// and reports may say so.
    /// </summary>
    public bool IsFallback { get; init; }

    /// <summary>The place's date at <paramref name="now"/>.</summary>
    public DateOnly Today(DateTimeOffset now) => DayOf(now);

    /// <summary>The place's date at <paramref name="instant"/>: a sale at 23:30 in São Paulo is that day there, wherever it is read.</summary>
    public DateOnly DayOf(DateTimeOffset instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);

    /// <summary>The first day of the week <paramref name="day"/> is in, by <see cref="WeekStart"/>.</summary>
    public DateOnly StartOfWeek(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek - (int)WeekStart + 7) % 7));

    /// <summary>The first day of the fiscal year <paramref name="day"/> is in, by <see cref="FiscalYearStartMonth"/>.</summary>
    public DateOnly StartOfFiscalYear(DateOnly day)
        => new(day.Month >= FiscalYearStartMonth ? day.Year : day.Year - 1, FiscalYearStartMonth, 1);

    /// <summary>A day of the <see cref="WorkWeek"/> that is not a holiday.</summary>
    public bool IsBusinessDay(DateOnly day) => WorkWeek.Contains(day.DayOfWeek) && !Holidays.IsHoliday(day);

    /// <summary>
    /// <paramref name="day"/> when it is a business day, else the first business day after it: a due date on a holiday
    /// moves to the next business day.
    /// </summary>
    /// <exception cref="InvalidOperationException">No business day within ten years.</exception>
    public DateOnly NextBusinessDay(DateOnly day)
    {
        for (var i = 0; i < MaxSearchDays; i++, day = day.AddDays(1))
            if (IsBusinessDay(day)) return day;
        throw NoBusinessDays();
    }

    /// <summary>
    /// The <paramref name="count"/>-th business day after <paramref name="day"/> (before it when negative);
    /// <paramref name="day"/> itself for 0. "3 business days after Friday" is Wednesday with a Monday-to-Friday week.
    /// </summary>
    /// <exception cref="InvalidOperationException">No business day within ten years.</exception>
    public DateOnly AddBusinessDays(DateOnly day, int count)
    {
        var step = count < 0 ? -1 : 1;
        var gap = 0;
        while (count != 0)
        {
            day = day.AddDays(step);
            if (IsBusinessDay(day))
            {
                count -= step;
                gap = 0;
            }
            else if (++gap > MaxSearchDays) throw NoBusinessDays();
        }
        return day;
    }

    /// <summary>
    /// The business days from <paramref name="from"/>, included, to <paramref name="to"/>, excluded; negative when
    /// <paramref name="to"/> is earlier.
    /// </summary>
    public int BusinessDaysBetween(DateOnly from, DateOnly to)
    {
        if (to < from) return -BusinessDaysBetween(to, from);
        var count = 0;
        for (var day = from; day < to; day = day.AddDays(1))
            if (IsBusinessDay(day)) count++;
        return count;
    }

    /// <summary>The <paramref name="n"/>-th business day of a month: "pay on the 5th business day".</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="n"/> is below 1 or above the month's business days.</exception>
    public DateOnly NthBusinessDay(int year, int month, int n)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(n, 1);
        var days = DateTime.DaysInMonth(year, month);
        var found = 0;
        for (var d = 1; d <= days; d++)
        {
            var day = new DateOnly(year, month, d);
            if (IsBusinessDay(day) && ++found == n) return day;
        }
        throw new ArgumentOutOfRangeException(nameof(n), n, $"{year}-{month:00} has {found} business days.");
    }

    /// <summary>
    /// The instant of <paramref name="time"/> on <paramref name="day"/> in this place (⚑FL102): once, skipped by a jump
    /// forward, or repeated by a jump back, from the zone's real offsets (also 30-minute shifts).
    /// </summary>
    public LocalTimeMapping Map(DateOnly day, TimeOnly time)
    {
        var local = day.ToDateTime(time, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(local))
        {
            var instant = FirstAfterGap(local);
            return new LocalTimeMapping(LocalTimeKind.Skipped, instant, instant);
        }
        if (Zone.IsAmbiguousTime(local))
        {
            var offsets = Zone.GetAmbiguousTimeOffsets(local);
            var earliest = offsets[0];
            var latest = offsets[0];
            foreach (var offset in offsets)
            {
                if (offset > earliest) earliest = offset;
                if (offset < latest) latest = offset;
            }
            // The larger offset puts the same wall time at the earlier instant.
            return new LocalTimeMapping(LocalTimeKind.Repeated, new DateTimeOffset(local, earliest), new DateTimeOffset(local, latest));
        }
        var exact = new DateTimeOffset(local, Zone.GetUtcOffset(local));
        return new LocalTimeMapping(LocalTimeKind.Exact, exact, exact);
    }

    /// <summary>The first instant of <paramref name="day"/> here: after the jump when midnight was skipped.</summary>
    public DateTimeOffset StartOfDay(DateOnly day) => Map(day, TimeOnly.MinValue).Instant;

    /// <summary>
    /// The instants of <paramref name="day"/> here, <c>[start, start of the next day)</c>: 23, 24 or 25 hours, or other lengths
    /// where the shift is not an hour.
    /// </summary>
    public ValueRange<DateTimeOffset> DayInstants(DateOnly day) => ValueRange.From(StartOfDay(day)).Until(StartOfDay(day.AddDays(1)));

    // The UTC instant of the jump: the first one whose offset is the offset after it. The wall time maps, read with
    // either offset, to two instants that bound the jump; a binary search over ticks finds it exactly.
    private DateTimeOffset FirstAfterGap(DateTime local)
    {
        var before = Zone.GetUtcOffset(local.AddHours(-GapWindowHours));
        var after = Zone.GetUtcOffset(local.AddHours(GapWindowHours));
        var low = (local - after).Ticks;
        var high = (local - before).Ticks;
        if (low > high) (low, high) = (high, low);
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (Zone.GetUtcOffset(new DateTimeOffset(middle, TimeSpan.Zero)) == after) high = middle;
            else low = middle + 1;
        }
        // Windows' zone data puts some jumps at 23:59:59.999 (São Paulo 2018): real ones fall on whole seconds.
        var second = TimeSpan.TicksPerSecond;
        low = (low + second - 1) / second * second;
        return new DateTimeOffset(low, TimeSpan.Zero).ToOffset(after);
    }

    private static InvalidOperationException NoBusinessDays()
        => new("The calendar has no business day within ten years: check its work week and holidays.");
}
