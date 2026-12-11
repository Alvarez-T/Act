using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex;

/// <summary>Units <see cref="Mass"/> can be expressed in. Canonical storage is the gram.</summary>
public enum MassUnit
{
    /// <summary>Milligram (mg) — 0.001 g.</summary>
    Milligram,
    /// <summary>Gram (g) — the canonical unit.</summary>
    Gram,
    /// <summary>Kilogram (kg) — 1000 g. The DF-e mass unit.</summary>
    Kilogram,
    /// <summary>Metric tonne (t) — 1 000 000 g.</summary>
    Tonne,
    /// <summary>Ounce (oz), avoirdupois — 28.349523125 g.</summary>
    Ounce,
    /// <summary>Pound (lb), avoirdupois — 453.59237 g.</summary>
    Pound,
    /// <summary>Stone (st) — 6350.29318 g (14 lb).</summary>
    Stone,
}

/// <summary>
/// A physical mass stored canonically in grams (up to 4-decimal / 0.1&#160;mg scale),
/// unit-agnostic in storage and unit-aware only when you read or format it. Mirrors the
/// value-object shape of <see cref="Quantity"/> / <see cref="Money"/> — implicit from a
/// gram <see cref="decimal"/>, full numeric/parse/format interfaces, and exact metric ↔
/// imperial conversions (pound = 453.59237 g, exact by definition).
///
/// <code>
/// var m = Mass.Kilograms(3.5m);   // 3500 g
/// m.InPounds;                     // 7.7162 (lb)
/// (m * 2m).ToString("kg");        // "7 kg"
/// m.To(MassUnit.Gram);            // 3500.0000
/// m.ToXmlString();                // "3.5" (kg, invariant — the DF-e wire form)
/// </code>
/// </summary>
[TypeConverter(typeof(MassTypeConverter))]
[JsonConverter(typeof(MassJsonConverter))]
public readonly partial struct Mass :
    IPrimitiveValue<Mass, decimal>,
    IComparable<Mass>,
    IComparable,
    IAdditionOperators<Mass, Mass, Mass>,
    ISubtractionOperators<Mass, Mass, Mass>,
    IMultiplyOperators<Mass, decimal, Mass>,
    IDivisionOperators<Mass, decimal, Mass>,
    IMinMaxValue<Mass>,
    IAmount<Mass>
{
    /// <summary>Logs as its raw value: no boxing and no formatting on the caller (YFex.Diagnostics).</summary>
    static void global::YFex.Diagnostics.ILogValue<Mass>.Write(in Mass value, ref global::YFex.Diagnostics.LogWriter writer, ushort field)
        => writer.WriteRawValue(field, in value);

    /// <summary>Canonical scale (grams, 4 decimal places → 0.1&#160;mg resolution).</summary>
    public const int Scale = 4;

    /// <summary>Rounds to <see cref="Scale"/> places, away from zero: every factory and operator goes through it.</summary>
    static decimal IPrimitiveValue<Mass, decimal>.Normalize(decimal value) => Math.Round(value, Scale, MidpointRounding.AwayFromZero);

    // grams per unit (exact by definition for avoirdupois imperial units).
    private const decimal GPerMilligram = 0.001m;
    private const decimal GPerGram = 1m;
    private const decimal GPerKilogram = 1000m;
    private const decimal GPerTonne = 1_000_000m;
    private const decimal GPerOunce = 28.349523125m;
    private const decimal GPerPound = 453.59237m;
    private const decimal GPerStone = 6350.29318m;

    /// <summary>The canonical value in grams (<see cref="IPrimitiveValue{TSelf, T}.Value"/>).</summary>
    public decimal Grams => Value;

    public bool IsZero => Value == 0m;
    public bool IsPositive => Value > 0m;
    public bool IsNegative => Value < 0m;
    public Mass Abs() => From(Math.Abs(Value));

    // ── Unit-typed accessors ─────────────────────────────────────────────────
    public decimal InMilligrams => Value / GPerMilligram;
    public decimal InKilograms => Value / GPerKilogram;
    public decimal InTonnes => Value / GPerTonne;
    public decimal InOunces => Value / GPerOunce;
    public decimal InPounds => Value / GPerPound;
    public decimal InStones => Value / GPerStone;

    private static decimal GramsPer(MassUnit unit) => unit switch
    {
        MassUnit.Milligram => GPerMilligram,
        MassUnit.Gram => GPerGram,
        MassUnit.Kilogram => GPerKilogram,
        MassUnit.Tonne => GPerTonne,
        MassUnit.Ounce => GPerOunce,
        MassUnit.Pound => GPerPound,
        MassUnit.Stone => GPerStone,
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };

    /// <summary>The value expressed in <paramref name="unit"/>.</summary>
    public decimal To(MassUnit unit) => Value / GramsPer(unit);

    // ── Factories ────────────────────────────────────────────────────────────
    public static Mass FromGrams(decimal value) => From(value);
    public static Mass Milligrams(decimal value) => From(value * GPerMilligram);
    public static Mass Kilograms(decimal value) => From(value * GPerKilogram);
    public static Mass Tonnes(decimal value) => From(value * GPerTonne);
    public static Mass Ounces(decimal value) => From(value * GPerOunce);
    public static Mass Pounds(decimal value) => From(value * GPerPound);
    public static Mass Stones(decimal value) => From(value * GPerStone);

    /// <summary>Creates a mass from a value in an arbitrary <paramref name="unit"/>.</summary>
    public static Mass From(decimal value, MassUnit unit) => From(value * GramsPer(unit));

    // ── Well-known values ────────────────────────────────────────────────────
    public static readonly Mass Zero = default;
    public static Mass MinValue => new(decimal.MinValue);   // the generated constructor: raw, no rounding
    public static Mass MaxValue => new(decimal.MaxValue);
    static Mass IMinMaxValue<Mass>.MinValue => MinValue;
    static Mass IMinMaxValue<Mass>.MaxValue => MaxValue;

    /// <summary>Raw type <c>"mass"</c> (decimal storage, grams); <c>ToRaw</c> and <c>TryFromRaw</c> are generated.</summary>
    public static RawType RawType { get; } = RawType.Define<Mass>("mass", ValueKind.Decimal);

    // ── Operators ────────────────────────────────────────────────────────────
    public static Mass operator +(Mass a, Mass b) => From(a.Value + b.Value);
    public static Mass operator -(Mass a, Mass b) => From(a.Value - b.Value);
    public static Mass operator -(Mass a) => From(-a.Value);
    public static Mass operator *(Mass a, decimal factor) => From(a.Value * factor);
    public static Mass operator *(decimal factor, Mass a) => From(a.Value * factor);
    public static Mass operator /(Mass a, decimal divisor) => From(a.Value / divisor);
    /// <summary>The dimensionless ratio between two masses.</summary>
    public static decimal operator /(Mass a, Mass b) => a.Value / b.Value;

    /// <summary>Implicit from a gram <see cref="decimal"/> (canonical unit).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Mass(decimal grams) => From(grams);
    public static explicit operator decimal(Mass m) => m.Value;

    public int CompareTo(object? obj) => obj is Mass m ? CompareTo(m) : 1;

    // ── Formatting ───────────────────────────────────────────────────────────

    /// <summary>Default display: canonical grams, e.g. "3500 g".</summary>
    public override string ToString() => ToString(null, CultureInfo.CurrentCulture);

    /// <summary>
    /// Format is a unit token — <c>mg</c>, <c>g</c>, <c>kg</c>, <c>t</c>, <c>oz</c>,
    /// <c>lb</c>, <c>st</c> — rendering the value in that unit with its suffix
    /// (e.g. <c>"kg"</c> → "3.5 kg"). Null/empty renders canonical grams.
    /// </summary>
    public string ToString(string? format, IFormatProvider? provider)
    {
        provider ??= CultureInfo.CurrentCulture;
        if (string.IsNullOrEmpty(format))
            return Value.ToString("0.####", provider) + " g";

        var unit = ParseUnit(format);
        return To(unit).ToString("0.####", provider) + " " + Suffix(unit);
    }

    /// <summary>The text of <see cref="ToString(string?, IFormatProvider?)"/> without allocating; the current culture when <paramref name="provider"/> is null.</summary>
    /// <exception cref="FormatException"><paramref name="format"/> is not a unit token.</exception>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        var unit = format.IsEmpty ? MassUnit.Gram : ParseUnit(format);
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

    /// <summary>Invariant kilograms, trimmed — the DF-e XML wire form (e.g. "3.5").</summary>
    public string ToXmlString() => InKilograms.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Suffix(MassUnit unit) => unit switch
    {
        MassUnit.Milligram => "mg",
        MassUnit.Gram => "g",
        MassUnit.Kilogram => "kg",
        MassUnit.Tonne => "t",
        MassUnit.Ounce => "oz",
        MassUnit.Pound => "lb",
        MassUnit.Stone => "st",
        _ => "",
    };

    private static MassUnit ParseUnit(ReadOnlySpan<char> token) => token.Trim() switch
    {
        "mg" => MassUnit.Milligram,
        "g" => MassUnit.Gram,
        "kg" => MassUnit.Kilogram,
        "t" => MassUnit.Tonne,
        "oz" => MassUnit.Ounce,
        "lb" => MassUnit.Pound,
        "st" => MassUnit.Stone,
        _ => throw new FormatException($"Unknown mass unit \"{token.ToString()}\"."),
    };

    // ── Parsing ──────────────────────────────────────────────────────────────
    // Accepts a bare number (grams) or "<number> <unit>", e.g. "3.5 kg", "16oz".

    // Parse(string), Parse(span) and the TryParse overloads without a provider or over a string are generated and call this one.

    public static bool IsValid([NotNullWhen(true)] string? s) => TryParse(s, out _);

    /// <summary>Reads a bare number (grams) or a number and a unit token; the current culture when <paramref name="provider"/> is null, then the invariant one.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Mass result)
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

        var unit = MassUnit.Gram;
        if (!unitPart.IsEmpty)
        {
            try { unit = ParseUnit(unitPart); }
            catch (FormatException) { return false; }
        }

        result = From(value, unit);
        return true;
    }
}

