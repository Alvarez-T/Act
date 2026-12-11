using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;

namespace YFex;

/// <summary>An ISO 4217 alphabetic currency code. The open set permits future codes without an enum release.</summary>
/// <remarks>
/// A primitive value written by hand (⚑VO17, ⚑VO22): <see langword="default"/> is BRL, not an empty value, so its
/// <see cref="Value"/> is <c>"BRL"</c>, which the generator cannot express (generated string values read <c>""</c> at default).
/// </remarks>
[TypeConverter(typeof(CurrencyTypeConverter))]
[JsonConverter(typeof(PrimitiveValueJsonConverter<Currency, string>))]
public readonly record struct Currency : IPrimitiveValue<Currency, string>
{
    private readonly string? _code;

    private Currency(string code) => _code = code;

    /// <summary>The code; the default value represents BRL for existing fiscal callers.</summary>
    public string Code => _code ?? "BRL";

    /// <summary>The code (<see cref="Code"/>): <c>"BRL"</c> for <see langword="default"/>.</summary>
    public string Value => Code;

    public static Currency BRL => default;
    public static Currency USD => new("USD");
    public static Currency EUR => new("EUR");

    /// <summary>ISO 4217 minor-unit digits for common exceptions; two for other codes.</summary>
    public int MinorUnitDigits => Code switch
    {
        "CLF" or "UYW" => 4,
        "BHD" or "IQD" or "JOD" or "KWD" or "LYD" or "OMR" or "TND" => 3,
        "CLP" or "DJF" or "GNF" or "ISK" or "JPY" or "KMF" or "KRW" or "PYG" or "RWF" or "UGX" or "VND" or "VUV" or "XAF" or "XOF" or "XPF" => 0,
        _ => 2,
    };

    public string Symbol => Code switch
    {
        "BRL" => "R$", "USD" => "$", "EUR" => "€", "GBP" => "£", "JPY" => "¥", _ => Code,
    };

    /// <summary>Trimmed and upper-cased (ASCII letters).</summary>
    static string IPrimitiveValue<Currency, string>.Normalize(string value) => value.Trim().ToUpperInvariant();

    /// <summary>Three ASCII letters.</summary>
    static bool IPrimitiveValue<Currency, string>.IsValid(string value) =>
        value.Length == 3 && char.IsAsciiLetter(value[0]) && char.IsAsciiLetter(value[1]) && char.IsAsciiLetter(value[2]);

    /// <summary>Reads a code through <see cref="TryParse(ReadOnlySpan{char}, IFormatProvider?, out Currency)"/>: trimmed, either case.</summary>
    /// <exception cref="ArgumentException"><paramref name="value"/> is not three ASCII letters.</exception>
    public static Currency From(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return TryParse(value.AsSpan(), null, out var currency)
            ? currency : throw new ArgumentException("The value is not a valid Currency.", nameof(value));
    }

    public static Currency Parse(string s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var currency) ? currency : throw new FormatException("A currency code must contain three ASCII letters.");

    public static Currency Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) =>
        TryParse(s, provider, out var currency) ? currency : throw new FormatException("A currency code must contain three ASCII letters.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Currency result) =>
        TryParse(s.AsSpan(), provider, out result);

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Currency result)
    {
        s = s.Trim();
        if (s.Length != 3 || !char.IsAsciiLetter(s[0]) || !char.IsAsciiLetter(s[1]) || !char.IsAsciiLetter(s[2]))
        {
            result = default;
            return false;
        }

        Span<char> code = stackalloc char[3];
        for (var i = 0; i < 3; i++) code[i] = char.ToUpperInvariant(s[i]);
        result = code.SequenceEqual("BRL") ? default : new Currency(new string(code));
        return true;
    }

    public override string ToString() => Code;

    /// <summary>The code; <paramref name="format"/> and <paramref name="formatProvider"/> are not used.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => Code;

    /// <summary>Writes the code without allocating.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        string code = Code;
        charsWritten = code.TryCopyTo(destination) ? code.Length : 0;
        return charsWritten != 0;
    }
}

public sealed class CurrencyTypeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string s ? Currency.Parse(s, culture) : base.ConvertFrom(context, culture, value);

    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        destinationType == typeof(string) && value is Currency currency
            ? currency.Code : base.ConvertTo(context, culture, value, destinationType);
}
