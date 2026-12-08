using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Filters;

/// <summary>
/// A filter relative to the caller's context: "this month" needs the place's calendar and now, "me" the acting actor, "my
/// store" the caller's place (filters ⚑FL99, 01 §3, 05 §1). It never matches by itself: <see cref="Resolve"/> turns it
/// into a plain filter with the context, once per query, and only the resolved filter matches rows. The value keeps the
/// rule, never the resolved values, so a saved view, a deep link or a schedule stays right tomorrow.
/// </summary>
/// <typeparam name="TSelf">The filter type itself.</typeparam>
/// <typeparam name="TContext">What resolving needs: a calendar and now for time filters, the caller's path for tenancy.</typeparam>
/// <typeparam name="TResolved">The plain filter it resolves to: a range of days, a set of actors.</typeparam>
/// <remarks>
/// <typeparamref name="TContext"/> tells generic code what to fetch: the filter-record generator (FL-P4) writes one
/// <c>Resolve</c> per query record that takes exactly the contexts its fields need. The parse, format, hash and spec
/// members are those of <see cref="IFilter{TSelf, TValue}"/>; matching, intersection and the term belong to
/// <typeparamref name="TResolved"/>.
/// </remarks>
/// <example><code>
/// // "my store and below", relative to the caller's home (04 §2)
/// public readonly struct TenancyFilter : IContextualFilter&lt;TenancyFilter, TenancyPath, TenancyPathSet&gt; { … }
///
/// TenancyPathSet places = q.Place.Resolve(callerHome);
///
/// static TResolved ResolveAny&lt;TFilter, TContext, TResolved&gt;(in TFilter filter, in TContext context)
///     where TFilter : struct, IContextualFilter&lt;TFilter, TContext, TResolved&gt;
///     =&gt; filter.Resolve(in context);
/// </code></example>
public interface IContextualFilter<TSelf, TContext, TResolved> : IValueObject, IEquatable<TSelf>,
    ISpanFormattable, ISpanParsable<TSelf>, IUtf8SpanFormattable, IUtf8SpanParsable<TSelf>
    where TSelf : struct, IContextualFilter<TSelf, TContext, TResolved>
{
    /// <summary>No filter: resolves to a filter every value passes. True for <see langword="default"/>.</summary>
    bool IsUnrestricted { get; }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    static abstract TSelf Unrestricted { get; }

    /// <summary>The plain filter this rule means in <paramref name="context"/>.</summary>
    TResolved Resolve(in TContext context);

    /// <summary>One spelling per meaning: equal rules have equal canonical forms (05 §2.4).</summary>
    TSelf Canonical();

    /// <summary>
    /// Appends the canonical rule, not its resolved values, to a stable hash: a cache key also names when the resolution
    /// expires (05 §2.4).
    /// </summary>
    void AppendTo(ref StableHash64 hash);

    /// <summary>Reads the compact text (⚑FL48) and says why it failed, as <see cref="IFilter{TSelf, TValue}.TryParse(ReadOnlySpan{char}, IFormatProvider?, out TSelf, out FilterProblem)"/>.</summary>
    static abstract bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TSelf result, out FilterProblem problem);

    /// <summary>
    /// The rule as one <see cref="FilterSpec"/> of <paramref name="path"/>: <see cref="FilterOperator.Rule"/> with the compact
    /// text, so a saved view keeps "this month" (⚑FL45); <see langword="null"/> for no filter.
    /// </summary>
    FilterSpec? ToFilterSpec(string path);

    /// <summary>Reads a <see cref="FilterSpec"/> sent for this filter's field, as <see cref="IFilter{TSelf, TValue}.TryFromFilterSpec"/>.</summary>
    static abstract bool TryFromFilterSpec(FilterSpec spec, out TSelf result, out FilterProblem problem);
}
