# 09 — FL-P0 spikes

Part of the [filter value types design](README.md). The three spikes of FL-P0 (07 §1): what was tried, what came out, what
it changes. Throwaway code: `C:\Dev\YFex\_ignore\filters-p0-spikes` (`S1.Json`, `S2.Sql`, `S3.Bench`, a shared
`ValueRange<T>` prototype with only what the spikes measure). Run with the .NET 11.0.100 SDK on Windows 11 x64.

## 1. JSON: an open generic converter under Native AOT (⚑FL47)

**Question.** Does `[JsonConverter(typeof(ValueRangeJsonConverter<>))]` on the generic struct `ValueRange<T>` work with
System.Text.Json source generation, published with Native AOT, with no trim or AOT warnings?

**Tried.** `ValueRangeJsonConverter<T> : JsonConverter<ValueRange<T>>` writes the ends through `T`'s own type info
(`options.GetTypeInfo(typeof(T))`), so `Money` keeps its own converter. A record `SalesSearch(ValueRange<Money> Total,
ValueRange<DateOnly> Day, ValueRange<int> Count, ValueRange<decimal> Rate)` in two source-generated contexts; core
`Money` by project reference; `JsonSerializerIsReflectionEnabledByDefault=false`; `dotnet publish -r win-x64`.

**Result: it works.** 0 warnings, the exe runs, round trips equal.

- The source generator closes the converter itself: the generated `ValueRange<Money>` type info calls
  `new ValueRangeJsonConverter<Money>()`, with no `MakeGenericType`, so nothing is left for run time.
- **The end types must be in the context.** A context that lists only the record fails at run time with
  `NotSupportedException: JsonTypeInfo metadata for type 'YFex.Money' was not provided` (no build warning): the generator
  cannot see that the converter asks for `T`. Listing `Money`, `DateOnly`, `int`, `decimal` fixes it.
- **The operator keys are escaped by default.** The default encoder writes `{"\u003E":100,"\u003C=":500}` for
  `{ ">": 100, "<=": 500 }`. Both spellings read back. Saved filters, golden files and AI-facing JSON would show the
  escapes unless the writer uses a relaxed encoder.
- Exactly (`42.5`), `{ "between": [1, 2] }` and the `empty` key read as designed.

**Changes to the design.**

- The fallback in 05 §4 (generated closed converters) is not needed: one hand-written open generic converter per type.
- The filter-record generator (⚑FL41) adds `[JsonSerializable(typeof(T))]` for every end type its records use, or
  reports a diagnostic when the app's context misses one; a filter type used outside a record needs the same line by
  hand. A missing end type stays System.Text.Json's `NotSupportedException`, which names the type (⚑FL95).
- ⚑FL47 should say which encoder writes filter JSON: the operator keys stay as designed, and writers that people or
  models read (saved views, golden files, Capabilities schemas) use `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` or keys
  without `<` and `>`.

## 2. SQL: folded `LIKE` through EF Core (⚑FL19, ⚑FL46, ⚑FL68)

**Question.** Over a folded shadow column (⚑FL19), does EF Core send every `TextMatch` mode as parameterized SQL that
returns exactly the rows in-memory matching returns, on SQLite, SQL Server and PostgreSQL, and can a starts-with use the
column's index?

**Tried.** EF Core 11.0.0 (Sqlite, SqlServer, Npgsql providers); SQLite 3.53.4 (file), SQL Server LocalDB
(`SQL_Latin1_General_CP1_CI_AS`), PostgreSQL 17.12 in WSL (`en_US.utf8`). Table `customer(id, name, name_folded)`,
`name_folded` a shadow property written in `SaveChanges` with a copy of `TextFolding.Fold`, a b-tree index on it;
25 crafted names (`50% Off`, `a_b`, `Back\slash`, `[promo]`, `İstanbul`, `Straße`, `Æsir`, `Øster`, `ﬁnance`, Portuguese
accents) plus 20 000 generated. Twenty cases over the five modes, each written two ways:

