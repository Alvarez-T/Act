# 08 — Placement and phases

## 1. Where the pieces live (⚑HR1)

The user's first guess was YFex.Data. The pieces split by who must name them:

| Piece | Named by | Home (proposed) |
|---|---|---|
| `IHierarchyKey<T>`, `HierarchyPath<TKey>`, `HierarchyRange`, `HierarchyIndex<TKey>`, `IHierarchySource<T>`, `ITreeSource<TKey, TRow>`, `TreeNodeInfo`, `TreeRequest`/`TreePage`, `TreeChange<TKey>`, `IHierarchyEvent<TKey>`, `IHierarchyWriter<TKey>` | Filters (core), Data, Persistence, EventSourcing, UI, Tenancy, Rules, Cqrs | **core**, namespace `YFex.Hierarchies` |
| `ObservableTree<TKey, TRow>` (flattened visible rows) | UI controls, view models | **core** `YFex.Collections`, next to `ObservablePagedCollection<T>` (⚑HR24) |
| mapping attributes, generator output, DDL indexes, queries, writes, moves, verify, recursive CTE, closure table | Data only | **`YFex.Data.Hierarchies`** package in the YFex.Data repository (attributes beside `[DataTable]`) |
| dialect member `BuildRecursiveCte` | Data only | `IQueryDialect` (YFex.Data) |
| path SQL per engine (conditions, move rewrite with its concatenation and substring) | Data only | `IHierarchyPathStorage` in `YFex.Data.Hierarchies` (02 §8) |
| key-value tree layout | Persistence only | YFex.Persistence, once ordered scan and batch write exist (⚑HR19) |
| structure aggregate pattern | apps | apps, with `HierarchyIndex` (core); EventSourcing ships no tree package (⚑HR21) |
| `YTreeDataGrid`, `YTreeView` paging | UI | YFex.UI |
| `HierarchyFilter<T>` and its SQL | filters | core filters + `YFex.Data.Filtering` (which calls `YFex.Data.Hierarchies`) |

Options weighed:

| Option | For | Against |
|---|---|---|
| **contracts in core, storage in each owner** (recommended) | Filters, UI, Tenancy and Rules cannot reference Data; core already holds `TenancyPath`, `PagedList`, `ObservablePagedCollection`, `ViewSpec`; every engine piece sits with the storage it talks to | one more namespace in core (≈ 12 types) |
| a new repository `YFex.Hierarchies` | one place to read | it would hold either contracts only (then core is the rule) or SQL and key-value code that duplicates Data and Persistence; a new repository at the bottom of the layer order would be a second core |
| everything in YFex.Data | the user's first guess; most of the code is SQL | filters (core), UI, Tenancy, Rules and Persistence cannot name its types; `ObservableTree` and `HierarchyIndex` are not database code |
| everything in core | one reference | SQL and DDL in core break the core rule (behaviour goes to the owner) |

## 2. Phases and acceptance

| Phase | Builds | Must prove |
|---|---|---|
| HR-P0 | decisions; spikes: (a) the ordinal range predicate on PostgreSQL, SQL Server, SQLite, Oracle with plans showing an index range scan and the collation per engine; (a2) `Below` as a semi-join vs an expanded `IN` list over 10, 1 000 and 100 000 categories on the four engines (05 §4); (b) move of 10 000 / 100 000 nodes; (c) `ObservableTree` expand of 1 000 rows in the gallery's `Light` grid | spike notes in this folder, budgets of 04 §7 confirmed or corrected |
| HR-P1 | core contracts (05), `TenancyPath : IHierarchyKey`, `HierarchyPath<TKey>`, `HierarchyIndex<TKey>`, `HierarchyRange` | unit tests: `IsWithin` table of cases shared with `TenancyPath`'s; range bounds for `/` and `.`; `HierarchyIndex` cycle, depth, remove modes, 1 000 000-node build under 1 s; AOT smoke; 0 B per `SelfAndAncestors` walk |
| HR-P2 | `YFex.Data.Hierarchies`: attributes, generator, indexes in the schema model, path storage contract with the text storage (02 §8), `Tree` queries, writes, moves, `Verify` | per engine: results of `Descendants`/`Ancestors` equal `HierarchyIndex` over the same rows; move keeps every invariant (`Verify` clean); concurrent move test without deadlock; generator snapshot and diagnostics tests; no generated SQL spells the path outside the storage |
| HR-P3 | recursive CTE in `IQueryDialect`, closure table option | adjacency-only results equal the path results; cycle in data ends at `maxDepth` on all four engines |
| HR-P4 | `ITreeSource` implementations (Data, in memory, Cqrs adapter), keyset cursors, `PathToAsync`, `SearchAsync`, caches, `TreeChange` publishing | budgets of 04 §7 on the 1 000 000-node tree; a `TreeChange` evicts only the affected parents |
| HR-P5 | `ObservableTree` (core); UI: `YTreeDataGrid`, `YTreeView` paging over it | gallery pages (category tree, chart of accounts, org chart); probes; StressKit 1 000 000 nodes; selection and expansion survive reload and live changes |
| HR-P6 | Persistence key-value layout over ordered scan and batch write | same result tests as HR-P2 on memory and file stores |
| HR-P7 | EventSourcing: `HierarchyIndex` fold state with MemoryPack snapshot, `IHierarchyWriter.ApplyAsync`, rebuild through `Verify(repair)` | org chart sample; replay of 100 000 structure events into SQLite and PostgreSQL equals the live read model |
| HR-P8 | duplications: `RuleTierPath`, Offline, AgentTelemetry, `SelfAndAncestors` adoption in Jobs and Logging | each owner's tests unchanged and green; AgentTelemetry test with `_` in a folder name |
