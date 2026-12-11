# 05 — Core contracts (`YFex.Hierarchies` in core)

Core holds a type only when more than one boundary names it (YFex `AGENTS.md`). Each type below is named by at least
three: Filters, Data, Persistence, EventSourcing, UI, Tenancy, Rules, Cqrs. No SQL, no I/O, no engine in core. Names are
⚑HR5. All code `// (sketch)`.

## 1. `IHierarchyKey<TSelf>`: a value that knows its place (⚑HR2)

Filters ⚑FL37 proposed `IHierarchyKey<T>` with `IsWithin` and prefix text. Proposed shape, a superset:

```csharp
public interface IHierarchyKey<TSelf> : IEquatable<TSelf> where TSelf : struct, IHierarchyKey<TSelf>
{
    static abstract char Separator { get; }        // '/' for TenancyPath and HierarchyPath, '.' for account codes
    static abstract TSelf Root { get; }            // the empty path (default)
    int Depth { get; }                             // 0 for Root
    TSelf Parent { get; }                          // Root for a depth-1 path
    bool IsWithin(in TSelf ancestor);              // self or below; everything is within Root
    ReadOnlySpan<char> PathText { get; }           // the stored text, ordinal
    AncestorEnumerator<TSelf> SelfAndAncestors();  // struct enumerator, nearest first, no allocation
}

public readonly record struct HierarchyRange          // a value, not a tuple
{
    // the half-open ordinal range of every strict descendant (01 §5): [text + sep, text + (sep + 1))
    public string Low { get; }
    public string? High { get; }                       // null for the root: every non-empty path (IsAll)
    public static HierarchyRange Descendants<T>(in T node) where T : struct, IHierarchyKey<T>;
    public static HierarchyRange Descendants(ReadOnlySpan<char> path, char separator);
    public bool Contains(ReadOnlySpan<char> path);
}
```

| Implementer | Today | Change |
|---|---|---|
| core `TenancyPath` | `IsWithin`, `Parent`, `Depth`, `None` (`TenancyPath.cs:31`) | implements the interface (additive; `Root` = `None`) |
| core `HierarchyPath<TKey>` | new (§2) | — |
| YFex.Rules `RuleTierPath` | `Parent`, `Covers` (`RuleTierPath.cs:65,75`) | implements it; `Covers(x)` = `x.IsWithin(this)` (⚑HR29) |
| app codes (`AccountCode`, `NcmCode`) | app types | implement it with `Separator = '.'` |

What it gives: `HierarchyFilter<T>` resolves in memory and in SQL with no source (filters 04 §4 first row);
`SelfAndAncestors()` replaces the hand-written walks of layered settings (06 §2, D2); the range helper is the one place that
builds descendant bounds.

## 2. `HierarchyPath<TKey>`: the path of node keys (⚑HR7)

```csharp
public readonly record struct HierarchyPath<TKey> : IHierarchyKey<HierarchyPath<TKey>>,
    ISpanFormattable, ISpanParsable<HierarchyPath<TKey>>, ICanonicalValue<HierarchyPath<TKey>>, ILogValue<HierarchyPath<TKey>>
    where TKey : IEquatable<TKey>, ISpanFormattable, ISpanParsable<TKey>
{
    public const int MaxLevels = 32, MaxLength = 900;
    public TKey Node { get; }                                   // the last segment
    public HierarchyPath<TKey> Child(TKey key);                 // this + '/' + key; a key text that is empty or has '/' is refused
    public static HierarchyPath<TKey> FromKeys(params ReadOnlySpan<TKey> keys);
    public KeyEnumerator Keys { get; }                          // root first, parsed from the text, no allocation
    public HierarchyPath<TKey> Rebase(in HierarchyPath<TKey> from, in HierarchyPath<TKey> to);   // the move rewrite (02 §4.2) in memory
}
```

Stored as one text column; JSON as the text; canonical bytes as `TenancyPath` does (length + UTF-8). Strongly typed ids
(`CategoryId`) satisfy the constraints through their own formatting. Parsing is strict: each segment must format back to
the same text (`012` is refused). A parent shares its child's string (text + length), so `Parent` and `SelfAndAncestors()`
allocate nothing; `TenancyPath` stores itself the same way.

## 3. `HierarchyIndex<TKey>`: a tree in memory (⚑HR4)

One in-memory structure for every small tree and every fold state:

```csharp
public sealed class HierarchyIndex<TKey> : IHierarchySource<TKey> where TKey : struct, IEquatable<TKey>   // ⚑HR42: null parent = top level
{
    public bool Add(TKey node, TKey? parent, int position = -1);           // false when present
    public MoveCheck CanMove(TKey node, TKey? newParent);       // Ok | Cycle | MissingNode | TooDeep
    public void Move(TKey node, TKey? newParent, int position = -1);
    public bool Remove(TKey node, RemoveMode mode);             // RefuseIfChildren | Subtree | LiftChildren; false when missing
    public ChildEnumerator ChildrenOf(TKey? parent);            // in sibling order, with Count
    public int Depth(TKey node);                                // 0 for a top-level node, as the depth column (02 §1)
    public AncestorEnumerator SelfAndAncestors(TKey node);
    public DescendantEnumerator Descendants(TKey? node, int maxDepth = int.MaxValue);       // depth-first; null = whole tree
    public ValueSet<TKey> Below(params ReadOnlySpan<TKey> nodes);                            // for filters
    public HierarchyIndex<TKey> Snapshot();                     // read-only copy for readers on other threads
    public long Version { get; }
}
```

