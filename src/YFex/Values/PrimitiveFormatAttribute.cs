namespace YFex;

/// <summary>
/// Shapes the text of a generated primitive value (primitive values ⚑VO20): YFex.Values.Generator reads it for format, parse
/// (UTF-16 and UTF-8), string equality and the log, and <see cref="PrimitiveValueJsonConverter{TSelf, T}"/> then writes the
/// value as that text instead of a JSON number. Without options it only makes JSON use the type's text, for a type that
/// writes its own <c>TryFormat</c> and <c>TryParse</c>.
/// <para>The stored forms do not change: <c>Value</c>, canonical bytes, raw values and the YFex.Data column hold the value
/// without prefix or padding. A misused option is YFPV0006.</para>
/// </summary>
/// <example><code>
/// [JsonConverter(typeof(PrimitiveValueJsonConverter&lt;UsbVendorId, ushort&gt;))]
/// [PrimitiveFormat(Prefix = "VID_", Style = PrimitiveTextStyle.Hex, Digits = 4)]
/// public readonly partial struct UsbVendorId : IPrimitiveValue&lt;UsbVendorId, ushort&gt;;
///
/// UsbVendorId.From(0x0403).ToString();     // "VID_0403"
/// UsbVendorId.Parse("vid_403");            // prefix optional, any case
///
/// [JsonConverter(typeof(PrimitiveValueJsonConverter&lt;HardwareId, string&gt;))]
/// [PrimitiveFormat(IgnoreCase = true)]
/// public readonly partial struct HardwareId : IPrimitiveValue&lt;HardwareId, string&gt;;
/// </code></example>
[AttributeUsage(AttributeTargets.Struct, Inherited = false)]
public sealed class PrimitiveFormatAttribute : Attribute
{
    /// <summary>
    /// Printable ASCII written before the value (<c>COM</c>, <c>VID_</c>). Parse accepts the text with or without it, in any
    /// ASCII case. Its last character may not be one the value's text starts with (a digit or sign; a hex digit for
    /// <see cref="PrimitiveTextStyle.Hex"/> and Guid), so text without the prefix never reads as another value. Not for bool.
    /// </summary>
    public string? Prefix { get; init; }

    /// <summary>How the value itself is written; <see cref="PrimitiveTextStyle.Hex"/> needs an integer backing type.</summary>
    public PrimitiveTextStyle Style { get; init; }

    /// <summary>Integers only: the minimum number of digits, padded with zeros (<c>COM0007</c>); 0 for none. Parse accepts any count.</summary>
    public int Digits { get; init; }

    /// <summary>
    /// String-backed only: equality, hash and order ignore case (<see cref="StringComparison.OrdinalIgnoreCase"/>); <c>Value</c>
    /// keeps the case it was given. Not with <c>ICanonicalValue</c> (equal values would write different bytes): fold the
    /// case in <c>Normalize</c> instead.
    /// </summary>
    public bool IgnoreCase { get; init; }
}
