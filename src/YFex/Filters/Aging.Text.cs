using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace YFex.Filters;

// The compact text (⚑FL114): age>N, aging:<edges>[:<bands>], aging-future:<edges>[:<bands>], then |empty.
public readonly partial struct Aging
{
    // aging-future: + 31 edges of up to 5 digits and commas + : + 32 band indexes + |empty is under 320 characters.
    internal const int MaxTextLength = 384;

    private const string EmptySuffix = "|empty";
    private const string OlderThanPrefix = "age>";
    private const string AgingPrefix = "aging:";
    private const string AgingFuturePrefix = "aging-future:";

    /// <summary>
    /// The compact text: <c>age&gt;90</c>, <c>aging:0,30,60,90</c>, <c>aging:0,30,60,90:2,3</c>, <c>aging-future:0,7,30:1</c>,
    /// <c>age&gt;90|empty</c>; <c>""</c> is no filter.
    /// </summary>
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
        var edges = _edges;
        if (edges is null) return true;
        var written = 0;
        bool fits;
        if (IsOlderThan) fits = Append(destination, ref written, OlderThanPrefix) && Append(destination, ref written, edges[0]);
        else
        {
            fits = Append(destination, ref written, _direction == AgingDirection.Future ? AgingFuturePrefix : AgingPrefix);
            for (var i = 0; fits && i < edges.Length; i++)
                fits = (i == 0 || Append(destination, ref written, ",")) && Append(destination, ref written, edges[i]);
            if (fits && !HasEveryBand)
            {
                var separator = ":";
                for (var band = 0; fits && band <= edges.Length; band++)
                {
                    if ((_bands & (1u << band)) == 0) continue;
                    fits = Append(destination, ref written, separator) && Append(destination, ref written, band);
                    separator = ",";
                }
            }
        }
        if (fits && AcceptsEmpty) fits = Append(destination, ref written, EmptySuffix);
        charsWritten = fits ? written : 0;
        return fits;
    }

    private static bool Append(Span<char> destination, ref int written, string text)
    {
        if (!text.TryCopyTo(destination[written..])) return false;
        written += text.Length;
        return true;
    }

    private static bool Append(Span<char> destination, ref int written, int value)
    {
        if (!value.TryFormat(destination[written..], out var count, default, CultureInfo.InvariantCulture)) return false;
        written += count;
        return true;
    }

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Span<char> chars = stackalloc char[MaxTextLength];
        TryFormat(chars, out var written, format, provider);
        // The text is ASCII: one byte per character.
        return Encoding.UTF8.TryGetBytes(chars[..written], utf8Destination, out bytesWritten);
    }

    public static Aging Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static Aging Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new FormatException($"\"{s}\" is not an aging.");

    public static Aging Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not an aging.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Aging result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>Reads the compact text, ignoring case and white space around it and its numbers; <c>""</c> is no filter.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Aging result)
        => TryParse(s, provider, out result, out _);

    /// <summary>
    /// Reads the compact text and says why it failed: <see cref="FilterProblem.Malformed"/> for an unknown form, an edge below
    /// 0 or above 36,600, edges not strictly increasing, an empty or out-of-range band list;
    /// <see cref="FilterProblem.TooManyValues"/> for more than <see cref="MaxEdges"/> edges.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Aging result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = s.Trim();
        if (s.IsEmpty) return true;

        var acceptsEmpty = false;
        if (s.EndsWith(EmptySuffix, StringComparison.OrdinalIgnoreCase))
        {
            acceptsEmpty = true;
            s = s[..^EmptySuffix.Length].TrimEnd();
        }

        Span<int> edges = stackalloc int[MaxEdges + 1];
        Span<int> bands = stackalloc int[MaxEdges + 1];
        int edgeCount, bandCount = 0;
        var direction = AgingDirection.Past;
        if (s.StartsWith(OlderThanPrefix, StringComparison.OrdinalIgnoreCase))
        {
            if (!TryList(s[OlderThanPrefix.Length..], edges, out edgeCount, out problem)) return false;
            if (edgeCount != 1) return Malformed(out problem);
            bands[bandCount++] = 1;
        }
        else
        {
            if (s.StartsWith(AgingFuturePrefix, StringComparison.OrdinalIgnoreCase))
            {
                direction = AgingDirection.Future;
                s = s[AgingFuturePrefix.Length..];
            }
            else if (s.StartsWith(AgingPrefix, StringComparison.OrdinalIgnoreCase)) s = s[AgingPrefix.Length..];
            else return Malformed(out problem);

            var colon = s.IndexOf(':');
            var edgeText = colon < 0 ? s : s[..colon];
            if (!TryList(edgeText, edges, out edgeCount, out problem)) return false;
            // A band list longer than the bands can be (repeats included) is malformed, not too many values.
            if (colon >= 0 && !TryList(s[(colon + 1)..], bands, out bandCount, out _)) return Malformed(out problem);
        }
        problem = Make(direction, edges[..edgeCount], bands[..bandCount], acceptsEmpty, out result);
        return problem == FilterProblem.None;
    }

    // A comma-separated list of whole numbers, at least one; TooManyValues when it does not fit the buffer.
    private static bool TryList(ReadOnlySpan<char> s, Span<int> values, out int count, out FilterProblem problem)
    {
        count = 0;
        problem = FilterProblem.None;
        foreach (var range in s.Split(','))
        {
            var part = s[range].Trim();
            if (count == values.Length)
            {
                problem = FilterProblem.TooManyValues;
                return false;
            }
            if (!int.TryParse(part, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out values[count++]))
                return Malformed(out problem);
        }
        return count > 0 || Malformed(out problem);
    }

    private static bool Malformed(out FilterProblem problem)
    {
        problem = FilterProblem.Malformed;
        return false;
    }

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Aging result)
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
}
