using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Filters;

/// <summary>
/// A window in the time of day that may wrap midnight (filters ⚑FL30, 03 §4): night sales <c>22:00..06:00</c>, opening
/// hours <c>08:00..18:00</c>. It tests a local <see cref="TimeOnly"/> (⚑FL115); an instant field's local time in the
/// calendar's zone is read by <c>InstantFilter</c>'s resolution. The start is included and the end excluded (⚑FL116), so
/// shifts tile and the complement is a window again. <see langword="default"/> is no filter.
/// </summary>
/// <remarks>
/// Text (⚑FL118): <c>""</c> no filter, <c>22:00..06:00</c>, <c>08:00..18:00|empty</c> (empty fields too), <c>empty</c>,
/// <c>!empty</c> (any time), <c>nothing</c>; times <c>HH:mm</c>, with seconds or a fraction only when set. JSON:
/// <see langword="null"/>, <c>{ "timeOfDay": ["22:00", "06:00"] }</c> with <c>"empty": true</c> beside it, and the
/// empties shortcuts of every filter. Term (⚑FL117): a <see cref="FilterTerm.Range"/> of <see cref="TimeOnly"/>, or
/// <see cref="FilterTerm.AnyOf"/> of the two pieces of a window that wraps midnight.
/// </remarks>
/// <example><code>
/// new SalesSearch(At: TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0)));     // night sales
/// var day = !TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0));               // 06:00..22:00
/// </code></example>
[JsonConverter(typeof(TimeWindowJsonConverter))]
[UnionCaseJson(Keys = [FilterJsonNames.Keys.TimeOfDay], SharedKeys = [FilterJsonNames.Keys.Empty, FilterJsonNames.Keys.Nothing])]
public readonly partial struct TimeWindow : IFilter<TimeWindow, TimeOnly>, ILogValue<TimeWindow>
{
    // Flags chosen so that default (0) is no filter: every time, empty fields too.
    private const byte WindowFlag = 1;
    private const byte NoTimesFlag = 2;
    private const byte RejectsEmptyFlag = 4;

    private const long Day = TimeSpan.TicksPerDay;

    private readonly TimeOnly _start;
    private readonly TimeOnly _end;
    private readonly byte _flags;

    private TimeWindow(TimeOnly start, TimeOnly end, byte flags)
    {
        _start = start;
        _end = end;
        _flags = flags;
    }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static TimeWindow Unrestricted => default;

    /// <summary>No time and no empty field passes.</summary>
    public static TimeWindow Nothing => new(default, default, NoTimesFlag | RejectsEmptyFlag);

    /// <summary>
    /// From <paramref name="start"/> (included) to <paramref name="end"/> (excluded), wrapping midnight when the end is
    /// earlier; empty fields do not pass. <c>Between(22:00, 00:00)</c> runs to the end of the day.
    /// </summary>
    /// <exception cref="ArgumentException">The ends are equal: the whole day is <see cref="Unrestricted"/> or <c>!empty</c> (⚑FL116).</exception>
    public static TimeWindow Between(TimeOnly start, TimeOnly end)
    {
        if (start == end) throw new ArgumentException("A time window's ends differ; the whole day is TimeWindow.Unrestricted.", nameof(end));
        return new(start, end, WindowFlag | RejectsEmptyFlag);
    }

    /// <summary>No filter: every time and every empty field passes.</summary>
    public bool IsUnrestricted => _flags == 0;

    /// <summary>No time and no empty field passes.</summary>
    public bool AllowsNothing => _flags == (NoTimesFlag | RejectsEmptyFlag);

    /// <summary>An empty field (a <see cref="Nullable{T}"/> time with no value) passes.</summary>
    public bool AcceptsEmpty => (_flags & RejectsEmptyFlag) == 0;

    /// <summary>No filter (<see cref="IValueObject"/>): a form shows it as an empty editor.</summary>
    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>A window with two ends; false for no filter, any time (<c>!empty</c>) and no time (<c>empty</c>, <c>nothing</c>).</summary>
    public bool HasWindow => (_flags & WindowFlag) != 0;

    /// <summary>The first time that passes; midnight when there is no window.</summary>
    public TimeOnly Start => _start;

    /// <summary>The first time after the window that does not pass; midnight when there is no window or it runs to the end of the day.</summary>
    public TimeOnly End => _end;

    /// <summary>The window crosses midnight (<c>22:00..06:00</c>); <c>22:00..00:00</c> ends at midnight and does not.</summary>
    public bool WrapsMidnight => HasWindow && _end != TimeOnly.MinValue && _end < _start;

    /// <summary>The same times, and empty fields pass too.</summary>
    public TimeWindow OrEmpty() => new(_start, _end, (byte)(_flags & ~RejectsEmptyFlag));

    /// <summary>The same times, and empty fields do not pass.</summary>
    public TimeWindow WithoutEmpty() => new(_start, _end, (byte)(_flags | RejectsEmptyFlag));

    /// <summary>Whether <paramref name="time"/> passes. Never boxes, allocates or throws.</summary>
    public bool Matches(in TimeOnly time)
    {
        if ((_flags & WindowFlag) == 0) return (_flags & NoTimesFlag) == 0;
        var t = time.Ticks;
        var start = _start.Ticks;
        var end = _end.Ticks;
        return end > start || end == 0
            ? t >= start && (end == 0 || t < end)
            : t >= start || t < end;
    }

    /// <summary>
    /// Both must hold. False when the times of both are two separate windows (<c>22:00..06:00</c> and
    /// <c>04:00..23:00</c>): the caller keeps both filters (05 §2.1).
    /// </summary>
    public static bool TryIntersect(in TimeWindow a, in TimeWindow b, out TimeWindow result)
    {
        var rejectsEmpty = (byte)((a._flags | b._flags) & RejectsEmptyFlag);
        if (a.HasNoTimes || b.HasNoTimes)
        {
            result = new(default, default, (byte)(NoTimesFlag | rejectsEmpty));
            return true;
        }
        if (!a.HasWindow || !b.HasWindow)
        {
            var window = a.HasWindow ? a : b;
            result = new(window._start, window._end, (byte)((window._flags & WindowFlag) | rejectsEmpty));
            return true;
        }

        Span<Arc> left = stackalloc Arc[2];
        Span<Arc> right = stackalloc Arc[2];
        Span<Arc> both = stackalloc Arc[4];
        left = left[..a.Arcs(left)];
        right = right[..b.Arcs(right)];
        var count = 0;
        foreach (var l in left)
            foreach (var r in right)
            {
                var low = Math.Max(l.Low, r.Low);
                var high = Math.Min(l.High, r.High);
                if (low < high) both[count++] = new Arc(low, high);
            }
        both = both[..count];
        both.Sort(static (x, y) => x.Low.CompareTo(y.Low));

        switch (count)
        {
            case 0:
                result = new(default, default, (byte)(NoTimesFlag | rejectsEmpty));
                return true;
            case 1:
                result = new(new TimeOnly(both[0].Low), new TimeOnly(both[0].High % Day), (byte)(WindowFlag | rejectsEmpty));
                return true;
            case 2 when both[0].Low == 0 && both[1].High == Day:
                result = new(new TimeOnly(both[1].Low), new TimeOnly(both[0].High), (byte)(WindowFlag | rejectsEmpty));
                return true;
            default:
                result = default;
                return false;
        }
    }

    /// <summary>
    /// Every time and empty field <paramref name="other"/> lets pass, this lets pass too: arc containment on the 24-hour
    /// clock (05 §2.1).
    /// </summary>
    public bool Covers(in TimeWindow other)
    {
        if (other.AcceptsEmpty && !AcceptsEmpty) return false;
        if (other.HasNoTimes || !(HasWindow || HasNoTimes)) return true;
        if (HasNoTimes || !other.HasWindow) return false;

        Span<Arc> mine = stackalloc Arc[2];
        Span<Arc> theirs = stackalloc Arc[2];
        mine = mine[..Arcs(mine)];
        theirs = theirs[..other.Arcs(theirs)];
        foreach (var arc in theirs)
        {
            var inside = false;
            foreach (var outer in mine)
                if (outer.Low <= arc.Low && arc.High <= outer.High)
                {
                    inside = true;
                    break;
                }
            if (!inside) return false;
        }
        return true;
    }

    /// <summary>Already canonical: one value per meaning.</summary>
    public TimeWindow Canonical() => this;

    /// <summary>Appends the type and its meaning to a stable hash (05 §2.4): format version, type tag, flags, then start and end ticks of a window.</summary>
    public void AppendTo(ref StableHash64 hash)
    {
        FilterHash.Begin(ref hash, FilterTypeTag.TimeWindow);
        hash.Append(_flags);
        if (!HasWindow) return;
        hash.Append(_start.Ticks);
        hash.Append(_end.Ticks);
    }

    /// <summary>
    /// The untyped twin (⚑FL117): <see cref="FilterTerm.Range"/> from the start (included) to the end (excluded), an end at
    /// midnight left open; <see cref="FilterTerm.AnyOf"/> of <c>[00:00, end)</c> and <c>[start, …)</c> for a window that
    /// wraps midnight; <see cref="FilterTerm.All"/> / <see cref="FilterTerm.Nothing"/> with the empties bit otherwise.
    /// </summary>
    public FilterTerm ToTerm()
    {
        if (!HasWindow)
            return HasNoTimes
                ? AcceptsEmpty ? FilterTerm.EmptyOnly : FilterTerm.None
                : AcceptsEmpty ? FilterTerm.Unrestricted : FilterTerm.NotEmpty;
        if (!WrapsMidnight) return Piece(_start, _end, AcceptsEmpty);
        return new FilterTerm.AnyOf(
            [Piece(TimeOnly.MinValue, _end, acceptsEmpty: false), Piece(_start, TimeOnly.MinValue, acceptsEmpty: false)],
            AcceptsEmpty);
    }

    // [low, high) of the day: a low end at midnight and a high end at midnight (the end of the day) are left open.
    private static FilterTerm.Range Piece(TimeOnly low, TimeOnly high, bool acceptsEmpty) => new(
        low == TimeOnly.MinValue ? RawValue.None : RawValue.From(low), low != TimeOnly.MinValue,
        high == TimeOnly.MinValue ? RawValue.None : RawValue.From(high), false,
        false, acceptsEmpty);

    /// <summary>
    /// The complement (05 §2.1): the window from the end to the start, any time ↔ no time, and the empties bit flips (as
    /// <see cref="ValueSet{T}"/>'s, ⚑FL83).
    /// </summary>
    public static TimeWindow operator !(TimeWindow a)
    {
        var rejectsEmpty = (byte)(~a._flags & RejectsEmptyFlag);
        if (a.HasWindow) return new(a._end, a._start, (byte)(WindowFlag | rejectsEmpty));
        return new(default, default, (byte)((a.HasNoTimes ? 0 : NoTimesFlag) | rejectsEmpty));
    }

    /// <summary><see cref="Filter.Empty"/>, <see cref="Filter.NotEmpty"/>: the target picks the type (01 §9).</summary>
    public static implicit operator TimeWindow(EmptyMatch match)
        => new(default, default, (byte)((match.AcceptsPresent ? 0 : NoTimesFlag) | (match.AcceptsEmpty ? 0 : RejectsEmptyFlag)));

    public static bool operator ==(TimeWindow a, TimeWindow b) => a.Equals(b);

    public static bool operator !=(TimeWindow a, TimeWindow b) => !a.Equals(b);

    public bool Equals(TimeWindow other) => _flags == other._flags && _start == other._start && _end == other._end;

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is TimeWindow other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(_flags, _start, _end);

    /// <summary>The window as a <see cref="FilterSpec"/> of <paramref name="path"/>: <c>Rule</c> with the text (⚑FL117), the empties shortcuts, or <see langword="null"/>.</summary>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return HasWindow
            ? FilterSpecs.Rule(path, this)
            : FilterSpecs.Empties(path, this, IsUnrestricted, AllowsNothing, AcceptsEmpty);
    }

    /// <summary>
    /// Reads <c>Rule</c> (this type's text), <c>IsEmpty</c> and <c>IsNotEmpty</c> (⚑FL117); any other operator is
    /// <see cref="FilterProblem.NotSupported"/>: a classic <c>Between</c> includes both ends and cannot wrap.
    /// </summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out TimeWindow result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (FilterSpecs.TryCommon<TimeWindow, TimeOnly>(spec, out result, out problem, out var handled) || handled)
            return problem == FilterProblem.None;
        return FilterSpecs.NotSupported(out result, out problem);
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<TimeWindow>.Write(in TimeWindow value, ref LogWriter writer, ushort field)
    {
        Span<char> buffer = stackalloc char[MaxTextLength];
        value.TryFormat(buffer, out var written, default, null);
        writer.Write(field, buffer[..written]);
    }

    private bool HasNoTimes => (_flags & NoTimesFlag) != 0;

    internal static TimeWindow FromEnds(TimeOnly start, TimeOnly end, bool acceptsEmpty)
        => new(start, end, (byte)(WindowFlag | (acceptsEmpty ? 0 : RejectsEmptyFlag)));

    // The window's times as one or two [Low, High) arcs of ticks on [0, Day).
    private int Arcs(Span<Arc> arcs)
    {
        var start = _start.Ticks;
        var end = _end.Ticks == 0 ? Day : _end.Ticks;
        if (end > start)
        {
            arcs[0] = new Arc(start, end);
            return 1;
        }
        arcs[0] = new Arc(0, end);
        arcs[1] = new Arc(start, Day);
        return 2;
    }

    private readonly record struct Arc(long Low, long High);
}
