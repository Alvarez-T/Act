using YFex.Filters;

namespace YFex.Hierarchies;

/// <summary>
/// A tree seen as keys only (hierarchies ⚑HR3, 05 §4): what filters need to expand <c>HierarchyFilter.Below</c> for a tree
/// outside the database, what Rules and Authorization need to see that a grant at a node covers what is below it. Rows,
/// pages and counts are <see cref="ITreeSource{TKey, TRow}"/>'s job. <see cref="HierarchyIndex{TKey}"/> is the in-memory source;
/// an app implements it over a remote API or a file.
/// </summary>
/// <example><code>
/// ValueSet&lt;CategoryId&gt; ids = await categories.BelowAsync([beverages], ct);          // beverages and every subcategory
/// IReadOnlyList&lt;OrgUnitId&gt; chain = await units.PathOfAsync(unit, ct);                 // top first, unit last
/// </code></example>
public interface IHierarchySource<TKey> where TKey : struct, IEquatable<TKey>
{
    /// <summary>
    /// <paramref name="nodes"/> and everything below them, each key once. A node the source does not know stays as itself,
    /// so rows that name it still match; reporting it is the caller's validation (<c>filter.hierarchy.unknown-node</c>).
    /// </summary>
    ValueTask<ValueSet<TKey>> BelowAsync(IReadOnlyList<TKey> nodes, CancellationToken cancellationToken);

    /// <summary>The keys from the top-level node down to <paramref name="node"/>, which is last; empty when the node is unknown.</summary>
    ValueTask<IReadOnlyList<TKey>> PathOfAsync(TKey node, CancellationToken cancellationToken);

    /// <summary>The children of <paramref name="parent"/> in sibling order, the top-level nodes when null; empty when the parent is unknown.</summary>
    ValueTask<IReadOnlyList<TKey>> ChildrenKeysAsync(TKey? parent, CancellationToken cancellationToken);
}
