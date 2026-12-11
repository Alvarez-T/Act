using System.Text;
using YFex.Primitives.Collections;

namespace YFex.Hierarchies;

/// <summary>Limits of a <see cref="TreePageCache{TKey, TRow}"/>.</summary>
public sealed record TreePageCacheOptions
{
    /// <summary>The most pages, paths and searches kept; the oldest go first. 1 000 by default.</summary>
    public int MaxEntries { get; init; } = 1000;

    /// <summary>How long an entry is served without asking the source again. Five minutes by default.</summary>
    public TimeSpan Lifetime { get; init; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// Keeps the pages a tree source answered, in process, and forgets only those a change touched (hierarchies 04 §5, ⚑HR26,
/// ⚑HR55): a page of children per (scope, parent, view, cursor, limit, depth), a path to a node, a search. Put it in front of a
/// source that queries (a YFex.Data table, a remote service) and connect it to the tree's changes, so an expand that was
/// answered before costs no query and a move reloads only the parents it touched.
/// </summary>
/// <remarks>
/// <para>A <see cref="TreeChange{TKey}"/> evicts the pages of the parents it names and the pages that list those parents (their
/// child count changed). A move also evicts the pages under the moved node (their depths changed): the cache learns parent
/// links from the rows it holds, so a page whose parent it never saw listed is evicted too, to be safe. Paths to a node that
/// pass through a changed node go; searches go on any change.</para>
/// <para>The scope (a tenant, a user) is read with each request and is part of every key. Thread-safe; two misses for the same
/// page may both ask the source.</para>
/// </remarks>
/// <example><code>
/// var cache = new TreePageCache&lt;CategoryId, CategoryRow&gt;(CategoryRow.Tree.For(connection).AsTreeSource(), TimeProvider.System,
///     scope: () =&gt; tenant.Current?.ToString());
/// tree.Changes = cache;                     // or: a Messaging subscription calls cache.ApplyAsync(change, ct)
/// </code></example>
public sealed class TreePageCache<TKey, TRow> : ITreeSource<TKey, TRow>, ITreeChangeSink<TKey> where TKey : struct, IEquatable<TKey>
{
    private readonly ITreeSource<TKey, TRow> _inner;
    private readonly TimeProvider _time;
    private readonly TreePageCacheOptions _options;
    private readonly Func<string?>? _scope;
    private readonly Lock _gate = new();
    private readonly Dictionary<EntryKey, Entry> _entries = [];
    private readonly Queue<EntryKey> _age = new();
    private readonly Dictionary<TKey, TKey?> _parents = [];

    /// <summary>A cache in front of <paramref name="inner"/>; <paramref name="scope"/> names the caller's scope, read on each request.</summary>
    public TreePageCache(ITreeSource<TKey, TRow> inner, TimeProvider timeProvider, TreePageCacheOptions? options = null, Func<string?>? scope = null)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _inner = inner;
        _time = timeProvider;
        _options = options ?? new TreePageCacheOptions();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_options.MaxEntries, nameof(options));
        _scope = scope;
    }

    /// <summary>The entries held now, expired ones included until they are read or pushed out.</summary>
    public int Count
    {
        get
        {
            lock (_gate) return _entries.Count;
        }
    }

    public async ValueTask<TreePage<TKey, TRow>> ChildrenAsync(TreeRequest<TKey> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var key = new EntryKey(EntryKind.Children, _scope?.Invoke(), Parent(request.Parent), ViewText(request.View), request.After, request.Limit, request.MaxDepth,
            request.Before, Parent(request.StartAt));
        if (TryGet(key, out var cached)) return (TreePage<TKey, TRow>)cached;
        var page = await _inner.ChildrenAsync(request, cancellationToken).ConfigureAwait(false);
        Store(key, page, page.Items);
        return page;
    }

    public async ValueTask<IReadOnlyList<TreeItem<TKey, TRow>>> PathToAsync(TKey node, CancellationToken cancellationToken)
    {
        var key = new EntryKey(EntryKind.PathTo, _scope?.Invoke(), Parent(node), "", null, 0, 0, null, default);
        if (TryGet(key, out var cached)) return (IReadOnlyList<TreeItem<TKey, TRow>>)cached;
        var path = await _inner.PathToAsync(node, cancellationToken).ConfigureAwait(false);
        Store(key, path, path);
        return path;
    }

    public async ValueTask<TreePage<TKey, TRow>> SearchAsync(TreeRequest<TKey> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var key = new EntryKey(EntryKind.Search, _scope?.Invoke(), Parent(request.Parent), ViewText(request.View), request.After, request.Limit, 0, null, default);
        if (TryGet(key, out var cached)) return (TreePage<TKey, TRow>)cached;
        var page = await _inner.SearchAsync(request, cancellationToken).ConfigureAwait(false);
        Store(key, page, page.Items);
        return page;
    }

