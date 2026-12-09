using YFex.Time;

namespace YFex.Filters;

/// <summary>
/// A date field: a fixed range of days, a period counted from today, or an aging band (filters ⚑FL11, 03 §6). A generated
/// union whose default is <see cref="NoFilter"/>; it is resolved once per query into the days it means, so the per-row path
/// never touches the union.
/// </summary>
/// <example><code>
/// new SalesSearch { Date = Period.ThisMonth };
/// new SalesSearch { Date = ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)) };
/// new ReceivableSearch { DueDate = Aging.OlderThan(90) };
///
/// sales = sales.Where(q.Date, s =&gt; s.Date, now);                   // resolved once with the place's calendar
/// var before = q.Date.Shift(-1);                                     // the period before, for a comparison
/// </code></example>
public readonly partial struct DateFilter : IFilterUnion<ValueRange<DateOnly>, Period, Aging>
{
    /// <summary>
    /// The days this filter means in <paramref name="now"/>'s place and until when (⚑FL99, ⚑FL112): a fixed range as it is,
    /// valid for ever; a period or an aging from the place's today, valid until its next midnight; no filter, every day.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="now"/> is <see langword="default"/> and the filter needs a calendar.</exception>
    public ResolvedDays Resolve(in CalendarNow now) => this switch
    {
        NoFilter => new ResolvedDays(default, DateTimeOffset.MaxValue),
        ValueRange<DateOnly> range => new ResolvedDays(range, DateTimeOffset.MaxValue),
        Period period => FromPeriod(period.Resolve(now)),
        Aging aging => aging.Resolve(now),
    };

    private static ResolvedDays FromPeriod(in ResolvedPeriod resolved) => new(resolved.Days, resolved.ValidUntil);

    /// <summary>
    /// The filter <paramref name="periods"/> steps later (earlier when negative), for comparisons (⚑FL121, 06 §3): a range
    /// with both ends moves by its own length in days (1–31 January by -1 is 1–31 December); a period by whole periods
    /// (⚑FL109); an open-ended range, an aging and no filter stay as they are.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The shifted range leaves <see cref="DateOnly"/>'s range.</exception>
    public DateFilter Shift(int periods) => this switch
    {
        NoFilter => this,
        ValueRange<DateOnly> range => ShiftRange(range, periods),
        Period period => period.Shift(periods),
        Aging => this,
    };

    private static ValueRange<DateOnly> ShiftRange(in ValueRange<DateOnly> range, int periods)
    {
        // Canonical: excluded day ends become the included neighbours, so the length counts both ends.
        var c = range.Canonical();
        if (periods == 0 || !c.HasLow || !c.HasHigh) return range;
        var length = (long)c.High.DayNumber - c.Low.DayNumber + 1;
        var low = c.Low.DayNumber + periods * length;
        var high = c.High.DayNumber + periods * length;
        if (low < DateOnly.MinValue.DayNumber || high > DateOnly.MaxValue.DayNumber)
            throw new ArgumentOutOfRangeException(nameof(periods), periods, "The shifted range leaves the range of DateOnly.");
        return ValueRange<DateOnly>.FromParts(DateOnly.FromDayNumber((int)low), DateOnly.FromDayNumber((int)high), c.Flags);
    }

    /// <summary>Exactly <paramref name="day"/>: union conversions do not chain through <see cref="ValueRange{T}"/>.</summary>
    public static implicit operator DateFilter(DateOnly day) => new(ValueRange.Exactly(day));
}

/// <summary>
/// An instant field: a fixed range of instants, a period counted from today (its instants), a window in the time of day or
/// days of the week, both read in the place's zone (filters ⚑FL11, ⚑FL119, 03 §4, §6). A generated union whose default is
/// <see cref="NoFilter"/>; it is resolved once per query into a <see cref="ResolvedInstants"/>.
/// </summary>
/// <example><code>
/// new SalesSearch { At = TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0)) };   // night sales
/// new SalesSearch { At = WeekdaySet.Weekend };
/// new SalesSearch { At = Period.Today };
///
/// sales = sales.Where(q.At, s =&gt; s.At, now);
/// </code></example>
public readonly partial struct InstantFilter : IFilterUnion<ValueRange<DateTimeOffset>, Period, TimeWindow, WeekdaySet>
{
    /// <summary>
    /// What this filter means in <paramref name="now"/>'s place (⚑FL119): a fixed range as it is; a period's instants in the
    /// zone, valid until the next midnight; a window or weekdays read in the zone for each instant.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="now"/> is <see langword="default"/> and the filter needs a calendar.</exception>
    public ResolvedInstants Resolve(in CalendarNow now) => this switch
    {
        NoFilter => ResolvedInstants.Ranges(default, DateTimeOffset.MaxValue),
        ValueRange<DateTimeOffset> range => ResolvedInstants.Ranges(range, DateTimeOffset.MaxValue),
        Period period => FromPeriod(period.Resolve(now)),
        TimeWindow window => window.HasWindow
            ? ResolvedInstants.InZone(window, Zone(now))
            : ResolvedInstants.Ranges(Presence(window.Matches(TimeOnly.MinValue), window.AcceptsEmpty), DateTimeOffset.MaxValue),
        WeekdaySet days => days.Count is 0 or 7
            ? ResolvedInstants.Ranges(Presence(days.Count == 7, days.AcceptsEmpty), DateTimeOffset.MaxValue)
            : ResolvedInstants.InZone(days, Zone(now)),
    };

    private static ResolvedInstants FromPeriod(in ResolvedPeriod resolved) => ResolvedInstants.Ranges(resolved.Instants, resolved.ValidUntil);

    private static TimeZoneInfo Zone(in CalendarNow now)
        => (now.Calendar ?? throw new ArgumentException("A default CalendarNow has no calendar to resolve in.", nameof(now))).Zone;

    // A window or weekday set that leaves no time or day out: only its presence bits remain, no zone needed.
    private static EmptyMatch Presence(bool present, bool empty)
        => present ? empty ? EmptyMatch.Any : EmptyMatch.NotEmpty : empty ? EmptyMatch.Empty : EmptyMatch.Nothing;
}
