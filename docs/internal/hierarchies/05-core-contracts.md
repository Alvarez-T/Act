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

public static class HierarchyRange
{
    // the half-open ordinal range of every strict descendant (01 §5): [text + sep, text + (sep + 1))
    public static (string Low, string High) Descendants<T>(in T node) where T : struct, IHierarchyKey<T>;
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
    public HierarchyPath<TKey> Child(TKey key);                 // this + '/' + key
    public KeyEnumerator<TKey> Keys { get; }                    // root first, parsed from the text, no allocation
    public HierarchyPath<TKey> Rebase(in HierarchyPath<TKey> from, in HierarchyPath<TKey> to);   // the move rewrite (02 §4.2) in memory
}
```

Stored as one text column; JSON as the text; canonical bytes as `TenancyPath` does (length + UTF-8). Strongly typed ids
(`CategoryId`) satisfy the constraints through their own formatting.

## 3. `HierarchyIndex<TKey>`: a tree in memory (⚑HR4)

One in-memory structure for every small tree and every fold state:

```csharp
public sealed class HierarchyIndex<TKey> where TKey : notnull, IEquatable<TKey>
{
    public bool Add(TKey node, TKey? parent, int position = -1);
    public MoveCheck CanMove(TKey node, TKey newParent);        // Ok | Cycle | MissingNode | TooDeep
    public void Move(TKey node, TKey? newParent, int position = -1);
    public void Remove(TKey node, RemoveMode mode);             // RefuseIfChildren | Subtree | LiftChildren
    public ReadOnlySpan<TKey> ChildrenOf(TKey? parent);         // in sibling order
    public int Depth(TKey node);
    public KeyEnumerator<TKey> SelfAndAncestors(TKey node);
    public DescendantEnumerator<TKey> Descendants(TKey node, int maxDepth = int.MaxValue);   // depth-first
    public ValueSet<TKey> Below(params ReadOnlySpan<TKey> nodes);                            // for filters
    public HierarchyIndex<TKey> Snapshot();                     // immutable copy for readers on other threads
}
```

Arrays of keys and parent indexes inside (no node objects); depth and descendant walks without recursion; MemoryPack and
JSON forms for snapshots and the whole-tree key-value value (03 §1). Users: EventSourcing fold state (03 §2.2), small-tree
caches (04 §5), `IHierarchySource` in memory, filter expansion, menus and settings trees (06 §3), UI tests.

## 4. `IHierarchySource<TKey>` and `HierarchyFilter<T>` (⚑HR3, ⚑HR28)

Two roles, kept apart:

| Contract | Level | Answers | Used by |
|---|---|---|---|
| `IHierarchySource<TKey>` | keys only | `ExpandAsync(HierarchyFilter<TKey>) → ValueSet<TKey>`, `PathOfAsync(key)`, `ChildrenKeysAsync(key)` | filters (resolution), Rules (scoped data), Authorization (grant covers below) |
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

## 5. `TreeChange<TKey>` and `IHierarchyEvent<TKey>` (⚑HR25)

```csharp
public union TreeChange<TKey>(TreeChange<TKey>.Added, TreeChange<TKey>.Updated, TreeChange<TKey>.Removed, TreeChange<TKey>.Moved)
{
    public sealed record Added(TKey Node, TKey? Parent, int Position);
    public sealed record Updated(TKey Node);
    public sealed record Removed(TKey Node, TKey? Parent);
    public sealed record Moved(TKey Node, TKey? OldParent, TKey? NewParent, string OldPath, string NewPath);
}
```

- `TreeChange` is what a write *did* (Data writer, Persistence layout, an in-memory index): sources, caches and
  `ObservableTree` consume it.
- `IHierarchyEvent<TKey>` (03 §2.1) is what an app's domain event *says*: projections turn it into writes, which produce
  `TreeChange`.
- `IHierarchyWriter<TKey>` (03 §3) is the one write contract: `AddAsync`, `MoveAsync`, `RemoveAsync`, `ReorderAsync`,
  `ApplyAsync(IHierarchyEvent<TKey>)`, each returning the `TreeChange`.

## 6. What core does not get

SQL, dialects, DDL (`YFex.Data.Hierarchies`); key-value layouts (Persistence); controls and the grid's row containers
(YFex.UI); projections (apps, with the writer); the "nearest ancestor wins" resolvers of settings (each owner keeps its
own semantics, 06 §2).
