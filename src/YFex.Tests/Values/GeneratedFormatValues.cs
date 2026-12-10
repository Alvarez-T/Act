using System.Globalization;
using System.Text.Json.Serialization;

namespace YFex.Tests.Values.Formats;

// VO-P5: declarations with [PrimitiveFormat] (⚑VO20; build details in primitive values log VO-P5).

[JsonConverter(typeof(PrimitiveValueJsonConverter<ComPort, ushort>))]
[PrimitiveFormat(Prefix = "COM")]
internal readonly partial struct ComPort : IPrimitiveValue<ComPort, ushort>, IComparable<ComPort>, IValueObject,
    IUtf8SpanFormattable, IUtf8SpanParsable<ComPort>
{
    static bool IPrimitiveValue<ComPort, ushort>.IsValid(ushort value) => value is >= 1 and <= 4096;
}

[JsonConverter(typeof(PrimitiveValueJsonConverter<VendorId, ushort>))]
[PrimitiveFormat(Prefix = "VID_", Style = PrimitiveTextStyle.Hex, Digits = 4)]
internal readonly partial struct VendorId : IPrimitiveValue<VendorId, ushort>, IUtf8SpanFormattable, IUtf8SpanParsable<VendorId>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<Offset, int>))]
[PrimitiveFormat(Style = PrimitiveTextStyle.Hex)]
internal readonly partial struct Offset : IPrimitiveValue<Offset, int>, IUtf8SpanFormattable, IUtf8SpanParsable<Offset>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<Lane, int>))]
[PrimitiveFormat(Prefix = "L", Digits = 3)]
internal readonly partial struct Lane : IPrimitiveValue<Lane, int>, IUtf8SpanFormattable, IUtf8SpanParsable<Lane>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<HardwareId, string>))]
[PrimitiveFormat(IgnoreCase = true)]
internal readonly partial struct HardwareId : IPrimitiveValue<HardwareId, string>, IComparable<HardwareId>, IValueObject;

[JsonConverter(typeof(PrimitiveValueJsonConverter<OrderCode, string>))]
[PrimitiveFormat(Prefix = "ORD-")]
internal readonly partial struct OrderCode : IPrimitiveValue<OrderCode, string>, IValueObject, IUtf8SpanFormattable, IUtf8SpanParsable<OrderCode>
{
    public const int MaxLength = 6;
}

[JsonConverter(typeof(PrimitiveValueJsonConverter<DeviceKey, Guid>))]
[PrimitiveFormat(Prefix = "dev:")]
internal readonly partial struct DeviceKey : IPrimitiveValue<DeviceKey, Guid>, IUtf8SpanFormattable, IUtf8SpanParsable<DeviceKey>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<ReleaseDay, DateOnly>))]
[PrimitiveFormat(Prefix = "R")]
internal readonly partial struct ReleaseDay : IPrimitiveValue<ReleaseDay, DateOnly>, IUtf8SpanFormattable, IUtf8SpanParsable<ReleaseDay>;

[JsonConverter(typeof(PrimitiveValueJsonConverter<Fee, decimal>))]
[PrimitiveFormat(Prefix = "R$")]
internal readonly partial struct Fee : IPrimitiveValue<Fee, decimal>, IUtf8SpanFormattable, IUtf8SpanParsable<Fee>;

/// <summary>No options: its own text (hand-written, with group separators), and JSON as that text.</summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<BuildNumber, ulong>))]
[PrimitiveFormat]
internal readonly partial struct BuildNumber : IPrimitiveValue<BuildNumber, ulong>
{
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => Value.TryFormat(destination, out charsWritten, "N0", CultureInfo.InvariantCulture);

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out BuildNumber result)
    {
        result = default;
        return ulong.TryParse(s, NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out ulong value) && TryFrom(value, out result);
    }
}

/// <summary>
/// Hand-written dotted text (<c>major.minor</c> packed in 64 bits) that also lists the UTF-8 interfaces: the generated UTF-8
/// parse calls the hand-written one (⚑VO24).
/// </summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<PackedVersion, ulong>))]
[PrimitiveFormat]
internal readonly partial struct PackedVersion : IPrimitiveValue<PackedVersion, ulong>, IUtf8SpanFormattable, IUtf8SpanParsable<PackedVersion>
{
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        // No interpolation: its handler boxes the parts until the method is tiered up, and the allocation test counts it.
        charsWritten = 0;
        if (!((uint)(Value >> 32)).TryFormat(destination, out int major, default, CultureInfo.InvariantCulture) || major >= destination.Length)
            return false;
        destination[major] = '.';
        if (!((uint)Value).TryFormat(destination[(major + 1)..], out int minor, default, CultureInfo.InvariantCulture)) return false;
        charsWritten = major + 1 + minor;
        return true;
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out PackedVersion result)
    {
        result = default;
        s = s.Trim();
        int dot = s.IndexOf('.');
        return dot > 0
            && uint.TryParse(s[..dot], NumberStyles.None, CultureInfo.InvariantCulture, out uint major)
            && uint.TryParse(s[(dot + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out uint minor)
            && TryFrom(((ulong)major << 32) | minor, out result);
    }
}

/// <summary>
/// A string-backed type that reads its own text (<c>#</c> and the code, upper-cased): string text goes through the
/// hand-written span parse too, so string, span, UTF-8 and JSON read the same (⚑VO27).
/// </summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<TicketCode, string>))]
[PrimitiveFormat]
internal readonly partial struct TicketCode : IPrimitiveValue<TicketCode, string>, IUtf8SpanFormattable, IUtf8SpanParsable<TicketCode>
{
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        charsWritten = 0;
        if (destination.Length <= Value.Length) return false;
        destination[0] = '#';
        Value.CopyTo(destination[1..]);
        charsWritten = Value.Length + 1;
        return true;
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TicketCode result)
    {
        result = default;
        s = s.Trim();
        return s.Length > 1 && s[0] == '#' && TryFrom(s[1..].ToString().ToUpperInvariant(), out result);
    }
}

internal sealed record FormatEnvelope(
    ComPort Port,
    VendorId Vendor,
    Offset Offset,
    Lane Lane,
    HardwareId Hardware,
    OrderCode Order,
    DeviceKey Device,
    ReleaseDay Release,
    Fee Fee,
    BuildNumber Build,
    Dictionary<VendorId, int> Counts,
    Dictionary<OrderCode, int> Orders);

[JsonSerializable(typeof(FormatEnvelope))]
[JsonSerializable(typeof(TicketCode))]
[JsonSerializable(typeof(Dictionary<TicketCode, int>))]
internal sealed partial class FormatJson : JsonSerializerContext;