- **A**: `EF.Functions.Like(folded, pattern, "\\")` with the pattern built and escaped by the client (`\`, `%`, `_`, `[`),
  the shape `SqlFilterWriter` would emit; Words as one `LIKE` per word joined by `AND`.
- **B**: EF's own `Contains` / `StartsWith` / `EndsWith` / `==` on the folded property.

Each result was compared with `TextMatch` semantics in memory (fold both sides, ordinal comparison) over the same rows.
The exact command came from a `DbCommandInterceptor`; plans from `EXPLAIN QUERY PLAN`, `SET STATISTICS PROFILE ON`, `EXPLAIN`.

**Result.**

| | SQLite | SQL Server | PostgreSQL |
|---|---|---|---|
| A: client-escaped `LIKE` | all equal except `İstanbul` | 4 differ (`ß`, `æ`, `ﬁ`, `İ`) with the database collation; all equal with `Latin1_General_100_BIN2` on the column | all equal |
| B: EF string methods | all equal; `Contains` → `instr(...) > 0`, starts/ends → `LIKE … ESCAPE '\'` | as A; `Contains` → `LIKE @p ESCAPE N'\'`, pattern escaped by EF | all equal; `LIKE @p` with no `ESCAPE` (default `\`), EF doubles `\` |
| value in the SQL text | never | never | never |
| starts-with uses the index | only with `PRAGMA case_sensitive_like = ON`, or written as a range `>= 'joao' AND < 'joap'` | yes: Index Seek, either collation | only with the `C` collation on the column or a `text_pattern_ops` index; the range form uses the default index |
| contains, ends, words | full scan | full index range (a seek from `Constant Scan`, every row read) | Seq Scan |

- **The folded column's collation decides the result.** A case-insensitive or linguistic collation compares more
  generously than ordinal matching in memory: SQL Server's default collation finds `Straße` for `strasse`, `Æsir` for
  `aesir`, `ﬁnance` for `finance`. SQLite's `LIKE` ignores ASCII case. With a binary collation (`*_BIN2`, `C`, `BINARY`)
  every engine returns exactly the rows `Matches` returns, so a client-side recheck of a page never drops rows the server
  sent.
- **`TextFolding.Fold` has a bug.** It lowercases before removing accents, so `İ` (U+0130) becomes `I` plus a dot,
  then `I`: `Fold("İstanbul")` is `"Istanbul"` with a capital, while `FoldChar('İ')` is `'i'`. The two folds disagree, and
  the folded column holds a capital that a lowercase pattern misses (SQLite found the row only because its `LIKE` ignores
  ASCII case). The fix is to lowercase after decomposing, as `FoldChar` does.
- **Letters without a decomposition are not folded**: `ø`, `ß`, `æ`, `œ`, `ł`, `đ`, ligatures such as `ﬁ`. Typing
  `oster` does not find `Øster`. The collation and `unaccent` fallbacks do fold them, so on those letters the fallback finds
  rows that `Matches` rejects.
- **Fallbacks without a folded column** (SQL Server `COLLATE Latin1_General_100_CI_AI`, PostgreSQL `unaccent(lower(name))`
  with the `unaccent` extension): equal to the folded results on Portuguese text (8 of 13 contains cases); they differ on
  the letters above, and no index helps them. SQLite has no built-in fallback.
- **Escaping.** One rule works on all three engines: escape `\`, `%`, `_` and `[` with `\` and always write
  `ESCAPE '\'`. SQL Server needs `[` escaped, PostgreSQL's default escape is already `\`, SQLite has none without `ESCAPE`.

**Changes to the design.**

- ⚑FL19 / ⚑FL68: YFex.Data's generated mapping gives every `<column>_folded` a binary collation (SQL Server
  `Latin1_General_100_BIN2` or `_BIN2_UTF8` for `varchar`, PostgreSQL `C`, SQLite `BINARY`). On PostgreSQL this also lets
  the plain index serve starts-with, so `text_pattern_ops` is not needed.
- ⚑FL46: `SqlFilterWriter` writes `LIKE` with the client-escaped pattern above and `ESCAPE '\'` on every dialect; SQLite
  writes a starts-with as the range `col >= @p AND col < @p_next` (next = last character + 1), because the `LIKE`
  optimization needs a per-connection pragma. EF's own string methods are correct too, so the IQueryable builder may use
  them, except SQLite `Contains` (`instr`), which is equal but skips `LIKE`.
- ⚑FL18: before `TextFolding` moves to core, fix the lowercase-then-decompose order in `Fold` and decide whether
  `ø ß æ œ ł đ` and ligatures fold (`ß` → `ss` changes the length, which `FoldKeepingPositions` must keep).
- Contains, ends-with and words never use a b-tree index on any engine: a PostgreSQL `pg_trgm` index or full text is
  the only route, and belongs to Search (FL-P3 notes it as a dialect capability, not a requirement).
- YFex.Data pins EF Core `11.0.0-preview.4.26230.115`; the spike used `11.0.0`.

## 3. Per-row cost of `Matches` (FL-P1 gate)

**Question.** Is `ValueRange<T>.Matches(in T)` within 10 % of the condition a developer writes by hand, and does it
allocate nothing, including the partition check of `Money` (⚑FL6)?

**Tried.** BenchmarkDotNet 0.15.8 (`InProcessEmitToolchain`, `MemoryDiagnoser`), .NET 11.0.0, Intel Core Ultra 7 258V;
100 000 `Sale` rows in an array, each benchmark counts the matches. The prototype `ValueRange<T>` holds `T _low, T _high,
byte _flags`; `Matches` makes at most two `CompareTo` calls. The partition check is
`if (default(T) is IPartitionedComparable<T>) … ((IPartitionedComparable<T>)anchor).CanCompare(in value)`, constant for a
value-type `T`. A `SpikeMoney(decimal Amount, int Currency)` stands in for core `Money`. A second variant,
`MatchesThreshold`, turns each end's inclusivity into the threshold `CompareTo` is tested against (low: fail below 0 or
1; high: fail above 0 or -1), which removes the "equal and excluded" branches. Setup checks that both variants agree on
ten range shapes, at the ends too. Two runs; the second repeated the loop cases with the threshold variant.

**Result** (ratio to the hand-written baseline of its group; about 13 ns a row for the baseline, decimal comparison
dominates):

| Case | `Matches` run 1 | `Matches` run 2 | `MatchesThreshold` run 2 (median) | Allocated |
|---|---|---|---|---|
| one `decimal` field, loop | 1.09 | 1.00 | 1.04 | 0 B |
| `Money`-like with the currency check | 1.10 | 1.08 | 1.03 | 0 B |
| record of three filters, all set (generated `Matches(in TRow)` shape) | 1.15 | 1.09 | 1.06 | 0 B |
| record of three, two unrestricted, against one hand-written condition | 1.07 | 1.11 | 1.04 | 0 B |
| through a delegate, `s => range.Matches(s.Total)` | 1.15 | — | — | 0 B |
| `rows.Where(range, s => s.Total)` against `rows.Where(s => …)` | 2.55 | — | — | 232 B vs 208 B per call (the enumerator), 0 B per row |

- **0 B per row everywhere.** The cast to `IPartitionedComparable<T>` on a struct does not allocate: the JIT removes the box.
- Runs differ by about 5 % for the same baseline, so the gate needs a margin: one run is not proof.
- **`MatchesThreshold` meets the target** in every loop case (3 to 6 %); the branchy `Matches` misses it in some runs.
- **The `IEnumerable.Where(filter, selector)` extension costs 2.5×**: it calls two delegates per row. It is a
  convenience; the generated record `Matches` and a hand-written `s => q.Total.Matches(s.Total)` are the fast paths.
- **`IPartitionedComparable<TSelf>` cannot have the self constraint** (`where TSelf : IPartitionedComparable<TSelf>`):
  `ValueRange<T>` with an unconstrained `T` could not name it (CS0314).
- The disassembly diagnoser of BenchmarkDotNet 0.15.8 fails on .NET 11 ("CLR debugging layer reported a version of 10");
  no machine code was inspected.

**Changes to the design.**

- FL-P1 writes `Matches` the threshold way, and its allocation and speed gate (07 §2) compares medians over at least two
  runs with a 10 % bound.
- 01 §6: `IPartitionedComparable<TSelf>` loses the self constraint; `ValueRange<T>` tests it with
  `default(T) is IPartitionedComparable<T>`.
- 01 §7 lists the `IEnumerable.Where(filter, selector)` extension as convenience, not for hot paths; the in-memory engine
  (FL-P10) and generated code use `Matches(in TRow)`.

## 4. What the spikes leave for the decisions

| ⚑ | What the spikes add |
|---|---|
| ⚑FL47 | open generic converter confirmed under AOT; end types must be in the context; encoder for `<` / `>` keys (§1) |
| ⚑FL46 | one `LIKE` escaping rule for all dialects; SQLite starts-with as a range (§2) |
| ⚑FL68 | the folded column has a binary collation (§2) |
| ⚑FL18 | fix `TextFolding.Fold` (`İ`) before the move; decide letters without decomposition (§2) |
| ⚑FL6 | `IPartitionedComparable<TSelf>` without the self constraint; check costs 0 B (§3) |
