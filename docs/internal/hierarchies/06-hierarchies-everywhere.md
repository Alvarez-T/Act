# 06 — Hierarchies beyond data: survey and duplications

Surveyed 2026-12-05 in the current source of every `YFex.*` repository (worktrees and backups excluded).

## 1. Where trees already are

| Hierarchy | Where | Form | Questions it answers |
|---|---|---|---|
| tenancy (company → branch → store → terminal) | core `TenancyPath` (`YFex/src/YFex/Tenancy/TenancyPath.cs:31`) | materialized path `{rank}={value}/…`, `IsWithin` (`:71`), `Parent`, `Depth` | Q4, Q5 |
| the same, ambient | YFex.Tenancy `ScopeIdentity` (`ScopeIdentity.cs:53`), `ScopeChain`, `ScopeFormat` | rungs most specific first; own `IsWithin` | Q4, Q5 |
| rule tiers (code → company → branch) | YFex.Rules `RuleTierPath` (`Situations/RuleTierPath.cs:65,75`) | `RawValue` path, depth ≤ 4, `Parent`, `Covers` | Q4, Q5; "most specific data wins" |
| layered settings by scope | YFex.Jobs `JobSettingsResolver` (`Configuration/JobSettingsResolver.cs:152,157,286`), `JobOverrides`; YFex.Logging `ScopedOverrides` (`Engine/ScopedOverrides.cs:39`); tenancy design's calendar settings "inherited down the tree" ([tenancy README](../tenancy/README.md)) | walk the scope's ancestors, nearest wins | Q4 |
| permission grants at a scope | YFex.Authorization `PermissionSources.cs:141`, `ApprovalTokenVerifier.cs:110` | `IsWithin` on scopes | Q5 |
| offline content scope | YFex.Offline `OfflineReconciliation.cs:500` | private `IsWithin(string, string)` wrapper parsing both | Q5 |
| key partitions | YFex.Persistence `PersistenceKeyScoper.cs:49`, `IKeyValueStore.GetKeysWithPrefixAsync` | key prefix | Q3 by prefix |
| scope filter, hierarchy filter | filters design ([04 §2, §4](../filters/04-context-and-structure.md)) | `ScopeFilter`, `HierarchyFilter<T>` (⚑FL37) | Q3, Q5 |
| file paths under a root | YFex.AgentTelemetry `Store/ReadsStore.cs:169,355` | `path like root + '/%'` | Q3 |
| remote folders | YFex.Files design (`FilePath`) | folder paths; listing per folder | Q1 (lazy) |
| UI tree controls | YFex.UI `YTreeView` + `ChildrenReader` (`YTreeView.cs:163`), core `TreeCheck` (`YFex.UI/TreeCheck.cs:42`) | object graph, lazy children through `ItemsSource`, cascade checks | Q1, Q2 in memory |
| suggestion groups | YFex.UI `SuggestionEngine` (`Suggestions/SuggestionEngine.cs:59–74,310`), `SuggestionItem.Parent` | parent links, `HasChildren`, `ChildrenListed` (lazy) | Q1, Q2 |
| logic builder conditions | YFex.UI `ConditionModel` (`Logic/ConditionModel.cs:53,111`), `ConditionEdit.Move` | immutable groups, `ParentOf`, moves | Q1, Q4, Q6 in memory |
| threads and nested actions | YFex.UI.Public `CommentItem.Parent` (`Chat/CommentItem.cs:80`), `ChatAction.Children`, `ToolRunPart.Children` | parent link or child list | Q1 |
| explanation trees | YFex.UI `WhyTreeNode` (`Controls/Why/WhyRows.cs:181`) over core `WhyReport` | child list | Q1 |
| navigation catalogues | gallery `NavNode`, `TreePageRoute` (app code) | child list | Q1 |
| tree grid (planned) | components plan C10 `YTreeDataGrid` ([03 §4](../../../../YFex.UI/docs/plans/avalonia-components-plan/03-controls.md)) | "`ChildrenPath` or `ITreeSource`, lazy child loading, flattened virtualized rows" | Q1, Q2 |
| SQL recursion | YFex.Data `RowSecurityRewriter.cs:133` (parses `WITH RECURSIVE`) | none generated | — |
| field paths | core `FieldPath`, `IndexPath`; Validation `IPathMap` | positions inside one object, not data trees | not a fit |

Domain trees the apps need and build today by hand: product categories, chart of accounts, cost centres, org units,
fiscal classification tables (NCM), menus per profile.

## 2. Duplications

| # | Same thing written several times | Evidence | Proposal | ⚑ |
|---|---|---|---|---|
| D1 | "is A within B" on a path | `TenancyPath.IsWithin` (`:71`), `ScopeIdentity.IsWithin` (`:53`), `RuleTierPath.Covers` (`:75`), Offline's private `IsWithin` (`:500`) | one rule: `IHierarchyKey<T>.IsWithin`; `TenancyPath` and `RuleTierPath` implement it; `ScopeIdentity` keeps its interned rungs but its doc and tests bind it to `TenancyPath`'s rule; Offline calls `TenancyPath.IsWithin` directly | ⚑HR29 |
| D2 | walk my ancestors, nearest value wins | Jobs `JobSettingsResolver`, Logging `ScopedOverrides`, Rules tier data, tenancy calendar settings (design) | core `SelfAndAncestors()` on the key (no allocation); each library keeps its resolver (their layers differ: code, tenant, override, TTL) | ⚑HR30 |
| D3 | SQL "under this path" | AgentTelemetry `ReadsStore.cs:169,355` (`LIKE root + '/%'` with no `ESCAPE`: `_` in a folder name matches any character, and SQLite's `LIKE` ignores ASCII case), filters' `ScopeFilter` plan (`LIKE … || '/%' ESCAPE`) | one descendant predicate in YFex.Data (ordinal range, 01 §5) used by Filtering and by apps; AgentTelemetry moves to it (bug fix) | ⚑HR31 |
| D4 | walk an in-memory tree (branch, parent of, depth) | `TreeCheck.Branch`, `ConditionModel.ParentOf`, `SuggestionEngine` nodes, `YTreeView.ChildrenReader` | keep them: they walk object graphs the UI already holds; new code with keyed trees uses `HierarchyIndex`. Not worth moving | ⚑HR32 |
| D5 | lazy children | `YTreeView` (`ItemsSource` read on expand), `SuggestionEngine.ChildrenListed`, planned `YTreeDataGrid` `ITreeSource` | one `ITreeSource` (04 §1) and `ObservableTree` (04 §4) for both tree controls; suggestions stay | ⚑HR24 |

## 3. Non-data hierarchies and what they use

| Hierarchy | Storage | Uses from this design |
|---|---|---|
| tenancy scopes | `TenancyPath` everywhere; tenant registry rows (tenancy design) | `IHierarchyKey` (D1), range predicate, `[Hierarchy]` mapping for the registry table keyed by its path (⚑HR34) |
| settings and overrides by scope | owners' stores | `SelfAndAncestors()` (D2) |
| categories, chart of accounts, cost centres, org units | app tables | the full relational pattern (02), `ITreeSource`, `HierarchyFilter` |
| menus and navigation per profile | declarations (Capabilities, app) | `HierarchyIndex` in memory, `ITreeSource` in memory for menu trees (⚑HR33) |
| file trees | YFex.Files remote stores | an `ITreeSource` adapter listing one folder per expand; `FilePath` could implement `IHierarchyKey` (fits later, ⚑HR33) |
| documents (outline, headings) | YFex.Documents model | not used: a document outline is an object graph owned by its model |
| conditions, formulas | UI logic builder, Expressions | not used (D4) |
