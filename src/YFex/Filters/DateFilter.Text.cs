using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using YFex.Diagnostics;
using YFex.Helpers;
using YFex.Primitives.Collections;
using YFex.Time;

namespace YFex.Filters;

// Canonical form, hash, text and FilterSpec of core's filter unions (⚑FL124–FL126, 03 §6, 05 §2.4, §6.1). A union is its
// active case: a case with no restriction is NoFilter, one that tests only presence is the first case with the same bits;
// the text and hash are the case's own; reading tries the cases in an order where none misreads another's text.
public readonly partial struct DateFilter : IContextualFilter<DateFilter, CalendarNow, ResolvedDays>, ILogValue<DateFilter>
{
    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static DateFilter Unrestricted => default;

    /// <summary>No filter: <see cref="NoFilter"/>, or a case with no restriction.</summary>
    public bool IsUnrestricted => this switch
    {
        NoFilter => true,
        ValueRange<DateOnly> range => range.IsUnrestricted,
        Period period => period.IsUnrestricted,
        Aging aging => aging.IsUnrestricted,
    };

    /// <summary>No filter (<see cref="IValueObject"/>): a form shows it as an empty editor.</summary>
    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>One value per meaning (⚑FL124): a case with no restriction becomes <see cref="NoFilter"/>, any other its own canonical form.</summary>
    public DateFilter Canonical() => this switch
    {
        NoFilter => default,
        ValueRange<DateOnly> range => range.IsUnrestricted ? default(DateFilter) : range.Canonical(),
        Period period => period.IsUnrestricted ? default(DateFilter) : period.Canonical(),
        Aging aging => aging.IsUnrestricted ? default(DateFilter) : aging.Canonical(),
    };

    /// <summary>Appends the canonical case's own hash (⚑FL124): <c>DateFilter(Period.ThisMonth)</c> hashes as <c>Period.ThisMonth</c>.</summary>
    public void AppendTo(ref StableHash64 hash)
        => _ = Canonical() switch
        {
            NoFilter none => FilterUnionCases.Hash(none, ref hash),
            ValueRange<DateOnly> range => FilterUnionCases.Hash(range, ref hash),
            Period period => FilterUnionCases.Hash(period, ref hash),
            Aging aging => FilterUnionCases.Hash(aging, ref hash),
        };

    /// <summary>The case's compact text (⚑FL125): <c>this-month</c>, <c>2026-01-01..2026-01-31</c>, <c>age&gt;90</c>; <c>""</c> is no filter.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => FilterUnionCases.ToString(this);

    /// <summary>Writes the case's compact text, invariant whatever <paramref name="provider"/> says.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => this switch
        {
            NoFilter none => FilterUnionCases.TryFormat(none, destination, out charsWritten),
            ValueRange<DateOnly> range => FilterUnionCases.TryFormat(range, destination, out charsWritten),
            Period period => FilterUnionCases.TryFormat(period, destination, out charsWritten),
            Aging aging => FilterUnionCases.TryFormat(aging, destination, out charsWritten),
        };

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => FilterUnionCases.TryFormatUtf8(this, utf8Destination, out bytesWritten);

    public static DateFilter Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static DateFilter Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result, out var problem) ? result : throw new FormatException($"\"{s}\" is not a date filter ({problem}).");

    public static DateFilter Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a date filter.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out DateFilter result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result, out _);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DateFilter result) => TryParse(s, provider, out result, out _);

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out DateFilter result)
        => FilterUnionCases.TryParseUtf8(utf8Text, provider, out result);

    /// <summary>
    /// Reads the text of any case (⚑FL125): <c>""</c> is no filter; <c>empty</c>, <c>!empty</c>, <c>nothing</c> a range;
    /// then a period, an aging, a range. Text no case reads reports the range's problem (an inverted range says so).
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DateFilter result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = s.Trim();
        if (s.IsEmpty) return true;
        if (!FilterUnionCases.IsPresenceWord(s))
        {
            if (Period.TryParse(s, provider, out var period, out _)) return Found(period, out result);
            if (Aging.TryParse(s, provider, out var aging, out _)) return Found(aging, out result);
        }
        if (!ValueRange<DateOnly>.TryParse(s, provider, out var range, out problem)) return false;
        return Found(range, out result);
    }

    private static bool Found(DateFilter value, out DateFilter result)
    {
        result = value;
        return true;
    }

    /// <summary>
    /// The canonical case's <see cref="FilterSpec"/> (⚑FL125): a range's classic operator, a period's or aging's <c>Rule</c>;
    /// <see langword="null"/> for no filter.
    /// </summary>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Canonical() switch
        {
            NoFilter => null,
            ValueRange<DateOnly> range => range.ToFilterSpec(path),
            Period period => period.ToFilterSpec(path),
            Aging aging => aging.ToFilterSpec(path),
        };
    }

    /// <summary>Reads <c>Rule</c> as the union's text (⚑FL125); every other operator as the range case reads it.</summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out DateFilter result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.Operator == FilterOperator.Rule)
        {
            if (spec.Value is { } text) return TryParse(text, CultureInfo.InvariantCulture, out result, out problem);
            return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
        }
        if (!ValueRange<DateOnly>.TryFromFilterSpec(spec, out var range, out problem)) return FilterSpecs.Fail(problem, out result, out _);
        return Found(range, out result);
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<DateFilter>.Write(in DateFilter value, ref LogWriter writer, ushort field) => FilterUnionCases.Log(value, ref writer, field);
}

