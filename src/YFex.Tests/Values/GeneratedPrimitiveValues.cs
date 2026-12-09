using System.Numerics;
using System.Text.Json.Serialization;
using YFex.Privacy;

namespace YFex.Tests.Values.Generated;

/// <summary>Twin of the hand-written <see cref="PrimitiveValueMarkerTests.ShelfCode"/>: the same normal form and check.</summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<GenShelfCode, string>))]
internal readonly partial struct GenShelfCode : IPrimitiveValue<GenShelfCode, string>
{
    static string IPrimitiveValue<GenShelfCode, string>.Normalize(string value) => value.Trim().ToUpperInvariant();
    static bool IPrimitiveValue<GenShelfCode, string>.IsValid(string value) => value.Length > 0 && !value.Contains(' ');
}

/// <summary>Twin of the hand-written <see cref="PrimitiveValueMarkerTests.Bin"/>: marker defaults only.</summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<GenBin, int>))]
internal readonly partial struct GenBin : IPrimitiveValue<GenBin, int>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<CustomerId, int>))]
public readonly partial struct CustomerId : IPrimitiveValue<CustomerId, int>, IComparable<CustomerId>, IValueObject
{
    static bool IPrimitiveValue<CustomerId, int>.IsValid(int value) => value >= 0;
}

/// <summary>A string identity with a length limit, every text opt-in and an empty value.</summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<Sku, string>))]
internal readonly partial struct Sku : IPrimitiveValue<Sku, string>, IComparable<Sku>, IValueObject,
    IUtf8SpanFormattable, IUtf8SpanParsable<Sku>
{
    public const int MaxLength = 8;
    static string IPrimitiveValue<Sku, string>.Normalize(string value) => value.Trim();
    static bool IPrimitiveValue<Sku, string>.IsValid(string value) => value.Length > 0;
}

[JsonConverter(typeof(PrimitiveValueJsonConverter<OrderId, Guid>))]
internal readonly partial struct OrderId : IPrimitiveValue<OrderId, Guid>, IValueObject, IUtf8SpanFormattable, IUtf8SpanParsable<OrderId>;

/// <summary>A measure: arithmetic through decimal, results checked by From.</summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<Weight, decimal>))]
internal readonly partial struct Weight : IPrimitiveValue<Weight, decimal>, IComparable<Weight>,
    IAdditionOperators<Weight, Weight, Weight>, ISubtractionOperators<Weight, Weight, Weight>,
    IMultiplyOperators<Weight, decimal, Weight>, IDivisionOperators<Weight, decimal, Weight>,
    IUnaryNegationOperators<Weight, Weight>, IAdditiveIdentity<Weight, Weight>
{
    static bool IPrimitiveValue<Weight, decimal>.IsValid(decimal value) => value is >= -1000m and <= 1000m;
}

[JsonConverter(typeof(PrimitiveValueJsonConverter<Day, DateOnly>))]
internal readonly partial struct Day : IPrimitiveValue<Day, DateOnly>, IComparable<Day>, IUtf8SpanFormattable, IUtf8SpanParsable<Day>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<Enabled, bool>))]
internal readonly partial struct Enabled : IPrimitiveValue<Enabled, bool>, IUtf8SpanFormattable, IUtf8SpanParsable<Enabled>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<Level, byte>))]
internal readonly partial struct Level : IPrimitiveValue<Level, byte>, IComparable<Level>, IAdditionOperators<Level, Level, Level>,
    IUtf8SpanFormattable, IUtf8SpanParsable<Level>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<Ticket, ulong>))]
internal readonly partial struct Ticket : IPrimitiveValue<Ticket, ulong>, IComparable<Ticket>;

/// <summary>A member written by hand replaces the generated one: the short form, as KeyId's "S".</summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<ShortKey, Guid>))]
internal readonly partial struct ShortKey : IPrimitiveValue<ShortKey, Guid>, IUtf8SpanFormattable
{
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        Span<char> full = stackalloc char[32];
        Value.TryFormat(full, out _, "N");
        charsWritten = full[..8].TryCopyTo(destination) ? 8 : 0;
        return charsWritten != 0;
    }
}

/// <summary>
/// Personal data: the generated log writer goes through the mask. The IClassifiedData members stand in for what the
/// YFex.Privacy generator writes on a [Sensitive] declaration (core tests cannot reference it).
/// </summary>
[Sensitive(DataSensitivity.Personal)]
[JsonConverter(typeof(PrimitiveValueJsonConverter<Nickname, string>))]
internal readonly partial struct Nickname : IPrimitiveValue<Nickname, string>, IClassifiedData<Nickname>
{
    public static DataClassification Classification => new(DataSensitivity.Personal, DataCategory.None);
    public static int MaxMaskedLength => 64;
    public static bool TryWriteMasked(in Nickname value, Span<char> destination, out int written)
        => Masks.TryWriteFirst(value.Value, 1, destination, out written);
}

internal sealed record Envelope(
    CustomerId Customer,
    GenShelfCode Shelf,
    OrderId Order,
    Weight Weight,
    Day Day,
    Enabled Enabled,
    Level Level,
    Ticket Ticket,
    Dictionary<CustomerId, int> Counts,
    CustomerId? Missing);

[JsonSerializable(typeof(Envelope))]
internal sealed partial class ValuesJson : JsonSerializerContext;
