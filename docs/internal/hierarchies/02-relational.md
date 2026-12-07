# 02 — Relational storage (YFex.Data)

Package `YFex.Data.Hierarchies` in the YFex.Data repository (⚑HR1), on top of the `[DataTable]` generator, `IQueryDialect`,
`QueryParameterBuilder` and the DDL dialects (data-schema design). Code here is `// (sketch)`: names are checked against
source when HR-P2 starts.

## 1. One mapping convention for hierarchical rows (⚑HR12)

A table becomes a hierarchy by marking its row; the generator knows the columns and emits indexes, DDL and a typed `Tree`
accessor. No convention by column name.

```csharp
// (sketch)
[DataTable("category"), Hierarchy]
public sealed partial record CategoryRow(
    [property: Key] CategoryId Id,
    [property: HierarchyParent] CategoryId? ParentId,          // truth; FK to category(id), null for roots
    [property: HierarchyPath] HierarchyPath<CategoryId> Path,  // maintained: "12/57/203"
    [property: HierarchyDepth] short Depth,                    // maintained: 0 for roots
    [property: HierarchyChildCount] int ChildCount,            // maintained, optional
    [property: HierarchyOrder] int SortOrder,                  // optional sibling order (⚑HR17)
    string Name);
```

| Column | Required | Maintained by | Notes |
|---|---|---|---|
| parent | yes | the app (through `Tree` writes) | FK to the key, `ON DELETE NO ACTION`; nullable for roots |
| path | yes (default model) | library | binary collation, unique |
| depth | recommended | library | lets "to depth *d*" and "level *d*" use an index |
| child count | optional | library | without it, Q2 is a correlated `EXISTS` per row of the page |
| sibling order | optional | the app (positions), library (gaps) | without it, children sort by the view's sort or the key |
| scope | optional | the app | a tenancy column (`TenancyPath`) leads every index when the table is shared by tenants (row security) |

A table with only `[HierarchyParent]` is an adjacency-only hierarchy: queries use the recursive CTE (§6) and moves are one
row. A table may add `[Hierarchy(Closure = true)]` for the closure table (§7).

## 2. Indexes and DDL

Emitted by the generator into the schema model, so every engine's DDL renderer writes them:

| Index | Columns | Serves |
|---|---|---|
| children | `(scope?, parent_id, sort_order?, id)` | Q1 keyset pages, Q2 counts when `child_count` is absent |
| path | `(scope?, path)` unique, include `depth` where the engine supports `INCLUDE` | Q3 range, Q7 order, move |
| depth (optional) | `(scope?, depth, path)` | "all nodes of level *d*" (a grid's level filter, reports by level) |
| closure | `(ancestor_id, depth, descendant_id)` PK + `(descendant_id, depth)` | Q3, Q4 when the closure is on |

Per engine: PostgreSQL declares `path` `COLLATE "C"`; SQL Server `varchar(900) COLLATE Latin1_General_100_BIN2_UTF8`;
SQLite needs nothing (`BINARY` is the default); Oracle `VARCHAR2(900 BYTE)` with binary comparison (the default
`NLS_COMP`). A check constraint keeps the cheap invariants: `depth >= 0`, `(parent_id IS NULL) = (depth = 0)`.

## 3. Queries

The generated accessor writes parameterized SQL through the dialect; each method returns the `SqlQuery` (to compose with
`SqlQueryBuilder`) or runs it.

```csharp
// (sketch) generated for CategoryRow
CategoryRow.Tree.Children(parent, after: lastKey, limit: 200);         // Q1: keyset page, child_count in the row
CategoryRow.Tree.Descendants(node, maxDepth: 2);                       // Q3: path range (+ depth ≤)
CategoryRow.Tree.SubtreeOf(node);                                      // node + descendants
CategoryRow.Tree.Ancestors(path);                                      // Q4: keys parsed from the path, IN (…)
CategoryRow.Tree.Level(depth: 1);                                      // all nodes of a level
CategoryRow.Tree.Below(Columns.CategoryId, nodes);                     // predicate for another table (§3.1)
```

### 3.1 Filtering another table by a node (`Below`)

`product.category_id` holds only the key. "Products below beverages" is one statement with a semi-join; the app never
expands the subtree:

```sql
-- PostgreSQL / SQLite / Oracle / SQL Server alike
WHERE p.category_id IN (
  SELECT c.id FROM category c
  WHERE c.path >= @lo AND c.path < @hi        -- bounds from the node's path, read once and cached (§3.3)
     OR c.id = @node)
```

When the node's path is not known yet, the bounds come from a subquery (`(SELECT path || '/' FROM category WHERE id =
@node)`); the engines plan both as a range seek. This is the resolution ⚑HR28 proposes for `HierarchyFilter<T>` when `T` is
the key of a mapped hierarchy (the request to filters, README Requests).

### 3.2 Counts and subtree totals

- Children count: the `child_count` column (Q2), or `COUNT(*) GROUP BY parent_id` over the page's keys when absent.
- Subtree totals for a grid's rollup columns ("balance of 1.01 including sub-accounts"): one `GROUP BY` over the path range
  joined to the facts, computed per expanded node on demand, or kept by a projection for hot trees (⚑HR18).

### 3.3 Path lookups

Ancestors and `Below` need a node's path. The accessor keeps a small per-request cache `key → path` filled by every row
it reads (rows carry their path), so "reveal node" and repeated filters cost no extra query.

## 4. Writes: insert, move, delete, reorder

### 4.1 Insert (⚑HR15)

`path = parent.path + '/' + id`, `depth = parent.depth + 1`, `parent.child_count + 1`, in one transaction. The key must be
known before the insert: keys from a sequence block (`IQueryDialect.BuildNextSequence` exists) or `Guid` v7. With an
identity column the library inserts, then updates the path (two statements, same transaction).

### 4.2 Move (⚑HR16)

```sql
-- move 57 (path 12/57) under 90 (path 3/90); every descendant of 57 follows
-- 1. guard: the new parent is not inside the moved subtree (cycle) → 3/90 is not within 12/57
-- 2. one statement rewrites the subtree
UPDATE category
SET path  = @newPrefix || SUBSTRING(path, @oldLen + 1),     -- dialect: SUBSTRING / SUBSTR, || / +
    depth = depth + @depthDelta
