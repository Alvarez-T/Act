using YFex.Helpers;

namespace YFex.Filters;

/// <summary>
/// A filter over present values of <typeparamref name="TValue"/>, plus one bit for empty fields (filters 01 §3, §9). A
/// query declares one filter-typed parameter per filterable result field; the parameter's type carries the operator and
/// <see langword="default"/> means "no filter".
/// </summary>
/// <typeparam name="TValue">The type of the field the filter tests.</typeparam>
public interface IFilter<TValue>
{
    /// <summary>No filter: every present value and every empty field passes. True for <see langword="default"/>.</summary>
    bool IsUnrestricted { get; }

    /// <summary>Neither a present value nor an empty field passes: a query can answer without asking its source.</summary>
    bool AllowsNothing { get; }

    /// <summary>An empty field (<see langword="null"/>, <c>""</c> or <see cref="IValueObject.IsEmpty"/>) passes.</summary>
    bool AcceptsEmpty { get; }

    /// <summary>Whether the present value <paramref name="value"/> passes. Never boxes, allocates or throws.</summary>
    bool Matches(in TValue value);
}

/// <summary>
/// The side every filter type shares, for generic code: generated query code, Datasets, projections, cache keys
/// (filters ⚑FL2, 01 §3). Filter types are <c>readonly struct</c>s whose <see langword="default"/> is
/// <see cref="Unrestricted"/>, the identity of intersection.
/// </summary>
/// <typeparam name="TSelf">The filter type itself.</typeparam>
/// <typeparam name="TValue">The type of the field the filter tests.</typeparam>
/// <example><code>
/// static bool AnyAllowed&lt;TFilter, TValue&gt;(in TFilter user, in TFilter permission)
///     where TFilter : struct, IFilter&lt;TFilter, TValue&gt;
///     =&gt; !TFilter.TryIntersect(user, permission, out var both) || !both.AllowsNothing;
/// </code></example>
public interface IFilter<TSelf, TValue> : IFilter<TValue>, IValueObject, IEquatable<TSelf>,
    ISpanFormattable, ISpanParsable<TSelf>, IUtf8SpanFormattable, IUtf8SpanParsable<TSelf>
    where TSelf : struct, IFilter<TSelf, TValue>
{
    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    static abstract TSelf Unrestricted { get; }

    /// <summary>The filter no value and no empty field passes.</summary>
    static abstract TSelf Nothing { get; }

    /// <summary>
    /// Both filters must hold. <see langword="false"/> when the intersection is not one value of
    /// <typeparamref name="TSelf"/> (two different text searches): the caller then keeps both filters, which is always
    /// correct.
    /// </summary>
    static abstract bool TryIntersect(in TSelf a, in TSelf b, out TSelf result);

    /// <summary>
    /// Every value and empty field <paramref name="other"/> accepts, this accepts too, so rows loaded with this filter can
    /// be narrowed to <paramref name="other"/> in memory (05 §2.3). Conservative: <see langword="false"/> when unsure.
    /// </summary>
    bool Covers(in TSelf other);

    /// <summary>One spelling per meaning (sorted sets, normalized ends): equal filters have equal canonical forms (05 §2.4).</summary>
    TSelf Canonical();

    /// <summary>Appends the canonical form to a stable hash: cache keys, saved-view equality, export audit (05 §2.4).</summary>
    void AppendTo(ref StableHash64 hash);

    /// <summary>The untyped twin every projection reads: SQL, expressions, <c>FilterSpec</c> (05 §1).</summary>
    FilterTerm ToTerm();
}
