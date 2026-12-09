# 01 — Storage models and the recommended default

## 1. What every tree consumer asks

The same seven questions come from filters (⚑FL37), Data's query builder, tree grids, reports, tenancy and settings. A storage
model is good or bad only by how it answers them.

| # | Question | Who asks |
|---|---|---|
| Q1 | children of a node, one page, in sibling order | tree grid expand, menus, file browser |
| Q2 | does the node have children, how many | the expand chevron, "12 sub-accounts" |
| Q3 | every descendant (optionally to depth *d*) | `HierarchyFilter.Below`, "expand all", subtree totals |
| Q4 | every ancestor, root first | breadcrumb, "reveal node", settings inheritance, permission "granted above" |
| Q5 | is A within B | `IsWithin` in memory, row security, scope checks |
| Q6 | move a subtree under another parent | reorganising categories, org charts |
| Q7 | depth-first order of a whole subtree | indented reports, export, chart of accounts |

## 2. The models compared

| Model | Stores | Q1 children | Q3 descendants | Q4 ancestors | Q6 move | Portable | Weak spot |
|---|---|---|---|---|---|---|---|
| adjacency list | `parent_id` | index seek | recursive CTE (one per level) | recursive CTE | 1 row | yes | Q3/Q4 cost grows with depth; every engine spells recursion differently |
| materialized path | `path` = ancestors' keys | `path` range + depth = d+1 (or `parent_id`) | **one index range** | **parse the path** → `IN (…)`, no query on structure | every row of the subtree (one statement) | yes | path length limit; moves rewrite the subtree |
| nested sets | `lft`, `rgt` | awkward (needs depth) | one range `lft BETWEEN` | one range | renumbers ~half the table | yes | every insert renumbers; concurrent writers serialize |
| closure table | `(ancestor, descendant, depth)` per pair | `depth = 1` seek | one seek | one seek | subtree × ancestors rows | yes | rows = n × average depth; writes touch many rows |
| `ltree` (PostgreSQL) | label path, GiST index | `~` lquery | `<@` | `@>` | update subtree | PostgreSQL only | not in SQL Server, SQLite, Oracle |
| `hierarchyid` (SQL Server) | binary path, depth-first order | `GetAncestor(1)` | `IsDescendantOf` | `GetAncestor(n)` | `GetReparentedValue` per row | SQL Server only | needs CLR type in clients; not in other engines |
| Oracle `CONNECT BY` | `parent_id` | seek | `START WITH … CONNECT BY` | `CONNECT BY` reversed | 1 row | Oracle only | same depth cost as recursion |

Shapes for a tree of 1 000 000 nodes, depth ≤ 12: the path range reads the descendants of any node with one index range
scan (measured on the four engines, 09 §1); the recursive CTE runs one join per level and its plan cannot use a covering
index on depth; the closure table answers Q3 equally fast but holds ~8 000 000 rows (both estimates, checked in HR-P3).

## 3. The recommended default: path-indexed adjacency (⚑HR6)

**`parent_id` is the truth; `path`, `depth` and `child_count` are maintained beside it** by the library's write methods
(⚑HR13). Every question then has a single-index answer and nothing needs recursion:

| Question | Answer with the default |
|---|---|
| Q1 children | `WHERE parent_id = @p ORDER BY sort_order, id` with keyset paging (index `(parent_id, sort_order, id)`) |
| Q2 has children | the `child_count` column, read with the row (no extra query, no `EXISTS` per row) |
| Q3 descendants | `WHERE path >= @p_lo AND path < @p_hi` (§5), optionally `AND depth <= @d` |
| Q4 ancestors | the path is parsed in memory into keys (`HierarchyPath<TKey>.Ancestors`, 05 §2), then `WHERE id IN (…)`: one seek per key, no structural query |
| Q5 within | `path` comparison in memory (`IsWithin`), the same rule as `TenancyPath` |
| Q6 move | one statement rewrites the subtree's `path` prefix and `depth` (02 §4.2) |
| Q7 depth-first | `ORDER BY path` gives depth-first order by key; display order comes from `HierarchyIndex` in memory or an optional sort path (⚑HR17) |

Why `parent_id` stays: it is the column foreign keys and every ORM already understand, it makes "children" a plain
seek with any sibling sort, and it lets the verifier (02 §5) rebuild `path` when it is ever wrong. A path without a
parent column would make the parent a substring operation and its integrity uncheckable by a foreign key.

