# 04 — Loading on demand, tree grids and performance

The main consumers are YFex.UI's `YTreeView` (built; lazy children through `ItemsSource`, "not yet: incremental loading
of very long child lists") and the planned `YTreeDataGrid` (components plan C10: "`ChildrenPath` or `ITreeSource`, lazy
child loading, flattened virtualized rows"). Loading performance is the known problem: today a tree screen loads every
node and builds the tree in memory, or runs one query per expanded node with no count, no paging and no cache.

## 1. The loading contract (⚑HR3, ⚑HR23)

```csharp
// (sketch) core YFex.Hierarchies
public interface ITreeSource<TKey, TRow> where TKey : struct, IEquatable<TKey>   // ⚑HR42: null parent = top level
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
public sealed record TreeRequest<TKey>(TKey? Parent, ViewSpec View, int Limit, string? After = null, int MaxDepth = 1,
    TKey? StartAt = null, string? Before = null);                      // ⚑HR59, ⚑HR63; EnsureValid(): one starting point
public sealed record TreePage<TKey, TRow>(IReadOnlyList<TreeItem<TKey, TRow>> Items, string? Next, int? TotalCount,
    IReadOnlyDictionary<TKey, string>? NextOf = null,                  // ⚑HR54: cursors of deeper parents cut at Limit
    string? Previous = null);                                          // ⚑HR63: reads the rows before the first one
```

