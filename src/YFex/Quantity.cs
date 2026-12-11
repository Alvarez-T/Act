using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace YFex;

/// <summary>
/// A quantity with up to 4-decimal scale (DF-e <c>qCom</c>/<c>qTrib</c> carry up to
/// 4 fraction digits). Value object with the modern numeric/parse/format interfaces.
///
/// <code>
/// Quantity q = 3.5m;        // implicit
/// (q * 2m);                 // 7.0000
/// q.ToXmlString();          // "3.5" (invariant, trimmed)
/// </code>
/// </summary>
[JsonConverter(typeof(PrimitiveValueJsonConverter<Quantity, decimal>))]
public readonly partial struct Quantity :
    IPrimitiveValue<Quantity, decimal>,
    IComparable<Quantity>,
    IComparable,
    IAdditionOperators<Quantity, Quantity, Quantity>,
    ISubtractionOperators<Quantity, Quantity, Quantity>,
    IMultiplyOperators<Quantity, decimal, Quantity>,
    IMinMaxValue<Quantity>,
    IAmount<Quantity>
{
    /// <summary>Logs as its raw value: no boxing and no formatting on the caller (YFex.Diagnostics).</summary>
    static void global::YFex.Diagnostics.ILogValue<Quantity>.Write(in Quantity value, ref global::YFex.Diagnostics.LogWriter writer, ushort field)
        => writer.WriteRawValue(field, in value);

    public const int Scale = 4;

    /// <summary>Rounds to <see cref="Scale"/> places, away from zero: <c>From</c>, the operators and parse go through it.</summary>
    static decimal IPrimitiveValue<Quantity, decimal>.Normalize(decimal value) => Math.Round(value, Scale, MidpointRounding.AwayFromZero);

    public bool IsZero => Value == 0m;
    public bool IsPositive => Value > 0m;

    public static readonly Quantity Zero = default;
    public static Quantity MinValue => new(decimal.MinValue);   // the generated constructor: raw, no rounding
    public static Quantity MaxValue => new(decimal.MaxValue);
    static Quantity IMinMaxValue<Quantity>.MinValue => MinValue;
    static Quantity IMinMaxValue<Quantity>.MaxValue => MaxValue;

    /// <summary>Raw type <c>"quantity"</c> (decimal storage); <c>ToRaw</c> and <c>TryFromRaw</c> are generated.</summary>
    public static RawType RawType { get; } = RawType.Define<Quantity>("quantity", ValueKind.Decimal, RawType.SpanFormatter<Quantity>());

    public static Quantity operator +(Quantity a, Quantity b) => From(a.Value + b.Value);
    public static Quantity operator -(Quantity a, Quantity b) => From(a.Value - b.Value);
    public static Quantity operator *(Quantity a, decimal factor) => From(a.Value * factor);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator Quantity(decimal value) => From(value);
    public static explicit operator decimal(Quantity q) => q.Value;

    public int CompareTo(object? obj) => obj is Quantity q ? CompareTo(q) : 1;

    public override string ToString() => ToString(null, CultureInfo.CurrentCulture);
    public string ToString(string? format, IFormatProvider? provider)
        => Value.ToString(format ?? "0.####", provider ?? CultureInfo.CurrentCulture);
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => Value.TryFormat(destination, out charsWritten, format.IsEmpty ? "0.####" : format, provider);

    /// <summary>Invariant, trimmed to significant decimals — the DF-e wire form.</summary>
    public string ToXmlString() => Value.ToString("0.####", CultureInfo.InvariantCulture);

    // Parse(string), Parse(span) and the TryParse overloads without a provider or over a string are generated and call this one.

    public static bool IsValid([NotNullWhen(true)] string? s) => TryParse(s, out _);

    /// <summary>Reads a number in <paramref name="provider"/> (the current culture when null), then in the invariant culture.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Quantity result)
    {
        if (decimal.TryParse(s, NumberStyles.Number, provider ?? CultureInfo.CurrentCulture, out var d) ||
            decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out d))
        {
            result = From(d);
            return true;
        }
        result = default;
        return false;
    }
}