public readonly partial struct InstantFilter : IContextualFilter<InstantFilter, CalendarNow, ResolvedInstants>, ILogValue<InstantFilter>
{
    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static InstantFilter Unrestricted => default;

    /// <summary>No filter: <see cref="NoFilter"/>, or a case with no restriction.</summary>
    public bool IsUnrestricted => this switch
    {
        NoFilter => true,
        ValueRange<DateTimeOffset> range => range.IsUnrestricted,
        Period period => period.IsUnrestricted,
        TimeWindow window => window.IsUnrestricted,
        WeekdaySet days => days.IsUnrestricted,
    };

    /// <summary>No filter (<see cref="IValueObject"/>): a form shows it as an empty editor.</summary>
    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>
    /// One value per meaning (⚑FL124): a case with no restriction becomes <see cref="NoFilter"/>; a window or weekday set
    /// that leaves no time or day out (<c>empty</c>, <c>!empty</c>, <c>nothing</c>) becomes the range with the same bits.
    /// </summary>
    public InstantFilter Canonical() => this switch
    {
        NoFilter => default,
        ValueRange<DateTimeOffset> range => range.IsUnrestricted ? default(InstantFilter) : range.Canonical(),
        Period period => period.IsUnrestricted ? default(InstantFilter) : period.Canonical(),
        TimeWindow window => window.IsUnrestricted ? default(InstantFilter)
            : window.HasWindow ? window
            : PresenceRange(window.Matches(TimeOnly.MinValue), window.AcceptsEmpty),
        WeekdaySet days => days.IsUnrestricted ? default(InstantFilter)
            : days.Count is 0 or 7 ? PresenceRange(days.Count == 7, days.AcceptsEmpty)
            : days,
    };

    // A bare default or mixed case types in a conditional take a case's type, not the union's: keep every arm an InstantFilter.
    private static InstantFilter PresenceRange(bool present, bool empty) => (ValueRange<DateTimeOffset>)Presence(present, empty);

    /// <summary>Appends the canonical case's own hash (⚑FL124).</summary>
    public void AppendTo(ref StableHash64 hash)
        => _ = Canonical() switch
        {
            NoFilter none => FilterUnionCases.Hash(none, ref hash),
            ValueRange<DateTimeOffset> range => FilterUnionCases.Hash(range, ref hash),
            Period period => FilterUnionCases.Hash(period, ref hash),
            TimeWindow window => FilterUnionCases.Hash(window, ref hash),
            WeekdaySet days => FilterUnionCases.Hash(days, ref hash),
        };

    /// <summary>The case's compact text (⚑FL125): <c>22:00..06:00</c>, <c>sat,sun</c>, <c>today</c>, an ISO instant range; <c>""</c> is no filter.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => FilterUnionCases.ToString(this);

    /// <summary>Writes the case's compact text, invariant whatever <paramref name="provider"/> says.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => this switch
        {
            NoFilter none => FilterUnionCases.TryFormat(none, destination, out charsWritten),
            ValueRange<DateTimeOffset> range => FilterUnionCases.TryFormat(range, destination, out charsWritten),
            Period period => FilterUnionCases.TryFormat(period, destination, out charsWritten),
            TimeWindow window => FilterUnionCases.TryFormat(window, destination, out charsWritten),
            WeekdaySet days => FilterUnionCases.TryFormat(days, destination, out charsWritten),
        };

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => FilterUnionCases.TryFormatUtf8(this, utf8Destination, out bytesWritten);

    public static InstantFilter Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static InstantFilter Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result, out var problem) ? result : throw new FormatException($"\"{s}\" is not an instant filter ({problem}).");

    public static InstantFilter Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not an instant filter.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out InstantFilter result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result, out _);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out InstantFilter result) => TryParse(s, provider, out result, out _);

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out InstantFilter result)
        => FilterUnionCases.TryParseUtf8(utf8Text, provider, out result);

    /// <summary>
    /// Reads the text of any case (⚑FL125): <c>""</c> is no filter; <c>empty</c>, <c>!empty</c>, <c>nothing</c> a range;
    /// then weekdays, a window, a period, a range of ISO instants (⚑FL123). Text no case reads reports the range's problem.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out InstantFilter result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = s.Trim();
        if (s.IsEmpty) return true;
        if (!FilterUnionCases.IsPresenceWord(s))
        {
            if (WeekdaySet.TryParse(s, provider, out var days, out _)) return Found(days, out result);
            if (TimeWindow.TryParse(s, provider, out var window, out _)) return Found(window, out result);
            if (Period.TryParse(s, provider, out var period, out _)) return Found(period, out result);
        }
        if (!ValueRange<DateTimeOffset>.TryParse(s, provider, out var range, out problem)) return false;
        return Found(range, out result);
    }

    private static bool Found(InstantFilter value, out InstantFilter result)
    {
        result = value;
        return true;
    }

    /// <summary>
    /// The canonical case's <see cref="FilterSpec"/> (⚑FL125, ⚑FL126): a range's classic operator; any other case's
    /// <c>Rule</c> with its text, so it reads back; <see langword="null"/> for no filter.
    /// </summary>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Canonical() switch
        {
            NoFilter => null,
            ValueRange<DateTimeOffset> range => range.ToFilterSpec(path),
            Period period => period.ToFilterSpec(path),
            TimeWindow window => FilterUnionCases.AsRule(window.ToFilterSpec(path), path, window),
            WeekdaySet days => FilterUnionCases.AsRule(days.ToFilterSpec(path), path, days),
        };
    }

    /// <summary>Reads <c>Rule</c> as the union's text (⚑FL125); every other operator as the range case reads it.</summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out InstantFilter result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.Operator == FilterOperator.Rule)
        {
            if (spec.Value is { } text) return TryParse(text, CultureInfo.InvariantCulture, out result, out problem);
            return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
        }
        if (!ValueRange<DateTimeOffset>.TryFromFilterSpec(spec, out var range, out problem)) return FilterSpecs.Fail(problem, out result, out _);
        return Found(range, out result);
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<InstantFilter>.Write(in InstantFilter value, ref LogWriter writer, ushort field) => FilterUnionCases.Log(value, ref writer, field);
}
