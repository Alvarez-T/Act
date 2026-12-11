namespace YFex.Hierarchies;

/// <summary>
/// The one write contract of a stored tree (hierarchies 03 §3, 05 §5): every write keeps the stored path, depth and child
/// counts in step and returns the <see cref="TreeChange{TKey}"/> it made, for caches, sources and live grids. Implemented
/// by <c>YFex.Data.Hierarchies</c> (relational tables) and later by the Persistence key-value layout.
/// </summary>
/// <remarks>
/// <see cref="AddAsync"/> attaches a node whose row is already stored with its parent (a projection's other handler wrote
/// its details): it fills the node's tree columns. Inserting a whole row is the typed table's <c>InsertAsync(row)</c>, which
/// knows the row's other columns (⚑HR50). Writes are idempotent where a replayed event needs it: moving a node under the
/// parent it already has changes nothing. A <c>position</c> of <c>-1</c> means after the last sibling, as
/// <see cref="HierarchyIndex{TKey}"/> takes it.
/// </remarks>
/// <example><code>
/// TreeChange&lt;CategoryId&gt; change = await tree.MoveAsync(beverages, newParent: drinks, ct: ct);
/// await tree.RemoveAsync(discontinued, RemoveMode.LiftChildren, ct);
/// </code></example>
public interface IHierarchyWriter<TKey> where TKey : struct, IEquatable<TKey>
{
    /// <summary>
    /// Attaches <paramref name="node"/>, whose row is stored with <paramref name="parent"/> as its parent, at
    /// <paramref name="position"/> among its siblings: fills its path and depth and counts it in its parent.
    /// </summary>
    ValueTask<TreeChange<TKey>> AddAsync(TKey node, TKey? parent, int position = -1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves <paramref name="node"/> and everything below it under <paramref name="newParent"/> (<see langword="null"/>: the
    /// top level), at <paramref name="position"/> among its new siblings. A move under the node itself or below it is refused.
    /// </summary>
    ValueTask<TreeChange<TKey>> MoveAsync(TKey node, TKey? newParent, int position = -1, CancellationToken cancellationToken = default);

    /// <summary>Removes <paramref name="node"/>; <paramref name="mode"/> says what happens to its children.</summary>
    ValueTask<TreeChange<TKey>> RemoveAsync(TKey node, RemoveMode mode = RemoveMode.RefuseIfChildren, CancellationToken cancellationToken = default);

    /// <summary>Puts <paramref name="node"/> at <paramref name="position"/> among its siblings.</summary>
    ValueTask<TreeChange<TKey>> ReorderAsync(TKey node, int position, CancellationToken cancellationToken = default);
}
