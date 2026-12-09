using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace YFex.Filters;

// The compact text of a time window (⚑FL118, 03 §4):
//   ""             no filter            22:00..06:00         start included, end excluded (⚑FL116)
//   !empty         any time             08:00..18:00|empty   empty fields too
//   empty          only empty fields    nothing              no time, no empty field
// Times are HH:mm, HH:mm:ss when seconds are set, HH:mm:ss.FFFFFFF when ticks are; reading also takes one-digit hours.
public readonly partial struct TimeWindow
{
    // "HH:mm:ss.fffffff..HH:mm:ss.fffffff|empty" is 40 characters.
    private const int MaxTextLength = 64;

    private const string Separator = "..";
    private const string EmptySuffix = "|empty";
    private const string EmptyText = "empty";
    private const string NotEmptyText = "!empty";
    private const string NothingText = "nothing";

    private static readonly string[] s_timeFormats =
        ["HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss", "HH:mm:ss.FFFFFFF", "H:mm:ss.FFFFFFF"];

    /// <summary>The compact text: <c>22:00..06:00</c>, <c>08:00..18:00|empty</c>, <c>empty</c>, <c>!empty</c>, <c>nothing</c>; <c>""</c> is no filter.</summary>
    public override string ToString()
    {
        Span<char> buffer = stackalloc char[MaxTextLength];
        TryFormat(buffer, out var written, default, null);
        return new string(buffer[..written]);
    }

    /// <summary>The compact text; <paramref name="format"/> and <paramref name="formatProvider"/> are ignored (always invariant).</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        charsWritten = 0;
        if (IsUnrestricted) return true;
        if (!HasWindow)
            return Append(destination, ref charsWritten, HasNoTimes ? AcceptsEmpty ? EmptyText : NothingText : NotEmptyText);
        return AppendTime(destination, ref charsWritten, _start)
            && Append(destination, ref charsWritten, Separator)
            && AppendTime(destination, ref charsWritten, _end)
            && (!AcceptsEmpty || Append(destination, ref charsWritten, EmptySuffix));
    }

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Span<char> chars = stackalloc char[MaxTextLength];
        TryFormat(chars, out var written, format, provider);
        // The text is ASCII: one byte per character.
        return Encoding.UTF8.TryGetBytes(chars[..written], utf8Destination, out bytesWritten);
    }

    // The shortest form that keeps the time exactly (⚑FL118).
    internal static bool TryFormatTime(TimeOnly time, Span<char> destination, out int charsWritten)
    {
        var format = time.Ticks % TimeSpan.TicksPerSecond != 0 ? "HH:mm:ss.FFFFFFF"
            : time.Second != 0 ? "HH:mm:ss"
            : "HH:mm";
        return time.TryFormat(destination, out charsWritten, format, CultureInfo.InvariantCulture);
    }

    internal static bool TryParseTime(ReadOnlySpan<char> text, out TimeOnly time)
        => TimeOnly.TryParseExact(text.Trim(), s_timeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    private static bool AppendTime(Span<char> destination, ref int written, TimeOnly time)
    {
        if (!TryFormatTime(time, destination[written..], out var count)) return false;
        written += count;
        return true;
    }

    private static bool Append(Span<char> destination, ref int written, string text)
    {
        if (!text.TryCopyTo(destination[written..])) return false;
        written += text.Length;
        return true;
    }

    public static TimeWindow Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static TimeWindow Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new FormatException($"\"{s}\" is not a time window.");

    public static TimeWindow Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a time window.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out TimeWindow result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>Reads the compact text, ignoring case and white space around times and keywords; <c>""</c> is no filter.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TimeWindow result)
        => TryParse(s, provider, out result, out _);

    /// <inheritdoc cref="IFilter{TSelf, TValue}.TryParse(ReadOnlySpan{char}, IFormatProvider?, out TSelf, out FilterProblem)"/>
    /// <remarks>Equal ends and a missing end are <see cref="FilterProblem.Malformed"/> (⚑FL116).</remarks>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TimeWindow result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = s.Trim();
        if (s.IsEmpty) return true;
        if (s.Equals(EmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.Empty, out result);
        if (s.Equals(NotEmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.NotEmpty, out result);
        if (s.Equals(NothingText, StringComparison.OrdinalIgnoreCase)) return Found(Nothing, out result);

        var acceptsEmpty = false;
        if (s.EndsWith(EmptySuffix, StringComparison.OrdinalIgnoreCase))
        {
            acceptsEmpty = true;
            s = s[..^EmptySuffix.Length].TrimEnd();
        }
        var separator = s.IndexOf(Separator, StringComparison.Ordinal);
        if (separator < 0
            || !TryParseTime(s[..separator], out var start)
            || !TryParseTime(s[(separator + Separator.Length)..], out var end)
            || start == end)
        {
            problem = FilterProblem.Malformed;
            return false;
        }
        return Found(FromEnds(start, end, acceptsEmpty), out result);
    }

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out TimeWindow result)
    {
        Span<char> chars = stackalloc char[MaxTextLength];
        if (utf8Text.Length > chars.Length || !Ascii.IsValid(utf8Text))
        {
            result = default;
            return false;
        }
        var written = Encoding.ASCII.GetChars(utf8Text, chars);
        return TryParse(chars[..written], provider, out result);
    }

    private static bool Found(TimeWindow value, out TimeWindow result)
    {
        result = value;
        return true;
    }
}
