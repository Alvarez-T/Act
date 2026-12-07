using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace YFex;

/// <summary>Case of <see cref="Rate"/>: a percentage of a base amount.</summary>
public readonly record struct PercentRate(Percentual Percent);

/// <summary>Case of <see cref="Rate"/>: a fixed amount, independent of the base.</summary>
public readonly record struct FixedRate(Money Amount);

/// <summary>Which case a <see cref="Rate"/> holds.</summary>
public enum RateKind : byte { None = 0, Percent = 1, Fixed = 2 }

/// <summary>
/// "Percent or fixed amount" — discounts, fees, interest, commissions (Rules, Finance, Payment,
/// Fiscal). <see cref="Apply"/> computes the amount from a base with explicit rounding, so callers
/// never do money math themselves. A generated union (unions 01): <c>default</c> holds no case.
/// <code>
/// Rate r = Rate.Percent(Percentual.FromPercentage(5));
/// Money off = r.Apply(new Money(200m), RoundingPolicy.Currency());   // 10.00
/// var text = r switch { PercentRate p => …, FixedRate f => …, null => … };   // non-boxing match
/// </code>
/// </summary>
/// <remarks>
/// Equality compares the percentage value, not <see cref="Percentual.DecimalPlaces"/>: 5 % rounded to two or to four
/// places is the same rate, because <see cref="Apply"/> gives the same amount. JSON is the active case, untagged
/// (<c>{"Percent":5}</c>, <c>{"Amount":7}</c>, <c>null</c>); <see cref="RateClassifier"/> reads it back by property name.
/// </remarks>
[JsonUnion(TypeClassifier = typeof(RateClassifier))]
public readonly partial struct Rate : IUnionCases<PercentRate, FixedRate>, IEquatable<Rate>
{
    public static Rate Percent(Percentual percent) => new PercentRate(percent);
    public static Rate Fixed(Money amount) => new FixedRate(amount);

    public RateKind Kind => this switch
    {
        PercentRate => RateKind.Percent,
        FixedRate => RateKind.Fixed,
        null => RateKind.None,
    };

    /// <summary>
    /// Amount this rate represents over <paramref name="base"/>: percent → base × p, rounded by
    /// <paramref name="rounding"/>; fixed → the fixed amount (rounded too); none → zero.
    /// </summary>
    public Money Apply(Money @base, in RoundingPolicy rounding)
    {
        if (TryGetValue(out PercentRate percent))
            return new Money(rounding.Round(percent.Percent.ApplyTo(@base.Amount)));
        if (TryGetValue(out FixedRate @fixed))
            return rounding.Round(@fixed.Amount);
        return Money.Zero;
    }

    public bool Equals(Rate other)
    {
        if (TryGetValue(out PercentRate percent))
            return other.TryGetValue(out PercentRate otherPercent)
                   && percent.Percent.ToPercentageValue() == otherPercent.Percent.ToPercentageValue();
        if (TryGetValue(out FixedRate @fixed))
            return other.TryGetValue(out FixedRate otherFixed) && @fixed.Amount == otherFixed.Amount;
        return !other.HasValue;
    }

    public override bool Equals(object? obj) => obj is Rate other && Equals(other);

    public override int GetHashCode()
    {
        if (TryGetValue(out PercentRate percent)) return HashCode.Combine(1, percent.Percent.ToPercentageValue());
        if (TryGetValue(out FixedRate @fixed)) return HashCode.Combine(2, @fixed.Amount);
        return 0;
    }

    public static bool operator ==(Rate left, Rate right) => left.Equals(right);
    public static bool operator !=(Rate left, Rate right) => !left.Equals(right);

    /// <summary>The case's value as text (<c>5.00</c>, <c>R$ 7,00</c>); empty when no case is set.</summary>
    public override string ToString()
    {
        if (TryGetValue(out PercentRate percent)) return percent.Percent.ToString();
        if (TryGetValue(out FixedRate @fixed)) return @fixed.Amount.ToString();
        return string.Empty;
    }
}

/// <summary>
/// Reads the case of a <see cref="Rate"/> from its JSON object by property name: <c>Percent</c> → <see cref="PercentRate"/>,
/// <c>Amount</c> → <see cref="FixedRate"/>, ignoring case so naming policies (camelCase, snake_case) read too. Both cases
/// are JSON objects, which System.Text.Json's built-in classifier cannot tell apart (unions YFU0005).
/// </summary>
internal sealed class RateClassifier : JsonTypeClassifierFactory
{
    public override bool CanClassify(JsonTypeClassifierContext context) => context.Kind == JsonTypeClassifierKind.Union;

    public override JsonTypeClassifier CreateJsonClassifier(JsonTypeClassifierContext context, JsonSerializerOptions options)
        => static (ref reader) =>
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException($"A Rate is a JSON object or null, not '{reader.TokenType}'.");
            var copy = reader;
            while (copy.Read() && copy.TokenType == JsonTokenType.PropertyName)
            {
                var name = copy.GetString();
                if (string.Equals(name, nameof(PercentRate.Percent), StringComparison.OrdinalIgnoreCase)) return typeof(PercentRate);
                if (string.Equals(name, nameof(FixedRate.Amount), StringComparison.OrdinalIgnoreCase)) return typeof(FixedRate);
                if (!copy.Read() || !copy.TrySkip()) break;
            }
            throw new JsonException($"A Rate object needs a '{nameof(PercentRate.Percent)}' or an '{nameof(FixedRate.Amount)}' property.");
        };
}