Arrays of keys, parent indexes and sibling links inside (no node objects), so children are an enumerator rather than a
span; depth and descendant walks without recursion or stack; JSON `{"keys":[…],"parents":[…]}` in depth-first order for
snapshots and the whole-tree key-value value (03 §1); the MemoryPack form is EventSourcing's, over `Descendants(null)` (⚑HR43). Users: EventSourcing fold state (03 §2.2), small-tree
caches (04 §5), `IHierarchySource` in memory, filter expansion, menus and settings trees (06 §3), UI tests.

## 4. `IHierarchySource<TKey>` and `HierarchyFilter<T>` (⚑HR3, ⚑HR28)

Two roles, kept apart:

| Contract | Level | Answers | Used by |
|---|---|---|---|
| `IHierarchySource<TKey>` | keys only | `BelowAsync(nodes) → ValueSet<TKey>` (filters map `HierarchyFilter<TKey>` onto it), `PathOfAsync(key)`, `ChildrenKeysAsync(parent)` | filters (resolution), Rules (scoped data), Authorization (grant covers below) |
| `ITreeSource<TKey, TRow>` (04 §1) | rows | pages of children with node info, path to a node, search in context | UI, Cqrs queries, reports |

`HierarchyFilter<T>` stays as filters ⚑FL37 defines it (`Below`, `Only`, `ChildrenOf`, text `below:7,9`). The
resolution order this design proposes to filters (request in the README):

| `T` is | In memory | SQL (`YFex.Data.Filtering` + `YFex.Data.Hierarchies`) |
|---|---|---|
| an `IHierarchyKey<T>` (`TenancyPath`, `HierarchyPath<…>`, `AccountCode`) | `IsWithin` | ordinal range on the column itself (01 §5) |
| the key of a mapped hierarchy table (`CategoryId` with `CategoryRow` marked `[Hierarchy]`) | expanded through `IHierarchySource` (cached `HierarchyIndex`) | semi-join through the table's path (02 §3.1), no expansion, no size limit |
| a key with only an app `IHierarchySource<T>` (tree outside the database: a remote API, a file) | expanded | `IN` / array parameter of the expansion (bounded, as FL37 says) |
| the key of an adjacency-only table | expanded | recursive CTE from the dialect (02 §6) |

The registration that tells the bridge "`CategoryId` is the key of `CategoryRow`'s hierarchy" is generated from the
`[Hierarchy]` mapping; nothing is written per query.

The SQL column is what the default text storage writes. Every case takes its SQL from the table's path storage (02 §8),
so a database-specific storage (PostgreSQL `ltree`, SQL Server `hierarchyid`, Oracle `CONNECT BY` for adjacency-only
tables) can replace it per engine; the filter, the query and the call site do not change. Measured against the expanded
`IN` list (10, 1 000 and 100 000 nodes, four engines): the semi-join is as fast or faster, and ties on Oracle at 100 000
once the list's expansion is counted (09 §2).

## 5. `TreeChange<TKey>` and `IHierarchyEvent<TKey>` (⚑HR25)

```csharp
[JsonPolymorphic(InferClosedTypePolymorphism = true)]        // related cases of one family: a closed hierarchy (yfex-csharp)
public closed record TreeChange<TKey>(TKey Node) where TKey : struct, IEquatable<TKey>
{
    public sealed record Added(TKey Node, TKey? Parent, int Position) : TreeChange<TKey>(Node);
    public sealed record Updated(TKey Node) : TreeChange<TKey>(Node);
    public sealed record Removed(TKey Node, TKey? Parent) : TreeChange<TKey>(Node);
    public sealed record Moved(TKey Node, TKey? OldParent, TKey? NewParent, string OldPath, string NewPath,
        int NewPosition = -1) : TreeChange<TKey>(Node);                        // ⚑HR60
}
```

- `Position` and `NewPosition` are the place among the parent's children the writer was asked for; −1 when none was given or
  the table has no order column (key order places the node), so `ObservableTree` appends it only to a level loaded to its end.

- `TreeChange` is what a write *did* (Data writer, Persistence layout, an in-memory index): sources, caches and
  `ObservableTree` (an `ITreeChangeSink`, 04 §6) consume it.
- `ITreeChangeSink<TKey>` (`ApplyAsync(change, ct)`) receives a committed change: `TreePageCache` evicts with it, a
  Messaging bridge publishes it; YFex.Data calls it after commit (⚑HR56).
- `IHierarchyEvent<TKey>` (03 §2.1) is what an app's domain event *says*: projections turn it into writes, which produce
  `TreeChange`.
- `IHierarchyWriter<TKey>` (03 §3) is the one write contract: `AddAsync`, `MoveAsync`, `RemoveAsync`, `ReorderAsync`,
  `ApplyAsync(IHierarchyEvent<TKey>)`, each returning the `TreeChange`.

## 6. What core does not get

SQL, dialects, DDL (`YFex.Data.Hierarchies`); key-value layouts (Persistence); controls and the grid's row containers
(YFex.UI); projections (apps, with the writer); the "nearest ancestor wins" resolvers of settings (each owner keeps its
own semantics, 06 §2).
