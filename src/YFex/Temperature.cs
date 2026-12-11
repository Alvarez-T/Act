using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex;

/// <summary>Display and entry units for an absolute temperature.</summary>
public enum TemperatureUnit : byte { Celsius, Fahrenheit, Kelvin }

/// <summary>
/// An absolute temperature stored in kelvins (<see cref="IPrimitiveValue{TSelf, T}.Value"/>, 6 decimal places). Absolute temperatures
/// intentionally have no addition operator. <c>From(decimal)</c> takes kelvins; below absolute zero is refused.
/// </summary>
[TypeConverter(typeof(TemperatureTypeConverter))]
[JsonConverter(typeof(TemperatureJsonConverter))]
public readonly partial struct Temperature : IPrimitiveValue<Temperature, decimal>, IComparable<Temperature>
{
    /// <summary>Rounds to 6 places, away from zero.</summary>
    static decimal IPrimitiveValue<Temperature, decimal>.Normalize(decimal value) => Math.Round(value, 6, MidpointRounding.AwayFromZero);

    /// <summary>Absolute zero or above.</summary>
    static bool IPrimitiveValue<Temperature, decimal>.IsValid(decimal value) => value >= 0m;

    /// <summary>Logs the text of the Celsius format, as before the move (⚑VO17): <c>21.5°C</c>.</summary>
    static void global::YFex.Diagnostics.ILogValue<Temperature>.Write(in Temperature value, ref global::YFex.Diagnostics.LogWriter writer, ushort field)
        => writer.WriteSpanFormattable(field, in value);

    /// <summary>The value in kelvins.</summary>
    public decimal Kelvin => Value;

    /// <exception cref="ArgumentOutOfRangeException">The value is below absolute zero.</exception>
    public static Temperature From(decimal value, TemperatureUnit unit)
    {
        var kelvin = ToKelvin(value, unit);
        if (kelvin < 0m) throw new ArgumentOutOfRangeException(nameof(value), "Below absolute zero.");
        return From(kelvin);
    }

    public decimal To(TemperatureUnit unit) => unit switch
    {
        TemperatureUnit.Celsius => Kelvin - 273.15m,
        TemperatureUnit.Fahrenheit => Kelvin * 9m / 5m - 459.67m,
        TemperatureUnit.Kelvin => Kelvin,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    public override string ToString() => ToString("C", CultureInfo.CurrentCulture);

    public string ToString(string? format, IFormatProvider? provider)
    {
        var unit = UnitFor(format);
        return To(unit).ToString("0.##", provider) + Suffix(unit);
    }

    /// <summary>The text of <see cref="ToString(string?, IFormatProvider?)"/> without allocating.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        var unit = UnitFor(format);
        string suffix = Suffix(unit);
        if (To(unit).TryFormat(destination, out int number, "0.##", provider) && destination.Length >= number + suffix.Length)
        {
            suffix.CopyTo(destination[number..]);
            charsWritten = number + suffix.Length;
            return true;
        }
        charsWritten = 0;
        return false;
    }

    private static string Suffix(TemperatureUnit unit) => unit switch { TemperatureUnit.Fahrenheit => "°F", TemperatureUnit.Kelvin => " K", _ => "°C" };

    private static TemperatureUnit UnitFor(ReadOnlySpan<char> format)
    {
        if (format.Equals("F", StringComparison.OrdinalIgnoreCase) || format.Equals("°F", StringComparison.OrdinalIgnoreCase)) return TemperatureUnit.Fahrenheit;
        if (format.Equals("K", StringComparison.OrdinalIgnoreCase)) return TemperatureUnit.Kelvin;
        return TemperatureUnit.Celsius;
    }

    private static decimal ToKelvin(decimal value, TemperatureUnit unit) => unit switch
    {
        TemperatureUnit.Celsius => value + 273.15m,
        TemperatureUnit.Fahrenheit => (value + 459.67m) * 5m / 9m,
        TemperatureUnit.Kelvin => value,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    // Parse(string), Parse(span) and the TryParse overloads without a provider or over a string are generated and call this one.

    /// <summary>Reads a number with an optional unit (<c>°C</c>, <c>C</c>, <c>°F</c>, <c>F</c>, <c>K</c>; Celsius without one) in
    /// <paramref name="provider"/>, the current culture when null; below absolute zero is refused.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Temperature result)
    {
        s = s.Trim();
        var unit = TemperatureUnit.Celsius;
        if (s.EndsWith("°F", StringComparison.OrdinalIgnoreCase)) { unit = TemperatureUnit.Fahrenheit; s = s[..^2].TrimEnd(); }
        else if (s.EndsWith("°C", StringComparison.OrdinalIgnoreCase)) { s = s[..^2].TrimEnd(); }
        else if (s.EndsWith("K", StringComparison.OrdinalIgnoreCase)) { unit = TemperatureUnit.Kelvin; s = s[..^1].TrimEnd(); }
        else if (s.EndsWith("F", StringComparison.OrdinalIgnoreCase)) { unit = TemperatureUnit.Fahrenheit; s = s[..^1].TrimEnd(); }
        else if (s.EndsWith("C", StringComparison.OrdinalIgnoreCase)) { s = s[..^1].TrimEnd(); }

        result = default;
        if (!decimal.TryParse(s, NumberStyles.Number, provider ?? CultureInfo.CurrentCulture, out var value)) return false;
        var kelvin = ToKelvin(value, unit);
        return kelvin >= 0m && TryFrom(kelvin, out result);
    }
}

public sealed class TemperatureTypeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string s ? Temperature.Parse(s, culture) : base.ConvertFrom(context, culture, value);
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        destinationType == typeof(string) && value is Temperature temperature
            ? temperature.ToString("C", culture) : base.ConvertTo(context, culture, value, destinationType);
}

/// <summary>JSON stores canonical kelvins as a number.</summary>
public sealed class TemperatureJsonConverter : JsonConverter<Temperature>
{
    public override Temperature Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number ? Temperature.From(reader.GetDecimal(), TemperatureUnit.Kelvin)
        : reader.TokenType == JsonTokenType.String ? Temperature.Parse(reader.GetString()!, CultureInfo.InvariantCulture)
        : throw new JsonException("Invalid temperature.");
    public override void Write(Utf8JsonWriter writer, Temperature value, JsonSerializerOptions options) => writer.WriteNumberValue(value.Kelvin);
}
