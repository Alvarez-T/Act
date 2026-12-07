using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;

namespace YFex.Filters;

/// <summary>
/// Whether a field must be empty or have a value (filters ⚑FL4, ⚑FL23, 02 §4): the filter of a field with no richer filter
/// type (a note, a file, a JSON blob), and the value behind <see cref="Filter.Empty"/> and <see cref="Filter.NotEmpty"/>,
/// which every filter type converts from. A field is empty when it is <see langword="null"/>, <c>""</c> or an
/// <see cref="IValueObject"/> whose <see cref="IValueObject.IsEmpty"/> is true. <see langword="default"/> is
/// <see cref="Any"/>: no filter.
/// </summary>
/// <remarks>
/// Not an <see cref="IFilter{TSelf, TValue}"/>: it tests presence, not a value, so it has no value type. It has the same
/// members otherwise. A <c>readonly struct</c>, not an enum, so a literal <c>0</c> never converts into a filter.
/// Text: <c>""</c> (any), <c>empty</c>, <c>!empty</c>, <c>nothing</c>. JSON: <see langword="null"/>, <c>"empty"</c>,
/// <c>"present"</c>, <c>"nothing"</c>.
/// </remarks>
/// <example><code>
/// public sealed partial record InvoiceSearch(EmptyMatch Attachment = default);
/// new InvoiceSearch(Attachment: Filter.Empty);        // invoices with no PDF
/// q.Attachment.Matches(hasValue: row.Pdf is not null);
/// </code></example>
[JsonConverter(typeof(EmptyMatchJsonConverter))]
public readonly struct EmptyMatch : IValueObject, IEquatable<EmptyMatch>, ISpanFormattable, ISpanParsable<EmptyMatch>,
    IUtf8SpanFormattable, IUtf8SpanParsable<EmptyMatch>, ILogValue<EmptyMatch>
{
    // What is rejected, so that default (0) rejects nothing.
    private const byte RejectsPresent = 1;
    private const byte RejectsEmpty = 2;
    private const byte RejectsBoth = RejectsPresent | RejectsEmpty;

    private const string EmptyText = "empty";
    private const string NotEmptyText = "!empty";
    private const string NothingText = "nothing";

    private readonly byte _rejects;

    private EmptyMatch(byte rejects) => _rejects = rejects;

    /// <summary>No filter: empty fields and present values pass. Equal to <see langword="default"/>.</summary>
    public static EmptyMatch Any => default;

    /// <summary>Only empty fields pass.</summary>
    public static EmptyMatch Empty => new(RejectsPresent);

    /// <summary>Only fields with a value pass.</summary>
    public static EmptyMatch NotEmpty => new(RejectsEmpty);

    /// <summary>No filter; the same as <see cref="Any"/>.</summary>
    public static EmptyMatch Unrestricted => default;

    /// <summary>Nothing passes, neither an empty field nor a value (<c>Empty &amp; NotEmpty</c>).</summary>
    public static EmptyMatch Nothing => new(RejectsBoth);

    /// <summary>No filter.</summary>
    public bool IsUnrestricted => _rejects == 0;

    /// <summary>Neither an empty field nor a value passes.</summary>
    public bool AllowsNothing => _rejects == RejectsBoth;

    /// <summary>An empty field passes.</summary>
    public bool AcceptsEmpty => (_rejects & RejectsEmpty) == 0;

    /// <summary>A field with a value passes.</summary>
    public bool AcceptsPresent => (_rejects & RejectsPresent) == 0;

    /// <summary>No filter (<see cref="IValueObject"/>): a form shows it as an empty editor.</summary>
    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>Whether a field passes, given whether it has a value.</summary>
    public bool Matches(bool hasValue) => hasValue ? AcceptsPresent : AcceptsEmpty;

    /// <summary>Both must hold. Always one <see cref="EmptyMatch"/>.</summary>
    public static bool TryIntersect(in EmptyMatch a, in EmptyMatch b, out EmptyMatch result)
    {
        result = a & b;
        return true;
    }

    /// <summary>Every field <paramref name="other"/> lets pass, this lets pass too.</summary>
    public bool Covers(in EmptyMatch other) => (_rejects & ~other._rejects) == 0;

    /// <summary>Already canonical: one value per meaning.</summary>
    public EmptyMatch Canonical() => this;

    /// <summary>Appends the type and its meaning to a stable hash.</summary>
    public void AppendTo(ref StableHash64 hash)
    {
        FilterHash.Begin(ref hash, FilterTypeTag.EmptyMatch);
        hash.Append(_rejects);
    }

    /// <summary>The untyped twin: <see cref="FilterTerm.All"/> or <see cref="FilterTerm.Nothing"/> with the empties bit.</summary>
    public FilterTerm ToTerm() => _rejects switch
    {
        0 => FilterTerm.Unrestricted,
        RejectsPresent => FilterTerm.EmptyOnly,
        RejectsEmpty => FilterTerm.NotEmpty,
        _ => FilterTerm.None,
    };

    /// <summary>Intersection: both must hold.</summary>
    public static EmptyMatch operator &(EmptyMatch a, EmptyMatch b) => new((byte)(a._rejects | b._rejects));

    /// <summary>Union: either holds.</summary>
    public static EmptyMatch operator |(EmptyMatch a, EmptyMatch b) => new((byte)(a._rejects & b._rejects));

    /// <summary>Complement: what <paramref name="a"/> rejects passes, and the reverse.</summary>
    public static EmptyMatch operator !(EmptyMatch a) => new((byte)(~a._rejects & RejectsBoth));

    public static bool operator ==(EmptyMatch a, EmptyMatch b) => a._rejects == b._rejects;

    public static bool operator !=(EmptyMatch a, EmptyMatch b) => a._rejects != b._rejects;

    public bool Equals(EmptyMatch other) => _rejects == other._rejects;

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is EmptyMatch other && Equals(other);

    public override int GetHashCode() => _rejects;

    /// <summary>The compact text: <c>""</c>, <c>empty</c>, <c>!empty</c> or <c>nothing</c>.</summary>
    public override string ToString() => Text;

    public string ToString(string? format, IFormatProvider? formatProvider) => Text;

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        var text = Text;
        if (text.TryCopyTo(destination))
        {
            charsWritten = text.Length;
            return true;
        }
        charsWritten = 0;
        return false;
    }

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        // The texts are ASCII: one byte per character.
        => Encoding.UTF8.TryGetBytes(Text, utf8Destination, out bytesWritten);

    private string Text => _rejects switch
    {
        0 => "",
        RejectsPresent => EmptyText,
        RejectsEmpty => NotEmptyText,
        _ => NothingText,
    };

    public static EmptyMatch Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static EmptyMatch Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new FormatException($"\"{s}\" is not an empty-match filter.");

    public static EmptyMatch Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not an empty-match filter.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out EmptyMatch result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>Reads the compact text, ignoring case and surrounding white space; <c>""</c> is <see cref="Any"/>.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out EmptyMatch result)
    {
        s = s.Trim();
        if (s.IsEmpty) return Found(default, out result);
        if (s.Equals(EmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Empty, out result);
        if (s.Equals(NotEmptyText, StringComparison.OrdinalIgnoreCase)) return Found(NotEmpty, out result);
        if (s.Equals(NothingText, StringComparison.OrdinalIgnoreCase)) return Found(Nothing, out result);
        result = default;
        return false;
    }

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out EmptyMatch result)
    {
        utf8Text = utf8Text[Ascii.Trim(utf8Text)];
        if (utf8Text.IsEmpty) return Found(default, out result);
        if (Ascii.EqualsIgnoreCase(utf8Text, EmptyText)) return Found(Empty, out result);
        if (Ascii.EqualsIgnoreCase(utf8Text, NotEmptyText)) return Found(NotEmpty, out result);
        if (Ascii.EqualsIgnoreCase(utf8Text, NothingText)) return Found(Nothing, out result);
        result = default;
        return false;
    }

    private static bool Found(EmptyMatch value, out EmptyMatch result)
    {
        result = value;
        return true;
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<EmptyMatch>.Write(in EmptyMatch value, ref LogWriter writer, ushort field)
        => writer.Write(field, value.Text);

    internal static bool TryFromJson(string? text, out EmptyMatch result)
    {
        switch (text)
        {
            case null: return Found(default, out result);
            case EmptyText: return Found(Empty, out result);
            case JsonPresent: return Found(NotEmpty, out result);
            case NothingText: return Found(Nothing, out result);
            default:
                result = default;
                return false;
        }
    }

    internal string? JsonText => _rejects switch
    {
        0 => null,
        RejectsPresent => EmptyText,
        RejectsEmpty => JsonPresent,
        _ => NothingText,
    };

    private const string JsonPresent = "present";
}