## 4. Path encoding (⚑HR7)

`HierarchyPath<TKey>` (core, 05 §2) is the path of **node keys**, root first, separated by `/`, no leading or trailing
separator: node 203 under 57 under 12 has the path `12/57/203`. Each segment is the key's invariant text
(`ISpanFormattable` with the invariant culture: a `long` in decimal, a `Guid` in `N` form, a strongly typed id through its
own formatter). Keys must not contain `/`; key types that could are rejected by the generator (diagnostic) or escaped the
`TenancyPath` way (`%2F`, `%25`).

| Choice | Value |
|---|---|
| separator | `/` (same as `TenancyPath`; one rule for prefix ranges, §5) |
| limits | at most 32 levels and 900 UTF-8 bytes (SQL Server's clustered index key limit; 27 levels of `Guid`) |
| stored as | `varchar`/`text` with **ordinal (binary) collation**: PostgreSQL `COLLATE "C"`, SQL Server `Latin1_General_100_BIN2_UTF8`, Oracle `NLS_SORT = BINARY` (default), SQLite `BINARY` (default) |
| depth | stored (`smallint`), not derived from the text in SQL, so `depth = @d` is indexable |

**Codes as keys.** A chart of accounts whose user-visible code *is* the position (`1.01.02.007`) is itself a materialized
path with `.` as separator: the app's `AccountCode` implements `IHierarchyKey<AccountCode>` (05 §1) and no extra path
column is needed. When the code can change while the account stays the same (renumbering), the key is the account id and
the code is an ordinary column: renumbering must not rewrite history.

Rejected encodings (see ⚑HR7): fixed-width base-36 segments (shorter and ordered by sibling position, but opaque in
logs and SQL, and every sibling reorder rewrites paths); paths of names or codes (rename = move).

## 5. The descendant predicate: an ordinal range, not `LIKE` (⚑HR8)

Every descendant of path `p` with separator `s` starts with `p + s`. With ordinal comparison the set of such strings is
exactly the half-open range `[p + s, p + (s + 1))`; for `/` that is `[p + '/', p + '0')`.

```sql
-- descendants of 12/57 (the node itself excluded); one index range scan on every engine
WHERE path >= '12/57/' AND path < '12/570'        -- parameters, never literals: @lo, @hi
-- the node and its descendants
WHERE path = @p OR (path >= @lo AND path < @hi)
```

- No escaping: `%` and `_` in keys or tenancy values mean nothing in a range (the `LIKE` form needs `ESCAPE` and gets
  it wrong easily: 06 §2, D3).
- No collation surprise: PostgreSQL uses a B-tree for `LIKE 'x%'` only with `text_pattern_ops` or the `C` collation; a
  range works with any B-tree on an ordinal column.
- Index: the predicate is written for the `(scope?, path)` index with each engine's binary collation (02 §2); it plans an
  index range scan on all four engines, prepared or not, where `LIKE` does not on SQLite nor in a PostgreSQL generic plan
  (09 §1).
- The same two bounds serve in memory (`string.CompareOrdinal`), in a key-value prefix scan (03 §1) and in a sorted
  in-memory index (`HierarchyIndex`, 05 §3).
- `TenancyPath` gets the same predicate for `ScopeFilter` (filters 04 §2), which today plans `LIKE … || '/%'`.

## 6. When to choose another model

| Situation | Choose | Why |
|---|---|---|
| a node may have several parents (a product in two categories as a DAG, a person in two org units) | closure table (⚑HR9) | a path names one lineage; the closure holds every ancestor pair |
| ancestors are joined in hot reporting SQL (every sale joined to every region above its store) | closure table beside the default | a join on `(descendant, depth)` beats parsing paths in SQL |
| the table cannot get a path column (third-party schema, read-only replica) | adjacency + recursive CTE (⚑HR14) | the only option; bounded by a depth limit |
| tiny static trees (menus, settings, enumerations of kinds) | no table structure at all: one value or code, loaded into `HierarchyIndex` (⚑HR26) | a few hundred nodes are cheaper in memory than any query |
| read-mostly, totally ordered, rarely edited (a published classification such as NCM or CFOP tables) | path default with `ORDER BY path`; nested sets only if a measured report needs `lft`/`rgt` | nested sets renumber on every edit |
| PostgreSQL-only deployment that wants `ltree` operators | later, as a dialect storage of `HierarchyPath` (⚑HR10) | same contract, different column type |
