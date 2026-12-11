using System.Globalization;
using YFex.Primitives.Collections;

namespace YFex.Hierarchies;

/// <summary>
/// A small tree held in memory as a <see cref="HierarchyIndex{TKey}"/> seen as pages of rows (hierarchies 04 §1, §5, ⚑HR26):
/// menus, categories, a chart of accounts, org units, loaded once and answered without a query. Children come in sibling
/// order; the view's search and filters go through <c>matches</c>, which the app builds from the view (⚑HR57).
/// </summary>
/// <remarks>
/// Reads the index as it is: give it a <see cref="HierarchyIndex{TKey}.Snapshot"/> when another thread writes the index, and
/// build a new source (or a new snapshot) after a change. A cursor is the last row's sibling position and key, so a page stays
/// in place while siblings are added above it. A <see cref="ViewSpec"/> with a sort is refused: sorting by a field path needs the
/// row's generated readers, which core does not have.
/// </remarks>
/// <example><code>
/// var source = new HierarchyIndexTreeSource&lt;CategoryId, CategoryRow&gt;(index.Snapshot(), id =&gt; rows[id],
///     (row, view) =&gt; view.Search is not { } text || row.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
/// var roots = await source.ChildrenAsync(new TreeRequest&lt;CategoryId&gt;(null, ViewSpec.Default, Limit: 100), ct);
/// </code></example>
public sealed class HierarchyIndexTreeSource<TKey, TRow> : ITreeSource<TKey, TRow>
    where TKey : struct, IEquatable<TKey>, ISpanFormattable, ISpanParsable<TKey>
{
    private readonly HierarchyIndex<TKey> _index;
    private readonly Func<TKey, TRow> _row;
    private readonly Func<TRow, ViewSpec, bool>? _matches;

    /// <summary>
    /// A source over <paramref name="index"/>, reading each node's row with <paramref name="row"/>, and matching rows against a
    /// view's search and filters with <paramref name="matches"/> (a view with either is refused without it).
    /// </summary>
    public HierarchyIndexTreeSource(HierarchyIndex<TKey> index, Func<TKey, TRow> row, Func<TRow, ViewSpec, bool>? matches = null)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(row);
        _index = index;
        _row = row;
        _matches = matches;
    }

    public ValueTask<TreePage<TKey, TRow>> ChildrenAsync(TreeRequest<TKey> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.EnsureValid();
        var filtered = IsFiltered(request.View);
        if (request.Parent is { } parent && !_index.Contains(parent))
            return new(new TreePage<TKey, TRow>([], null, 0));

        int? total = filtered ? CountMatching(request.Parent, request.View) : _index.ChildCount(request.Parent);
        if (request.Before is { } before) return new(Backward(request, before, filtered, total));

        var items = new List<TreeItem<TKey, TRow>>();
        Dictionary<TKey, string>? nextOf = null;
        var start = request.After is { } after ? StartAfter(request.Parent, after)
            : request.StartAt is { } at && PositionOf(request.Parent, at) is var position and >= 0 ? position
            : 0;
        var next = AddLevel(items, request.Parent, start, request, filtered, 1, ref nextOf);
        var previous = items.Count > 0 && AnyBefore(request.Parent, start, request.View, filtered)
            ? Cursor(start, items[0].Node.Key)
            : null;
        return new(new TreePage<TKey, TRow>(items, next, total, nextOf, previous));
    }

    public ValueTask<IReadOnlyList<TreeItem<TKey, TRow>>> PathToAsync(TKey node, CancellationToken cancellationToken)
    {
        if (!_index.Contains(node)) return new([]);
        var chain = new List<TreeItem<TKey, TRow>>();
        foreach (var key in _index.SelfAndAncestors(node)) chain.Add(Item(key));
        chain.Reverse();
        return new(chain);
    }

    /// <summary>
    /// The rows that match the view (below <see cref="TreeRequest{TKey}.Parent"/> when given), at most
    /// <see cref="TreeRequest{TKey}.Limit"/> of them, each preceded by those of its ancestors not yet listed, in depth-first order.
    /// </summary>
    /// <exception cref="NotSupportedException">The source has no matcher, or the view sorts.</exception>
    public ValueTask<TreePage<TKey, TRow>> SearchAsync(TreeRequest<TKey> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Limit);
        CheckSort(request.View);
        if (_matches is null) throw new NotSupportedException("This source has no matcher: give one to search the tree.");
        if (request.Parent is { } parent && !_index.Contains(parent)) return new(new TreePage<TKey, TRow>([], null, null));

        TKey? after = request.After is { } cursor ? ParseKey(cursor) : null;
        var skipping = after is not null;
        var listed = new HashSet<TKey>();
        var items = new List<TreeItem<TKey, TRow>>();
        var found = 0;
        string? next = null;
        var chain = new List<TKey>();
        foreach (var key in _index.Descendants(request.Parent))
        {
            if (skipping)
            {
                if (key.Equals(after!.Value)) skipping = false;
                continue;
            }
            if (!_matches(_row(key), request.View)) continue;
            if (found == request.Limit)
            {
                next = Format(items[^1].Node.Key);
                break;
            }
            chain.Clear();
            foreach (var up in _index.SelfAndAncestors(key)) chain.Add(up);
            for (var i = chain.Count - 1; i >= 0; i--)
                if (listed.Add(chain[i])) items.Add(Item(chain[i]));
            found++;
        }
        return new(new TreePage<TKey, TRow>(items, next, null));
    }

    /// <summary>
    /// Adds one level of <paramref name="parent"/>'s children from sibling position <paramref name="start"/>, and below each the
    /// deeper levels up to the request's depth; returns the cursor of the level when it was cut at the limit.
    /// </summary>
    private string? AddLevel(List<TreeItem<TKey, TRow>> items, TKey? parent, int start, TreeRequest<TKey> request, bool filtered,
        int level, ref Dictionary<TKey, string>? nextOf)
    {
        var taken = 0;
        var index = 0;
        TKey last = default;
        foreach (var key in _index.ChildrenOf(parent))
        {
            if (index++ < start) continue;
            if (filtered && !_matches!(_row(key), request.View)) continue;
            if (taken == request.Limit) return Cursor(PositionOf(parent, last), last);
            items.Add(Item(key));
            last = key;
            taken++;
            if (level < request.MaxDepth && _index.ChildCount(key) > 0)
            {
                var deeper = AddLevel(items, key, 0, request, filtered, level + 1, ref nextOf);
                if (deeper is not null) (nextOf ??= [])[key] = deeper;
            }
        }
        return null;
    }

    /// <summary>
    /// The rows just before the cursor's row, at most the limit, in sibling order (⚑HR63); <see cref="TreePage{TKey, TRow}.Previous"/>
    /// when more come before them, <see cref="TreePage{TKey, TRow}.Next"/> the cursor of the last one.
    /// </summary>
    private TreePage<TKey, TRow> Backward(TreeRequest<TKey> request, string before, bool filtered, int? total)
    {
        var end = StartAfter(request.Parent, before) - 1;          // the cursor's row: the page ends just before it
        var children = new List<TKey>();
        foreach (var key in _index.ChildrenOf(request.Parent)) children.Add(key);
        var picked = new List<int>();
        for (var i = Math.Min(end, children.Count) - 1; i >= 0 && picked.Count <= request.Limit; i--)
            if (!filtered || _matches!(_row(children[i]), request.View)) picked.Add(i);

        var more = picked.Count > request.Limit;
        if (more) picked.RemoveAt(picked.Count - 1);
        picked.Reverse();
        var items = new List<TreeItem<TKey, TRow>>(picked.Count);
        foreach (var i in picked) items.Add(Item(children[i]));
        if (items.Count == 0) return new TreePage<TKey, TRow>(items, null, total);
        return new TreePage<TKey, TRow>(items, Cursor(picked[^1], children[picked[^1]]), total, null,
            more ? Cursor(picked[0], children[picked[0]]) : null);
    }

    /// <summary>The sibling position right after the cursor's row; its old position + 1 when the row moved away since.</summary>
    private int StartAfter(TKey? parent, string cursor)
    {
        var (position, key) = ParseCursor(cursor);
        return PositionOf(parent, key) is var now and >= 0 ? now + 1 : position + 1;
    }

    /// <summary>True when a child before sibling position <paramref name="start"/> passes the view.</summary>
    private bool AnyBefore(TKey? parent, int start, ViewSpec view, bool filtered)
    {
        if (start == 0) return false;
        if (!filtered) return true;
        var index = 0;
        foreach (var key in _index.ChildrenOf(parent))
        {
            if (index++ >= start) break;
            if (_matches!(_row(key), view)) return true;
        }
        return false;
    }

    private bool IsFiltered(ViewSpec view)
    {
        ArgumentNullException.ThrowIfNull(view);
        CheckSort(view);
        var filtered = view.Search is not null || view.Filters.Count > 0;
        if (filtered && _matches is null)
            throw new NotSupportedException("The view searches or filters, but this source has no matcher.");
        return filtered;
    }

    private static void CheckSort(ViewSpec view)
    {
        if (view.Sort.Count > 0)
            throw new NotSupportedException("A tree source lists children in sibling order; sorting by a field is not supported (⚑HR57).");
    }

    private int CountMatching(TKey? parent, ViewSpec view)
    {
        var count = 0;
        foreach (var key in _index.ChildrenOf(parent))
            if (_matches!(_row(key), view)) count++;
        return count;
    }

    private int PositionOf(TKey? parent, TKey child)
    {
        var at = 0;
        foreach (var key in _index.ChildrenOf(parent))
        {
            if (key.Equals(child)) return at;
            at++;
        }
        return -1;
    }

    private TreeItem<TKey, TRow> Item(TKey key)
        => new(new TreeNodeInfo<TKey>(key, _index.ParentOf(key), _index.Depth(key), _index.ChildCount(key)), _row(key));

    private static string Cursor(int position, TKey key) => position.ToString(CultureInfo.InvariantCulture) + ":" + Format(key);

    private static (int Position, TKey Key) ParseCursor(string cursor)
    {
        var colon = cursor.IndexOf(':');
        if (colon > 0 && int.TryParse(cursor.AsSpan(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out var position)
            && TKey.TryParse(cursor.AsSpan(colon + 1), CultureInfo.InvariantCulture, out var key))
            return (position, key);
        throw new ArgumentException($"'{cursor}' is not a cursor of this source.", nameof(cursor));
    }

    private static TKey ParseKey(string cursor)
        => TKey.TryParse(cursor, CultureInfo.InvariantCulture, out var key)
            ? key
            : throw new ArgumentException($"'{cursor}' is not a cursor of this source.", nameof(cursor));

    private static string Format(TKey key) => key.ToString(null, CultureInfo.InvariantCulture);
}
