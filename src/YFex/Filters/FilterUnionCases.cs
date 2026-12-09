using System.Globalization;
using System.Text;
using YFex.Diagnostics;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Filters;

// What core's filter unions (DateFilter, InstantFilter) share for their text, hash and log (⚑FL124, ⚑FL125): one call per
// case type, so each union writes one exhaustive switch over its cases.
internal static class FilterUnionCases
{
    private const int TextBuffer = 256;

    internal static bool TryFormat(in NoFilter _, Span<char> destination, out int charsWritten)
    {
        charsWritten = 0;
        return true;
    }

    internal static bool TryFormat<T>(in T filter, Span<char> destination, out int charsWritten) where T : ISpanFormattable
        => filter.TryFormat(destination, out charsWritten, default, CultureInfo.InvariantCulture);

    internal static bool Hash(in NoFilter filter, ref StableHash64 hash)
    {
        filter.AppendTo(ref hash);
        return true;
    }

    internal static bool Hash<T>(in ValueRange<T> filter, ref StableHash64 hash) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
    {
        filter.AppendTo(ref hash);
        return true;
    }

    internal static bool Hash(in Period filter, ref StableHash64 hash)
    {
        filter.AppendTo(ref hash);
        return true;
    }

    internal static bool Hash(in Aging filter, ref StableHash64 hash)
    {
        filter.AppendTo(ref hash);
        return true;
    }

    internal static bool Hash(in TimeWindow filter, ref StableHash64 hash)
    {
        filter.AppendTo(ref hash);
        return true;
    }

    internal static bool Hash(in WeekdaySet filter, ref StableHash64 hash)
    {
        filter.AppendTo(ref hash);
        return true;
    }

    // "empty", "!empty", "nothing": read by a union's first case (⚑FL125), as its canonical form holds them (⚑FL124).
    internal static bool IsPresenceWord(ReadOnlySpan<char> text)
        => text.Equals("empty", StringComparison.OrdinalIgnoreCase)
            || text.Equals("!empty", StringComparison.OrdinalIgnoreCase)
            || text.Equals("nothing", StringComparison.OrdinalIgnoreCase);

    // A case whose own spec is a classic operator writes Rule inside a union, so the union reads it back (⚑FL126).
    internal static FilterSpec? AsRule<T>(FilterSpec? spec, string path, in T filter) where T : ISpanFormattable
        => spec is null || spec.Operator is FilterOperator.Rule ? spec : FilterSpecs.Rule(path, in filter);

    internal static string ToString<T>(in T filter) where T : ISpanFormattable
    {
        Span<char> buffer = stackalloc char[TextBuffer];
        return filter.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture)
            ? new string(buffer[..written])
            : filter.ToString(null, CultureInfo.InvariantCulture);
    }

    internal static bool TryFormatUtf8<T>(in T filter, Span<byte> utf8Destination, out int bytesWritten) where T : ISpanFormattable
    {
        Span<char> buffer = stackalloc char[TextBuffer];
        return filter.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture)
            ? Encoding.UTF8.TryGetBytes(buffer[..written], utf8Destination, out bytesWritten)
            : Encoding.UTF8.TryGetBytes(filter.ToString(null, CultureInfo.InvariantCulture), utf8Destination, out bytesWritten);
    }

    internal static bool TryParseUtf8<T>(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out T result) where T : ISpanParsable<T>
    {
        if (utf8Text.Length <= TextBuffer)
        {
            Span<char> chars = stackalloc char[TextBuffer];
            if (Encoding.UTF8.TryGetChars(utf8Text, chars, out var written)) return T.TryParse(chars[..written], provider, out result!);
        }
        return T.TryParse(Encoding.UTF8.GetString(utf8Text), provider, out result!);
    }

    internal static void Log<T>(in T filter, ref LogWriter writer, ushort field) where T : ISpanFormattable
    {
        Span<char> buffer = stackalloc char[TextBuffer];
        if (filter.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture)) writer.Write(field, buffer[..written]);
        else writer.Write(field, filter.ToString(null, CultureInfo.InvariantCulture));
    }
}