WHERE path = @old OR (path >= @lo AND path < @hi);
-- 3. parent_id of 57 := 90; child_count: old parent − 1, new parent + 1
```

- Cost: one indexed range update of the subtree's rows; no row outside the subtree changes (unlike nested sets).
- Locks: rows are updated in path order; the two parents' rows are locked first in key order, so two concurrent moves
  cannot deadlock on the parents.
- Large subtrees (≥ a configured row count, default 50 000): the move runs as batches in path order inside the same
  transaction, or is refused with `hierarchy.move-too-large` so the app can schedule it through YFex.Jobs (⚑HR16).
- The move returns a `TreeChange.Moved(key, oldPath, newPath)` (05 §5) for caches and live grids.

### 4.3 Delete

Refuses a node with children (`hierarchy.has-children`) unless asked to delete the subtree (one path-range delete,
children first is not needed with `NO ACTION` deferred to the statement end on PostgreSQL and SQL Server; SQLite and
Oracle delete in reverse path order) or to re-parent the children to the deleted node's parent (a move per child).

### 4.4 Sibling order (⚑HR17)

`sort_order` integers with gaps of 1 024. Inserting between two siblings takes the midpoint; when no gap is left, the
library renumbers that parent's children (one statement). Lexicographic fractional keys ("lexorank") are rejected:
unbounded growth and hard to read.

## 5. Integrity

| Invariant | Kept by |
|---|---|
| parent exists | FK |
| no cycle | move guard (§4.2); insert cannot create one |
| `path = parent.path + '/' + id`, `depth = parent.depth + 1` | library writes; `Tree.Verify()` |
| `child_count` = real count | library writes; `Tree.Verify()` |
| one root per scope (when the app wants it) | the app's rule (YFex.Rules or a unique filtered index) |

`Tree.Verify(repair: false)` checks the invariants level by level (a recursive walk from the roots comparing the stored
path with the computed one) and reports the first *n* bad rows; with `repair: true` it rewrites them. It runs after a
bulk import, after a restore, or on a schedule through a YFex.Jobs job; a bulk import (`IBulkRow`) writes parents and
fills paths afterwards with one `Verify(repair: true)`. Triggers are not used (⚑HR13): four engines, hidden logic.

## 6. Recursive CTE per dialect (⚑HR14)

For adjacency-only tables and the verifier. `IQueryDialect` gains `BuildRecursiveCte(name, columns, anchor, step)`:

| Engine | Spelling |
|---|---|
| PostgreSQL, SQLite | `WITH RECURSIVE t(id, depth) AS (anchor UNION ALL step) …`; PostgreSQL 14+ `CYCLE id SET is_cycle USING route` |
| SQL Server | `WITH t(id, depth) AS (…)` (no `RECURSIVE`), `OPTION (MAXRECURSION n)` at the end of the outer statement |
| Oracle | `WITH t(id, depth) AS (…)` (column list required), `CYCLE id SET is_cycle TO 'Y' DEFAULT 'N'` |

Every generated recursion carries `depth < @maxDepth` in the step (default 32, `HierarchyPath`'s limit) so a corrupt
cycle ends. YFex.Data's row-security rewriter already walks `WITH RECURSIVE` bodies (`RowSecurityRewriter.cs:133`), so
row security keeps applying inside the recursion.

## 7. Closure table (⚑HR9)

`category_closure(ancestor_id, descendant_id, depth)`, one row per pair including `(n, n, 0)`. Maintained by the same
write methods: insert adds `depth(n)+1` rows; a move deletes the pairs that link the subtree to its old ancestors and
inserts the cross product with the new ones (two statements). Offered for DAGs (several parents: the parent column becomes
a link table) and for SQL that joins every ancestor; never the default.

## 8. Native types (⚑HR10)

`ltree` and `hierarchyid` are not used in the first phases: they exist in one engine each, need driver types and give
nothing the range predicate does not. Later, a dialect may store `HierarchyPath` as `ltree` (GiST index, `<@`) behind the
same accessor; the contract does not change.

## 9. EF Core and MongoDB

- **EF Core** (`YFex.Data.EntityFramework`): the same marked columns; `Tree` methods return `IQueryable` predicates
  (`c => string.Compare(c.Path, lo) >= 0 && string.Compare(c.Path, hi) < 0`, translated to the range on the four
  providers); moves run the §4.2 statement through `ExecuteUpdate`. EF's own SQL Server `HierarchyId` package is not used
  (one engine, ⚑HR10).
- **MongoDB** (`YFex.Data/src/YFex.MongoDb`): a document per node with `parentId`, `path`, `depth`; index `{ path: 1 }`;
  descendants by the same range (`{ path: { $gte: lo, $lt: hi } }`), not by `$regex` or `$graphLookup` (⚑HR11).
