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