    /// <summary>Evicts what <paramref name="change"/> made stale, in every scope (a change names no scope).</summary>
    public ValueTask ApplyAsync(TreeChange<TKey> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(change);
        lock (_gate)
        {
            // Pages of these parents list changed children; pages listing them show a changed child count or row.
            var parents = new List<ParentKey>(2);
            var listed = new HashSet<TKey>();
            var subtree = false;
            switch (change)
            {
                case TreeChange<TKey>.Added added:
                    parents.Add(Parent(added.Parent));
                    if (added.Parent is { } addedTo) listed.Add(addedTo);
                    listed.Add(added.Node);   // a path to the node may have been cached as unknown
                    break;
                case TreeChange<TKey>.Updated updated:
                    listed.Add(updated.Node);
                    break;
                case TreeChange<TKey>.Removed removed:
                    parents.Add(Parent(removed.Parent));
                    parents.Add(Parent(removed.Node));
                    if (removed.Parent is { } removedFrom) listed.Add(removedFrom);
                    listed.Add(removed.Node);
                    subtree = true;
                    break;
                case TreeChange<TKey>.Moved moved:
                    parents.Add(Parent(moved.OldParent));
                    parents.Add(Parent(moved.NewParent));
                    if (moved.OldParent is { } oldParent) listed.Add(oldParent);
                    if (moved.NewParent is { } newParent) listed.Add(newParent);
                    listed.Add(moved.Node);
                    subtree = true;
                    break;
            }

            var stale = new List<EntryKey>();
            foreach (var (key, entry) in _entries)
            {
                if (key.Kind == EntryKind.Search
                    || (key.Kind == EntryKind.Children && parents.Contains(key.Parent))
                    || entry.Lists(listed)
                    || (key.Kind == EntryKind.PathTo && listed.Contains(key.Parent.Key))   // a path cached as unknown
                    || (subtree && key.Kind == EntryKind.Children && IsUnder(key.Parent, change.Node)))
                    stale.Add(key);
            }
            foreach (var key in stale) _entries.Remove(key);
            if (subtree) _parents.Remove(change.Node);
        }
        return ValueTask.CompletedTask;
    }

    /// <summary>Forgets everything (every scope).</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
            _age.Clear();
            _parents.Clear();
        }
    }

    private bool TryGet(EntryKey key, out object value)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var entry))
            {
                if (entry.Expires > _time.GetUtcNow())
                {
                    value = entry.Value;
                    return true;
                }
                _entries.Remove(key);
            }
        }
        value = null!;
        return false;
    }

    private void Store(EntryKey key, object value, IReadOnlyList<TreeItem<TKey, TRow>> items)
    {
        var keys = new HashSet<TKey>(items.Count);
        foreach (var item in items) keys.Add(item.Node.Key);
        lock (_gate)
        {
            foreach (var item in items) _parents[item.Node.Key] = item.Node.Parent;
            if (!_entries.ContainsKey(key)) _age.Enqueue(key);
            _entries[key] = new Entry(value, keys, _time.GetUtcNow() + _options.Lifetime);
            while (_entries.Count > _options.MaxEntries && _age.TryDequeue(out var oldest)) _entries.Remove(oldest);
            // The queue holds keys already evicted by changes; drop them once it grows past twice the limit.
            if (_age.Count > 2 * _options.MaxEntries)
            {
                var live = new Queue<EntryKey>(_entries.Count);
                foreach (var queued in _age)
                    if (_entries.ContainsKey(queued)) live.Enqueue(queued);
                _age.Clear();
                foreach (var queued in live) _age.Enqueue(queued);
            }
        }
    }

    /// <summary>True when <paramref name="parent"/> is <paramref name="node"/> or below it, or its place is unknown (evict to be safe).</summary>
    private bool IsUnder(ParentKey parent, TKey node)
    {
        if (parent.IsTop) return false;
        TKey? at = parent.Key;
        for (var steps = 0; at is { } key && steps <= HierarchyIndex<TKey>.DefaultMaxLevels; steps++)
        {
            if (key.Equals(node)) return true;
            if (!_parents.TryGetValue(key, out at)) return true;
        }
        return false;
    }

    private static ParentKey Parent(TKey? parent) => parent is { } key ? new ParentKey(false, key) : new ParentKey(true, default);

    /// <summary>A view as text, so two equal views with different list instances share their pages.</summary>
    internal static string ViewText(ViewSpec view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.Sort.Count == 0 && view.Search is null && view.Filters.Count == 0) return "";
        var text = new StringBuilder();
        foreach (var sort in view.Sort) Part(text, "s", sort.Path).Append(sort.Direction == SortDirection.Descending ? '-' : '+');
        if (view.Search is { } search) Part(text, "q", search);
        foreach (var filter in view.Filters)
        {
            Part(text, "f", filter.Path).Append((int)filter.Operator).Append(';');
            if (filter.Value is { } value) Part(text, "v", value);
            foreach (var each in filter.Values) Part(text, "w", each);
            if (filter.Expression is { } expression) Part(text, "e", expression);
        }
        return text.ToString();

        static StringBuilder Part(StringBuilder text, string tag, string value)
            => text.Append(tag).Append(value.Length).Append(':').Append(value);
    }

    private enum EntryKind : byte
    {
        Children,
        PathTo,
        Search,
    }

    /// <summary>A parent, or the top level, as a dictionary key (a null <c>TKey?</c> cannot be one).</summary>
    private readonly record struct ParentKey(bool IsTop, TKey Key);

    private readonly record struct EntryKey(EntryKind Kind, string? Scope, ParentKey Parent, string View, string? After, int Limit, int MaxDepth,
        string? Before, ParentKey StartAt);

    private sealed record Entry(object Value, HashSet<TKey> Keys, DateTimeOffset Expires)
    {
        public bool Lists(HashSet<TKey> keys) => Keys.Overlaps(keys);
    }
}
