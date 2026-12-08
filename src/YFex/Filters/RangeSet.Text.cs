using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace YFex.Filters;

// The compact text of a set of ranges (filters ⚑FL48, 02 §5): deep links, saved views, logs, the grid's filter row.
//   ""              no filter               0..50,100..200   two bands, each in ValueRange<T>'s text
//   !10..20         outside 10..20          !10..20|empty    and empty fields
//   |empty          suffix, once            empty, !empty, nothing: no band
// Inside an end, ',' and '!' are %-escaped too (ValueRange<T> escapes % | ( ) [ ]). A partitioned T writes each fixed band
// with its partition and field bands bare; bands in two partitions are refused (⚑FL106). An inverted band is refused (⚑FL107).
public readonly partial struct RangeSet<T>
{
    private const string EmptySuffix = "|empty";
    private const string EmptyText = "empty";
    private const string NotEmptyText = "!empty";
    private const string NothingText = "nothing";

    /// <summary>The compact text (02 §5): <c>0..50,100..200</c>, <c>!10..20</c>, <c>&gt;5|empty</c>; <c>""</c> is no filter.</summary>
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
    {
        charsWritten = 0;
        var bands = _bands;
        if (bands is null) return Append(destination, ref charsWritten, AcceptsEmpty ? "" : NotEmptyText);
        if (bands.Length == 0) return Append(destination, ref charsWritten, AcceptsEmpty ? EmptyText : NothingText);
        if (IsComplementForm(bands))
        {
            if (!Append(destination, ref charsWritten, "!")) return Failed(out charsWritten);
            bands = Gaps(bands);
        }
        for (var i = 0; i < bands.Length; i++)
        {
            if (i > 0 && !Append(destination, ref charsWritten, ",")) return Failed(out charsWritten);
            if (!bands[i].TryFormatBand(destination[charsWritten..], out var written)) return Failed(out charsWritten);
            charsWritten += written;
        }
        return !AcceptsEmpty || Append(destination, ref charsWritten, EmptySuffix) || Failed(out charsWritten);
    }

    /// <summary>Writes the compact text as UTF-8.</summary>
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, out var written, format, provider))
            return Encoding.UTF8.TryGetBytes(buffer[..written], utf8Destination, out bytesWritten);
        return Encoding.UTF8.TryGetBytes(ToString(), utf8Destination, out bytesWritten);
    }

    private static bool Append(Span<char> destination, ref int written, string text)
    {
        if (!text.TryCopyTo(destination[written..])) return false;
        written += text.Length;
        return true;
    }

    private static bool Failed(out int charsWritten)
    {
        charsWritten = 0;
        return false;
    }

    public static RangeSet<T> Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    /// <summary>Reads the compact text.</summary>
    /// <exception cref="FormatException">The text is not a set of ranges of <typeparamref name="T"/>, or a band is invalid.</exception>
    public static RangeSet<T> Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result, out var problem)
            ? result
            : throw new FormatException($"\"{s}\" is not a set of ranges of {typeof(T).Name}: {problem}.");

    public static RangeSet<T> Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a set of ranges of {typeof(T).Name}.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out RangeSet<T> result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result, out _);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RangeSet<T> result)
        => TryParse(s, provider, out result, out _);

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out RangeSet<T> result)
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
    /// Reads the compact text, ignoring case of the keywords and white space around bands; ends use
    /// <typeparamref name="T"/>'s invariant text whatever <paramref name="provider"/> says. <paramref name="problem"/> says
    /// why it failed: <see cref="FilterProblem.Malformed"/>, a band's own problem (<see cref="FilterProblem.InvertedRange"/>,
    /// <see cref="FilterProblem.EmptyRange"/>, <see cref="FilterProblem.IncomparableEnds"/>), bands in two partitions
    /// (<see cref="FilterProblem.IncomparableEnds"/>) or more than <see cref="RangeSet.MaxBands"/>
    /// (<see cref="FilterProblem.TooManyValues"/>).
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RangeSet<T> result, out FilterProblem problem)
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
        var complement = !s.IsEmpty && s[0] == '!';
        if (complement) s = s[1..].TrimStart();
        if (s.IsEmpty)
        {
            problem = FilterProblem.Malformed;
            return false;
        }
        var count = s.Count(',') + 1;
        if (count > RangeSet.MaxBands)
        {
            problem = FilterProblem.TooManyValues;
            return false;
        }
        var bands = new ValueRange<T>[count];
        var index = 0;
        foreach (var part in s.Split(','))
        {
            if (!ValueRange<T>.TryParse(s[part], provider, out var band, out problem)) return false;
            // A band has an end and no empties of its own: "|empty" and the keywords belong to the whole set.
            if (band.AcceptsEmpty || (!band.HasLow && !band.HasHigh))
            {
                problem = FilterProblem.Malformed;
                return false;
            }
            bands[index++] = band;
        }
        problem = FromRanges(bands, out var set);
        if (problem != FilterProblem.None) return false;
        result = (complement ? !set : set).WithEmpties(rejectsEmpty);
        return true;
    }

    private static bool Found(RangeSet<T> value, out RangeSet<T> result)
    {
        result = value;
        return true;
    }
}
