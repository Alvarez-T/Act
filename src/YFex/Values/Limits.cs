namespace YFex;

/// <summary>
/// Inclusive <c>[Min, Max]</c> limits: guards on rule parameters, input limits, Composer facets. Not a filter: a filter
/// over a range is <c>ValueRange&lt;T&gt;</c> (filters ⚑FL15).
/// (Own type: <see cref="System.Range"/> is int-index only.)
/// <code>
/// var guard = new Limits&lt;Percentual&gt;(Percentual.Zero, Percentual.FromPercentage(20));
/// guard.Contains(p); guard.Clamp(p);
/// </code>
/// </summary>
public readonly record struct Limits<T>(T Min, T Max);

/// <summary>Operations on <see cref="Limits{T}"/> for comparable <typeparamref name="T"/>.</summary>
public static class LimitsExtensions
{
    /// <summary>True when <paramref name="value"/> lies within the inclusive limits.</summary>
    public static bool Contains<T>(this in Limits<T> limits, T value) where T : IComparable<T>
        => value.CompareTo(limits.Min) >= 0 && value.CompareTo(limits.Max) <= 0;

    /// <summary>Returns <paramref name="value"/> limited to the inclusive limits.</summary>
    public static T Clamp<T>(this in Limits<T> limits, T value) where T : IComparable<T>
        => value.CompareTo(limits.Min) < 0 ? limits.Min
         : value.CompareTo(limits.Max) > 0 ? limits.Max
         : value;

    /// <summary>True when Min ≤ Max.</summary>
    public static bool IsValid<T>(this in Limits<T> limits) where T : IComparable<T>
        => limits.Min.CompareTo(limits.Max) <= 0;

    /// <summary>The overlap of two limits (max of mins, min of maxes). May be invalid (empty).</summary>
    public static Limits<T> Intersect<T>(this in Limits<T> limits, in Limits<T> other) where T : IComparable<T>
        => new(limits.Min.CompareTo(other.Min) >= 0 ? limits.Min : other.Min,
               limits.Max.CompareTo(other.Max) <= 0 ? limits.Max : other.Max);
}
