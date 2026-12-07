# 04 — Loading on demand, tree grids and performance

The main consumers are YFex.UI's `YTreeView` (built; lazy children through `ItemsSource`, "not yet: incremental loading
of very long child lists") and the planned `YTreeDataGrid` (components plan C10: "`ChildrenPath` or `ITreeSource`, lazy
child loading, flattened virtualized rows"). Loading performance is the known problem: today a tree screen loads every
node and builds the tree in memory, or runs one query per expanded node with no count, no paging and no cache.

## 1. The loading contract (⚑HR3, ⚑HR23)

```csharp
// (sketch) core YFex.Hierarchies
public interface ITreeSource<TKey, TRow> where TKey : notnull
{
    /// One page of a node's children (null parent = roots), in the view's order, each with its node info.
    ValueTask<TreePage<TKey, TRow>> ChildrenAsync(TreeRequest<TKey> request, CancellationToken ct);

    /// The chain root → node (rows included), for "reveal", breadcrumbs and deep links.
    ValueTask<IReadOnlyList<TreeItem<TKey, TRow>>> PathToAsync(TKey node, CancellationToken ct);

    /// Rows matching the view's search or filters, each with its ancestors, for a tree that shows matches in context.
    ValueTask<TreePage<TKey, TRow>> SearchAsync(TreeRequest<TKey> request, CancellationToken ct);
}

public readonly record struct TreeNodeInfo<TKey>(TKey Key, TKey? Parent, int Depth, int ChildCount);   // ChildCount −1 = unknown, > 0 or unknown = expandable
public readonly record struct TreeItem<TKey, TRow>(TreeNodeInfo<TKey> Node, TRow Row);
public sealed record TreeRequest<TKey>(TKey? Parent, ViewSpec View, int Limit, string? After = null, int MaxDepth = 1);
public sealed record TreePage<TKey, TRow>(IReadOnlyList<TreeItem<TKey, TRow>> Items, string? Next, int? TotalCount);
```

