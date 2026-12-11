# Hierarchies — storing, loading and querying trees across the ecosystem — Log

## 2026-12-11 · HR-P5 · built

- Built: core (worktree .claude/worktrees/hr-p5/YFex, 1181230): ObservableTree<TKey, TRow>, TreeRow<TKey, TRow>, IObservableTree, ITreeRow (src/YFex/Collections); TreeRequest.StartAt, Before, EnsureValid; TreePage.Previous; TreeChange.Moved.NewPosition; HierarchyIndexTreeSource and TreePageCache answer StartAt and Before; YFex.Data (1c0393a): HierarchyTreeSource StartAt (point read, then page, size and anything-before in one round trip) and Before (backward keyset), writes report NewPosition, -1 without an order column; YFex.UI (b57d00b + this batch): YTreeDataGrid (Light and Drawn through internal YDataGrid hooks in YDataGrid.Tree.cs: app row, indent, expander, child count, one-line load rows, Right/Left keys, no client sort), flat YTreeView body (virtualizing, IndentLevel, cascading checks by branch), texts ui.tree.* en and pt-BR, icon ListBarTree, gallery page Tree grid (chart of accounts 48 000 nodes, categories, org chart with live changes, a million nodes), probe tree-grid.probe, StressKit rows YTreeDataGridLight, YTreeDataGridDrawn, YTreeViewFlat (1 000 000 nodes), fluent YTreeDataGrid() and Bind; design 04 §1–§4, §6 and 05 §5 at the built shapes
- Deviations: one gallery page with four sections (accounts, categories, org chart, a million nodes) instead of three pages; one probe script (tree-grid.probe) covers paging too; search in the grid goes through the page's search box calling ObservableTree.SetViewAsync, the grid's own search box is not wired to it; YTreeView load rows load when realized (no trigger property); 04 §2 rule 3 corrected: restoring a saved expansion is one request per expanded row, at most four at a time
- Gotchas: GalleryShots runs in pt-BR, so --page matches the Portuguese title; GalleryShots must be rebuilt itself or it renders the old YFex.Avalonia; the shared YFex.Localization checkout held another session's uncommitted code needing core changes, so the worktree folder uses its own YFex.Localization worktree at HEAD; stress reports are written per control type (YTreeDataGrid.md), so the Light and Drawn rows share one file
- Tests: YFex.Tests 1718/1718 Release (3 Filters allocation tests failed once while a stress run loaded the machine, 9/9 alone); ObservableTreeTests 12/12, TreeSourceTests (StartAt, Before) included; YFex.Data.Hierarchies.Tests 86/86 on SQLite, PostgreSQL 17.12, SQL Server 2022, Oracle 23.26 Free; YFex.Avalonia.Tests TreeDataGridTests 4/4, TreeViewFlatTests 4/4, DataGrid, TreeView and DataViews classes 155/155 (4 skipped); StressKit YTreeDataGridLight, YTreeDataGridDrawn, YTreeViewFlat, YTreeView, YTreeViewItem, YDataGridLight, YDataGridDrawn 8/8, 0 errors (warnings: Avalonia's undefined enum and letter spacing limits; 1 000 000-node grid layout at 4000x3000 194 ms, Enter and Ctrl+Space 20-52 ms); probe tree-grid.probe 0 errors (3 trimmed nav labels of other pages in pt-BR); GalleryShots light and dark looked at; yfex-texts missing: nothing; AOT smoke win-x64 0 warnings, observable tree section ok
- Not verified: YFex.Data.Tests outside the hierarchy package (unchanged code); YFex.Cqrs TreeQuerySource with StartAt and Before (passes the request through); a Data tree source behind the grid in the gallery (all gallery trees are in memory); linux-x64; Uno and Blazor (YTreeDataGrid is Avalonia only, like YDataGrid)
- Next: commit and push per repository on the user's OK; data-and-logic plan log entry for ⚑DG132 built (its decision is uncommitted in the shared YFex.UI checkout)

## 2026-12-11 · HR-P5 · building

- Decisions: user OK 2026-12-11 for the HR-P5 build details: TreeRequest.StartAt (point read of the child's order and key, then a keyset page; TreePageCache keys it), with Before and TreePage.Previous (⚑HR63); ObservableTree<TKey, TRow> in src/YFex/Collections (namespace YFex.Primitives.Collections) over an ITreeSource, or a children delegate without reveal and search; rows TreeRow<TKey, TRow> (Row, Node, IsExpanded, IsLoading, Kind Node, LoadMore, LoadEarlier); non-generic IObservableTree for the grid; one range event per expand or collapse; collapse cancels the node's request and keeps its children; expand to level d one MaxDepth request; restoring a saved expansion one request per expanded node, parents first, at most 4 at a time (04 §2 rule 3 corrected); reveal, search with the earlier expansion back when cleared; ITreeChangeSink applied on the creating SynchronizationContext; Added placed at Position when the list was loaded from its first child, otherwise counted; Updated reread through PathToAsync; a checked unloaded branch stored as its key, TreeCheck overload by key; YTreeDataGrid derived from YDataGrid (Light and Drawn), columns bound against TRow, first column chevron, indent and count, load-more rows by LoadMoreTrigger, Left/Right keys, column sort off (⚑HR57), search box to SearchAsync; gallery pages category tree, chart of accounts, org chart; probes tree-grid and tree-paging; StressKit 1 000 000 nodes; YFex.UI built in a worktree; user decided ⚑HR60–HR63
- Next: step 1: StartAt, Before, Previous and Moved.NewPosition in core, Data and the cache

## 2026-12-11 · docs · decided

- Decisions: user decided ⚑HR60–HR63

## 2026-12-11 · HR-P4 · pushed

- Built: HR-P4 code pushed to origin/main: core c70ff12, YFex.Data 36a08c9, YFex.Cqrs 63d5398; design, decisions and log in YFex (this entry's commit)
- Commits: YFex c70ff12, YFex.Data 36a08c9, YFex.Cqrs 63d5398
- Next: HR-P5 waits on data-and-logic ⚑DG132 (YTreeDataGrid, YTreeView paging); build TreeRequest.StartAt (⚑HR59) with ObservableTree; HR-P6 waits on YFex.Persistence ⚑HR38

## 2026-12-11 · docs · decided

- Decisions: user decided ⚑HR59

## 2026-12-10 · HR-P4 · built

- Built: core (worktree .claude/worktrees/hr-p3/YFex at 02eb99d): TreePage.NextOf, ITreeChangeSink<TKey>, HierarchyIndexTreeSource<TKey, TRow>, TreePageCache<TKey, TRow> + TreePageCacheOptions, tests TreeSourceTests, AOT smoke section; YFex.Data (worktree .claude/worktrees/hr-p3/YFex.Data at 7fab31e): YFexConnection.AfterCommitAsync (internal), HierarchyTable.Changes delivered after commit, HierarchyTreeSource<TRow, TKey> via AsTreeSource(TreeViewCondition?) (ITreeSource + IHierarchySource), TreeViewCondition, tests TreeSourceTests and the gated TreeBudgetTests (YFEX_TEST_TREE_BUDGET=1), AOT smoke section; YFex.Cqrs (worktree .claude/worktrees/hr-p3/YFex.Cqrs at e196939): TreeQuerySource<TKey, TRow> + TreeQuerySource.Create, TreeCacheTag, tests TreeQuerySourceTests (in YFex.Cqrs.SourceGenerator.Test, the only test project referencing YFex.Cqrs); design 04 §1, §5, §6 and 05 §5 updated to the built shapes; all uncommitted
- Deviations: the budget test gathers statistics after the bulk load: without them Oracle scanned the whole table for the roots page (21.8 ms, over the 20 ms budget)
- Gotchas: a freshly bulk-loaded Oracle table without statistics plans parent_id IS NULL ORDER BY … FETCH FIRST as a full scan, while the count beside it uses the children index; with DBMS_STATS it is an index range scan
- Tests: 04 §7 budget on 1 050 001 nodes (HR-P0 tree + a 50 000-child root), medians: first screen SQLite 1.49, PostgreSQL 1.02, SQL Server 1.00, Oracle 2.33 ms; expand 5 000-child node 0.89–2.14 ms, next page 1.02–1.50; 50 000-child node first page 0.99–2.11, page after child 49 000 1.03–3.42; reveal at depth 11 in 13 source calls 8.8–17.4 ms; keys below a 100 000-node subtree 41.5–70.6 ms (one range scan); move of 10 000 nodes PostgreSQL 89, SQL Server 411, Oracle 215, SQLite 788 ms; bulk load and statistics 9–184 s; a TreeChange evicts only the touched parents (core and Data tests); YFex.Data.Hierarchies.Tests 86/86 on SQLite, PostgreSQL 17.12, SQL Server 2022 CU27-GDR, Oracle 23.26.4 Free; YFex.Data.Tests 471/471 on the same engines; YFex.Tests 1702/1702 Release; YFex.Cqrs.SourceGenerator.Test 29/29 (1 skipped, existing); data.slnx and cqrs.slnx Release 0 errors, no new warnings; AOT smoke win-x64: YFex.Hierarchies.AotSmoke 0 warnings, YFex.Data.AotSmoke only the documented ODP.NET and MemoryPack warnings, both run ok
- Not verified: the YFex.Messaging sink dropping tagged Cqrs pages (request ⚑HR58); reveal opening each ancestor's page at the next ancestor (⚑HR59, measured with first pages); a TreeViewCondition with row security; linux-x64; budgets on slower hardware (one laptop, engines in WSL2 containers)
- Next: user review of HR-P4 and ⚑HR59 (needed by HR-P5); commit per repository on the user's OK

## 2026-12-10 · HR-P4 · building

- Built: step 3 (not committed, worktree .claude/worktrees/hr-p3/YFex.Cqrs at e196939): YFex.Cqrs TreeQuerySource<TKey, TRow> (ITreeSource over IDispatcher, built with TreeQuerySource.Create from the app's children, path-to and optional search queries; a failed query throws ErrorResultException) and TreeCacheTag.Of(parent) for TaggedBy (⚑HR58); step 2 (not committed, worktree .claude/worktrees/hr-p3/YFex.Data): YFexConnection.AfterCommitAsync (internal; runs after the outermost scoped transaction commits, dropped on rollback); HierarchyTable.Changes (ITreeChangeSink) fed every write's TreeChange after commit (⚑HR56); HierarchyTreeSource<TRow, TKey> from table.AsTreeSource(TreeViewCondition?) implementing ITreeSource and IHierarchySource: keyset pages on (order, key) with the list's size in the same round trip, deeper levels one ranked statement per level with NextOf, PathToAsync, SearchAsync (matches, then the missing ancestors), BelowAsync, PathOfAsync, ChildrenKeysAsync; TreeViewCondition delegate; step 1 (not committed, worktree .claude/worktrees/hr-p3/YFex at 02eb99d): core TreePage.NextOf (⚑HR54), ITreeChangeSink<TKey> (⚑HR56), HierarchyIndexTreeSource<TKey, TRow> (sibling-order pages with position+key cursors, MaxDepth with NextOf, PathToAsync, SearchAsync with ancestors, matcher for search and filters, sort refused, ⚑HR57), TreePageCache<TKey, TRow> + TreePageCacheOptions (⚑HR55: pages per scope, parent, view, cursor; evicts the changed parents' pages, pages listing them, the moved or removed node's subtree pages, paths through it, all searches)
- Decisions: user OK 2026-12-10 for the HR-P4 build details (core, Data, Cqrs names and behaviour as listed in the plan put to the user); user decided ⚑HR54–HR58; the request of ⚑HR58 to YFex.Messaging is in README Requests
- Deviations: MaxDepth > 1 reads one statement per level below the first (each parent's children ranked with ROW_NUMBER and cut at the limit), not one path-range statement (04 §1): a range to depth d under a wide parent reads every sibling's subtree
- Tests: core, YFex.Data.Hierarchies and YFex.Cqrs Release builds 0 errors, no new warnings (no tests yet: step 4)
- Next: step 4: tests on four engines, the 1 000 000-node budget run, AOT smoke

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑HR56, ⚑HR58

## 2026-12-10 · HR-P3 · committed

- Built: HR-P3 code committed in YFex.Data 7fab31e; design, decisions and log in YFex (this entry's commit)
- Commits: YFex.Data 7fab31e

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑HR54, ⚑HR55, ⚑HR57

## 2026-12-10 · HR-P3 · built

- Built: YFex.Data: RecursiveCte record and IQueryDialect.BuildRecursiveCte (default body: the standard WITH RECURSIVE), SqlDialect virtual + StartRecursiveCte, overrides for PostgreSQL (CYCLE … USING), Oracle (CYCLE … TO 'Y'), SQL Server (no RECURSIVE, OPTION (MAXRECURSION n+1)); YFex.Data.Hierarchies: HierarchyTable answers Descendants, Subtree, Ancestors, Level (also without a depth column), Below, moves (cycle and depth checks, depth column rewritten by key lists) and subtree removal for tables without a path, through the closure when present or the recursive CTE (HierarchyTable.Adjacency.cs); closure table kept by insert, add, move, remove and checked and repaired by VerifyAsync (HierarchyTable.Closure.cs); generator: [Hierarchy(Closure = true)] emits Tree.ClosureSchema (<table>_closure, pk, descendant index, two foreign keys) and passes it to Tree.For; tests AdjacencyTests, RecursiveCteTests, rows HrNodeRow, HrUnitRow, HrLinkRow; AOT smoke tree section without a path; design 02 §6, §7 rewritten to the built shape; all uncommitted, in the worktree .claude/worktrees/hr-p3/YFex.Data (detached at a36f211)
- Decisions: user OK 2026-12-10 for the build details: BuildRecursiveCte(RecursiveCte cte, string body) returning the whole statement, RecursiveCte(Name, Columns, Anchor, Step, KeyColumn, DepthColumn, MaxDepth = 32, StepCondition) with the dialect writing the guard name.depth < MaxDepth; a default interface body so outside implementations keep compiling; the body is a SELECT, rows of a cycle may repeat and are read through IN; adjacency rows depth-first in sibling order sorted in memory; moves check cycles upward from the new parent and the subtree's height, depth rewritten by key lists of at most 1 000; subtree removal by levels, deepest first; closure names pk_/ix_/fk_<table>_closure…, writes keep it, path tables keep using the path, Verify compares pairs and repair rewrites a node's; user decided ⚑HR51, ⚑HR52 and changed ⚑HR53 (nest where allowed, expand on SQL Server); SQL Server's no-nesting is read from the dialect's ProviderId as TextHierarchyPathStorage does (no new public member)
- Deviations: work moved to a worktree: the shared YFex.Data checkout did not compile while another session changed IFilterDialect and the engine dialects (same files as BuildRecursiveCte); my edits were taken back out of the shared checkout
- Gotchas: Oracle accepts the recursive WITH nested in an IN subquery; SQL Server needs matching anchor and step column types (both int levels); Oracle caps IN lists at 1 000 expressions, hence the key-list size
- Tests: YFex.Data.Hierarchies.Tests 70/70 (16 new engine tests on SQLite, PostgreSQL 17.12, SQL Server 2022 CU27-GDR, Oracle 23.26.4 Free; 4 new unit tests); YFex.Data.Tests 471/471 on the same engines; data.slnx Release 0 errors, no CS or IL warning; AOT smoke win-x64: only the documented ODP.NET warnings, 26 checks ok including the tree without a path
- Not verified: the recursive CTE's and the closure's cost on the 1 000 000-node tree (01 §2 estimates); row security inside the recursive CTE on SQL Server and Oracle spellings (WITH without RECURSIVE); a closure on a code-as-key table; linux-x64
- Next: user review of HR-P3; then HR-P4 build details and ⚑HR54–HR58

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑HR51, ⚑HR52; changed ⚑HR53 (nest the CTE in the caller's IN subquery where the engine allows it (PostgreSQL…)

## 2026-12-10 · HR-P2 · pushed

- Built: HR-P2 code YFex.Data 8cc13e2 (with FL-P3 step 5 1702c13) and core + docs YFex 78ae44d pushed to origin/main
- Commits: YFex.Data 8cc13e2; YFex 78ae44d (pushed with origin/main at 235d26f)
- Next: HR-P3 (recursive CTE, closure), then HR-P4 (ITreeSource); HR-P6 waits on YFex.Persistence ⚑HR38 (ordered scan, batch write, batch get not built)

## 2026-12-10 · HR-P2 · built

- Built: YFex.Data.Hierarchies (attributes, IHierarchyPathStorage + TextHierarchyPathStorage, HierarchyTable<TRow, TKey>: children pages, descendants, subtree, ancestors, level, BelowAsync, InsertAsync, AddAsync, MoveAsync, RemoveAsync, ReorderAsync, VerifyAsync; HierarchyWriteException, HierarchyVerifyResult); core IHierarchyWriter<TKey>; generator: [Hierarchy] rows get the parent FK, ix_<table>_children, ux_<table>_path, an OrdinalString(n, ascii) path, Tree (columns, SchemaSql, For) and a reader + shape, YFHR001–006; ColumnType.OrdinalString(n, ascii) (⚑HR49); tests/YFex.Data.Hierarchies.Tests; AOT smoke tree section; all uncommitted (steps 1–4 below)
- Deviations: every write locks its parent rows first (one UPDATE per parent, in key order when keys compare), then reads siblings and the subtree, as 02 §4.2 says; step 3 had read first and locked parents with one IN statement; the moved node's parent and order are set in the subtree-rewrite statement so the depth check holds per row; lift-children puts the children at the node's place, as HierarchyIndex does; VerifyAsync reads the tree columns as raw values (a path that no longer parses is reported, not thrown) and walks in memory (02 §5 says level by level in SQL); MaxMoveRows is settable (Tree.For returns the built table)
- Gotchas: the depth check rejected moves done as two statements (depth, then parent) on PostgreSQL, SQL Server and Oracle; SQL Server seeks a parameterized IN list in parameter order, so a move 1→2 and a move 2→1 deadlocked on the parents; without RCSI a SELECT holding an S lock on ix_children during its key lookup deadlocked with a concurrent move under the same parent; Oracle Free refuses bursts of unpooled sessions (ORA-12516); the WSL VM stops when the linuxKit exec that started the containers ends (containers exit 255), so a background exec must hold it; once the VM stalled for 4 minutes (Oracle: time drifted 235 s) and SQL Server tests timed out
- Tests: YFex.Data.Hierarchies.Tests 50/50 on SQLite, PostgreSQL 17.12, SQL Server 2022 CU27-GDR (16.0.4315.2), Oracle 23.26.4 Free (Docker in WSL2), 6 consecutive full runs clean and the concurrent-move test 8 more times; YFex.Data.Tests 466/466 with the same engines; YFex.Data.EntityFramework.Tests 41/41; YFex.Data.Tenancy.Tests 13/13; YFex.Data.Localization.Tests 7/7; YFex.Tests 1683/1683; data.slnx Release 0 errors; AOT smoke win-x64: no YFex trim/AOT warning (MemoryPack and ODP.NET only, as documented), 25 checks ok, tree section included
- Not verified: database-generated keys in InsertAsync; adjacency-only tables beyond children and level pages; code-as-key tables on the server engines (generator tests only); query plans of the generated statements (09 measured the shapes, not this code); SQL Server with READ_COMMITTED_SNAPSHOT; 04 §7 budgets (HR-P4); AOT and tests on linux-x64
- Next: user review and commit of HR-P2 (YFex.Data and the core IHierarchyWriter); then HR-P3 (recursive CTE, closure) and HR-P4

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑HR50

## 2026-12-10 · HR-P2 · building

- Built: step 3 (not committed): core IHierarchyWriter<TKey> (YFex/src/YFex/Hierarchies); YFex.Data.Hierarchies HierarchyTable<TRow, TKey> (ChildrenAsync keyset pages, DescendantsAsync, SubtreeAsync, AncestorsAsync, LevelAsync, BelowAsync, InsertAsync, AddAsync, MoveAsync, RemoveAsync, ReorderAsync, VerifyAsync), HierarchyWriteException, HierarchyVerifyResult; generator emits Tree.For(connection) and a private subclass for struct keys; YFex.Data InternalsVisibleTo YFex.Data.Hierarchies (ParameterWriter for the insert); step 2 (not committed): YFex.Data.Generator reads [Hierarchy] rows (DataTableParser.Hierarchy.cs, HierarchyEmitter.cs, HierarchyDiagnostics.cs): parent FK fk_<table>_parent, indexes ix_<table>_children (parent, order?, key) and unique ux_<table>_path in Schema; path column (and a code-as-key key) OrdinalString(n, ascii: true); nested Tree class with Key, Parent, Path, Depth, ChildCount, Order columns and SchemaSql (⚑HR46); YFHR001–YFHR006; DataRowGenerator emits a reader and shape for every [Hierarchy] row (⚑HR47); step 1 (not committed): src/YFex.Data.Hierarchies (in data.slnx): [Hierarchy] (Closure), [HierarchyParent], [HierarchyPath], [HierarchyDepth], [HierarchyChildCount], [HierarchyOrder]; IHierarchyPathStorage and TextHierarchyPathStorage (02 §8); ColumnType.OrdinalString(maxLength, ascii) with SQL Server Latin1_General_100_BIN2_UTF8 and Oracle varchar2(n byte) for ASCII ordinal columns (⚑HR49)
- Decisions: user OK 2026-12-10 for the step 3 build details: YFex.Data InternalsVisibleTo YFex.Data.Hierarchies (ParameterWriter for the insert); refusals are HierarchyWriteException with Code, a fourth code hierarchy.too-deep (deeper than 32 levels), a missing node throws KeyNotFoundException; BelowAsync (async: may read the node path first) instead of Below, paths read are kept per table object (one unit of work); Tree.For only for struct keys (⚑HR42); moves refused on code-as-key tables, adjacency-only tables get no descendant, ancestor or subtree-move until HR-P3, database-generated keys not supported by InsertAsync yet; VerifyAsync reads the table into memory, sibling renumbering is one UPDATE per sibling, sibling orders may go below zero; a move updates both parents in one statement before the subtree rewrite (same lock order for concurrent moves); user OK 2026-12-10 for the step 2 build details: names ix_<table>_children, ux_<table>_path, fk_<table>_parent, ck_<table>_depth; the parent foreign key is part of Schema (a module version adds it, SchemaAssert.InSync compares it); a code-as-key key column is OrdinalString(n, ascii); a tree attribute on a row without [Hierarchy] is YFSCH110 (warning); [Hierarchy(Closure = true)] is read, nothing emitted until HR-P3; step 3 names: core IHierarchyWriter<TKey> (AddAsync, MoveAsync, RemoveAsync, ReorderAsync returning TreeChange<TKey>; ApplyAsync in HR-P7); HierarchyTable<TRow, TKey> from generated Tree.For(connection) with ChildrenAsync, DescendantsAsync, SubtreeAsync, AncestorsAsync, LevelAsync, Below, InsertAsync, MoveAsync, RemoveAsync, ReorderAsync, VerifyAsync → HierarchyVerifyResult; codes hierarchy.has-children, hierarchy.move-too-large, hierarchy.cycle; user OK 2026-12-10 for the step 1 build details: move SQL (concatenation and substring) lives in TextHierarchyPathStorage, picked from the dialect's ISchemaDialect provider, so IQueryDialect gets no move members (only BuildRecursiveCte, HR-P3); Ancestors matches the path column on its prefixes (path IN (…)) instead of keys parsed from the path; parameters named hp<n>, skipping names the caller's builder holds; Descendants and Ancestors take a separator (default /) for code-as-key tables; an empty path is the place above the roots; MoveRewrite takes prefixes ending in the separator and never binds an empty one (Oracle '' is NULL)
- Tests: after step 3: YFex.Data.Tests 395/395 (26 skipped), YFex.Data.EntityFramework.Tests 41/41, YFex.Tests Hierarchies 91/91 Release; SQLite smoke run in a scratch project (insert, children pages, subtree, descendants to a depth, ancestors, level, BelowAsync, move, cycle and has-children refusals, reorder, Verify with repair, lift children, subtree delete with foreign keys on) all as expected, not a test yet; earlier: YFex.Data.Tests 395/395 (26 skipped) and YFex.Data.EntityFramework.Tests 41/41 Release after step 2; data.slnx Release build 0 errors; a scratch project with valid and invalid [Hierarchy] rows printed the schema, SchemaSql and readers and raised YFHR001–006 (not a test yet); step 1: Release build 0 errors (YFex.Data.Hierarchies, SqlServer, Oracle); probe of the SQL each engine gets (scratchpad, not a test)
- Not verified: no hierarchy tests yet (step 4); PostgreSQL, SQL Server and Oracle have not run the SQL; concurrent moves; identity keys (InsertAsync writes the path with the row); AOT publish of YFex.Data.Hierarchies
- Next: step 4 (tests on four engines, AOT smoke)

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑HR49

## 2026-12-09 · docs · decided

- Decisions: changed ⚑HR44 (value-object columns first, in YFex.Data (data-schema ⚑DS35); HR-P2 then maps c…); user decided ⚑HR45–HR48

## 2026-12-09 · HR-P1 · pushed

- Built: HR-P1 code b113497 and docs 5850b39 pushed to origin/main
- Commits: YFex b113497, 5850b39 (pushed with origin/main at 998edda)

## 2026-12-09 · HR-P1 · built

- Built: core src/YFex/Hierarchies: IHierarchyKey<TSelf> + AncestorEnumerator, HierarchyPath<TKey> (+ JSON converter), HierarchyRange, HierarchyIndex<TKey> (MoveCheck, RemoveMode, JSON converter), IHierarchySource<TKey>, ITreeSource<TKey, TRow>, TreeNodeInfo, TreeItem, TreeRequest, TreePage, TreeChange<TKey>; TenancyPath implements IHierarchyKey (text + length storage, PathText, SelfAndAncestors); AOT smoke src/YFex.Hierarchies.AotSmoke (in yfex.slnx)
- Decisions: user OK 2026-12-09 for the build details: TreeChange as a closed record (Node on the base, JSON $type) instead of a union; HierarchyRange a record struct (High null = all, for the root) instead of a tuple; HierarchyIndex keeps sibling links, so ChildrenOf is a struct enumerator with Count; node depth 0 at the top as Data's column; Add false when present, Remove false when missing, Move throws unless CanMove is Ok; Below keeps unknown nodes; JSON keys + parent positions depth-first; IHierarchySource.BelowAsync instead of ExpandAsync(HierarchyFilter); HierarchyPath strict canonical parse, keys with / refused, FromKeys; walks end at the root
- Deviations: 05 §1, §3, §4, §5 and 04 §1 sketches updated to the built shapes (⚑HR42, ⚑HR43 and the decisions above); IHierarchyEvent and IHierarchyWriter not built (HR-P2, HR-P7)
- Tests: YFex.Tests Hierarchies 91/91 (IsWithin table shared by TenancyPath, HierarchyPath, an AccountCode key; range bounds for / and .; HierarchyIndex cycle, depth, remove modes, 1 000 000-node build under 1 s; 0 B walks), Tenancy 44/44, whole suite 1580/1580 Release; core Release build 0 warnings; AOT smoke win-x64 publish 0 warnings, run ok, 1 000 000 nodes in 27 ms
- Not verified: AOT smoke on linux-x64 and macOS; the 1 s build budget on a slower machine (27 ms AOT, under 1 s in Debug tests here)
- Next: HR-P2 (YFex.Data.Hierarchies) and HR-P6; filters FL-P7 maps HierarchyFilter onto IHierarchySource.BelowAsync and IHierarchyKey

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑HR41, ⚑HR42, ⚑HR43

## 2026-12-09 · HR-P0 · built

- Built: spikes (a), (a2), (b), (c) and the 04 §7 database rows on a 1 000 000-node tree with 1 000 000 products, on PostgreSQL 17.12, SQL Server 2022 CU27, SQLite 3.46.1 and Oracle 23.26 Free (Docker in WSL2 via linuxKit) plus a headless YDataGrid run; results in 09-p0-spikes.md; design fixed in 01 §2, 01 §5, 02 §2, 02 §3.1, 02 §4.2, 02 §8, 04 §7, 05 §4; ⚑HR41 opened; throwaway code in _ignore/hierarchies-p0-spikes
- Deviations: (c) used a throwaway FlatTree list instead of ObservablePagedCollection segments, headless Avalonia 12.1.4 (no GPU); the tree's deepest level is 11, not 12; SQLite ran in process on the Windows disk, the server engines in containers on the same laptop (times vary up to 2x between runs, ranges given)
- Gotchas: Oracle NVARCHAR2 binds (DbType.String) make the path range a full scan; Oracle NLS_COMP=LINGUISTIC with a linguistic NLS_SORT returns no rows; column COLLATE BINARY needs MAX_STRING_SIZE=EXTENDED (ORA-43929); PostgreSQL generic plans lose LIKE's index and misplan the semi-join page (848 ms); subquery bounds misplan on PostgreSQL, SQL Server and Oracle; SQL Server escalates a 10 000-row move to OBJECT X; Microsoft.Data.Sqlite retries SQLITE_BUSY until CommandTimeout, not busy_timeout
- Tests: no test suite (spikes): medians of 30 runs after 5 warm-ups, interleaved rounds for (a2); every (a2) variant returned the expected product count on four engines
- Not verified: scoped (scope, path) index; Oracle covering (path, id) index together with the unique constraint on path; PostgreSQL keyset paging under a 50 000-child parent; desktop rendering of the grid expand (HR-P5); recursive CTE and closure shapes of 01 §2 (HR-P3)
- Next: HR-P1; ⚑HR41 waits on the user before HR-P2

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑HR19, ⚑HR38, ⚑HR23, ⚑HR24, ⚑HR26, ⚑HR29–HR34, ⚑HR36, ⚑HR37, ⚑HR39, ⚑HR40, ⚑HR27, ⚑HR11; changed ⚑HR25 (writes return TreeChange<TKey> (a value, always); publishing it as YFex.Messagi…)
- Next: HR-P0 (all ⚑HR1–HR40 answered; design approved 2026-12-09 by the user)

## 2026-12-08 · docs · decided

- Decisions: changed ⚑HR28 (key type → IsWithin in memory, ⚑HR15 (the table's mapping picks one of three key kinds: app-assigned id (sequence blo…); key of a mapped hierarchy → semi-join through it…); user decided ⚑HR35, ⚑HR12–HR14, ⚑HR18, ⚑HR16, ⚑HR17, ⚑HR20–HR22

## 2026-12-07 · docs · decided

- Decisions: user decided ⚑HR1–HR6, ⚑HR7–HR9; changed ⚑HR10 (not used now; path storage goes through a per-engine contract in YFex.Data.Hier…)

## 2026-12-05 · docs · built

- Built: design 01–08, decisions ⚑HR1–HR39 (all open), Phases HR-P0–HR-P8 with Needs, Ecosystem fit for every library of
  the map; requests recorded with owners: filters ⚑FL71 (⚑HR35), data-and-logic ⚑DG132 (⚑HR36), data-schema README
  requests table (⚑HR37), YFex.Persistence README requests section (⚑HR38), the event-sourcing design part 02 (⚑HR39); atlas finding
  F53 (duplications D1–D3, D5)
- Decisions: none answered; the user asked (filters ⚑FL37 discussion) for one pattern for trees across relational,
  NoSQL and event sourcing, used by filters, Data's query builder and tree grids, and where it should live (their first
  guess: YFex.Data)
- Not verified: no spike run yet (HR-P0); API names in 02–07 are sketches, not checked against source beyond the survey
  in 06
- Next: HR-P0
