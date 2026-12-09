using YFex.Helpers;
using YFex.Primitives.Collections;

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

    /// <summary>
    /// Reads the compact text (⚑FL48) and says why it failed: <see cref="FilterProblem.Malformed"/> or the type's own
    /// problems (inverted range, too many values, text too long). Keywords and white space are read loosely; values use
    /// their invariant text whatever <paramref name="provider"/> says.
    /// </summary>
    static abstract bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TSelf result, out FilterProblem problem);

    /// <summary>
    /// The filter as one <see cref="FilterSpec"/> of <paramref name="path"/> (⚑FL88, 05 §6.1): the classic operator when one
    /// states the whole filter (<c>Equals</c>, <c>GreaterOrEqual</c>, <c>Between</c>, <c>OneOf</c>…), so a grid shows it as
    /// a chip, else <see cref="FilterOperator.Rule"/> with the compact text; <see langword="null"/> for no filter. Generated
    /// <c>ToViewSpec()</c> calls it per parameter (FL-P4).
    /// </summary>
    FilterSpec? ToFilterSpec(string path);

    /// <summary>
    /// Reads a <see cref="FilterSpec"/> sent for this filter's field (its path is the caller's business). False with
    /// <see cref="FilterProblem.NotSupported"/> for an operator this type cannot hold (<c>Contains</c> on a range,
    /// <c>Expression</c>): a leftover (05 §6.2); <see cref="FilterProblem.Malformed"/> for values that do not read as the
    /// field's type. Generated <c>WithViewSpec</c> calls it per parameter (FL-P4).
    /// </summary>
    /// <example><code>
    /// var spec = new FilterSpec("Total", FilterOperator.GreaterOrEqual) { Value = "100" };
    /// ValueRange&lt;decimal&gt;.TryFromFilterSpec(spec, out var total, out var problem);   // at least 100
    /// </code></example>
    static abstract bool TryFromFilterSpec(FilterSpec spec, out TSelf result, out FilterProblem problem);
}
