using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace YFex.Filters;

// Every PeriodUnit is named in these switches; Make refuses any other value.
#pragma warning disable CS8524

// The compact text (⚑FL28, ⚑FL111): a named form, then "@<units>" and "@<years>y" shifts, then "|empty".
public readonly partial struct Period
{
    // previous-2500-business-days-to-date@-36600@-100y|empty is 52 characters.
    internal const int MaxTextLength = 96;

    private const string EmptySuffix = "|empty";
    private const string ToDateSuffix = "-to-date";
    private const string TodayText = "today";
    private const string YesterdayText = "yesterday";
    private const string TomorrowText = "tomorrow";
    private const string ThisPrefix = "this-";
    private const string LastPrefix = "last-";
    private const string NextPrefix = "next-";
    private const string PreviousPrefix = "previous-";

    internal static string UnitText(PeriodUnit unit) => unit switch
    {
        PeriodUnit.Day => "day",
        PeriodUnit.Week => "week",
        PeriodUnit.Month => "month",
        PeriodUnit.Quarter => "quarter",
        PeriodUnit.Year => "year",
        PeriodUnit.FiscalYear => "fiscal-year",
        PeriodUnit.BusinessDay => "business-day",
    };

    /// <summary>
    /// The compact text: <c>this-month</c>, <c>last-30-days</c>, <c>month-to-date@-1</c>, <c>today@-1y</c>,
    /// <c>last-week|empty</c>; <c>""</c> is no filter.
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
        if (IsUnrestricted) return true;
        var unit = UnitText(_unit);
        var written = 0;
        var fits = true;
        long shift;
        if (_length == 1 && !IsToDate)
        {
            shift = _offset is -1 or 0 or 1 ? 0 : _offset;
            if (_unit == PeriodUnit.Day)
                fits &= Append(destination, ref written, _offset switch { -1 => YesterdayText, 1 => TomorrowText, _ => TodayText });
            else
                fits &= Append(destination, ref written, _offset switch { -1 => LastPrefix, 1 => NextPrefix, _ => ThisPrefix })
                    && Append(destination, ref written, unit);
        }
        else if (_length == 1)
        {
            shift = _offset;
            fits &= Append(destination, ref written, unit) && Append(destination, ref written, ToDateSuffix);
        }
        else
        {
            // Last(n) counts from -(n-1); previous and next are named only without the to-date cut.
            var previous = !IsToDate && _offset == -_length;
            var next = !IsToDate && _offset == 0;
            var prefix = previous ? PreviousPrefix : next ? NextPrefix : LastPrefix;
            shift = previous || next ? 0 : _offset + _length - 1;
            fits &= Append(destination, ref written, prefix) && Append(destination, ref written, _length)
                && Append(destination, ref written, "-") && Append(destination, ref written, unit)
                && Append(destination, ref written, "s")
                && (!IsToDate || Append(destination, ref written, ToDateSuffix));
        }
        if (shift != 0) fits &= Append(destination, ref written, "@") && Append(destination, ref written, shift);
        if (_years != 0)
            fits &= Append(destination, ref written, "@") && Append(destination, ref written, _years) && Append(destination, ref written, "y");
        if (AcceptsEmpty) fits &= Append(destination, ref written, EmptySuffix);
        charsWritten = fits ? written : 0;
        return fits;
    }

    private static bool Append(Span<char> destination, ref int written, string text)
    {
        if (!text.TryCopyTo(destination[written..])) return false;
        written += text.Length;
        return true;
    }

    private static bool Append(Span<char> destination, ref int written, long value)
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

    public static Period Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static Period Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new FormatException($"\"{s}\" is not a period.");

    public static Period Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a period.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Period result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>Reads the compact text, ignoring case and white space around it; <c>""</c> is no filter.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Period result)
        => TryParse(s, provider, out result, out _);

    /// <summary>
    /// Reads the compact text and says why it failed: <see cref="FilterProblem.Malformed"/> for an unknown period, a count
    /// below 1 or a period beyond 100 years of its unit (Validation reports it as <c>filter.period.unknown</c>).
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Period result, out FilterProblem problem)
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

        long shift = 0, years = 0;
        bool hasShift = false, hasYears = false;
        var at = s.IndexOf('@');
        var named = at < 0 ? s : s[..at];
        while (at >= 0)
        {
            var rest = s[(at + 1)..];
            var next = rest.IndexOf('@');
            var part = next < 0 ? rest : rest[..next];
            at = next < 0 ? -1 : at + 1 + next;
            var isYears = part.EndsWith("y", StringComparison.OrdinalIgnoreCase);
            if (isYears) part = part[..^1];
            if ((isYears ? hasYears : hasShift)
                || !long.TryParse(part, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
                return Malformed(out problem);
            if (isYears) (years, hasYears) = (value, true);
            else (shift, hasShift) = (value, true);
        }

        if (!TryNamed(named, out var unit, out var offset, out var length, out var toDate)) return Malformed(out problem);
        problem = Make(unit, offset + shift, length, toDate, years, acceptsEmpty, out result);
        return problem == FilterProblem.None;
    }

    // A named form: today, yesterday, tomorrow; this-/last-/next-/previous- with one unit; last-/next-/previous- with a count
    // and units; a unit with -to-date; any of the counted or unit forms with -to-date.
    private static bool TryNamed(ReadOnlySpan<char> s, out PeriodUnit unit, out long offset, out long length, out bool toDate)
    {
        unit = PeriodUnit.Day;
        offset = 0;
        length = 1;
        toDate = s.EndsWith(ToDateSuffix, StringComparison.OrdinalIgnoreCase);
        if (toDate) s = s[..^ToDateSuffix.Length];

        if (s.Equals(TodayText, StringComparison.OrdinalIgnoreCase)) return true;
        if (s.Equals(YesterdayText, StringComparison.OrdinalIgnoreCase)) return Set(-1, out offset);
        if (s.Equals(TomorrowText, StringComparison.OrdinalIgnoreCase)) return Set(1, out offset);

        string? prefix = null;
        foreach (var candidate in (ReadOnlySpan<string>)[ThisPrefix, LastPrefix, NextPrefix, PreviousPrefix])
            if (s.StartsWith(candidate, StringComparison.OrdinalIgnoreCase))
            {
                prefix = candidate;
                s = s[candidate.Length..];
                break;
            }
        if (prefix is null) return toDate && TryUnit(s, plural: false, out unit);

        if (s.IsEmpty || !char.IsAsciiDigit(s[0]))
        {
            if (!TryUnit(s, plural: false, out unit)) return false;
            offset = prefix == ThisPrefix ? 0 : prefix == NextPrefix ? 1 : -1;
            return true;
        }
        if (prefix == ThisPrefix) return false;
        var dash = s.IndexOf('-');
        if (dash < 0 || !long.TryParse(s[..dash], NumberStyles.None, CultureInfo.InvariantCulture, out length)) return false;
        if (!TryUnit(s[(dash + 1)..], plural: true, out unit)) return false;
        offset = prefix == LastPrefix ? 1 - length : prefix == NextPrefix ? 0 : -length;
        return true;
    }

    private static bool Set(long value, out long target)
    {
        target = value;
        return true;
    }

    // Singular names; counted forms also take the plural ("last-1-days" and "last-1-day" both read).
    private static bool TryUnit(ReadOnlySpan<char> s, bool plural, out PeriodUnit unit)
    {
        for (unit = PeriodUnit.Day; unit <= PeriodUnit.BusinessDay; unit++)
        {
            var name = UnitText(unit);
            if (s.Equals(name, StringComparison.OrdinalIgnoreCase)) return true;
            if (plural && s.Length == name.Length + 1 && s.StartsWith(name, StringComparison.OrdinalIgnoreCase)
                && (s[^1] | 0x20) == 's')
                return true;
        }
        return false;
    }

    private static bool Malformed(out FilterProblem problem)
    {
        problem = FilterProblem.Malformed;
        return false;
    }

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out Period result)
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
