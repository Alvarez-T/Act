namespace YFex.Filters;

/// <summary>
/// What a <see cref="Period"/> means in a place at an instant (filters 03 §2): its days, its instants in the place's zone,
/// and until when that holds. Resolve once per query, or once per <see cref="ValidUntil"/> for a live list; then it is plain
/// ranges, matched without boxing or allocating.
/// </summary>
/// <example><code>
/// var resolved = Period.ThisMonth.Resolve(CalendarNow.ForDisplay(store, time));
/// sales.Where(s =&gt; resolved.Days.Matches(s.Day));           // a date field
/// events.Where(e =&gt; resolved.Instants.Matches(e.At));      // an instant field
/// if (time.GetUtcNow() &gt;= resolved.ValidUntil) resolved = …; // today rolled over: resolve again
/// </code></example>
public readonly record struct ResolvedPeriod
{
    internal ResolvedPeriod(ValueRange<DateOnly> days, ValueRange<DateTimeOffset> instants, DateTimeOffset validUntil)
    {
        Days = days;
        Instants = instants;
        ValidUntil = validUntil;
    }

    /// <summary>The first and last day, both included; empty fields pass when the period lets them.</summary>
    public ValueRange<DateOnly> Days { get; }

    /// <summary>
    /// From the first instant of the first day to the first instant of the day after the last, that one excluded: days of
    /// 23, 24 or 25 hours in the place's zone, starting after the jump when midnight was skipped (⚑FL102).
    /// </summary>
    public ValueRange<DateTimeOffset> Instants { get; }

    /// <summary>
    /// The first instant of tomorrow in the place's zone: until then the period resolves the same; caches and live lists
    /// resolve again from it. <see cref="DateTimeOffset.MaxValue"/> for no filter.
    /// </summary>
    public DateTimeOffset ValidUntil { get; }
}
