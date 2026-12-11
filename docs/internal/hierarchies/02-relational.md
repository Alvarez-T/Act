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

**Code as key.** When the key's type implements `IHierarchyKey<T>` (an `AccountCode` such as `002.111.244`, 01 §4), the
key is its own path: the row has no `[HierarchyPath]` column, the parent is the code without its last segment (still a
`[HierarchyParent]` column with its FK, so integrity stays checkable), and `[HierarchyDepth]` is optional. Moving such a
node changes its key and every descendant's, and every foreign key that points at them: the generator reports a warning
when a table is mapped this way, and the app uses it only for codes that never change (otherwise the key is an id and
the code an ordinary column).

```csharp
// (sketch)
[DataTable("account"), Hierarchy]
public sealed partial record AccountRow(
    [property: Key] AccountCode Code,                          // "002.111.244": key and path
    [property: HierarchyParent] AccountCode? ParentCode,       // "002.111"; FK to account(code)
    string Name);
```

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
`NLS_COMP`). A check constraint keeps the cheap invariants: `depth >= 0`, `(parent_id IS NULL) = (depth = 0)`. On SQL
Server the schema model gives every `[Hierarchy]` table `ALTER TABLE … SET (LOCK_ESCALATION = DISABLE)` (⚑HR41, §4.2).

