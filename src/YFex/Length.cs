using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex;

/// <summary>Units <see cref="Length"/> can be expressed in. Canonical storage is the metre.</summary>
public enum LengthUnit
{
    /// <summary>Millimetre (mm) — 0.001 m.</summary>
    Millimetre,
    /// <summary>Centimetre (cm) — 0.01 m.</summary>
    Centimetre,
    /// <summary>Metre (m) — the canonical unit.</summary>
    Metre,
    /// <summary>Kilometre (km) — 1000 m.</summary>
    Kilometre,
    /// <summary>Inch (in) — 0.0254 m (exact by definition).</summary>
    Inch,
    /// <summary>Foot (ft) — 0.3048 m (exact by definition).</summary>
    Foot,
    /// <summary>Yard (yd) — 0.9144 m (exact by definition).</summary>
    Yard,
    /// <summary>Mile (mi) — 1609.344 m (exact by definition).</summary>
    Mile,
}

/// <summary>
/// A physical length stored canonically in metres (up to 4-decimal / 0.1&#160;mm scale),
/// unit-agnostic in storage and unit-aware only when you read or format it. Mirrors the
/// value-object shape of <see cref="Mass"/> / <see cref="Quantity"/> — implicit from a
/// metre <see cref="decimal"/>, full numeric/parse/format interfaces, and exact metric ↔
/// imperial conversions (inch = 0.0254 m, exact by definition).
///
/// <code>
/// var d = Length.Centimetres(150m); // 1.5 m
/// d.InInches;                       // 59.0551 (in)
/// (d * 2m).ToString("cm");          // "300 cm"
/// d.To(LengthUnit.Millimetre);      // 1500.0000
/// d.ToXmlString();                  // "1.5" (m, invariant)
/// </code>
/// </summary>
[TypeConverter(typeof(LengthTypeConverter))]
[JsonConverter(typeof(LengthJsonConverter))]
public readonly partial struct Length :
    IPrimitiveValue<Length, decimal>,
    IComparable<Length>,
    IComparable,
    IAdditionOperators<Length, Length, Length>,
    ISubtractionOperators<Length, Length, Length>,
    IMultiplyOperators<Length, decimal, Length>,
    IDivisionOperators<Length, decimal, Length>,
    IMinMaxValue<Length>,
    IAmount<Length>
{
    /// <summary>Logs as its raw value: no boxing and no formatting on the caller (YFex.Diagnostics).</summary>
    static void global::YFex.Diagnostics.ILogValue<Length>.Write(in Length value, ref global::YFex.Diagnostics.LogWriter writer, ushort field)
        => writer.WriteRawValue(field, in value);

    /// <summary>Canonical scale (metres, 4 decimal places → 0.1&#160;mm resolution).</summary>
    public const int Scale = 4;

    /// <summary>Rounds to <see cref="Scale"/> places, away from zero: every factory and operator goes through it.</summary>
    static decimal IPrimitiveValue<Length, decimal>.Normalize(decimal value) => Math.Round(value, Scale, MidpointRounding.AwayFromZero);

    // metres per unit (exact by definition for imperial units).
    private const decimal MPerMillimetre = 0.001m;
    private const decimal MPerCentimetre = 0.01m;
    private const decimal MPerMetre = 1m;
    private const decimal MPerKilometre = 1000m;
    private const decimal MPerInch = 0.0254m;
    private const decimal MPerFoot = 0.3048m;
    private const decimal MPerYard = 0.9144m;
    private const decimal MPerMile = 1609.344m;

    /// <summary>The canonical value in metres (<see cref="IPrimitiveValue{TSelf, T}.Value"/>).</summary>
    public decimal Metres => Value;

    public bool IsZero => Value == 0m;
    public bool IsPositive => Value > 0m;
    public bool IsNegative => Value < 0m;
    public Length Abs() => From(Math.Abs(Value));

    // ── Unit-typed accessors ─────────────────────────────────────────────────
    public decimal InMillimetres => Value / MPerMillimetre;
    public decimal InCentimetres => Value / MPerCentimetre;
    public decimal InKilometres => Value / MPerKilometre;
    public decimal InInches => Value / MPerInch;
    public decimal InFeet => Value / MPerFoot;
    public decimal InYards => Value / MPerYard;
    public decimal InMiles => Value / MPerMile;

    private static decimal MetresPer(LengthUnit unit) => unit switch
    {
        LengthUnit.Millimetre => MPerMillimetre,
        LengthUnit.Centimetre => MPerCentimetre,
        LengthUnit.Metre => MPerMetre,
        LengthUnit.Kilometre => MPerKilometre,
        LengthUnit.Inch => MPerInch,
        LengthUnit.Foot => MPerFoot,
        LengthUnit.Yard => MPerYard,
        LengthUnit.Mile => MPerMile,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    /// <summary>The value expressed in <paramref name="unit"/>.</summary>
    public decimal To(LengthUnit unit) => Value / MetresPer(unit);

    // ── Factories ────────────────────────────────────────────────────────────
    public static Length FromMetres(decimal value) => From(value);
    public static Length Millimetres(decimal value) => From(value * MPerMillimetre);
    public static Length Centimetres(decimal value) => From(value * MPerCentimetre);
    public static Length Kilometres(decimal value) => From(value * MPerKilometre);
    public static Length Inches(decimal value) => From(value * MPerInch);
    public static Length Feet(decimal value) => From(value * MPerFoot);
    public static Length Yards(decimal value) => From(value * MPerYard);
    public static Length Miles(decimal value) => From(value * MPerMile);

    /// <summary>Creates a length from a value in an arbitrary <paramref name="unit"/>.</summary>
    public static Length From(decimal value, LengthUnit unit) => From(value * MetresPer(unit));

    // ── Well-known values ────────────────────────────────────────────────────
    public static readonly Length Zero = default;
    public static Length MinValue => new(decimal.MinValue);   // the generated constructor: raw, no rounding
    public static Length MaxValue => new(decimal.MaxValue);
    static Length IMinMaxValue<Length>.MinValue => MinValue;
    static Length IMinMaxValue<Length>.MaxValue => MaxValue;

    /// <summary>Raw type <c>"length"</c> (decimal storage, metres); <c>ToRaw</c> and <c>TryFromRaw</c> are generated.</summary>
    public static RawType RawType { get; } = RawType.Define<Length>("length", ValueKind.Decimal);

    // ── Operators ────────────────────────────────────────────────────────────
    public static Length operator +(Length a, Length b) => From(a.Value + b.Value);
    public static Length operator -(Length a, Length b) => From(a.Value - b.Value);
    public static Length operator -(Length a) => From(-a.Value);
    public static Length operator *(Length a, decimal factor) => From(a.Value * factor);
    public static Length operator *(decimal factor, Length a) => From(a.Value * factor);
    public static Length operator /(Length a, decimal divisor) => From(a.Value / divisor);
    /// <summary>The dimensionless ratio between two lengths.</summary>
    public static decimal operator /(Length a, Length b) => a.Value / b.Value;

    /// <summary>Implicit from a metre <see cref="decimal"/> (canonical unit).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Length(decimal metres) => From(metres);
    public static explicit operator decimal(Length l) => l.Value;

    public int CompareTo(object? obj) => obj is Length l ? CompareTo(l) : 1;

    // ── Formatting ───────────────────────────────────────────────────────────

    /// <summary>Default display: canonical metres, e.g. "1.5 m".</summary>
    public override string ToString() => ToString(null, CultureInfo.CurrentCulture);

    /// <summary>
    /// Format is a unit token — <c>mm</c>, <c>cm</c>, <c>m</c>, <c>km</c>, <c>in</c>,
    /// <c>ft</c>, <c>yd</c>, <c>mi</c> — rendering the value in that unit with its suffix
    /// (e.g. <c>"cm"</c> → "150 cm"). Null/empty renders canonical metres.
    /// </summary>
    public string ToString(string? format, IFormatProvider? provider)
    {
        provider ??= CultureInfo.CurrentCulture;
        if (string.IsNullOrEmpty(format))
            return Value.ToString("0.####", provider) + " m";

        var unit = ParseUnit(format);
        return To(unit).ToString("0.####", provider) + " " + Suffix(unit);
    }

    /// <summary>The text of <see cref="ToString(string?, IFormatProvider?)"/> without allocating; the current culture when <paramref name="provider"/> is null.</summary>
    /// <exception cref="FormatException"><paramref name="format"/> is not a unit token.</exception>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        var unit = format.IsEmpty ? LengthUnit.Metre : ParseUnit(format);
        string suffix = Suffix(unit);
        if (To(unit).TryFormat(destination, out int number, "0.####", provider ?? CultureInfo.CurrentCulture)
            && destination.Length >= number + 1 + suffix.Length)
        {
            destination[number] = ' ';
            suffix.CopyTo(destination[(number + 1)..]);
            charsWritten = number + 1 + suffix.Length;
            return true;
        }
        charsWritten = 0;
        return false;
    }

    /// <summary>Invariant metres, trimmed — the wire form (e.g. "1.5").</summary>
    public string ToXmlString() => Value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Suffix(LengthUnit unit) => unit switch
    {
        LengthUnit.Millimetre => "mm",
        LengthUnit.Centimetre => "cm",
        LengthUnit.Metre => "m",
        LengthUnit.Kilometre => "km",
        LengthUnit.Inch => "in",
        LengthUnit.Foot => "ft",
        LengthUnit.Yard => "yd",
        LengthUnit.Mile => "mi",
        _ => "",
    };

    private static LengthUnit ParseUnit(ReadOnlySpan<char> token) => token.Trim() switch
    {
        "mm" => LengthUnit.Millimetre,
        "cm" => LengthUnit.Centimetre,
        "m" => LengthUnit.Metre,
        "km" => LengthUnit.Kilometre,
        "in" => LengthUnit.Inch,
        "ft" => LengthUnit.Foot,
        "yd" => LengthUnit.Yard,
        "mi" => LengthUnit.Mile,
        _ => throw new FormatException($"Unknown length unit \"{token.ToString()}\"."),
    };

    // ── Parsing ──────────────────────────────────────────────────────────────
    // Accepts a bare number (metres) or "<number> <unit>", e.g. "1.5 m", "12in".

    // Parse(string), Parse(span) and the TryParse overloads without a provider or over a string are generated and call this one.

    public static bool IsValid([NotNullWhen(true)] string? s) => TryParse(s, out _);

    /// <summary>Reads a bare number (metres) or a number and a unit token; the current culture when <paramref name="provider"/> is null, then the invariant one.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Length result)
    {
        result = default;
        var span = s.Trim();
        if (span.IsEmpty) return false;

        // Split the trailing unit letters (if any) from the leading number.
        int split = span.Length;
        while (split > 0 && (char.IsLetter(span[split - 1]) || span[split - 1] == ' ')) split--;

        var numberPart = span[..split].Trim();
        var unitPart = span[split..].Trim();

        if (!decimal.TryParse(numberPart, NumberStyles.Number, provider ?? CultureInfo.CurrentCulture, out var value) &&
            !decimal.TryParse(numberPart, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
            return false;

        var unit = LengthUnit.Metre;
        if (!unitPart.IsEmpty)
        {
            try { unit = ParseUnit(unitPart); }
            catch (FormatException) { return false; }
        }

        result = From(value, unit);
        return true;
    }
}

/// <summary>XAML/<see cref="TypeConverter"/> support for <see cref="Length"/> ↔ string.</summary>
public sealed class LengthTypeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || sourceType == typeof(decimal) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        => value switch
        {
            string s => Length.Parse(s, culture),
            decimal d => Length.FromMetres(d),
            _ => base.ConvertFrom(context, culture, value),
        };

    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(string) || destinationType == typeof(decimal) || base.CanConvertTo(context, destinationType);

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (value is Length l)
        {
            if (destinationType == typeof(string)) return l.ToString("m", culture);
            if (destinationType == typeof(decimal)) return l.Metres;
        }
        return base.ConvertTo(context, culture, value, destinationType);
    }
}

/// <summary>
/// Serializes <see cref="Length"/> as a JSON number in canonical metres. Reads a number
/// (metres) or a string (tolerant of unit suffixes, e.g. "150 cm").
/// </summary>
public sealed class LengthJsonConverter : JsonConverter<Length>
{
    public override Length Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.TokenType switch
        {
            JsonTokenType.Number => Length.FromMetres(reader.GetDecimal()),
            JsonTokenType.String when Length.TryParse(reader.GetString(), out var l) => l,
            _ => throw new JsonException($"Cannot read Length from {reader.TokenType}."),
        };

    public override void Write(Utf8JsonWriter writer, Length value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value.Metres);

    public override void WriteAsPropertyName(Utf8JsonWriter writer, Length value, JsonSerializerOptions options)
        => writer.WritePropertyName(value.ToXmlString());

    public override Length ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => Length.Parse(reader.GetString() ?? "0");
}
