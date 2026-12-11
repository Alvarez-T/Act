# Hierarchies — storing, loading and querying trees across the ecosystem — Design

> Status: approved 2026-12-09 · prefix ⚑HR1–HR59 · open 0 · next HR-P7
> Kind: infrastructure (core contracts + packages in owner libraries) · Repos: YFex, YFex.Data, YFex.Persistence, YFex.EventSourcing, YFex.UI · Origin: 2026-12-05, the user (filters ⚑FL37) asked for one pattern to store, index, load on demand and query hierarchical data across relational, NoSQL and event sourcing

## Now

- next: HR-P7 — event-sourced structure, or HR-P8 — duplications D1–D3; HR-P6 after YFex.Persistence ⚑HR38
- blocked: HR-P5 by ⚑DG132 (data-and-logic)

## Goal

One way to keep and read trees (categories, chart of accounts, org units, tenancy scopes, menus, folders) in every storage
and every consumer. Parent links stay the truth; a maintained path of node keys, depth and child count turn every tree
question into one index seek or range (01 §3), on four SQL engines, in key-value stores and in memory. Core gets the shared
contracts (`IHierarchyKey`, `HierarchyPath`, `HierarchyIndex`, `ITreeSource`, `TreeChange`), so filters (`HierarchyFilter`),
Data's query builder, tree grids and event-sourced read models use the same rules; the tree grid loads one level page at a
time with counts, reveal and search in context, and applies live changes without reloading.
Not: a graph database or arbitrary graph queries (DAGs only through the closure table, ⚑HR9); document outlines and UI
object graphs (06 §3); SQL in core.

## Files

| File | Answers |
|---|---|
| [01-storage-models.md](01-storage-models.md) | the seven tree questions; adjacency, path, nested sets, closure, `ltree`, `hierarchyid` compared; the default; path encoding; the range predicate; when to use another model |
| [02-relational.md](02-relational.md) | YFex.Data: mapping convention, indexes per engine, queries, `Below` for another table, insert, move, delete, sibling order, integrity and verify, recursive CTE per dialect, closure table, native types, EF Core and MongoDB |
| [03-nosql-and-event-sourcing.md](03-nosql-and-event-sourcing.md) | key-value layouts and what Persistence lacks; event-sourced structure, events, fold state, projections, rebuild; temporal trees |
| [04-loading-and-tree-grids.md](04-loading-and-tree-grids.md) | `ITreeSource`, per-level keyset paging, counts, reveal, search in context, flattening for grids, caching, live updates, performance budget |
| [05-core-contracts.md](05-core-contracts.md) | `IHierarchyKey`, `HierarchyPath`, `HierarchyIndex`, `IHierarchySource` vs `ITreeSource`, `HierarchyFilter` resolution, `TreeChange`, what core does not get |
| [06-hierarchies-everywhere.md](06-hierarchies-everywhere.md) | survey of existing hierarchical code with evidence; duplications D1–D5; non-data hierarchies |
| [07-examples.md](07-examples.md) | before/after: category query, lazy tree grid, `Below(node)` filter, event-sourced org chart, inherited settings |
| [08-placement-and-phases.md](08-placement-and-phases.md) | where each piece lives and why; phase contents and acceptance |
| [09-p0-spikes.md](09-p0-spikes.md) | HR-P0 measured: range and `LIKE` plans per engine, `Below` semi-join vs list, move cost and locks, grid expand |
| [decisions.md](decisions.md) | every ⚑HR decision |
| [log.md](log.md) | what was built, when, commits, tests |

## Phases