/// <summary>XAML/<see cref="TypeConverter"/> support for <see cref="Mass"/> ↔ string.</summary>
public sealed class MassTypeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        => sourceType == typeof(string) || sourceType == typeof(decimal) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        => value switch
        {
            string s => Mass.Parse(s, culture),
            decimal d => Mass.FromGrams(d),
            _ => base.ConvertFrom(context, culture, value),
        };

    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(string) || destinationType == typeof(decimal) || base.CanConvertTo(context, destinationType);

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (value is Mass m)
        {
            if (destinationType == typeof(string)) return m.ToString("kg", culture);
            if (destinationType == typeof(decimal)) return m.Grams;
        }
        return base.ConvertTo(context, culture, value, destinationType);
    }
}

/// <summary>
/// Serializes <see cref="Mass"/> as a JSON number in canonical grams. Reads a number
/// (grams) or a string (tolerant of unit suffixes, e.g. "3.5 kg").
/// </summary>
public sealed class MassJsonConverter : JsonConverter<Mass>
{
    public override Mass Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.TokenType switch
        {
            JsonTokenType.Number => Mass.FromGrams(reader.GetDecimal()),
            JsonTokenType.String when Mass.TryParse(reader.GetString(), out var m) => m,
            _ => throw new JsonException($"Cannot read Mass from {reader.TokenType}."),
        };

    public override void Write(Utf8JsonWriter writer, Mass value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value.Grams);

    public override void WriteAsPropertyName(Utf8JsonWriter writer, Mass value, JsonSerializerOptions options)
        => writer.WritePropertyName(value.ToXmlString());

    public override Mass ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => Mass.Parse(reader.GetString() ?? "0");
}