Two binding rules keep the range a seek (09 §1): path values are bound as `varchar` (`DbType.AnsiString`), because an
Oracle `NVARCHAR2` bind converts the column into a full scan and a SQL Server `nvarchar` bind converts every row read;
and Oracle tree statements run with `NLS_SORT = BINARY` (ODP.NET's default), because a linguistic `NLS_SORT` sorts
`ORDER BY path` out of index order and, with `NLS_COMP = LINGUISTIC`, makes the range a full scan that returns no rows.
A column-level `COLLATE BINARY` would make this independent of the session but needs `MAX_STRING_SIZE = EXTENDED`.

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

The bounds are always parameters computed from the node's path, which comes from the per-request cache (§3.3) or one
point read first; never from a subquery: with bounds unknown at plan time PostgreSQL misestimates the range and pages by
walking the other table's key (935 ms for 10 categories), SQL Server seeks on one bound only, Oracle hashes (09 §2). For
the same reason PostgreSQL plans tree statements with their values: unprepared, as YFex.Data runs commands, or with
`plan_cache_mode = force_custom_plan` where an app turns on Npgsql auto-prepare. Measured against the expanded list, the
semi-join is as fast or faster at 10, 1 000 and 100 000 categories on PostgreSQL, SQL Server and SQLite, and ties on
Oracle once the list's own expansion is counted (09 §2). This is the resolution ⚑HR28 gives `HierarchyFilter<T>` when `T`
is the key of a mapped hierarchy (the request to filters, README Requests).

### 3.2 Counts and subtree totals

- Children count: the `child_count` column (Q2), or `COUNT(*) GROUP BY parent_id` over the page's keys when absent.
- Subtree totals for a grid's rollup columns ("balance of 1.01 including sub-accounts"): one `GROUP BY` over the path range
  joined to the facts, computed per expanded node on demand, or kept by a projection for hot trees (⚑HR18).

### 3.3 Path lookups

Ancestors and `Below` need a node's path. The accessor keeps a small per-request cache `key → path` filled by every row
it reads (rows carry their path), so "reveal node" and repeated filters cost no extra query.

## 4. Writes: insert, move, delete, reorder

### 4.1 Insert (⚑HR15)

`path = parent.path + '/' + id`, `depth = parent.depth + 1`, `parent.child_count + 1`, in one transaction. The table's
mapping picks one of three key kinds:

| Key kind | Mapped as | Insert |
|---|---|---|
| app-assigned id (recommended) | `[Key]` from a sequence block (`IQueryDialect.BuildNextSequence` exists; the app reserves a block of ids and hands them out in memory) or a `Guid` v7 | one statement, path written with the row |
| identity column | `[Key]` generated by the database | insert, then update the path: two statements, same transaction |
| code that is its own path | `[Key]` whose type implements `IHierarchyKey<T>` (§1, code as key) | one statement; nothing to compute, the library checks that the parent code exists |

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
  cannot deadlock on the parents. PostgreSQL and Oracle lock only the moved rows; SQLite holds its one database write
  lock; on SQL Server, where a move of more than about 5 000 rows would escalate to an exclusive table lock, the table is
  created with `LOCK_ESCALATION = DISABLE` (§2), so the move holds row locks only, about three key locks per moved node
  (⚑HR41, 09 §3); READ_COMMITTED_SNAPSHOT is recommended so readers of the moved rows do not wait either.
- Measured (09 §3): 10 000 nodes in 0.1–0.55 s, 100 000 in 1.5–3.4 s, one statement on every engine.
- Large subtrees (≥ a configured row count, default 50 000, about a second on the server engines): refused with
  `hierarchy.move-too-large` so the app can schedule it through YFex.Jobs (⚑HR16). Batches inside the same transaction
  were measured and give nothing: slower, same locks.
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

`VerifyAsync(repair: false)` reads the tree columns of every row as stored values (a path that no longer parses is a problem to report), walks the tree from the roots in memory comparing each stored path, depth and child count with the computed ones, and reports the first *n* bad rows; with `repair: true` it rewrites them. It runs after a
bulk import, after a restore, or on a schedule through a YFex.Jobs job; a bulk import (`IBulkRow`) writes parents and
fills paths afterwards with one `Verify(repair: true)`. Triggers are not used (⚑HR13): four engines, hidden logic.

## 6. Recursive CTE per dialect (⚑HR14)

For adjacency-only tables (⚑HR52: `VerifyAsync` stays in memory). `IQueryDialect.BuildRecursiveCte(RecursiveCte cte, string body)`
returns the whole statement; `RecursiveCte(Name, Columns, Anchor, Step, KeyColumn, DepthColumn, MaxDepth = 32, StepCondition)`
names the parts, and the dialect writes the guard `name.depth < MaxDepth` as the step's `WHERE`, so a cycle in the data ends.
The interface's default body is the standard form, so an implementation outside `SqlDialect` keeps compiling.

| Engine | Spelling |
|---|---|
| SQLite | `WITH RECURSIVE t(id, depth) AS (anchor UNION ALL step WHERE … t.depth < 32) body`; the guard only |
| PostgreSQL | the same, then `CYCLE id SET t_cycle USING t_route` (14+) |
| SQL Server | `WITH t(id, depth) AS (…) body OPTION (MAXRECURSION 33)` (no `RECURSIVE`, no cycle clause) |
| Oracle | `WITH t(id, depth) AS (…) CYCLE id SET t_cycle TO 'Y' DEFAULT 'N' body` (column list required) |

The body is a `SELECT`: Oracle allows no `WITH` before `UPDATE` or `DELETE`, and SQL Server's statement ends with its
option. Rows of a cycle may come more than once (until the guard on SQLite and SQL Server, once more flagged on PostgreSQL
and Oracle), so `HierarchyTable` always reads the expression through `key IN (…)` and returns rows depth-first in sibling
order, sorted in memory. Without a path, a move reads the subtree's keys once (cycle check upward from the new parent,
height for the depth limit) and rewrites a depth column by key lists of at most 1 000 (Oracle's `IN` limit); a subtree
delete removes the rows level by level, the deepest first. `BelowAsync` nests the statement in the caller's `IN` on
PostgreSQL, SQLite and Oracle; SQL Server allows no `WITH` in a subquery, so there the subtree's keys are read first and
listed (⚑HR53). YFex.Data's row-security rewriter already walks `WITH RECURSIVE` bodies (`RowSecurityRewriter.cs:133`).

## 7. Closure table (⚑HR9, ⚑HR51)

`[Hierarchy(Closure = true)]` adds `Tree.ClosureSchema`: `<table>_closure(ancestor, descendant, depth)`, one row per pair
including `(n, n, 0)`, primary key `pk_<table>_closure (ancestor, depth, descendant)`, index
`ix_<table>_closure_descendant (descendant, depth)`, foreign keys `fk_<table>_closure_ancestor` and `_descendant` to the
key; the app installs it with the table. The same writes keep it: insert adds the parent's pairs one level deeper and
`(n, n, 0)` (one `INSERT … SELECT`); a move deletes the pairs that link the subtree to its old ancestors and inserts the
cross product with the new ones (two statements); a removal deletes the pairs first. A table without a path answers every
question through it, `Below` included as a semi-join on every engine; a table with a path keeps using the path. `Verify`
compares each row's pairs with its chain of ancestors and repair rewrites them. Single parent only: a DAG link table and its
writes wait until an app needs one (⚑HR51); never the default.

## 8. Native types (⚑HR10)

`ltree` and `hierarchyid` are not used in the first phases: they exist in one engine each, need driver types and give
nothing the range predicate does not. So that one can be added per database later, every place that touches the path
column goes through one contract in `YFex.Data.Hierarchies`, built in HR-P2 with the plain-text storage as its only
implementation:

```csharp
// built (HR-P2 step 1): members write condition text into the caller's SQL and add values to its parameters (⚑HR48)
public interface IHierarchyPathStorage
{
    bool CanStore(Type keyType);                                         // e.g. hierarchyid: integer keys only
    ColumnType PathColumn(int maxLength);                                // text: OrdinalString(n, ascii: true) (§2, ⚑HR49)
    void Descendants(StringBuilder sql, QueryParameterBuilder parameters, string pathColumn, string pathText,
        bool includeSelf, string? depthColumn = null, int? maxDepth = null, char separator = '/');    // §3, §3.1
    void Ancestors(StringBuilder sql, QueryParameterBuilder parameters, string pathColumn, string pathText,
        char separator = '/');                                           // §3 Q4: path IN (its prefixes)
    void MoveRewrite(StringBuilder sql, QueryParameterBuilder parameters, string pathColumn,
        string oldPrefix, string newPrefix);                             // §4.2: the engine's concatenation and substring
}
```

| Storage | Column | Descendants | Status |
|---|---|---|---|
| text (default, all four engines) | `varchar` with binary collation (§2) | ordinal range (01 §5) | HR-P2 |
| PostgreSQL `ltree` | `ltree`, GiST index | `path <@ @p` | later, on request |
| SQL Server `hierarchyid` | `hierarchyid`, depth-first index | `path.IsDescendantOf(@p) = 1` | later, on request |

The generated accessor (§3), the writes (§4), `Verify` (§5) and `Below` (§3.1) call the storage and never spell path SQL
themselves, so a native storage changes no caller and no core contract (`HierarchyPath` stays text in memory). A storage
refuses key types it cannot hold with a generator diagnostic.

## 9. EF Core and MongoDB

- **EF Core** (`YFex.Data.EntityFramework`): the same marked columns; `Tree` methods return `IQueryable` predicates
  (`c => string.Compare(c.Path, lo) >= 0 && string.Compare(c.Path, hi) < 0`, translated to the range on the four
  providers); moves run the §4.2 statement through `ExecuteUpdate`. EF's own SQL Server `HierarchyId` package is not used
  (one engine, ⚑HR10).
- **MongoDB** (`YFex.Data/src/YFex.MongoDb`): a document per node with `parentId`, `path`, `depth`; index `{ path: 1 }`;
  descendants by the same range (`{ path: { $gte: lo, $lt: hi } }`), not by `$regex` or `$graphLookup` (⚑HR11).