Contents and acceptance in 08 §2.

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| HR-P0 | built 2026-12-09 | — | decisions; spikes: range predicate plans on four engines, `Below` semi-join vs expanded `IN` list (05 §4), subtree move cost, `ObservableTree` expand in the grid | spike notes in this folder; 04 §7 budgets confirmed or corrected |
| HR-P1 | pushed 2026-12-09 | HR-P0, ⚑HR1, ⚑HR2, ⚑HR3, ⚑HR4, ⚑HR5, ⚑HR7, ⚑HR8 | core `YFex.Hierarchies`: `IHierarchyKey`, `HierarchyPath`, `HierarchyRange`, `HierarchyIndex`, sources, `TreeChange`; `TenancyPath` implements the key | `IsWithin` and range tests, `HierarchyIndex` tests and 1 M-node build, AOT smoke, 0 B ancestor walk |
| HR-P2 | pushed 2026-12-10 | HR-P1, ⚑HR6, ⚑HR10, ⚑HR12, ⚑HR13, ⚑HR15, ⚑HR16, ⚑HR17, ⚑HR41, ⚑HR44, ⚑HR45, ⚑HR46, ⚑HR47, ⚑HR48, ⚑HR49, ⚑HR50, [⚑DS35](../data-schema/decisions.md), [DS-P10](../data-schema/README.md) | `YFex.Data.Hierarchies`: attributes, generator, indexes, path storage contract with the text storage (02 §8), `Tree` queries, writes, moves, `Verify` | per-engine results equal `HierarchyIndex`; `Verify` clean after moves; concurrent moves without deadlock |
| HR-P3 | committed 2026-12-10 | HR-P2, ⚑HR9, ⚑HR14 | recursive CTE in `IQueryDialect`; closure table option | adjacency results equal path results; data cycles end at the depth guard on four engines |
| HR-P4 | pushed 2026-12-11 | HR-P2, ⚑HR23, ⚑HR25, ⚑HR26, ⚑HR27 | `ITreeSource` for Data, memory and Cqrs; keyset cursors, reveal, search in context, caches, `TreeChange` publishing | 04 §7 budgets on the 1 M-node tree; a change evicts only affected parents |
| HR-P5 | blocked 2026-12-05 by ⚑DG132 | HR-P4, ⚑HR24, ⚑HR59 | `ObservableTree` (core); `YTreeDataGrid` and `YTreeView` paging (YFex.UI) | gallery pages, probes, StressKit 1 M nodes; selection and expansion survive reload and live changes |
| HR-P6 | planned | HR-P1, ⚑HR19 | Persistence key-value tree layout | HR-P2 result tests on memory and file stores |
| HR-P7 | planned | HR-P2, ⚑HR20, ⚑HR21 | event-sourced structure: `HierarchyIndex` fold state and snapshot, `IHierarchyWriter.ApplyAsync`, rebuild | org chart sample; replay of 100 000 events equals the live read model |
| HR-P8 | planned | HR-P1, ⚑HR29, ⚑HR30, ⚑HR31 | duplications D1–D3 in Rules, Offline, AgentTelemetry, Jobs, Logging | owners' tests green; AgentTelemetry test with `_` in a folder name |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used, better placement | home of the contracts, `HierarchyPath`, `HierarchyIndex`, `ObservableTree`; reuses `TenancyPath`, `ViewSpec`, `PagedList`, `ObservablePagedCollection`, `ValueSet`, `ICanonicalValue`, `ILogValue`, `ValidityPeriod` | ⚑HR1, ⚑HR2, ⚑HR4, ⚑HR24 |
| YFex.Filters (core types + repo) | used, lacks the resolution order | `HierarchyFilter<T>` resolves through `IHierarchyKey`, mapped tables and `IHierarchySource`; `ScopeFilter` SQL uses the range | ⚑HR28, ⚑HR8 |
| YFex.Data | used, lacks `YFex.Data.Hierarchies` | mapping, DDL, queries, moves, verify, recursive CTE, closure; the descendant predicate for `YFex.Data.Filtering`; MongoDB range | ⚑HR6, ⚑HR12–HR18, ⚑HR11 |
| YFex.Persistence | used, lacks ordered scan, batch write, batch get | whole-tree values now; node-per-key layout later; cache for small trees | ⚑HR19, ⚑HR26 |
| YFex.EventSourcing | used | structure aggregate with `HierarchyIndex` as fold state; projections call `IHierarchyWriter`; no tree package | ⚑HR20, ⚑HR21, ⚑HR22 |
| YFex.UI | used, lacks tree paging | `YTreeDataGrid` and `YTreeView` over `ObservableTree`; `TreeCheck` keeps its rule; in-memory UI trees stay | ⚑HR24, ⚑HR32 |
| YFex.Cqrs | used | tree queries answer `TreePage`; query cache keys children pages, dropped on `TreeChange` | ⚑HR27 |
| YFex.Messaging | used | carries `TreeChange` events to caches and open grids | ⚑HR25 |
| YFex.Tenancy (+ Registry) | used, better placement | `TenancyPath` is a hierarchy key; registry table as a `[Hierarchy]` table; `ScopeIdentity` bound to the same rule; settings walk `SelfAndAncestors` | ⚑HR29, ⚑HR30, ⚑HR34 |
| YFex.Rules | used, better placement | `RuleTierPath` implements `IHierarchyKey` (D1); tier data walks `SelfAndAncestors` | ⚑HR29, ⚑HR30 |
| YFex.Jobs | used | runs large moves and `Verify`; `JobSettingsResolver` adopts `SelfAndAncestors` (D2) | ⚑HR13, ⚑HR16, ⚑HR30 |
| YFex.Logging | used | `ScopedOverrides` adopts `SelfAndAncestors` (D2) | ⚑HR30 |
| YFex.Authorization | used | grants at a scope cover below through `IsWithin`; may expand org units through `IHierarchySource` | ⚑HR3, ⚑HR29 |
| YFex.Offline | used | private `IsWithin` wrapper removed (D1); sites keep whole-tree values or replay structure events | ⚑HR29, ⚑HR19 |
| YFex.Datasets (stub) | fits later | groups by hierarchy level and subtree rollups through the Data range | ⚑HR18 |
| YFex.Reports (design) | fits later | indented reports read depth-first order from `HierarchyIndex`; rollups on demand | ⚑HR17, ⚑HR18 |
| YFex.Files (design) | fits later | `ITreeSource` adapter listing one folder per expand; `FilePath` as a hierarchy key | ⚑HR33 |
| YFex.Capabilities | fits | menus of capabilities as `HierarchyIndex` trees | ⚑HR33 |
| YFex.Search | used | search in context: matches from Search, ancestors from paths | ⚑HR23 |
| YFex.Validation | used | invariants of tree writes reported with codes (`hierarchy.has-children`, `hierarchy.move-too-large`); no new feature | — |
| YFex.State | not used | `ObservableTree` is a core collection like `ObservablePagedCollection`; State's lists are not needed | — |
| YFex.Mvvm | not used | view models create `ObservableTree` directly | — |
| YFex.NavigatR | not used | deep links carry a node key; reveal is the source's job | — |
| YFex.Studio (design) | fits later | user-composed tree screens bind to `ITreeSource` | — |
| YFex.AgentTelemetry (tool) | used | hand `LIKE` replaced by the Data predicate (D3) | ⚑HR31 |
| YFex.Localization | not used | messages of the new codes go through its catalogs as usual | — |
| YFex.Expressions | not used | no tree functions in the language | — |
| YFex.Backup | not used | after a restore, `Verify` runs as a job (no Backup change) | — |
| YFex.CustomLogic | not used | selects implementations, holds no trees | — |
| YFex.Xml, YFex.Documents, YFex.Barcodes, YFex.Interchange | not used | document and interchange models are their own object graphs | — |
| YFex.Web | not used | remote trees reach `IHierarchySource` through an app adapter | — |
| YFex.Authentication | not used | — | — |
| YFex.Actors, YFex.Audit | not used | moves are audited as ordinary changes | — |
| YFex.Time | not used | temporal trees deferred | ⚑HR22 |
| YFex.Cryptography, YFex.Privacy | not used | paths hold keys, not personal data | — |
| YFex.Networking, YFex.Installations, YFex.Licensing | not used | — | — |
| YFex.Resilience, YFex.Orchestration | not used | a large move is one job, not a saga | — |
| YFex.Notifications, YFex.Profiling, YFex.Security, YFex.System, YFex.Devices, YFex.Automation | not used | — | — |
| YFex.Cluster, YFex.Provisioning, YFex.Hosting, YFex.Installer (designs) | not used | — | — |
| Outside libraries | not used | EF Core's SQL Server `HierarchyId` package and PostgreSQL `ltree` extensions (one engine each, ⚑HR10) | ⚑HR10 |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑HR35 | YFex.Filters | ⚑FL71 | ⚑FL37: resolve HierarchyFilter<T> in the order of hierarchies ⚑HR28 (IHierarchyKey → IsWithin and the ordinal range; key of a [Hierarchy] table → semi-join through its path, no expansion; app IHierarchySource → expansion and IN; adjacency-only → recursive CTE); take IHierarchyKey and IHierarchySource from core YFex.Hierarchies (⚑HR2, ⚑HR3); TenancyFilter SQL uses the range instead of LIKE (⚑HR8) | no | HR-P1 |
| ⚑HR36 | YFex.UI (data-and-logic) | [⚑DG132](../../../../YFex.UI/docs/plans/data-and-logic/decisions.md) | `YTreeDataGrid` (components plan C10) and `YTreeView` long child lists over core `ObservableTree` and `ITreeSource`: per-level keyset pages with counts, load-more row, reveal, search in context, selection and expansion by key, `TreeChange` applied to loaded parts; in the data-and-logic decisions | no (`YTreeDataGrid` is not built) | HR-P5 |
| ⚑HR37 | YFex.Data | [⚑DS45](../data-schema/decisions.md) | package `YFex.Data.Hierarchies` (attributes, generator output, indexes, `Tree` queries, writes, moves, `Verify`); `IQueryDialect.BuildRecursiveCte` with depth guard and cycle clause; substring/concat members for moves; the ordinal range as the descendant predicate of `YFex.Data.Filtering`; MongoDB path range; in [data-schema 12](../data-schema/12-overview.md) §5.1, ⚑DS45 | no (additive) | HR-P2, HR-P3 |
| ⚑HR44 | YFex.Data | [⚑DS35](../data-schema/decisions.md) | value-object columns: `[DataTable]`, row readers, bulk mappers and parameters map a struct value type (core `HierarchyPath<TKey>`, `TenancyPath`, app ids such as `CategoryId`, codes such as `AccountCode`) as one column | no (additive) | HR-P2 |
| ⚑HR45, ⚑HR47, ⚑HR48 | YFex.Data | [⚑DS36–DS38](../data-schema/decisions.md) | ordinal text facet `ColumnType.OrdinalText` in the schema model (⚑HR45); the hierarchy generator inside YFex.Data.Generator with two hooks (⚑HR47); path storage conditions as text + parameters until `SqlCondition` exists (⚑HR48); decided by the user with these rows | no (additive) | HR-P2 |
| ⚑HR58 | YFex.Messaging | — | an `ITreeChangeSink<TKey>` beside the query cache that drops the entries of Cqrs tree queries tagged by a changed parent (`TreeCacheTag.Of(parent)` through `QueryCacheKey.EntityTag` and `ICache.RemoveByTagAsync`); not yet in the YFex.Messaging README, which has no requests section | no (new type) | HR-P5 |
| ⚑HR38 | YFex.Persistence | — | `IKeyValueStore`: ordered `ScanAsync(prefix, startAfter, limit)` with values, atomic batch write, batch get; in the [YFex.Persistence README](../../../../YFex.Persistence/README.md) requests section | no (new members; providers implement them) | HR-P6 |
| ⚑HR39 | YFex.EventSourcing | — | guidance and a sample for the structure aggregate (`HierarchyIndex` fold state, MemoryPack snapshot); projections calling `IHierarchyWriter`; generator recognizes events implementing `IHierarchyEvent`; in [event-sourcing 02](../event-sourcing/02-projections-sync-marten.md) | no | HR-P7 |
| ⚑HR29, ⚑HR30, ⚑HR31, ⚑HR34 | YFex.Rules, YFex.Tenancy, YFex.Offline, YFex.Jobs, YFex.Logging, YFex.AgentTelemetry, YFex.Cqrs, YFex.Messaging | — | `RuleTierPath : IHierarchyKey` (⚑HR29); `ScopeIdentity` bound to `TenancyPath`'s rule and the registry as a `[Hierarchy]` table (⚑HR29, ⚑HR34); Offline's private `IsWithin` removed (⚑HR29); `SelfAndAncestors` in Jobs and Logging resolvers (⚑HR30); AgentTelemetry range predicate (⚑HR31); Cqrs tree queries and Messaging `TreeChange` events need no new feature; listed here only: these owners get the request when the ⚑ is accepted | no | HR-P8 |
