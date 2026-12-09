namespace YFex.Filters;

/// <summary>
/// The days a date filter relative to today means in a place at an instant, and until when that holds (filters ⚑FL112):
/// what <see cref="Aging.Resolve"/> returns. Resolve once per query, or once per <see cref="ValidUntil"/> for a live list;
/// then <see cref="Days"/> matches without boxing or allocating.
/// </summary>
/// <example><code>
/// var resolved = Aging.OlderThan(90).Resolve(CalendarNow.ForDisplay(store, time));
/// receivables.Where(r =&gt; resolved.Days.Matches(r.DueDate));
/// if (time.GetUtcNow() &gt;= resolved.ValidUntil) resolved = …;   // today rolled over: resolve again
/// </code></example>
public readonly record struct ResolvedDays
{
    internal ResolvedDays(RangeSet<DateOnly> days, DateTimeOffset validUntil)
    {
        Days = days;
        ValidUntil = validUntil;
    }

    /// <summary>The days that pass, as bands; empty fields pass when the filter lets them.</summary>
    public RangeSet<DateOnly> Days { get; }

    /// <summary>
    /// The first instant of tomorrow in the place's zone: until then the filter resolves the same; caches and live lists
    /// resolve again from it. <see cref="DateTimeOffset.MaxValue"/> for no filter.
    /// </summary>
    public DateTimeOffset ValidUntil { get; }
}
