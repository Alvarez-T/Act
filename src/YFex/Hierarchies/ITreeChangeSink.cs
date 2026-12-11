namespace YFex.Hierarchies;

/// <summary>
/// Receives what a tree write did, after the write is durable (hierarchies ⚑HR25, ⚑HR56, 04 §6): a write that rolls back is never
/// delivered. YFex.Data.Hierarchies calls it after the transaction commits; <see cref="TreePageCache{TKey, TRow}"/> evicts the
/// pages of the affected parents; a YFex.Messaging bridge publishes the change as an event (opt-in per hierarchy).
/// </summary>
/// <example><code>
/// var cache = new TreePageCache&lt;CategoryId, CategoryRow&gt;(source, TimeProvider.System);
/// var tree = CategoryRow.Tree.For(connection);
/// tree.Changes = cache;                                  // moves and inserts evict only the parents they touched
/// </code></example>
public interface ITreeChangeSink<TKey> where TKey : struct, IEquatable<TKey>
{
    /// <summary>Takes <paramref name="change"/>, which is already committed.</summary>
    ValueTask ApplyAsync(TreeChange<TKey> change, CancellationToken cancellationToken);
}