- `After`/`Next` is an opaque **keyset cursor** (the last row's sort values and key, encoded by the source), not an offset:
  a child list of 50 000 nodes pages in constant time and stays stable while rows are added above.
- `TotalCount` comes from the parent's `child_count` (02 §1), so the "312 more" row costs no `COUNT(*)`.
- `MaxDepth > 1` returns several levels in one call (expand all to depth *d*): one path-range query with `depth <= d`,
  returned in depth-first order, each level limited by `Limit`.
- `ViewSpec` (core, exists) carries sort, filters and search; filters on a tree apply per level ("hide inactive
  categories") unless the request asks for `SearchAsync`.

Sources ship for: a `YFex.Data.Hierarchies` table (generated from the mapping), a Cqrs query pair (⚑HR27), an in-memory
`HierarchyIndex` (small trees), and Persistence's key-value layout (HR-P6).

## 2. On demand, per level

```
expand "Beverages" (child_count 312, Limit 100)
  → ChildrenAsync(Parent: beverages, After: null, Limit: 100)      one index seek on (parent_id, sort_order, id)
  ← 100 rows, each with ChildCount (chevron or not, no extra query), Next = cursor, TotalCount = 312
  grid shows:  ▸ Juices (14)   ▸ Sodas (40)   · Water   …   ⋯ 212 more  ← a "load more" row of that level
scroll reaches the "load more" row (or the user clicks it)
  → ChildrenAsync(Parent: beverages, After: cursor, Limit: 100)
```

Rules:

1. Never ask for children of a node whose `ChildCount` is 0.
2. One request per expanded node at a time; collapsing a node cancels its pending request.
3. Expanding many nodes at once (restoring a saved expansion, "expand to level 2") is **one** `MaxDepth` request, not one
   per node.
4. A node's children are kept when it collapses (expansion is cheap to undo) until the cache evicts them (§5).

## 3. Reveal, deep links and search in context

| Need | Calls | Cost |
|---|---|---|
| open the grid at node *n* (deep link, "go to account 1.01.02.007") | `PathToAsync(n)`: the path parsed into keys, one `IN` query; then the first page of each ancestor's children that contains the next ancestor (a keyset page starting at it) | depth + 1 queries, all seeks |
| breadcrumb | `PathToAsync(n)` | one query |
| search "água" in a 200 000-node catalogue | `SearchAsync`: matching rows (search index or `TextMatch`) + their ancestors from their paths (one `IN` over the union of ancestor keys) | two queries; the grid shows matches expanded in context, other branches hidden |
| filter "only nodes with sales this month" | the same as search, filtered rows + ancestors | two queries |

## 4. Flattening and virtualization (⚑HR24)

A tree grid draws a flat list: the visible rows in depth-first order. `ObservableTree<TKey, TRow>` (core
`YFex.Collections`, next to the existing `ObservablePagedCollection<T>`) is that list:

- holds expanded keys, loaded children per node (pages and cursor), and the flat visible list as one array segment per
  expanded node; expanding inserts the children's segment after the node (one `CollectionChanged` with a range),
  collapsing removes it (one range event);
- rows carry `Depth` (indent), `ChildCount` (chevron) and `IsLoadMore` (the "⋯ 212 more" row);
- selection and expansion are kept **by key** (the grid rule of [data-and-logic 11](../../../../YFex.UI/docs/plans/data-and-logic/11-grid-loading-and-performance.md)), so a reload or a live update keeps
  them;
- works with every `RenderMode` of the grid (`Light`, `Drawn`), because the grid sees a flat list of rows of fixed height;
- `YTreeView` uses the same collection for long child lists (its missing "incremental loading of very long child lists"),
  and `TreeCheck` (UI core) keeps its cascade rule over it, reading unloaded branches through `ChildCount` and the
  source (a check on an unloaded branch is stored as "whole branch", not as every key).

The view model writes one line, like `ObservablePagedCollection` (07 §2).

## 5. Caching (⚑HR26)

| Tree size | Strategy |
|---|---|
| ≤ 10 000 nodes (configurable), changes rarely (categories, menus, chart of accounts, org units) | load whole once as a `HierarchyIndex<TKey>` (05 §3), cache it (Persistence cache or Cqrs query cache) with a version; every `ChildrenAsync` is answered in memory; `TreeChange` events or the version invalidate it |
| larger or busy | page cache per `(parent, view, cursor)` with a short lifetime; a `TreeChange` evicts the pages of the affected parents only |
| offline sites | the whole-tree value in the key-value store (03 §1), synced with the structure events |

Caches are keyed by tenant scope; the version is the tree's last event position or a row-version column of the table.

## 6. Live updates (⚑HR25)

Writes produce `TreeChange<TKey>` (05 §5): `Added(node, parent, position)`, `Updated(node)`, `Removed(node)`,
`Moved(node, oldPath, newPath)`. They travel as YFex.Messaging events (or EventSourcing projections) to sources and
caches. `ObservableTree` applies a change only to the loaded part:

| Change | Loaded part affected | Effect |
|---|---|---|
| `Added` under an expanded, loaded parent | the parent's segment | row inserted in sort position (or appended to "more") |
| `Added` under a collapsed or unloaded parent | the parent's row | its `ChildCount` + 1 (chevron appears) |
| `Moved` | old and new parents | removed from one segment, inserted or counted in the other; the moved node's expanded subtree moves with it |
| `Removed` | the parent | row and its subtree segment removed |

No change ever reloads the whole tree.

## 7. Performance budget (acceptance of HR-P4 and HR-P5)

Measured on the four engines with a generated tree of 1 000 000 nodes, depth 12, fan-out up to 5 000:

| Operation | Budget |
|---|---|
| first screen (roots page of 100 with counts) | ≤ 20 ms database time, one query |
| expand a node (page of 100) | ≤ 10 ms, one query, constant in the parent's child count |
| reveal a node at depth 12 | ≤ 13 queries, ≤ 60 ms total |
| descendants of a node with 100 000 below (keys only) | one range scan, no recursion |
| move a subtree of 10 000 nodes | one statement, ≤ 1 s on PostgreSQL and SQL Server |
| UI: expand inserting 1 000 rows | one collection change, no layout of off-screen rows (`Light` and `Drawn` modes) |
