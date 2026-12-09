using YFex.Helpers;

namespace YFex.Filters;

/// <summary>
/// The algebra every filter record has, for generic code: Cqrs cache keys, saved views, export audit (filters ⚑FL144,
/// 05 §2.4). <c>YFex.Filters.Generator</c> implements it on every filter record; <c>Covers</c> and <c>TryIntersect</c> are
/// generated on records whose fields need no context, without an interface.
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
}
