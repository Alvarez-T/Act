namespace YFex.Filters;

/// <summary>
/// Marks a filter record: a record whose filter-typed properties are named after the members of <typeparamref name="TRow"/>
/// (filters 04 §6, ⚑FL41). Write it only when the row is not inferable: a query whose result is not a row list
/// (<c>IQuery&lt;Money&gt;</c>), a record that is not a query (report or dataset parameters), or a query whose
/// parameters filter another row. On <c>IQuery&lt;PagedList&lt;TRow&gt;&gt;</c> and the other row-list results,
/// <c>YFex.Filters.Generator</c> adds it.
/// </summary>
/// <typeparam name="TRow">The row type the record's parameters filter.</typeparam>
/// <example><code>
/// public sealed partial record SalesTotal(ValueRange&lt;Money&gt; Total = default, ValueSet&lt;StoreId&gt; StoreId = default)
///     : IQuery&lt;Money&gt;, IFilterOf&lt;SaleRow&gt;;
/// </code></example>
public interface IFilterOf<TRow>;

/// <summary>
/// A filter over whole rows, for generic code (the in-memory engine, Datasets, Cqrs): every field filter of a record over
/// the row's members (⚑FL133). <c>YFex.Filters.Generator</c> implements it on a filter record whose fields need no context,
/// and on the resolved form of one that does.
/// </summary>
/// <typeparam name="TRow">The row type.</typeparam>
/// <example><code>
/// public sealed partial record SalesSearch(ValueRange&lt;Money&gt; Total = default, ValueSet&lt;StoreId&gt; StoreId = default)
///     : IQuery&lt;PagedList&lt;SaleRow&gt;&gt;;
///
/// static int Count&lt;TFilter&gt;(IReadOnlyList&lt;SaleRow&gt; rows, in TFilter filter) where TFilter : IRowFilter&lt;SaleRow&gt;
/// {
///     if (filter.AllowsNothing) return 0;
///     int n = 0;
///     foreach (var row in rows) if (filter.Matches(in row)) n++;
///     return n;
/// }
/// </code></example>
public interface IRowFilter<TRow>
{
    /// <summary>No parameter restricts anything: every row passes.</summary>
    bool IsUnrestricted { get; }

    /// <summary>A parameter allows nothing, so no row can pass: a query can answer without asking its source.</summary>
    bool AllowsNothing { get; }

    /// <summary>Whether <paramref name="row"/> passes every field filter. Never boxes, allocates or throws.</summary>
    bool Matches(in TRow row);
}

/// <summary>
/// A row filter that can say why a row passes or not (filters 06 §5, ⚑FL55, ⚑FL165): "I just saved this sale, where is
/// it?", the AI explaining an empty answer, support. <c>YFex.Filters.Generator</c> implements it wherever it implements
/// <see cref="IRowFilter{TRow}"/>.
/// </summary>
/// <typeparam name="TRow">The row type.</typeparam>
/// <example><code>
/// static void OfferWhy&lt;TFilter&gt;(in TFilter filter, in SaleRow saved, Toast toast) where TFilter : IRowExplainer&lt;SaleRow&gt;
/// {
///     if (!filter.Matches(saved)) toast.Offer("Why?", filter.Explain(saved));
/// }
/// </code></example>
public interface IRowExplainer<TRow> : IRowFilter<TRow>
{
    /// <summary>
    /// One <see cref="Reasons.WhyItem"/> per parameter that restricts anything, in declaration order (⚑FL160–FL163): its
    /// <see cref="Reasons.WhyItem.Field"/> is the parameter, its one condition the filter's compact text, whether
    /// <paramref name="row"/> passes it (<see cref="Reasons.WhyCheck.Passed"/> or <see cref="Reasons.WhyCheck.Failed"/>, every
    /// parameter checked) and the row's value, all invariant. A <c>Search</c> parameter is <see cref="Reasons.WhyCheck.Unknown"/>:
    /// the list's source decides its columns. Allocates; not for a per-row loop.
    /// </summary>
    Reasons.WhyReport Explain(in TRow row);
}