/// <summary>
/// JSON of <see cref="EmptyMatch"/>: <see langword="null"/> (any), <c>"empty"</c>, <c>"present"</c>, <c>"nothing"</c>
/// (filters ⚑FL47, 02 §4). <see langword="null"/> reads back as no filter.
/// </summary>
public sealed class EmptyMatchJsonConverter : JsonConverter<EmptyMatch>
{
    /// <summary>Reads <see langword="null"/> too, as <see cref="EmptyMatch.Any"/>.</summary>
    public override bool HandleNull => true;

    public override EmptyMatch Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.TokenType switch
        {
            JsonTokenType.Null => null,
            JsonTokenType.String => reader.GetString(),
            _ => throw new JsonException($"An empty-match filter is null or a string, not {reader.TokenType}."),
        };
        return EmptyMatch.TryFromJson(text, out var result)
            ? result
            : throw new JsonException($"\"{text}\" is not an empty-match filter: use \"empty\", \"present\" or \"nothing\".");
    }

    public override void Write(Utf8JsonWriter writer, EmptyMatch value, JsonSerializerOptions options)
    {
        if (value.JsonText is { } text) writer.WriteStringValue(text);
        else writer.WriteNullValue();
    }
}

/// <summary>
/// Shortcuts every filter type converts from, so the target picks the type and no generic argument is written
/// (filters ⚑FL4, 01 §9).
/// </summary>
/// <example><code>
/// Discount = Filter.NotEmpty;      // any discount at all   (EmptyMatch → ValueRange&lt;Percentual&gt;)
/// Attachment = Filter.Empty;       // an EmptyMatch parameter: no invoice PDF
/// </code></example>
public static class Filter
{
    /// <summary>Only empty fields pass.</summary>
    public static EmptyMatch Empty => EmptyMatch.Empty;

    /// <summary>Only fields with a value pass.</summary>
    public static EmptyMatch NotEmpty => EmptyMatch.NotEmpty;
}
