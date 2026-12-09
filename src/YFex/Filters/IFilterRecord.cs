using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Filters;

/// <summary>
/// What every filter record has, for generic code: the algebra for Cqrs cache keys, saved views and export audit (filters
/// ⚑FL144, 05 §2.4), and the shape and the <see cref="ViewSpec"/> translator for a grid's server mode and Datasets (⚑FL154,
/// 05 §6.2). <c>YFex.Filters.Generator</c> implements it on every filter record without an app filter union field
/// (⚑FL157); <c>Covers</c> and <c>TryIntersect</c> are generated on records whose fields need no context, without an
/// interface.
/// </summary>
/// <typeparam name="TSelf">The filter record itself.</typeparam>
/// <example><code>
/// public sealed partial record SalesSearch(ValueRange&lt;Money&gt; Total = default, TextMatch CustomerName = default,
///     int Page = 1) : IQuery&lt;PagedList&lt;SaleRow&gt;&gt;;
///
/// static ulong CacheKey&lt;TQuery&gt;(TQuery query) where TQuery : IFilterRecord&lt;TQuery&gt;
/// {
///     var hash = StableHash64.Create();
///     query.AppendTo(ref hash);       // the filters only: Page is left out
///     return hash.Finish();
/// }
/// </code></example>
public interface IFilterRecord<TSelf> where TSelf : IFilterRecord<TSelf>
{
    /// <summary>
    /// This record with every filter in its canonical form (05 §2.4), other parameters unchanged: records that mean the same
    /// filter have equal canonical forms.
    /// </summary>
    TSelf Canonical();

    /// <summary>
    /// Appends the record's filters to a stable hash (⚑FL143): a version byte, then each filter that restricts anything,
    /// sorted by name, as its name and its own hash (the rule, for a filter that resolves with a context). Parameters that are
    /// not filters are left out. Persisted: cache keys, saved views, export audit.
    /// </summary>
    void AppendTo(ref StableHash64 hash);

    /// <summary>
    /// Which parameter filters which row member with which filter type (⚑FL149): one cached instance per record type.
    /// </summary>
    static abstract FilterShape Shape { get; }

    /// <summary>
    /// This record with its filters read from <paramref name="view"/>, other parameters unchanged (⚑FL150, ⚑FL151, 05 §6.2).
    /// The view is the whole filter state: a filter the view does not name becomes unrestricted. <see cref="ViewSpec.Search"/>
    /// becomes <c>Search = TextMatch.Words(text)</c> (⚑FL152). Two specs on one path are intersected when the filter type can.
    /// </summary>
    /// <param name="view">A list's current view, as a grid sends it.</param>
    /// <param name="leftovers"><paramref name="view"/> with only what this record cannot take: specs whose path names no filter
    /// parameter, specs the parameter's type refuses, a second spec that cannot intersect, the search without a
    /// <c>Search</c> parameter, and always the sort; each spec unchanged and in its order. Never applied to one server page:
    /// filter the complete result in memory or refuse (05 §6.2).</param>
    /// <exception cref="ArgumentNullException"><paramref name="view"/> is null.</exception>
    /// <exception cref="ArgumentException"><see cref="ViewSpec.Filters"/> holds a null entry.</exception>
    TSelf WithViewSpec(ViewSpec view, out ViewSpec leftovers);

    /// <summary>
    /// The record's filters as a <see cref="ViewSpec"/> (⚑FL153): each filter's canonical form as one <see cref="FilterSpec"/>
    /// of its parameter, in declaration order, so a grid shows a server query as chips; a word search as
    /// <see cref="ViewSpec.Search"/>, any other <c>Search</c> as a <see cref="FilterOperator.Rule"/> spec on path
    /// <c>Search</c>. No sort. Filters that need a context are written as their rule, unresolved.
    /// </summary>
    ViewSpec ToViewSpec();
}
