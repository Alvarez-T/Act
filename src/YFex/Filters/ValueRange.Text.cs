using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace YFex.Filters;

// The compact text of a range (filters ⚑FL48, 02 §1): deep links, saved views, logs, the grid's filter row.
//   ""            no filter            100..500   both included      [100..500)  (100..500]  (100..500)
//   100 or =100   exactly              100..      >= 100             ..500       <= 500
//   >100 >=100    low end only         <500 <=500 high end only      a/b, a/..   instants: ISO 8601 half-open
//   |empty        suffix: empty fields pass too;  empty, !empty, nothing: no value end
// Ends use T's invariant text, ISO 8601 for dates and times; % | ( ) [ ] inside an end are %-escaped. A partitioned T
// (Money) writes fixed ends with their partition (BRL 10.00..BRL 20.00) and ends in the field's partition bare (10.00..20.00);
// a bare end reads as the field's partition, and one end with a partition fixes both (USD 10..20; ⚑FL87).
public readonly partial struct ValueRange<T>
{
    private const string EmptySuffix = "|empty";
    private const string EmptyText = "empty";
    private const string NotEmptyText = "!empty";
    private const string NothingText = "nothing";

    /// <summary>The compact text (02 §1): <c>100..500</c>, <c>&gt;100</c>, <c>[a..b)</c>, <c>100|empty</c>; <c>""</c> is no filter.</summary>
    public override string ToString()
    {
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, out var written, default, null)) return new string(buffer[..written]);
        for (var size = 1024; ; size *= 4)
        {
            var array = ArrayPool<char>.Shared.Rent(size);
            try
            {
                if (TryFormat(array, out written, default, null)) return new string(array, 0, written);
            }
            finally
            {
                ArrayPool<char>.Shared.Return(array);
            }
        }
    }

    /// <summary>The compact text; <paramref name="format"/> and <paramref name="formatProvider"/> are ignored (always invariant).</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    /// <summary>Writes the compact text, invariant whatever <paramref name="provider"/> says.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => TryFormatText(destination, out charsWritten, inList: false);

    // One band of a RangeSet<T>'s text: ends also escape ',' and '!', which separate and negate bands there.
    internal bool TryFormatBand(Span<char> destination, out int charsWritten) => TryFormatText(destination, out charsWritten, inList: true);

    private bool TryFormatText(Span<char> destination, out int charsWritten, bool inList)
    {
        var sink = new TextSink(destination, withPartition: !IsInFieldPartition, inList);
        var flags = _flags;
        if ((flags & RangeFlags.NoValues) != 0) sink.Append(AcceptsEmpty ? EmptyText : NothingText);
        else if (!HasEnds) sink.Append(AcceptsEmpty ? "" : NotEmptyText);
        else
        {
            var lowExcluded = (flags & RangeFlags.LowExcluded) != 0;
            var highExcluded = (flags & RangeFlags.HighExcluded) != 0;
            if (HasLow && HasHigh)
            {
                if (!lowExcluded && !highExcluded && _low.CompareTo(_high) == 0) sink.AppendEnd(in _low);
                else if (!lowExcluded && !highExcluded)
                {
                    sink.AppendEnd(in _low);
                    sink.Append("..");
                    sink.AppendEnd(in _high);
                }
                else
                {
                    sink.Append(lowExcluded ? "(" : "[");
                    sink.AppendEnd(in _low);
                    sink.Append("..");
                    sink.AppendEnd(in _high);
                    sink.Append(highExcluded ? ")" : "]");
                }
            }
            else if (HasLow)
            {
                if (lowExcluded) sink.Append(">");
                sink.AppendEnd(in _low);
                if (!lowExcluded) sink.Append("..");
            }
            else
            {
                sink.Append(highExcluded ? "<" : "..");
                sink.AppendEnd(in _high);
            }
            if (AcceptsEmpty) sink.Append(EmptySuffix);
        }
        charsWritten = sink.Written;
        return sink.Fits;
    }

    /// <summary>Writes the compact text as UTF-8.</summary>
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, out var written, format, provider))
            return Encoding.UTF8.TryGetBytes(buffer[..written], utf8Destination, out bytesWritten);
        return Encoding.UTF8.TryGetBytes(ToString(), utf8Destination, out bytesWritten);
    }

    public static ValueRange<T> Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    /// <summary>Reads the compact text.</summary>
    /// <exception cref="FormatException">The text is not a range of <typeparamref name="T"/>, or its ends are inverted, empty or incomparable.</exception>
    public static ValueRange<T> Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result, out var problem)
            ? result
            : throw new FormatException($"\"{s}\" is not a range of {typeof(T).Name}: {problem}.");

    public static ValueRange<T> Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a range of {typeof(T).Name}.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ValueRange<T> result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result, out _);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ValueRange<T> result)
        => TryParse(s, provider, out result, out _);

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out ValueRange<T> result)
    {
        char[]? rented = null;
        var chars = utf8Text.Length <= 256 ? stackalloc char[256] : (rented = ArrayPool<char>.Shared.Rent(utf8Text.Length));
        try
        {
            if (!Encoding.UTF8.TryGetChars(utf8Text, chars, out var count))
            {
                result = default;
                return false;
            }
            return TryParse(chars[..count], provider, out result, out _);
        }
        finally
        {
            if (rented is not null) ArrayPool<char>.Shared.Return(rented);
        }
    }

    /// <summary>
    /// Reads the compact text, ignoring case of the keywords and surrounding white space; ends use
    /// <typeparamref name="T"/>'s invariant text whatever <paramref name="provider"/> says. <paramref name="problem"/> says
    /// why it failed: <see cref="FilterProblem.Malformed"/>, <see cref="FilterProblem.InvertedRange"/>,
    /// <see cref="FilterProblem.EmptyRange"/> or <see cref="FilterProblem.IncomparableEnds"/> (01 §10).
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ValueRange<T> result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = s.Trim();
        if (s.IsEmpty) return true;
        if (s.Equals(EmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.Empty, out result);
        if (s.Equals(NotEmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.NotEmpty, out result);
        if (s.Equals(NothingText, StringComparison.OrdinalIgnoreCase)) return Found(Nothing, out result);

        var rejectsEmpty = true;
        if (s.EndsWith(EmptySuffix, StringComparison.OrdinalIgnoreCase))
        {
            s = s[..^EmptySuffix.Length].TrimEnd();
            rejectsEmpty = false;
        }
        if (!TryParseBody(s, out var hasLow, out var low, out var lowBare, out var lowExcluded, out var hasHigh, out var high,
                out var highBare, out var highExcluded))
        {
            problem = FilterProblem.Malformed;
            return false;
        }
        problem = BuildRead(hasLow, low, lowBare, lowExcluded, hasHigh, high, highBare, highExcluded, rejectsEmpty, out result);
        return problem == FilterProblem.None;
    }

    private static bool Found(ValueRange<T> value, out ValueRange<T> result)
    {
        result = value;
        return true;
    }

    private static bool TryParseBody(ReadOnlySpan<char> s, out bool hasLow, out T low, out bool lowBare, out bool lowExcluded,
        out bool hasHigh, out T high, out bool highBare, out bool highExcluded)
    {
        hasLow = hasHigh = lowExcluded = highExcluded = lowBare = highBare = false;
        low = high = default!;
        if (s.IsEmpty) return false;
        if (s.StartsWith(">=")) return hasLow = TryParseEnd(s[2..], out low, out lowBare);
        if (s.StartsWith("<=")) return hasHigh = TryParseEnd(s[2..], out high, out highBare);
        if (s[0] == '>') return hasLow = lowExcluded = TryParseEnd(s[1..], out low, out lowBare);
        if (s[0] == '<') return hasHigh = highExcluded = TryParseEnd(s[1..], out high, out highBare);
        if (s[0] == '=') return Exactly(s[1..], out hasLow, out low, out lowBare, out hasHigh, out high, out highBare);
        if (s.Length >= 2 && s[0] is '(' or '[' && s[^1] is ')' or ']')
        {
            var inner = s[1..^1];
            var dots = inner.IndexOf("..");
            if (dots < 0) return false;
            lowExcluded = s[0] == '(';
            highExcluded = s[^1] == ')';
            hasLow = hasHigh = true;
            return TryParseEnd(inner[..dots], out low, out lowBare) && TryParseEnd(inner[(dots + 2)..], out high, out highBare);
        }
        var slash = IsInstant ? s.IndexOf('/') : -1;
        if (slash >= 0)
        {
            // ISO 8601 interval a/b, as ValidityPeriod writes it: half-open, ".." for an open end.
            var from = s[..slash].Trim();
            var until = s[(slash + 1)..].Trim();
            hasLow = !from.SequenceEqual("..");
            hasHigh = !until.SequenceEqual("..");
            highExcluded = hasHigh;
            return (hasLow || hasHigh) && (!hasLow || TryParseEnd(from, out low, out lowBare)) && (!hasHigh || TryParseEnd(until, out high, out highBare));
        }
        var range = s.IndexOf("..");
        if (range >= 0)
        {
            var lowText = s[..range].Trim();
            var highText = s[(range + 2)..].Trim();
            hasLow = !lowText.IsEmpty;
            hasHigh = !highText.IsEmpty;
            return (hasLow || hasHigh) && (!hasLow || TryParseEnd(lowText, out low, out lowBare)) && (!hasHigh || TryParseEnd(highText, out high, out highBare));
        }
        return Exactly(s, out hasLow, out low, out lowBare, out hasHigh, out high, out highBare);
    }

    private static bool Exactly(ReadOnlySpan<char> s, out bool hasLow, out T low, out bool lowBare, out bool hasHigh, out T high,
        out bool highBare)
    {
        hasLow = hasHigh = TryParseEnd(s, out low, out lowBare);
        high = low;
        highBare = lowBare;
        return hasLow;
    }

    // Ends read from text or a FilterSpec. A partitioned end without its partition is in the field's partition, unless the
    // other end names one: then both are in that one (⚑FL87).
    private static FilterProblem BuildRead(bool hasLow, T low, bool lowBare, bool lowExcluded, bool hasHigh, T high, bool highBare,
        bool highExcluded, bool rejectsEmpty, out ValueRange<T> range)
    {
        var field = (hasLow || hasHigh) && (!hasLow || lowBare) && (!hasHigh || highBare);
        if (!field && default(T) is IPartitionedComparable<T>)
        {
            if (hasLow && lowBare) low = ((IPartitionedComparable<T>)low).WithPartitionOf(in high);
            else if (hasHigh && highBare) high = ((IPartitionedComparable<T>)high).WithPartitionOf(in low);
        }
        return ValueRange.Build(hasLow, low, lowExcluded, hasHigh, high, highExcluded, field, rejectsEmpty, out range);
    }

    private static bool IsInstant => typeof(T) == typeof(DateTimeOffset) || typeof(T) == typeof(DateTime);

    // Dates and times as ISO 8601 ("O"): DateOnly yyyy-MM-dd, TimeOnly HH:mm:ss.fffffff, instants round-trip.
    private static bool IsIsoTime => typeof(T) == typeof(DateOnly) || typeof(T) == typeof(TimeOnly) || IsInstant;

    private static bool TryParseEnd(ReadOnlySpan<char> text, out T value, out bool bare)
    {
        text = text.Trim();
        value = default!;
        bare = false;
        if (text.IsEmpty) return false;
        if (text.IndexOf('%') < 0) return TryParseValue(text, out value, out bare);
        Span<char> plain = text.Length <= 256 ? stackalloc char[text.Length] : new char[text.Length];
        var length = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '%') plain[length++] = text[i];
            else if (i + 2 < text.Length && byte.TryParse(text.Slice(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            {
                plain[length++] = (char)code;
                i += 2;
            }
            else return false;
        }
        return TryParseValue(plain[..length], out value, out bare);
    }

    // One end's invariant text, unescaped. bare: a partitioned value read without its partition (the field's, ⚑FL87).
    private static bool TryParseValue(ReadOnlySpan<char> text, out T value, out bool bare)
    {
        bare = false;
        if (default(T) is IPartitionedComparable<T> partitioned)
        {
            var ok = partitioned.TryParseInvariant(text, out value, out var hasPartition);
            bare = ok && !hasPartition;
            return ok;
        }
        // Instants read only ISO 8601 with a date and a time (⚑FL123): the loose parser fills a missing date with today and a
        // missing offset with the server's, so a stored text would mean something else on another machine or day.
        if (typeof(T) == typeof(DateTime))
        {
            // RoundtripKind keeps the kind the text says ("...Z" stays UTC instead of turning into local time).
            value = default!;
            return DateTime.TryParseExact(text, IsoInstants.DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind,
                out Unsafe.As<T, DateTime>(ref value));
        }
        if (typeof(T) == typeof(DateTimeOffset))
        {
            value = default!;
            return DateTimeOffset.TryParseExact(text, IsoInstants.InstantFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
                out Unsafe.As<T, DateTimeOffset>(ref value));
        }
        return T.TryParse(text, CultureInfo.InvariantCulture, out value!);
    }


    // One end's invariant text, unescaped: ISO 8601 for dates and times; a partitioned T with or without its partition.
    private static bool TryFormatEnd(in T value, Span<char> destination, out int written, bool withPartition)
    {
        if (default(T) is IPartitionedComparable<T>)
            return ((IPartitionedComparable<T>)value).TryFormatInvariant(destination, out written, withPartition);
        return value.TryFormat(destination, out written, IsIsoTime ? "O" : default(ReadOnlySpan<char>), CultureInfo.InvariantCulture);
    }

    private ref struct TextSink(Span<char> destination, bool withPartition, bool inList)
    {
        private readonly Span<char> _destination = destination;
        private readonly bool _withPartition = withPartition;
        private readonly bool _inList = inList;
        private int _written;
        private bool _overflow;

        public readonly int Written => _overflow ? 0 : _written;

        public readonly bool Fits => !_overflow;

        public void Append(scoped ReadOnlySpan<char> text)
        {
            if (_overflow) return;
            if (text.TryCopyTo(_destination[_written..])) _written += text.Length;
            else _overflow = true;
        }

        public void AppendEnd(in T value)
        {
            if (_overflow) return;
            Span<char> buffer = stackalloc char[128];
            int length;
            char[]? array = null;
            if (!TryFormatEnd(in value, buffer, out length, _withPartition))
            {
                array = new char[4096];
                if (!TryFormatEnd(in value, array, out length, _withPartition))
                {
                    _overflow = true;
                    return;
                }
                buffer = array;
            }
            foreach (var c in buffer[..length])
            {
                if (c is '%' or '|' or '(' or ')' or '[' or ']' || (_inList && c is ',' or '!'))
                {
                    Span<char> escaped = ['%', HexDigit(c >> 4), HexDigit(c & 0xF)];
                    Append(escaped);
                }
                else Append(new ReadOnlySpan<char>(in c));
            }
        }

        private static char HexDigit(int value) => (char)(value < 10 ? '0' + value : 'A' + value - 10);
    }
}

// The formats instants are read in (⚑FL123), once for every ValueRange<T>.
file static class IsoInstants
{
    // ISO 8601 date and time; K: "Z", an offset, or none (unspecified kind).
    internal static readonly string[] DateTimeFormats =
        ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mmK"];

    // ISO 8601 date and time with an offset or "Z" (AssumeUniversal only applies to the "Z" forms, which carry no offset field).
    internal static readonly string[] InstantFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz", "yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mmzzz",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", "yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm'Z'",
    ];
}