- `After`/`Next` is an opaque **keyset cursor** (the last row's sort values and key, encoded by the source), not an offset:
  a child list of 50 000 nodes pages in constant time and stays stable while rows are added above.
- `TotalCount` comes from the parent's `child_count` (02 §1), so the "312 more" row costs no `COUNT(*)`.
- `StartAt` opens a page at a child (reveal): the Data source reads the child's order and key (one point read), then the
  page, the list's size and whether a row comes before it in one round trip; a child of another parent gives the first page.
  `Previous` is null when the page starts at the list's first row; `Before` reads the page that ends just before a cursor,
  backwards on the same keyset index, one level only.
- `MaxDepth > 1` returns several levels in one call (expand all to depth *d*), in depth-first order, each parent's children
  limited by `Limit`: the Data source reads one statement per level below the first, ranking each parent's children
  (`ROW_NUMBER() OVER (PARTITION BY parent …)`); a parent cut at the limit gets its cursor in `NextOf` (⚑HR54).
- `ViewSpec` (core, exists) carries sort, filters and search; filters on a tree apply per level ("hide inactive
  categories") unless the request asks for `SearchAsync`. Sources page in sibling order; search and filters go through a
  matcher the app gives (a row predicate in memory, a `TreeViewCondition` in SQL), and a sort is refused (⚑HR57).

Sources ship for: a `YFex.Data.Hierarchies` table (`CategoryRow.Tree.For(connection).AsTreeSource(condition)`, also an
`IHierarchySource`), the app's Cqrs queries (`TreeQuerySource.Create(dispatcher, …)`, ⚑HR27), an in-memory
`HierarchyIndex` (`HierarchyIndexTreeSource`, small trees), and Persistence's key-value layout (HR-P6).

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
3. "Expand to level 2" is **one** `MaxDepth` request, not one per node. Restoring a saved expansion (keys at any depth) is
   one request per expanded node whose children are not loaded, parents first, at most four at a time.
4. A node's children are kept when it collapses (expansion is cheap to undo) until the cache evicts them (§5).

## 3. Reveal, deep links and search in context

| Need | Calls | Cost |
|---|---|---|
| open the grid at node *n* (deep link, "go to account 1.01.02.007") | `PathToAsync(n)`: the path parsed into keys, one `IN` query; then, for each level not already showing the next ancestor, a page starting at it (`StartAt`, ⚑HR59), with a "⋯ earlier" row above when rows come before it (`Before`, ⚑HR63) | depth + 1 queries, all seeks (Data: two round trips per level) |
| breadcrumb | `PathToAsync(n)` | one query |
| search "água" in a 200 000-node catalogue | `SearchAsync`: matching rows (search index or `TextMatch`) + their ancestors from their paths (one `IN` over the union of ancestor keys) | two queries; the grid shows matches expanded in context, other branches hidden |
| filter "only nodes with sales this month" | the same as search, filtered rows + ancestors | two queries |

## 4. Flattening and virtualization (⚑HR24)

A tree grid draws a flat list: the visible rows in depth-first order. `ObservableTree<TKey, TRow>` (core
`src/YFex/Collections`, namespace `YFex.Primitives.Collections`, next to `ObservablePagedCollection<T>`) is that list, built
from an `ITreeSource` (or, without reveal and search in context, from a children delegate such as a Cqrs query):

- holds expanded keys, loaded children per node (pages and cursor), and the flat visible list as one array segment per
  expanded node; expanding inserts the children's segment after the node (one `CollectionChanged` with a range),
  collapsing removes it (one range event);
- rows are `TreeRow<TKey, TRow>`, one object per loaded key (a reload or a change refreshes its `Row` and `Node` in place),
  with `Depth` (indent), `ChildCount` (chevron, count), `IsExpanded`, `IsLoading` and `Kind`: `Node`, `LoadMore` ("⋯ 212
  more", `Remaining`) or `LoadEarlier` ("⋯ earlier" above a level opened at a node); controls see them through the non-generic
  `IObservableTree` and `ITreeRow`;
- selection and expansion are kept **by key** (the grid rule of [data-and-logic 11](../../../../YFex.UI/docs/plans/data-and-logic/11-grid-loading-and-performance.md)), so a reload or a live update keeps
  them: `SelectedKeys` keeps keys that are not loaded, and the controls select again the rows whose keys are selected
  (⚑HR61);
- a view with search text shows the matches with their ancestors (`SearchAsync`), clearing it brings the earlier expansion
  back; filters alone apply per level;
- `YTreeDataGrid` (YFex.UI, a `YDataGrid`) works with `Light` and `Drawn`, because the grid sees a flat list of rows of fixed
  height: its columns read `TreeRow.Row`, the first column shows the indent, expander and child count, load rows draw as one
  line and load when they scroll into view or are clicked, Right/Left open, close and move; the grid's bodies ask it through
  internal hooks (`YDataGrid.Tree.cs`), so they hold no tree code;
- `YTreeView` shows an `ObservableTree` flat (⚑HR62): every visible row is a top-level `YTreeViewItem` indented by its depth
  in a virtualizing panel; `TreeCheck`'s cascade reads the loaded children, and a checked row stands for its whole branch:
  children loaded or shown later come checked.

The view model writes one line, like `ObservablePagedCollection` (07 §2).

## 5. Caching (⚑HR26)

| Tree size | Strategy |
|---|---|
| ≤ 10 000 nodes (configurable), changes rarely (categories, menus, chart of accounts, org units) | load whole once as a `HierarchyIndex<TKey>` (05 §3) and answer through `HierarchyIndexTreeSource`; the app keeps it (a singleton, Persistence cache) and rebuilds it on a `TreeChange` (⚑HR55) |
| larger or busy | core `TreePageCache<TKey, TRow>` in front of the source: pages per `(scope, parent, view, cursor, limit, depth)`, bounded, with a lifetime; it is an `ITreeChangeSink`, and a change evicts the pages of the parents it names, the pages listing them (their child count changed), a moved or removed node's subtree pages, paths through it and every search (⚑HR55); the Cqrs query cache tags children queries by parent (`TreeCacheTag`) and its owner, YFex.Messaging, drops them (request ⚑HR58) |
| offline sites | the whole-tree value in the key-value store (03 §1), synced with the structure events |

Caches are keyed by the scope the app gives (a tenant); without a change stream an entry lives until its lifetime ends.

## 6. Live updates (⚑HR25)

Writes produce `TreeChange<TKey>` (05 §5): `Added(node, parent, position)`, `Updated(node)`, `Removed(node)`,
`Moved(node, oldPath, newPath)`.

Live updates are opt-in; nothing listens or publishes unless asked:

| Piece | Default | Turned on by |
|---|---|---|
| `TreeChange` returned by a write | always (a value; costs nothing when ignored) | — |
| handing it to an `ITreeChangeSink` (a `TreePageCache`, a bridge) | off | `table.Changes = sink`: called after the write's transaction commits, never on rollback (⚑HR56) |
| publishing it as a YFex.Messaging event (or an EventSourcing projection) | off | the hierarchy's registration, per table (`.PublishChanges()`, sketch) |
| a plain read (`Tree` queries, `ITreeSource`, a report) | never live | — |
| `ObservableTree` in a view model | loads on demand, not live | it is an `ITreeChangeSink`: `table.Changes = tree` (or a Messaging bridge calling `ApplyAsync`); changes from another thread are applied on the thread that created it |
| whole-tree cache (§5) | checks the tree's version when read | the change stream, when published, evicts it sooner |

When connected, `ObservableTree` applies a change only to the loaded part:

| Change | Loaded part affected | Effect |
|---|---|---|
| `Added` under an expanded, loaded parent | the parent's segment | the row (read with `PathToAsync`) inserted at `Position` when the level was loaded from its first child, at the end when loaded to its last; otherwise only the counts change |
| `Added` under a collapsed or unloaded parent | the parent's row | its `ChildCount` + 1 (chevron appears) |
| `Moved` | old and new parents | removed from one segment, placed in the other by `NewPosition` (⚑HR60) or counted; the moved node's loaded subtree moves with it, one level deeper or shallower |
| `Updated` | the row | read again with `PathToAsync`, redrawn in place (a `Replace` of the same object) |
| `Removed` | the parent | row and its subtree segment removed |

No change ever reloads the whole tree.

## 7. Performance budget (acceptance of HR-P4 and HR-P5)

Measured on the four engines with a generated tree of 1 000 000 nodes, depth 12, fan-out up to 5 000:

| Operation | Budget | Measured in HR-P0 (09), median client time on the four engines |
|---|---|---|
| first screen (roots page of 100 with counts) | ≤ 20 ms database time, one query | 0.04–4.5 ms |
| expand a node (page of 100) | ≤ 10 ms, one query; an index seek on SQL Server, SQLite and Oracle, constant in the parent's child count; PostgreSQL may read the remaining siblings by bitmap scan and top-N sort, HR-P4 checks a 50 000-child parent | 0.05–5.6 ms in the 5 000-child node; PostgreSQL 2.2 ms reading 4 900 siblings |
| reveal a node at depth 12 | ≤ 13 queries, ≤ 60 ms total | 13 queries, 0.3–20 ms (deepest level of the tree: 11) |
| descendants of a node with 100 000 below (keys only) | one range scan, no recursion | one index range scan; 9–34 ms |
| move a subtree of 10 000 nodes | one statement, ≤ 1 s on PostgreSQL and SQL Server | 109 ms and 265 ms (SQLite 550, Oracle 235) |
| UI: expand inserting 1 000 rows | one collection change, no layout of off-screen rows (`Light` and `Drawn` modes); costs no more than scrolling to as many new rows | headless: `Light` 22–49 ms (a scroll 23), `Drawn` 1.4–2.6 ms; under 4 ms off-screen |
