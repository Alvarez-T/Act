using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;
using YFex.Time;

namespace YFex.Filters;

/// <summary>
/// How old a date is, in day bands counted from today (filters ⚑FL29, 03 §3): receivables current, 1–30, 31–60, 61–90 and
/// over 90 days overdue; stock age; ticket age; "due in 1–7 days". Stored as the rule (edges, direction, selected bands),
/// never as dates, so a saved view stays right tomorrow; <see cref="Resolve"/> turns it into the days that pass in the
/// place's calendar. <see langword="default"/> is no filter.
/// </summary>
/// <remarks>
/// <para>
/// Edges are whole calendar days (⚑FL113), strictly increasing, from 0 to 36,600 (100 years); n edges make n + 1 bands.
/// Band 0 is an age up to the first edge (with edge 0, "current": today and every later date); band i runs from the edge
/// before it + 1 to its own edge, so day 30 is in 1–30; the last band is every age above the last edge. Every band is
/// selected unless <see cref="Select"/> picks some: an aging of every band still passes only dated rows.
/// </para>
/// <para>
/// Text (⚑FL114): <c>age&gt;90</c>, <c>aging:0,30,60,90</c> (every band), <c>aging:0,30,60,90:2,3</c>,
/// <c>aging-future:0,7,30:1</c>, <c>|empty</c> at the end; <c>""</c> is no filter. JSON: <c>{ "olderThan": { "days": 90 } }</c>,
/// <c>{ "aging": { "edges": [0, 30, 60, 90], "bands": [2, 3] } }</c>, <c>"direction": "future"</c> inside it and
/// <c>"empty": true</c> beside it. Matching, <c>&amp;</c> and <c>Covers</c> work on the resolved days only (⚑FL99); band
/// labels are sentences (FL-P5), buckets FL-P7's (⚑FL100).
/// </para>
/// </remarks>
/// <example><code>
/// new ReceivableSearch { DueDate = Aging.OlderThan(90) };                  // due before today − 90
/// new ReceivableSearch { DueDate = Aging.Standard.Select(2, 3) };          // 31–90 days overdue
/// new PayableSearch { DueDate = Aging.Bands(AgingDirection.Future, 0, 7, 30).Select(1) };   // due in 1–7 days
///
/// // the handler, once per query, in the store's calendar
/// ResolvedDays days = q.DueDate.Resolve(CalendarNow.ForDisplay(store, time));
/// receivables = receivables.Where(r =&gt; days.Days.Matches(r.DueDate));
/// </code></example>
[JsonConverter(typeof(AgingJsonConverter))]
[UnionCaseJson(Keys = [FilterJsonNames.Keys.OlderThan, FilterJsonNames.Keys.Aging], SharedKeys = [FilterJsonNames.Keys.Empty])]
public readonly partial struct Aging : IContextualFilter<Aging, CalendarNow, ResolvedDays>, ILogValue<Aging>
{
    /// <summary>The most edges an aging has: 32 bands.</summary>
    public const int MaxEdges = 31;

    // An edge reaches at most 100 years of days, as a period of days does, so resolving never leaves DateOnly's range today.
    internal const int MaxDays = 36_600;

    private const byte AcceptsEmptyFlag = 1;

    private static readonly Aging s_standard = Create(AgingDirection.Past, [0, 30, 60, 90], [], acceptsEmpty: false);

    private readonly int[]? _edges;     // null: no filter; never exposed mutable, so equal rules may share one array
    private readonly uint _bands;       // bit i: band i passes; every band of the rule when none was picked
    private readonly AgingDirection _direction;
    private readonly byte _flags;

    private Aging(int[] edges, uint bands, AgingDirection direction, byte flags)
    {
        _edges = edges;
        _bands = bands;
        _direction = direction;
        _flags = flags;
    }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static Aging Unrestricted => default;

    /// <summary>
    /// Receivables aging: edges 0, 30, 60, 90 days in the past, every band (current, 1–30, 31–60, 61–90, over 90).
    /// <c>Standard.Select(4)</c> is over 90 days.
    /// </summary>
    public static Aging Standard => s_standard;

    /// <summary>
    /// Bands between <paramref name="edgesInDays"/>, counted <paramref name="direction"/> from today, every band selected:
    /// <c>Bands(Past, 0, 30, 60, 90)</c> is <see cref="Standard"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">No edge, more than <see cref="MaxEdges"/>, an edge below 0 or above 36,600, or an unknown direction.</exception>
    /// <exception cref="ArgumentException">The edges are not strictly increasing.</exception>
    public static Aging Bands(AgingDirection direction, params ReadOnlySpan<int> edgesInDays)
        => Build(direction, edgesInDays, [], nameof(edgesInDays));

    /// <summary>
    /// The dates more than <paramref name="days"/> days old: before today − <paramref name="days"/>. The same as
    /// <c>Bands(Past, days).Select(1)</c>; text <c>age&gt;90</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="days"/> is below 0 or above 36,600.</exception>
    public static Aging OlderThan(int days) => Build(AgingDirection.Past, [days], [1], nameof(days));

    /// <summary>
    /// As <see cref="Bands"/> and <see cref="Select"/> together, for edges and bands that arrive from people, settings or the
    /// wire: false with <see cref="FilterProblem.Malformed"/> (an edge out of range, edges not strictly increasing, a band
    /// index out of range) or <see cref="FilterProblem.TooManyValues"/> (more than <see cref="MaxEdges"/> edges) instead of
    /// throwing. No band index means every band.
    /// </summary>
    public static bool TryCreate(AgingDirection direction, ReadOnlySpan<int> edgesInDays, ReadOnlySpan<int> bandIndexes,
        out Aging aging, out FilterProblem problem)
    {
        problem = Make(direction, edgesInDays, bandIndexes, acceptsEmpty: false, out aging);
        return problem == FilterProblem.None;
    }

    private static Aging Create(AgingDirection direction, ReadOnlySpan<int> edges, ReadOnlySpan<int> bands, bool acceptsEmpty)
        => Make(direction, edges, bands, acceptsEmpty, out var aging) == FilterProblem.None
            ? aging
            : throw new InvalidOperationException("A built-in aging is invalid.");

    private static Aging Build(AgingDirection direction, ReadOnlySpan<int> edges, ReadOnlySpan<int> bands, string parameter)
    {
        if (Make(direction, edges, bands, acceptsEmpty: false, out var aging) == FilterProblem.None) return aging;
        if ((uint)direction > (uint)AgingDirection.Future)
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "Not an aging direction.");
        if (edges.IsEmpty || edges.Length > MaxEdges)
            throw new ArgumentOutOfRangeException(parameter, edges.Length, $"An aging has 1 to {MaxEdges} edges.");
        foreach (var edge in edges)
            if ((uint)edge > MaxDays)
                throw new ArgumentOutOfRangeException(parameter, edge, $"An aging edge is 0 to {MaxDays} days.");
        throw new ArgumentException("Aging edges are strictly increasing.", parameter);
    }

    /// <summary>
    /// The same edges with only <paramref name="bandIndexes"/> selected (repeats ignored): the filter "which bands".
    /// <c>Standard.Select(2, 3)</c> is 31–90 days old.
    /// </summary>
    /// <exception cref="ArgumentException">No band index, or this is no filter (it has no bands).</exception>
    /// <exception cref="ArgumentOutOfRangeException">A band index below 0 or at <see cref="BandCount"/> or above.</exception>
    public Aging Select(params ReadOnlySpan<int> bandIndexes)
    {
        if (_edges is null) throw new ArgumentException("No filter has no bands to select.", nameof(bandIndexes));
        if (bandIndexes.IsEmpty) throw new ArgumentException("Select at least one band.", nameof(bandIndexes));
        if (!TryMask(bandIndexes, _edges.Length + 1, out var bands))
            throw new ArgumentOutOfRangeException(nameof(bandIndexes), $"A band index is 0 to {_edges.Length}.");
        return new(_edges, bands, _direction, _flags);
    }

    /// <summary>No filter: resolves to days every value passes. True for <see langword="default"/>.</summary>
    public bool IsUnrestricted => _edges is null;

    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>Which way days are counted from today.</summary>
    public AgingDirection Direction => _direction;

    /// <summary>The edges in days, strictly increasing; none for no filter.</summary>
    public ReadOnlySpan<int> Edges => _edges;

    /// <summary>How many bands the edges make: one more than the edges; 0 for no filter.</summary>
    public int BandCount => _edges is null ? 0 : _edges.Length + 1;

    /// <summary>Whether band <paramref name="bandIndex"/> passes; false for an index out of range.</summary>
    public bool IsSelected(int bandIndex) => (uint)bandIndex < (uint)BandCount && (_bands & (1u << bandIndex)) != 0;

    /// <summary>An empty field (a date with no value) passes too.</summary>
    public bool AcceptsEmpty => IsUnrestricted || (_flags & AcceptsEmptyFlag) != 0;

    /// <summary>The same bands, and empty fields pass too.</summary>
    public Aging OrEmpty() => IsUnrestricted ? this : new(_edges!, _bands, _direction, (byte)(_flags | AcceptsEmptyFlag));

    /// <summary>The same bands, and empty fields do not pass.</summary>
    public Aging WithoutEmpty() => IsUnrestricted ? this : new(_edges!, _bands, _direction, (byte)(_flags & ~AcceptsEmptyFlag));

    /// <summary>
    /// Already canonical: equal rules have equal values (05 §2.4). Two rules with other edges may pass the same days
    /// (<c>Standard.Select(4)</c> and <c>OlderThan(90)</c>); compare their resolved days for that.
    /// </summary>
    public Aging Canonical() => this;

    /// <summary>
    /// The days the selected bands mean in <paramref name="now"/>'s calendar, and until when (⚑FL112): today is the place's
    /// date at <see cref="CalendarNow.Now"/>, valid until the first instant of tomorrow in its zone. A guarding use passes
    /// <see cref="CalendarNow.TryForGuard"/>'s trusted now (⚑T17). No filter resolves to every day, never expiring, with or
    /// without a calendar.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="now"/> is <see langword="default"/> (no calendar).</exception>
    public ResolvedDays Resolve(in CalendarNow now)
    {
        var edges = _edges;
        if (edges is null) return new ResolvedDays(default, DateTimeOffset.MaxValue);
        var calendar = now.Calendar ?? throw new ArgumentException("A default CalendarNow has no calendar to resolve in.", nameof(now));
        var today = calendar.Today(now.Now);
        var ranges = new ValueRange<DateOnly>[edges.Length + 1];
        var count = 0;
        for (var band = 0; band <= edges.Length; band++)
            if ((_bands & (1u << band)) != 0 && TryBandDays(edges, band, today.DayNumber, out var days)) ranges[count++] = days;
        var set = RangeSet.AnyOf<DateOnly>(ranges.AsSpan(0, count));
        return new ResolvedDays(AcceptsEmpty ? set.OrEmpty() : set, calendar.StartOfDay(today.AddDays(1)));
    }

    // The days of one band: ages from the edge before + 1 to the band's edge (band 0 has no low age, the last no high one),
    // turned into dates from today. An end beyond DateOnly's range is left open; a band wholly beyond it has no day.
    private bool TryBandDays(int[] edges, int band, long today, out ValueRange<DateOnly> days)
    {
        long? lowAge = band == 0 ? null : edges[band - 1] + 1L;
        long? highAge = band == edges.Length ? null : edges[band];
        long? first, last;
        if (_direction == AgingDirection.Past) (first, last) = (today - highAge, today - lowAge);
        else (first, last) = (today + lowAge, today + highAge);

        days = default;
        long min = DateOnly.MinValue.DayNumber, max = DateOnly.MaxValue.DayNumber;
        if (first > max || last < min) return false;
        if (first < min) first = null;
        if (last > max) last = null;
        days = (first, last) switch
        {
            ({ } a, { } b) => ValueRange.Between(DateOnly.FromDayNumber((int)a), DateOnly.FromDayNumber((int)b)),
            ({ } a, null) => ValueRange.AtLeast(DateOnly.FromDayNumber((int)a)),
            (null, { } b) => ValueRange.AtMost(DateOnly.FromDayNumber((int)b)),
            (null, null) => ValueRange<DateOnly>.Unrestricted,
        };
        days = days.WithoutEmpty();
        return true;
    }

    // The one place an aging is built: checks the limits and normalizes, so equal rules have equal fields.
    internal static FilterProblem Make(AgingDirection direction, ReadOnlySpan<int> edges, ReadOnlySpan<int> bandIndexes,
        bool acceptsEmpty, out Aging aging)
    {
        aging = default;
        if ((uint)direction > (uint)AgingDirection.Future || edges.IsEmpty) return FilterProblem.Malformed;
        if (edges.Length > MaxEdges) return FilterProblem.TooManyValues;
        for (var i = 0; i < edges.Length; i++)
            if ((uint)edges[i] > MaxDays || (i > 0 && edges[i] <= edges[i - 1])) return FilterProblem.Malformed;
        var all = AllBands(edges.Length + 1);
        var bands = all;
        if (!bandIndexes.IsEmpty && !TryMask(bandIndexes, edges.Length + 1, out bands)) return FilterProblem.Malformed;
        aging = new Aging(edges.ToArray(), bands, direction, acceptsEmpty ? AcceptsEmptyFlag : (byte)0);
        return FilterProblem.None;
    }

    private static uint AllBands(int count) => count >= 32 ? uint.MaxValue : (1u << count) - 1;

    private static bool TryMask(ReadOnlySpan<int> bandIndexes, int count, out uint mask)
    {
        mask = 0;
        foreach (var index in bandIndexes)
        {
            if ((uint)index >= (uint)count) return false;
            mask |= 1u << index;
        }
        return true;
    }

    // The rule age>N: one past edge, its last band only.
    internal bool IsOlderThan => _edges is { Length: 1 } && _direction == AgingDirection.Past && _bands == 2;

    internal bool HasEveryBand => _edges is not null && _bands == AllBands(_edges.Length + 1);

    /// <summary>
    /// Appends the type and the rule, not its resolved days, to a stable hash (05 §2.4): format version, type tag,
    /// direction, flags, edge count, each edge, the selected-band mask.
    /// </summary>
    public void AppendTo(ref StableHash64 hash)
    {
        FilterHash.Begin(ref hash, FilterTypeTag.Aging);
        hash.Append((byte)_direction);
        hash.Append(_flags);
        var edges = Edges;
        hash.Append(edges.Length);
        foreach (var edge in edges) hash.Append(edge);
        hash.Append(unchecked((int)_bands));
    }

    public static bool operator ==(Aging a, Aging b) => a.Equals(b);

    public static bool operator !=(Aging a, Aging b) => !a.Equals(b);

    /// <summary>The same edges, direction, selected bands and empties bit.</summary>
    public bool Equals(Aging other)
        => _bands == other._bands && _direction == other._direction && _flags == other._flags
            && (_edges is null ? other._edges is null : other._edges is not null && _edges.AsSpan().SequenceEqual(other._edges));

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Aging other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(_bands);
        hash.Add(_direction);
        hash.Add(_flags);
        hash.AddBytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(Edges));
        return hash.ToHashCode();
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<Aging>.Write(in Aging value, ref LogWriter writer, ushort field)
    {
        Span<char> buffer = stackalloc char[MaxTextLength];
        value.TryFormat(buffer, out var written, default, null);
        writer.Write(field, buffer[..written]);
    }
}
