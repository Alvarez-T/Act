# 09 — HR-P0 spikes

Part of the [hierarchies design](README.md). The four spikes of HR-P0 (08 §2): what was tried, what came out, what it
changes. Throwaway code: `C:\Dev\YFex\_ignore\hierarchies-p0-spikes` (`Spikes` for (a), (a2), (b) and the 04 §7 database
rows; `TreeGrid` for (c); every plan and run in `results\`).

**Setup.** One generated tree on every engine: 1 000 000 categories in 100 roots, 12 levels, fan-out up to 5 000 (one root
with 5 000 leaves); ids are a random permutation of 1…1 000 000, so path order does not follow id order; paths of node keys
(01 §4), 50 bytes on average, 83 at most. Columns and indexes as 02 §2: `id` primary key; `path` unique with each engine's
binary collation (PostgreSQL `text COLLATE "C"` `INCLUDE (depth)`, SQL Server `varchar(900) COLLATE
Latin1_General_100_BIN2_UTF8` `INCLUDE (depth)`, SQLite `TEXT`, Oracle `VARCHAR2(900 BYTE)`); children
`(parent_id, sort_order, id)`. A `product` table of 1 000 000 rows, each in a random category, indexed on `category_id`.
Statistics gathered after the load.

| Engine | Version | Where | Driver (YFex.Data's pin) |
|---|---|---|---|
| PostgreSQL | 17.12 | Docker in WSL2 (`linuxKit`), 1 GB, `shared_buffers` 256 MB | Npgsql 8.0.5 |
| SQL Server | 2022 CU27 (16.0.4315.2) Developer, RCSI off | Docker in WSL2, 2.5 GB | Microsoft.Data.SqlClient 5.2.2 |
| SQLite | 3.46.1, WAL, 256 MB page cache | a file on the Windows disk, in process | Microsoft.Data.Sqlite 9.0.1 |
| Oracle | 23.26.4 Free (`gvenzl/oracle-free:23-slim`), `NLS_COMP` and `NLS_SORT` `BINARY` | Docker in WSL2, 2.5 GB | Oracle.ManagedDataAccess.Core 23.6.1 |

The client is a .NET 11.0.100 console on Windows 11 (Intel Core Ultra 7 258V, mains power), reaching the containers over
WSL2's mirrored localhost (0.3 ms per round trip; SQLite has none). **Times** are client wall-clock medians in ms of 30
runs after 5 warm-up runs on one connection (warm cache) unless a cell says otherwise. Absolute times moved by up to 2×
between runs of the same plan on this laptop, so comparisons between variants come from **interleaved** rounds (each round
runs every variant once in a shuffled order); where runs disagree a cell gives the range. Plans are the engines' own
output with actual rows: PostgreSQL `EXPLAIN (ANALYZE, BUFFERS)`, SQL Server `SET STATISTICS PROFILE ON`, SQLite
`EXPLAIN QUERY PLAN`, Oracle `DBMS_XPLAN.DISPLAY_CURSOR(…, 'ALLSTATS LAST')` after a `gather_plan_statistics` run; below
they are cut to the operators that matter.

## 1. Spike (a): the ordinal range on four engines (⚑HR8)

**Question.** Does `path >= @lo AND path < @hi` (01 §5) run as an index range scan on the four engines with the 02 §2
index and binary collation, and what does `path LIKE @p || '/%'` plan to on each?

**Tried.** For a node with 1 002 nodes in its subtree and one with 100 000: the descendants range (A1), node and
descendants as one range `[p, p + '0')` (A1b), the 02 §4.2 form `path = @p OR (range)` (A1c), `LIKE @p || '/%'` (A2),
`LIKE @pattern` built by the client (A3), the range `ORDER BY path` (A4). Path parameters bound as `varchar`
(`DbType.AnsiString`); then SQL Server with `nvarchar` and Oracle with `NVARCHAR2` parameters; Oracle under a linguistic
session (`NLS_SORT = WEST_EUROPEAN`, then also `NLS_COMP = LINGUISTIC`); PostgreSQL with generic (prepared) plans.

**Result: the range is an index range scan on all four engines**, at 1 002 and at 100 000 rows, and in a PostgreSQL
generic plan. Keys and depth of the subtree read to the client:

| | PostgreSQL | SQL Server | SQLite | Oracle |
|---|---|---|---|---|
| A1, 1 001 rows | Index Scan · 0.67–1.24 | Index Seek · 1.23–1.35 | `SEARCH … (path>? AND path<?)` · 0.38 | INDEX RANGE SCAN · 1.76–2.48 |
| A1, 99 999 rows | Bitmap Index Scan on the range · 15–25 | Index Seek · 18 | `SEARCH …` · 75–226 ¹ | INDEX RANGE SCAN · 55–65 |
| A1c node OR range | BitmapOr of two index ranges | Merge Interval, one Index Seek | `MULTI-INDEX OR` of two searches | BITMAP OR of two range scans |
| A2, A3 `LIKE`, 1 001 rows | range derived from the pattern · 0.8–1.0 | Index Seek on `LikeRangeStart/End` · 1.1–1.6 | **SCAN of the table** · 47–110 | INDEX RANGE SCAN on `LIKE` · 1.75–2.6 |
| `LIKE`, generic plan | **Parallel Seq Scan** · 26 ms server time ² | — | — | — |
| A4 `ORDER BY path` | no sort at 1 001; at 99 999 a Sort over the bitmap scan (60 ms) | no sort | no sort | no sort; **SORT ORDER BY** with `NLS_SORT = WEST_EUROPEAN` |
| `nvarchar` / `NVARCHAR2` parameters | — | seek through `GetRangeThroughConvert` plus a `CONVERT_IMPLICIT` per row · 32 at 99 999 (×1.8) | — | **TABLE ACCESS FULL** on `SYS_OP_C2C("C"."PATH")` |
| `NLS_COMP = LINGUISTIC` | — | — | — | **TABLE ACCESS FULL, 0 rows** |

¹ Same plan in every run; SQLite reads the table row of each entry for `depth`, which the index lacks (no `INCLUDE`); a
keys-only read is covered (rowid). ² `PREPARE … WHERE path LIKE $1` with `plan_cache_mode = force_generic_plan`; the range
under a generic plan stays a Bitmap Index Scan, 0.02 ms server time.

```text
PostgreSQL  Index Scan using ux_category_path on category c (actual rows=1001 loops=1)
              Index Cond: ((path >= '638816/899423/321498/294736/'::text) AND (path < '638816/899423/321498/2947360'::text))
SQL Server  |--Index Seek(OBJECT:([spike].[dbo].[category].[ux_category_path] AS [c]), SEEK:([c].[path] >=
              CONVERT_IMPLICIT(varchar(900),[@lo],0) AND [c].[path] < CONVERT_IMPLICIT(varchar(900),[@hi],0)) ORDERED FORWARD)
SQLite      SEARCH c USING INDEX ux_category_path (path>? AND path<?)
Oracle      |*  3 |    INDEX RANGE SCAN    | UX_CATEGORY_PATH |      1 |      1 |   1001 |
              3 - access("C"."PATH">=:LO AND "C"."PATH"<:HI)
Oracle, NVARCHAR2 binds   |*  2 |   TABLE ACCESS FULL| CATEGORY |  1 |  2500 |  1001 |
              2 - filter((SYS_OP_C2C("C"."PATH")>=:LO AND SYS_OP_C2C("C"."PATH")<:HI))
```

- **⚑HR8 holds.** The range is the one form that seeks on every engine, with every parameter value, prepared or not.
  `LIKE` seeks on three engines only by deriving the same range from a pattern known at plan time: SQLite never does
  without `PRAGMA case_sensitive_like`, and PostgreSQL loses it in a generic plan.
- **Path parameters must be bound as `varchar` (`DbType.AnsiString`).** ODP.NET binds a `DbType.String` parameter as
  `NVARCHAR2`, which converts the column and turns the range into a full scan; SQL Server keeps the seek but converts
  every row. YFex.Data binds strings as `DbType.String` today.
- **Oracle needs `NLS_SORT = BINARY` in the session.** Under `NLS_COMP = LINGUISTIC` with a linguistic `NLS_SORT` the range
  is a full scan and returns no rows (in `WEST_EUROPEAN` order `/` and `0` do not bound the subtree); a linguistic
  `NLS_SORT` alone keeps the predicate binary but sorts `ORDER BY path` linguistically, which breaks a keyset by path.
  `NLS_COMP = LINGUISTIC` with `NLS_SORT = BINARY` plans the index range scan and returns the right rows. ODP.NET 23.6
  leaves `NLS_LANGUAGE = AMERICAN`, `NLS_SORT = BINARY` for en-US, pt-BR and de-DE clients alike, so only a DBA setting,
  a logon trigger or an app `ALTER SESSION` brings a linguistic sort. A column-level `COLLATE BINARY` is refused
  (`ORA-43929`) unless the database runs `MAX_STRING_SIZE = EXTENDED`.
- The node-or-range form of 02 §4.2 plans two index ranges everywhere and costs the same as one range.

## 2. Spike (a2): `Below` as a semi-join vs an expanded list (⚑HR28)

**Question.** Is "products below node X" faster as the 02 §3.1 semi-join through the category path, or with the
subtree's keys sent as a list, for subtrees of 10, 1 000 and 100 000 categories?

**Tried.** `COUNT(*)` of the products below the node, and the first page of 100 by `p.id`, for the node with 10
categories in its subtree, one with 1 002 and one with 100 000 (7, 967 and 99 981 products). Semi-joins: S1 the 02 §3.1
form `IN (SELECT c.id FROM category c WHERE (range) OR c.id = @node)`, S2 one range `[p, p + '0')`, S3 bounds from a
subquery (02 §3.1's "path not known yet"). Lists: L1 each engine's array-like parameter (PostgreSQL `= ANY(@ids bigint[])`,
SQL Server `OPENJSON(@ids)`, SQLite `json_each(@ids)`, Oracle `JSON_TABLE(@ids)` over a CLOB), L3 a SQL Server
table-valued parameter, L2 `IN (@i0, …)` up to 1 000. "Expand" is reading the subtree's keys by range, which the list route
needs first when the tree is in the database. Every variant returned the expected count.

**Result: the semi-join is as fast as the list or faster, except one Oracle case that ties once the list's expansion is
counted.** Interleaved rounds, median ms (count / page):

| Categories | Variant | PostgreSQL | SQL Server | SQLite | Oracle |
|---|---|---|---|---|---|
| 10 | S2 semi-join | 0.61 / 0.63 | 1.07 / 1.15 | 0.02 / 0.03 | 1.16 / 1.02 |
| 10 | L1 list | 0.50 / 0.53 | 0.94 / 1.05 | 0.02 / 0.03 | 0.94 / 0.98 |
| 1 002 | S2 semi-join | 2.13 / 2.89 | 3.29 / 5.92 | 0.66 / 0.85 | 2.66 / 3.98 |
| 1 002 | L1 list | 2.29 / **8.34** | 3.51 / 6.14 (TVP 6.03 / 8.83) | 0.71 / 0.91 | **21.0** / 7.15 |
| 100 000 | S2 semi-join | 52.7 / 6.78 | 134 / 354 | 63.9 / 64.6 | 114 / 244 |
| 100 000 | L1 list | 70.0 / **37.4** | **266** / 427 (TVP 238 / 359) | 65.6 / 63.4 | **76.0 / 201** |
| 100 000 | expand (keys read for the list) | 18.6 | 15.1 | 8.7 | 33.6 |
| 10 · 1 002 · 100 000 | S3 bounds from a subquery, page | **935 · 230 · 9.7** | **1 882 · 275 · 6.4** | 0.03 · 3.3 · 64 | **24 · 25 · 63** |

S1 (range `OR c.id`) is within noise of S2 on PostgreSQL, SQL Server and Oracle; on SQLite at 100 000 it is slower (81 /
77 against 64 / 65): the `MULTI-INDEX OR` builds a rowid set before the probe.

```text
PostgreSQL, S2, 10 categories                         Oracle, S2 count, 100 000 categories
Nested Loop (actual rows=7 loops=1)                   HASH JOIN                            A-Rows 99981
  -> Index Scan using ux_category_path on category c    TABLE ACCESS BY INDEX ROWID BATCHED  CATEGORY 100K
       Index Cond: ((path >= '…/380238') AND (path <     INDEX RANGE SCAN UX_CATEGORY_PATH  E-Rows 1, A-Rows 100K
                    '…/3802380'))                       INDEX FAST FULL SCAN IX_PRODUCT_CATEGORY  1000K
  -> Index Only Scan using ix_product_category on product p (actual rows=1 loops=10)
SQL Server, S3 (bounds from a subquery), 10 categories
|--Index Seek(… ux_category_path …, SEEK:([c].[path] < [Expr1007]))  542 536 rows read, then filtered on >=
```

- **The semi-join wins where it matters** (⚑HR28 holds): at 10 categories both routes are one index probe and differ by
  0.1 ms; at 1 002 and 100 000 the semi-join is equal or faster on PostgreSQL, SQL Server and SQLite. Oracle's
  `JSON_TABLE` list gets a full index scan and hash join at 1 002 (21 ms against 2.7). At 100 000 on Oracle the list query
  is faster (76 / 201 against 114 / 244) because the semi-join reads 100 000 category rows by rowid for `id` (the path
  index lacks it, and the bind estimate is 1 row); counting the 34 ms expansion the two tie, and with a covering
  `(path, id)` index and fresh statistics the semi-join counted in 111 ms (list 109–133) and paged in 6.4 ms. On
  PostgreSQL a covering `INCLUDE (depth, id)` made the same count slower (68 against 44 ms: the planner switched to a
  parallel hash join over a seq scan).
- **Bounds must be parameters; never a subquery.** With bounds unknown at plan time PostgreSQL estimates the range at its
  default selectivity and pages by walking the product key (935 ms for 10 categories), SQL Server seeks on one bound and
  filters the other (542 536 rows read for 10), Oracle hashes. 02 §3.1 said "the engines plan both as a range seek": they
  do not. The node's path comes from the per-request cache (02 §3.3) or one point read (0.3 ms) first.
- **PostgreSQL must plan these statements with their values.** A generic plan (`PREPARE`, or Npgsql `Max Auto Prepare`
  after 5 runs) has the same blindness: the S2 page for 10 categories took 848 ms server time, the count 4 ms instead of
  0.05. YFex.Data does not server-prepare statements (only its bulk writer prepares); an app that turns on auto-prepare
  needs `plan_cache_mode = force_custom_plan` for tree statements.
- **Paging a large subtree by an unrelated key is slow on three engines with either route**: for 100 000 categories the
  first page by `p.id` sorts all 99 981 products on SQL Server (354–711 ms), Oracle (201–298) and SQLite (60–74); only
  PostgreSQL walks the product key and stops after 100 (2–7 ms). That is the product query's index and row goal, not the
  tree's; HR-P2 does not fix it.

## 3. Spike (b): subtree move (⚑HR16)

**Question.** What does the 02 §4.2 move of 10 000 and 100 000 nodes cost: time, rows touched, locks held, who waits;
and is 50 000 the right limit?

**Tried.** One transaction as 02 §4.2: read the node and new parent, lock the old and new parent in key order
(`FOR UPDATE`, SQL Server `UPDLOCK, ROWLOCK, HOLDLOCK`), the guard, the one-statement rewrite `SET path = @np ||
substr(path, @ol + 1), depth = depth + @dd WHERE path = @old OR (path >= @lo AND path < @hi)`, then `parent_id` and both
`child_count`s. Subtrees of 10 000 and 100 000 nodes at depth 1 moved to a depth-1 node of another root and back: one
observed run (before commit, a second connection reads the locks and a third tries, with a 1 s lock timeout, to read a
row outside the subtree, read a moved row and write a row outside), then five timed runs. SQL Server also with batches of
`UPDATE TOP (4000)` in the same transaction, with `LOCK_ESCALATION = DISABLE` on the table, and with
`READ_COMMITTED_SNAPSHOT` on.

**Result.** Median ms of the UPDATE / of the whole transaction with commit:

| | PostgreSQL | SQL Server (defaults) | SQL Server, escalation disabled | SQLite | Oracle |
|---|---|---|---|---|---|
| 10 000 nodes | 78 / 109 | 225 / 265 | — / 198 | 120 / 550 | 229 / 235 |
| 100 000 nodes | 1 401 / 1 455 | 2 323 / 2 424 | — / 1 974 | 821 / 3 360 | 2 314 / 2 322 |
| locks held before commit | relation `RowExclusiveLock`; row locks live in the tuples | **`OBJECT X`** (escalated), a few key and page locks | `OBJECT IX`, `KEY X` ×30 002 / ×300 002, `PAGE IX` | the database write lock | `TM` mode 3, `TX` mode 6 |
| read a row outside the subtree | not blocked | **blocked** (1222) | not blocked | not blocked (WAL) | not blocked |
| read a moved row | not blocked | **blocked** | blocked; not blocked with RCSI | not blocked | not blocked |
| write a row outside the subtree | not blocked | **blocked** | not blocked | **blocked** (`database is locked`) | not blocked |
| log for 10 000 / 100 000 | WAL 5 / 52–92 MB | 4.8 / 53 MB | 5.3 / 55 MB | WAL file, 36 MB | undo 520 / 5 528 blocks (4 / 43 MB) |

- **Rows touched** are exactly the subtree (10 000 or 100 000) plus the three parent and count rows; no row outside the
  subtree changes. Each engine finds the rows through the path index (`BitmapOr` of the two ranges on PostgreSQL and
  Oracle, `Merge Interval` and one Index Seek on SQL Server, `MULTI-INDEX OR` on SQLite); SQL Server rewrites the unique
  path index with Split, Sort and Collapse (20 000 index rows for 10 000 nodes).
- **The 10 000-node budget of 04 §7 holds** (≤ 1 s on PostgreSQL and SQL Server: 109 and 265 ms). Times grow about
  linearly, so the 50 000 default of ⚑HR16 means a move of about 0.7 s on PostgreSQL, 1–1.2 s on SQL Server and Oracle,
  1.7 s on SQLite: **50 000 stays a sound default.**
- **SQL Server escalates to an exclusive table lock** from about 5 000 locks in one statement: during a 10 000-node move
  every reader (READ COMMITTED without RCSI) and every writer of any category waits, for 265 ms at 10 000 nodes and 2.4 s at
  100 000. Batches of 4 000 in the same transaction escalate the same way and take 4.9–7.0 s. RCSI frees the readers, not
  the writers. With `LOCK_ESCALATION = DISABLE` on the table the move holds only row locks (about three key locks per
  node, 300 002 for 100 000, ~30 MB of lock memory), nobody outside the subtree waits, and it is as fast (⚑HR41).
- PostgreSQL and Oracle lock only the moved rows; SQLite always blocks every other writer (one writer per database) and
  spends most of a small move outside the UPDATE, in the commit's flush to disk (the UPDATE is 120 of 550 ms at 10 000).
- Microsoft.Data.Sqlite retries `SQLITE_BUSY` until the command's `CommandTimeout`, not `busy_timeout`: a writer that
  meets a running move waits up to the command timeout (30 s by default) before `database is locked`.

## 4. Spike (c): expand of 1 000 rows in the grid (⚑HR24)

**Question.** Does one expand that inserts 1 000 rows into the flat list cost one collection change and no layout of
off-screen rows, in the grid's `Light` and `Drawn` modes (04 §4, §7)?

**Tried.** `ObservableTree` does not exist yet: a throwaway `FlatTree` (an `IList` with `INotifyCollectionChanged` over
the visible rows; expanding inserts the children's segment after the node, collapsing removes it) as the `ItemsSource`
of `YDataGrid` (YFex.Avalonia as built today, unchanged) in a headless Avalonia 12.1.4 app with the YFex theme, 800 × 600,
three columns, 3 000 roots. Expand of 1 000 children raised as **one** range `Add` (and, to compare, 1 000 single `Add`s)
for a node at the top (the new rows fill the viewport), far below the viewport and above it (rows shift down); then
collapse. Time from the change through layout and a forced render tick; ten runs after two warm-ups; row controls counted
in the visual tree. Baseline: scrolling three viewports, which rebinds every visible row.

**Result: confirmed.** One change per expand; the row controls stay at the 16 visible rows (`Light`) or none (`Drawn`).

| Mode | Where | One range event: expand / collapse | 1 000 `Add` events: expand | Scroll baseline |
|---|---|---|---|---|
| `Light` | top | 22–49 / 23–45 (handling the change itself 0.1) | 16–54 | 23 |
| `Light` | below / above the viewport | 0.5 / 0.4 · 0.3 / 0.3 | 3.4 · 4.3 | — |
| `Drawn` | top | 1.4–2.6 / 2.2–4.2 | 9–21 | 2.1 |
| `Drawn` | below / above the viewport | 3.7 / 3.8 · 2.0 / 1.8 | 14.5 · 11.0 | — |

- An expand costs what scrolling to new rows costs (the visible rows rebind); off-screen inserts cost under 4 ms and lay
  out nothing. The grid accepts a multi-item `Add` in both modes (`Drawn` passes it to its row list as it is).
- One range event against 1 000 events: in `Light` at the top the difference vanishes in the single layout pass that
  follows; off-screen and in `Drawn` one event is 4–14× cheaper. `ObservableTree` raises one range event as 04 §4 says.
- Headless drawing measures layout and the grid's own work, not GPU rendering; a desktop run is HR-P5's acceptance
  (StressKit, 04 §7).

## 5. What this changes

| Result | Changes |
|---|---|
| range seeks on four engines, `LIKE` does not on SQLite nor in a PostgreSQL generic plan (§1) | ⚑HR8 confirmed; 01 §5 cites this note |
| `nvarchar` / `NVARCHAR2` binds convert the column (§1) | 02 §2, 02 §8: the path storage binds paths as `DbType.AnsiString` |
| Oracle linguistic session: full scan, wrong rows (§1) | 02 §2: Oracle tree statements need `NLS_SORT = BINARY`; column collation is not available under `MAX_STRING_SIZE = STANDARD` |
| semi-join equal or faster than the list; Oracle at 100 000 ties with the expansion (§2) | ⚑HR28 confirmed; 05 §4 cites this note; Oracle's covering `(path, id)` index left to HR-P2 to measure with its unique constraint |
| subquery bounds and generic plans misplan (§2) | 02 §3.1: bounds are parameters from the node's path, never a subquery; PostgreSQL plans tree statements with their values |
| move: 10 000 in 0.1–0.55 s, 100 000 in 1.5–3.4 s; 50 000 a sound limit; batches in one transaction slower and no fewer locks (§3) | ⚑HR16 confirmed; 02 §4.2 drops batching inside the transaction |
| SQL Server escalates a move to a table lock (§3) | ⚑HR41: `LOCK_ESCALATION = DISABLE` on `[Hierarchy]` tables (02 §2, 02 §4.2) |
| PostgreSQL pages children by bitmap and top-N sort over the remaining siblings (2.2 ms for 4 900); seeks elsewhere (budget run) | 04 §7 expand row corrected |
| database rows of 04 §7 on the 1 000 000-node tree: first screen 0.04–4.5 ms, expand 0.05–5.6, reveal at depth 11 in 13 queries 0.3–20 (budget run) | 04 §7 confirmed, measured values added |
| expand of 1 000 rows: one change, no off-screen layout (§4) | 04 §7 UI row confirmed with the headless numbers |
