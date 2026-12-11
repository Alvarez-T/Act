using YFex.Primitives.Collections;

namespace YFex.Hierarchies;

/// <summary>
/// A tree seen as pages of rows (hierarchies ⚑HR3, ⚑HR23, 04 §1): one page of a node's children at a time, each row with its
/// node info, the chain down to a node for "reveal", and matches shown with their ancestors. Tree grids and tree views load
/// through it (directly or through a Cqrs query, ⚑HR27); YFex.Data.Hierarchies, Cqrs, Persistence and the in-memory index
/// provide it (HR-P4).
/// </summary>
/// <example><code>
/// var page = await categories.ChildrenAsync(new TreeRequest&lt;CategoryId&gt;(Parent: null, ViewSpec.Default, Limit: 100), ct);
/// foreach (var item in page.Items)
///     rows.Add(item.Row, expandable: item.Node.IsExpandable);
/// if (page.Next is { } next) …                                  // "312 more": page.TotalCount - rows.Count
/// </code></example>
public interface ITreeSource<TKey, TRow> where TKey : struct, IEquatable<TKey>
{
    /// <summary>One page of the children of <see cref="TreeRequest{TKey}.Parent"/> (top-level nodes when null), in the view's order.</summary>
    ValueTask<TreePage<TKey, TRow>> ChildrenAsync(TreeRequest<TKey> request, CancellationToken cancellationToken);

    /// <summary>The chain from the top-level node down to <paramref name="node"/>, rows included, for reveal, breadcrumbs and deep links; empty when the node is unknown.</summary>
    ValueTask<IReadOnlyList<TreeItem<TKey, TRow>>> PathToAsync(TKey node, CancellationToken cancellationToken);

    /// <summary>Rows that match the view's search or filters, each with its ancestors, for a tree that shows matches in context.</summary>
    ValueTask<TreePage<TKey, TRow>> SearchAsync(TreeRequest<TKey> request, CancellationToken cancellationToken);
}

/// <summary>Where a row sits in its tree: its key, its parent (null at the top), its depth (0 at the top) and how many children it has.</summary>
/// <param name="Key">The node.</param>
/// <param name="Parent">Its parent; null for a top-level node.</param>
/// <param name="Depth">0 for a top-level node.</param>
/// <param name="ChildCount">Its children; −1 when the source does not know.</param>
public readonly record struct TreeNodeInfo<TKey>(TKey Key, TKey? Parent, int Depth, int ChildCount) where TKey : struct, IEquatable<TKey>
{
    /// <summary>The <see cref="ChildCount"/> of a source that does not count children.</summary>
    public const int UnknownChildCount = -1;

    /// <summary>True when the node has children or may have (unknown count): the row shows an expander.</summary>
    public bool IsExpandable => ChildCount != 0;
}

/// <summary>A row with its place in the tree.</summary>
public readonly record struct TreeItem<TKey, TRow>(TreeNodeInfo<TKey> Node, TRow Row) where TKey : struct, IEquatable<TKey>;

/// <summary>
/// A request for one page of a node's children (or of search matches): the parent, the view (sort, filters, search), the page
/// size and the keyset cursor of the previous page.
/// </summary>
/// <param name="Parent">The node whose children are listed; null for the top-level nodes.</param>
/// <param name="View">Sort, filters and search; filters apply per level unless the request goes to <see cref="ITreeSource{TKey, TRow}.SearchAsync"/>.</param>
/// <param name="Limit">The most rows per level in the page.</param>
/// <param name="After">The <see cref="TreePage{TKey, TRow}.Next"/> of the previous page; null for the first page.</param>
/// <param name="MaxDepth">Levels to load in one call (expand to a level): 1 for the children only; deeper rows come in depth-first order.</param>
public sealed record TreeRequest<TKey>(TKey? Parent, ViewSpec View, int Limit, string? After = null, int MaxDepth = 1) where TKey : struct, IEquatable<TKey>;

/// <summary>One page of rows with their node info.</summary>
/// <param name="Items">The rows, in the view's order (depth-first when several levels were asked for).</param>
/// <param name="Next">
/// An opaque keyset cursor for the next page (the last row's sort values and key, encoded by the source); null after the last
/// page. Not an offset: a list of 50 000 children pages in constant time and stays stable while rows are added above.
/// </param>
/// <param name="TotalCount">All rows of the list (the parent's child count); null when the source does not know.</param>
/// <param name="NextOf">
/// For a page of several levels (<see cref="TreeRequest{TKey}.MaxDepth"/> &gt; 1): the cursor that continues each deeper parent
/// whose children were cut at the limit, by that parent's key (⚑HR54); null for a page of one level or when nothing was cut.
/// </param>
/// <example><code>
/// if (page.NextOf?.TryGetValue(juices, out var more) == true)
///     next = await source.ChildrenAsync(request with { Parent = juices, After = more, MaxDepth = 1 }, ct);
/// </code></example>
public sealed record TreePage<TKey, TRow>(IReadOnlyList<TreeItem<TKey, TRow>> Items, string? Next, int? TotalCount,
    IReadOnlyDictionary<TKey, string>? NextOf = null) where TKey : struct, IEquatable<TKey>;
