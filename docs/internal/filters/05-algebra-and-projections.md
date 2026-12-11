# 05 — Algebra and projections

Part of the [filter value types design](README.md). Every filter type has the same small algebra and the same projections.
Projections that need another library live in that library (core holds types, libraries hold behaviour).

## 1. Two stages: resolve, then project (⚑FL12)

```
 typed filter ──resolve (once per query)──► resolved typed filter ──ToTerm()──► FilterTerm ──► SQL / expression / FilterSpec
 "me", "this month", "my region"            ValueSet<ActorReference>,             untyped twin                ▲
                                            ValueRange<DateOnly>, prefix          (RawValue ends)             │
 typed filter ─────────────────────────────────────────────────────────────────────────────► sentence / JSON / text
                                    (sentences and saved forms keep the unresolved rule: "this month", "me")
```

- **Resolve** turns a context-relative filter into a plain one with the caller's calendar, actor and scope (03 §1, 04 §1–2).
  Only resolved filters match, so `Matches` never sees "me".
- **`FilterTerm`** (core, passive data) is the untyped twin of a resolved filter, as `RawValue` is of a typed value: a small
  closed set of term kinds (`Range`, `In` (values distinct, in `RawValue` order, with `Negated`), `Text` (mode, fold, the text in its fold's form, `Negated`), `Flags`, `Contains` for list fields, `Prefix` for paths, `Exists` with
  nested terms, `AnyOf` (the bands of a `RangeSet<T>` as `Range` terms, two or more, sorted and disjoint, ⚑FL100), `Local` (an instant's local time of day or weekday in a named zone, ⚑FL120), `All`, `Nothing`), each with the empties bit, so presence needs no kind of its own (`EmptyMatch.Empty` is
  `Nothing(AcceptsEmpty: true)`, `NotEmpty` is `All(false)`), values as `RawValue` (app types take part through `IRawValue<T>`, no type
  list anywhere). Every projection is written **once per term kind** instead of once per filter type and `T`; a
  dataset defined in JSON over a `[Readable]` row can match without knowing the CLR types.
- Rejected: each projection handles each filter type (about 15 types × 6 projections of near-duplicate code).

## 2. Algebra

### 2.1 Per type

| Type | `&` intersect | `\|` union | `!` complement | `Covers` |
|---|---|---|---|---|
| `ValueRange<T>` | closed | → `RangeSet<T>` | → `RangeSet<T>` | ends compare |
| `ValueSet<T>` | closed | closed | closed (in ↔ not in, empties bit flipped, ⚑FL83) | subset |
| `RangeSet<T>` | closed | closed | closed | band containment |
| `TextMatch` | `TryIntersect`: one covers the other; two starts (ends) that differ → nothing; equals with a same-fold test; contains/words → all the words; else keep both | — | closed (negation and empties bit flipped, ⚑FL83) | contains "sil" covers contains "silva"; starts "NF" covers starts "NF-1"; a looser fold covers a stricter one |
| `EmptyMatch` | closed | closed | closed | trivial |
| `FlagsMatch<TEnum>` | closed (merge masks) | any-of | — | mask containment |
| `SetMatch<T>` | `TryIntersect` | — | contains none ↔ contains any | subset rules |
| `Period`, `Aging`, `ActorFilter`, `TenancyFilter`, `HierarchyFilter` | after resolution | after resolution | after resolution | after resolution (`ValidUntil` limits reuse) |
| `WeekdaySet` | closed | closed | closed | mask |
| `TimeWindow` | `TryIntersect` (two wrapping windows may give two pieces) | — | → wrapped window | arc containment |
| `Related<T>` | `TryIntersect` (same quantifier, child records intersected) | — | Any ↔ None | child record covers |

### 2.2 Intersect and short-circuit

The main use is **user filter ∩ permission** (04 §3) and **saved view ∩ what a dashboard tile adds**. When the result
`AllowsNothing`, the caller returns an empty result without a round trip; the generated `q.AllowsNothing` checks every
parameter. `TryIntersect` returns false only when the result is not one value of the type (two different text searches);
generic code then keeps both filters, which is always correct.

### 2.3 `Covers`: narrowing without a round trip

If the rows already loaded were the **complete** result of filter `L` (not a page, not truncated by a limit) and the new
filter `N` is covered by `L`, the new result is the loaded rows matched in memory with `N`. Typing "silva" after "sil" in
a 300-row list never calls the server again. `Covers` is conservative: false when unsure. Context-relative filters cover
only within the `ValidUntil` of their resolution.

### 2.4 Canonical form and stable hash

- Canonical: sets sorted and distinct; ranges with normalized ends (integers and `DateOnly`: exclusive ends become
  inclusive neighbours, so `> 5` and `>= 6` are the same filter); empties resolved (`Auto` becomes `Include`/`Exclude`);
  unions reduced to their active case (a case with no restriction to `NoFilter`, a window or weekday set that tests only
  presence to the range; the union hashes as that case, `NoFilter` as type tag 10, ⚑FL124); text folded per its fold mode.
- Hash: `AppendTo(ref StableHash64)` writes the type tag, the term kind and the ends as their `RawValue` canonical bytes
  (core `StableHash64`, XXH64, stable across processes and versions); a decimal's `Unit` (`Money`'s currency outside BRL,
  ⚑FL86) is appended only when set, so every hash written before is unchanged. The core log writer records such a value as
  the text `USD 149.90` (a raw log entry has no length prefix to carry the unit, ⚑FL91). Uses: Cqrs cache keys (README#requests), saved-view equality
  ("is this the same view?"), the audit entry of an export (06 §8), Datasets' result cache.
- A context-relative filter hashes its **rule** for saved views and its **resolution** for caches (the cache entry
  expires at `ValidUntil`).

## 3. Projections

### 3.1 In memory (core)

`Matches(in T)` on the type; `Matches(T?)` extension for nullable struct fields (core `FilterMatching`; no value or an empty value object answers by the empties bit); `rows.Where(filter, selector)` on
`IEnumerable<TRow>` (core `FilterEnumerable`, built in FL-P1: an empty field, `null`, `""` or an empty value object, passes
by the empties bit; a nullable struct field has its own overload; no filter returns the rows unchanged; an `IQueryable<TRow>`
throws `NotSupportedException`, since it would be read whole, until FL-P3 adds the query overloads);
`rows.Where(q.Date, s => s.Date, now)` for `DateFilter` and `InstantFilter`, resolved once with `in CalendarNow` (⚑FL122); the
generated `Matches(in TRow)` of a filter record (04 §6). One closure per query, none per row; no boxing; no allocation.
Allocation tests in FL-P1 prove it (07).

### 3.2 SQL: the bridge `YFex.Data.Filtering` (⚑FL46)

A package in the YFex.Data repository (named for the bridge, as the naming rule asks; optional, so YFex.Data stays lean).
It writes **parameterized SQL only**: every value is a parameter of `QueryParameterBuilder`, never inlined text.

The verb is **`Filter`**, so it never meets the builder's own `Where(params string[])` (⚑FL12). A filter that is
`NoFilter` writes nothing; one that allows nothing writes `1 = 0`.

```csharp
// one filter at a time, over the generated column symbols of a [DataTable] row (DS-P4 `Columns`)
var sql = SqlQueryBuilder.WithDialect(dialect, selectSales)
    .Filter(q.Date, SaleRow.Columns.Date, calendar)
    .Filter(q.StoreId, SaleRow.Columns.StoreId)
    .Filter(q.CustomerName, SaleRow.Columns.CustomerName);
// WHERE date >= @f0 AND date < @f1 AND store_id IN (@f2, @f3) AND customer_name_folded LIKE @f4 ESCAPE '\'

// every filter of the record at once, when its row is a mapped [DataTable] row (field → column from the generator)
var sql = SqlQueryBuilder.WithDialect(dialect, selectSales).Filter(q, calendar);

// hand-written SQL: a condition placed wherever the query needs it; its values go into the query's parameters as the
// next free f<n> (⚑FL169); the generated column brings its type, folded copy and unit column, qualified by its table or
// by the alias given (⚑FL170)
var parameters = new QueryParameterBuilder().Add("canceled", false);
SqlCondition total = FilterSql.Condition(q.Total, SaleRow.Columns.Total, dialect, parameters, tableAlias: "t");
// total.Text: t.total >= @f0 AND t.total_unit IS NULL
var sql = $"SELECT … FROM sales t JOIN … WHERE t.canceled = @canceled AND {total.Text}";
```

- `SqlFilterWriter` writes one `FilterTerm` kind at a time through `IQueryDialect`: `LIKE` escaping, folded text
  (⚑FL19), large `IN` lists as array parameters, parameter limits (SQL Server's 2 100), bitwise *and*, local time in a
  zone, `EXISTS` from mapped relations, `TOP … WITH TIES`. The dialect additions are requests to YFex.Data (README#requests).
- **IQueryable** (`Where(filter, Expression<Func<TRow, T>>)`) builds the expression tree from the `FilterTerm`, provider
  neutral; EF-specific pieces (folded text through `EF.Functions` or a collation) come from YFex.Data.EntityFramework, so
  the bridge does not reference EF.
- **Mapping metadata it needs**: `Money` as amount + currency columns, relations for `Related`, list storage for
  `SetMatch`, folded shadow columns. All already the YFex.Data mapping's job; requests in README#requests.
- A filter the dialect cannot write (a time window on SQLite) throws `FilterNotPushableException` with a
  `FilterSqlReason`; `FilterSql.TryCondition` answers false with the reason and adds no parameter, and the leftover rule of
  §6 decides what happens (⚑FL168). Built in FL-P3 step 6 (07 §3).
- **The builder verb** (FL-P3 step 7, ⚑FL183): an `extension(SqlQueryBuilder builder)` block in the static class
  `SqlQueryBuilderFilterExtensions` (namespace `YFex.Data.Filtering`), so YFex.Data stays free of filter types:
  `Filter<TFilter>(in TFilter, SqlColumn, string? tableAlias = null) where TFilter : struct, IFilterTermSource`, and
  `Filter(in X, SqlColumn, in CalendarNow, string? tableAlias = null)` for `X` = `DateFilter`, `InstantFilter`, `Period`,
  `Aging`. Each returns the builder and writes through `FilterSql.Condition` with `builder.Dialect` and
  `builder.ParametersBuilder` (names `f<n>`, ⚑FL169); no filter writes nothing, a filter nothing passes writes `1 = 0`, one
  the dialect cannot write throws `FilterNotPushableException` (no `TryFilter`, ⚑FL179). The resolution's `ValidUntil` is
  not returned: a caller that caches resolves first and passes the resolved filter (`ResolvedInstants`,
  `ResolvedDays.Days`, `ResolvedPeriod.Days` or `.Instants`) to the plain overload. A `Period` filters by the column
  (⚑FL180); day filters on a `DateTime` column compare whole days (⚑FL181); instant filters refuse a column that holds no
  instants (⚑FL182).

### 3.3 Filters on the query result, not on the tables

Queries usually return projected rows (`SaleRow.CustomerName` comes from a join). The handler maps a parameter to the
expression that produces the field (`s => s.Customer.Name`); the generator checks the **row** field name and type. This is
why the handler keeps one typed line per filter instead of a generated `Apply` (agreed with the user): the generator cannot
know the join.

## 4. JSON (⚑FL47)

Field-implicit operator objects, with the operator keys of `ExprJson` where they exist (`">="`, `">"`, `"<="`, `"<"`,
`"=="`, `"!="`, `"in"`, `"between"`, `"not"`) and filter keys where they don't:

| Type | JSON |
|---|---|
| `ValueRange<T>` | `100` (exactly), `{ ">=": 100, "<": 500 }`, `{ "between": [100, 500] }`, `{ "==": 100, "empty": true }`, `{ ">=": 100, "fieldPartition": true }` (money in the field's currency, ⚑FL87), `{ "empty": "only" }`, `{ "nothing": true }` |
| `ValueSet<T>` | `[1, 2]`, `{ "in": [1, 2] }`, `{ "notIn": [3] }`, `{ "in": [1], "empty": true }`, `{ "nothing": true }` |
| `TextMatch` | `"silva"`, `{ "contains": "silva" }`, `{ "startsWith": "NF" }`, `{ "words": "joão silva", "fold": "exact" }`, `{ "not": {…}, "empty": true }`, `{ "empty": "only" }`, `{ "nothing": true }` |
| `RangeSet<T>` | `{ "anyOf": [ { "between": [0, 50] }, { ">=": 100 } ] }`, `{ "not": { "between": [10, 20] } }`, `{ "not": { "anyOf": [ … ] }, "empty": true }`; any `ValueRange<T>` JSON reads as one band |
| `Period` | `"today"`, `"yesterday"`, `"tomorrow"`, `{ "this": "month" }`, `{ "last": "month" }`, `{ "last": { "days": 30 } }`, `{ "previous": { "months": 3 } }`, `{ "toDate": "year" }`, `{ "toDate": { "months": 3 } }`, with `"shift"`, `"shiftYears"`, `"empty": true` (⚑FL111) |
| `Aging` | `{ "olderThan": { "days": 90 } }`, `{ "aging": { "edges": [0, 30, 60, 90], "bands": [2, 3] } }`, `{ "aging": { "edges": [0, 7, 30], "bands": [1], "direction": "future" } }`, `"empty": true` beside (⚑FL114) |
| `TimeWindow` | `{ "timeOfDay": ["22:00", "06:00"] }` (start included, end excluded), `"empty": true` beside (⚑FL116, ⚑FL118) |
| `ActorFilter` | `"me"`, `"team"`, `{ "kinds": ["Job"] }`, `{ "in": ["user:…"] }` |
| `TenancyFilter` | `"mine"`, `{ "upTo": 1 }`, `{ "in": ["0=acme/1=sul"], "below": true }` |
| `Related<T>` | `{ "any": { …child record… } }`, `{ "none": {…} }`, `{ "count": { ">": 10 } }` |
| empties on any type | `"empty": true` (include), `"empty": "only"`, `"empty": false` (exclude, the default for a restricting filter) |

- A filter record is an object of parameters: `{ "Date": { "this": "month" }, "Total": { ">=": 100 } }`, the shape the
  Datasets stub already shows. It is a **subset** of the Expressions JSON with the field implicit:
  `{ "Total": { ">=": 100 } }` ≡ `{ ">=": [ { "var": "Total" }, 100 ] }` (the expression projection, §7, converts).
- Ends and set values are written by `T`'s own converter (`Money` keeps its own JSON shape and reads every decimal place,
  ⚑FL96), except enums: a set writes an enum value as its code (`[EnumCode]`, else the name), as the text does, and reads
  a code or a name (⚑FL97). A context that misses an end type fails with System.Text.Json's `NotSupportedException`
  naming the type: a setup error, not a request problem (⚑FL95).
- One hand-written `[JsonConverter]` per type, on the type (generators cannot see each other's output). **AOT spike**:
  `[JsonConverter(typeof(ValueRangeJsonConverter<>))]` on a generic struct under System.Text.Json source generation; if
  open generic converters are not supported there, the filter-record generator emits the closed converters for the `T`s
  a record uses (FL-P0).
- Every key and fixed word is declared once in a `[UnionJsonNames]` class (core's `FilterJsonNames`, ⚑FL101): the
  converters write its `JsonEncodedText` names and switch on its `Keys` constants, and each type's `[UnionCaseJson]`
  shape names the same constants, from which the union generator writes a filter union's classifier (03 §6.1,
  [unions 01](../unions/01-generated-unions.md) §6.1). An app's filter type does the same with its own names class.
- The empties bit has one spelling in every type (⚑FL89): `"empty": true` beside a test; alone `null`,
  `{ "empty": "only" }`, `{ "empty": false }`, `{ "nothing": true }`, so each reader accepts what `EmptyMatch` writes.
- Operator keys (`">="`, `">"`, `"<="`, `"<"`, `"=="`) are written as spelled whatever the options' encoder (the default
  one would write `"\u003E="`); readers accept both.
- Readers report problems as `FilterProblem` with the JSON path, never `JsonException` text to a user (⚑FL85): a converter
  can only return a valid value or throw, so it throws `FilterJsonException : JsonException` with `Problem`, and
  System.Text.Json sets `Path` to the property holding the filter (`$.Total`, `$[1].Total`). An end or value `T`'s own
  converter refuses is `Malformed` with the cause kept. The boundary that deserializes a request (Cqrs, Datasets) catches
  that one type and reports `Problem` at `Path` as a validation error; reading stops at the first problem.

## 5. Text form and sentences

### 5.1 Compact text (⚑FL48)

One grammar per type (02–04), all with `|empty` for the empties bit and `%`-escaping of the separators. Used by deep links
(NavigatR route values), saved views, logs (`ILogValue`), the grid's filter row and the CLI. Example query string:
`Date=this-month&StoreId=12,15&Total=100..&CustomerName=silva&Seller=me`.

### 5.2 Sentences and chips (YFex.Localization, ⚑FL49)

`FilterText` in YFex.Localization writes a filter as people say it, with message keys declared once and texts in the
language files (no text in C#). Two lengths:

| Filter | Chip | Sentence |
|---|---|---|
| `Total: ValueRange.AtLeast(100)` | Total ≥ R$ 100,00 | total of at least R$ 100,00 |
| `Date: Period.Last(30, Day)` | Date: last 30 days | in the last 30 days |
| `Status: ValueSet.NotIn(Canceled)` | Status ≠ Canceled | status is not Canceled |
| `CustomerName: "silva"` | Customer contains "silva" | customer name contains "silva" |
| `Seller: ActorFilter.Me` | Seller: me | sold by me |
| `Lines: Related.Any(…)` | Lines: product Dipyrone, qty ≥ 5 | with a line of Dipyrone and quantity at least 5 |

The field label comes from the row's display names (Localization field labels). Users: the grid's filter chips, "why isn't
this row shown" (06 §5), report headers ("Sales — this month, store 7"), export audit (06 §8), AI answers ("I filtered
sales of the last 30 days above R$ 100").

## 6. `FilterSpec` / `ViewSpec`: the client language (⚑FL44, ⚑FL45)

`ViewSpec` stays the **client-side** language: rows already loaded, saved views, "print what I see", quick search
(⚑DT5). It is not how a query receives filters. Two pieces connect them.

### 6.1 Every `FilterOperator` has a typed home

| Core `FilterOperator` | Typed filter |
|---|---|
| `Contains`, `StartsWith`, `Equals` (text) | `TextMatch.Contains/StartsWith/Equals` |
| `Equals` (value) | `ValueRange.Exactly` (or `ValueSet.In` of one) |
| `NotEquals` | `ValueSet.NotIn` of one; for a `RangeSet` field, every value but that one |
| `IsEmpty`, `IsNotEmpty` | empties bit: `Filter.Empty`, `Filter.NotEmpty` (or `EmptyMatch`) |
| `OneOf` | `ValueSet.In` |
| `GreaterThan`, `GreaterOrEqual`, `LessThan`, `LessOrEqual`, `Between` | `ValueRange`, or a `RangeSet` of that one band |
| `Expression` | no filter type: the Expressions filter dialect; a leftover unless the query takes an expression parameter |
| `Rule` (⚑FL45) | any filter by its compact text (⚑FL48): several bands or outside (`RangeSet`), exclusive pairs, `\|empty`, negated or non-folded text, `EndsWith`, `Words`, `nothing`, and filter types of other libraries (`Period`, `ActorFilter`) |

Built in FL-P1 (⚑FL88): `IFilter<TSelf, TValue>` has `FilterSpec? ToFilterSpec(string path)` and `static bool
TryFromFilterSpec(FilterSpec, out TSelf, out FilterProblem)` (`EmptyMatch` has both without the interface). Each type
writes the classic operator when one states the whole filter, so a grid shows it as a chip, else `Rule` with the compact
text; no filter is `null`. Readers take both: a `Between` end that is `""` is open and `""` in `OneOf` lets empty fields
through, as YFex.UI's grid sends them; values use the field type's invariant text, unescaped. An operator the type cannot
hold (`Contains` on a range, several `OneOf` values for a range, `Expression`) is `FilterProblem.NotSupported`, a leftover
(§6.2). The developer writes none of it: the generated translator calls these per parameter. The grid's `InPeriod` keeps
its period once `Period` exists (FL-P2) as a `Rule` with the period's text.

### 6.2 The generated translator

```csharp
// generated on every IFilterOf<TRow> record (04 §6)
var query = SalesSearch.FromViewSpec(grid.CurrentView, out ViewSpec leftovers) with { Page = 1, PageSize = 100 };
if (leftovers.Filters.Count > 0 || leftovers.Search is not null) …   // filters this query cannot take (the sort is always left over)
```

- Path → parameter by the generated field map (no hand-written switch). `ViewSpec.Search` → the `Search` parameter when
  the query has one. Sort → the query's sort parameter (Cqrs/Datasets; outside this design).
- **A leftover is never applied to a single server page** (it would show "page 1 of the filtered rows" as if it were the
  whole result). The caller either loads the complete result when the source is small enough (the grid's client mode, a
  dataset with a declared row limit) and filters in memory, or refuses with `filter.not-supported` naming the field.
- `ToViewSpec()` is the reverse (a server query shown as chips in a grid).

## 7. Expressions (YFex.Expressions, ⚑FL50)

`FilterExpr.ToExpr(in FilterTerm, Expr field)` builds the rule-language tree (`>=`, `and`, `between`, `in`, `isSet`,
`contains`) so Studio, Rules and Reactions can show and evaluate a filter as a condition; `TryFromExpr` recognizes the
reverse (a condition `Total >= 100 and Total < 500` becomes a pushable `ValueRange`). Relative periods need date functions
(`startOfWeek`, `startOfMonth`, `addDays`, `today()` in a zone): request to Expressions. Field-vs-field conditions stay
expressions (04 §9).

## 8. JSON Schema for AI tools and Studio (⚑FL51)

Each filter type writes its JSON Schema (a static-abstract `WriteJsonSchema`), so YFex.Validation's `JsonSchemaWriter`
(which describes query records for AI tool parameters and Studio slots) shows, for `Total`, "a number, or an object with
`>=`, `>`, `<=`, `<`, `between`, `empty`" instead of "object". Models then write valid filters on the first try; a wrong
one comes back as a violation with the JSON path.
