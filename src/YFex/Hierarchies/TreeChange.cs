using System.Text.Json.Serialization;

namespace YFex.Hierarchies;

/// <summary>
/// What a write did to a tree (hierarchies ⚑HR25, 05 §5): every write of the Data writer, the Persistence layout or an
/// in-memory index returns one, always. Sources, caches and <c>ObservableTree</c> apply it to the parts they hold;
/// publishing it as YFex.Messaging events is opt-in per hierarchy. <see cref="Node"/> is the node the change is about, in
/// every case. JSON: the case's fields with <c>"$type"</c> naming the case.
/// </summary>
/// <example><code>
/// cache.Evict(change switch
/// {
///     TreeChange&lt;CategoryId&gt;.Added added =&gt; [added.Parent],
///     TreeChange&lt;CategoryId&gt;.Updated updated =&gt; [updated.Node],
///     TreeChange&lt;CategoryId&gt;.Removed removed =&gt; [removed.Parent],
///     TreeChange&lt;CategoryId&gt;.Moved moved =&gt; [moved.OldParent, moved.NewParent],
/// });
/// </code></example>
[JsonPolymorphic(InferClosedTypePolymorphism = true)]
public closed record TreeChange<TKey>(TKey Node) where TKey : struct, IEquatable<TKey>
{
    /// <summary>
    /// A node was added under <paramref name="Parent"/> (null: top level) at <paramref name="Position"/> among its siblings; −1 when the
    /// writer did not place it (after the last sibling, or where the tree's own order puts it).
    /// </summary>
    public sealed record Added(TKey Node, TKey? Parent, int Position) : TreeChange<TKey>(Node);

    /// <summary>A node's row changed; its place in the tree did not.</summary>
    public sealed record Updated(TKey Node) : TreeChange<TKey>(Node);

    /// <summary>A node was removed from under <paramref name="Parent"/> (null: top level).</summary>
    public sealed record Removed(TKey Node, TKey? Parent) : TreeChange<TKey>(Node);

    /// <summary>
    /// A node and its subtree moved; every path that started with <paramref name="OldPath"/> now starts with <paramref name="NewPath"/>.
    /// <paramref name="NewPosition"/> is its place among <paramref name="NewParent"/>'s children (⚑HR60), −1 as for
    /// <see cref="Added.Position"/>.
    /// </summary>
    public sealed record Moved(TKey Node, TKey? OldParent, TKey? NewParent, string OldPath, string NewPath, int NewPosition = -1) : TreeChange<TKey>(Node);
}
