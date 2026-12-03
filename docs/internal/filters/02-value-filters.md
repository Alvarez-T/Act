# 02 — Value filters: ranges, sets, text, presence, bands, flags, lists

Part of the [filter value types design](README.md). Each type follows the same outline: what it is, C# before → after,
conversions and operators, text and JSON, in memory, SQL, UI editor, validation. The shared contracts, conversions table
and empties model are in [01](01-model-and-usability.md); algebra and projections in [05](05-algebra-and-projections.md).
All types live in core, namespace `YFex.Filtering` (⚑FL1), unless a section says otherwise.

## 1. `ValueRange<T>` — two ends, each open, included or excluded (⚑FL13)

**What.** One parameter covers `≥`, `>`, `≤`, `<`, between, exactly, open ends and mixes (`> 100 and ≤ 500`), plus the
empties bit. `T : IComparable<T>` (01 §6).

```csharp
public readonly struct ValueRange<T> : IFilter<ValueRange<T>, T> where T : IComparable<T>
{
    // T _low, T _high, byte _flags: low end (open | included | excluded), high end (same), empties, set
    public bool HasLow { get; }  public T Low { get; }  public bool LowIncluded { get; }
    public bool HasHigh { get; } public T High { get; } public bool HighIncluded { get; }
    public bool IsExactly(out T value);
    public ValueRange<T> AtMost(T high);  public ValueRange<T> Below(T high);     // chain a second end
    public ValueRange<T> OrEmpty();       public ValueRange<T> WithoutEmpty();    // the empties bit (01 §9)
}

public static class ValueRange           // non-generic factories, so T is inferred
{
    public static ValueRange<T> Exactly<T>(T value);
    public static ValueRange<T> AtLeast<T>(T low);   public static ValueRange<T> Above<T>(T low);
    public static ValueRange<T> AtMost<T>(T high);   public static ValueRange<T> Below<T>(T high);
    public static ValueRange<T> Between<T>(T low, T high);          // both included
    public static RangeStart<T> From<T>(T low);                     // .Until(high) half-open, .To(high) included
}
```

**Before → after.**

```csharp
// before: two parameters per field, the operator fixed by the developer, inclusivity in a comment
public sealed record SalesSearch(decimal? MinTotal, decimal? MaxTotal, DateTimeOffset? From, DateTimeOffset? To);
if (q.MinTotal is { } min) sales = sales.Where(s => s.Total >= min);
if (q.MaxTotal is { } max) sales = sales.Where(s => s.Total <= max);      // < or ≤? the user can't choose

// after: one parameter, the user chooses
public sealed partial record SalesSearch(ValueRange<Money>? Total = null, ValueRange<DateTimeOffset>? At = null);
sales = sales.Where(q.Total, s => s.Total).Where(q.At, s => s.At);

new SalesSearch(Total: ValueRange.Above(new Money(100)).AtMost(new Money(500)));   // > 100 and ≤ 500
new SalesSearch(At: ValueRange.From(shiftStart).Until(shiftEnd));                  // [start, end)
new SalesSearch(Total: ValueRange<Money>.Empty);                                   // sales with no total yet
```

**Instants and days.** Instants use half-open ranges (`From(a).Until(b)`); `DateOnly` ranges include both days, as people
say them ("1 to 31 January"). A day range filters a timestamp column through the caller's calendar:
`range.ToInstants(calendar)` gives `[first day 00:00 in the zone, day after the last 00:00)`; the `Where` overloads that take
a `CalendarContext` do it for the handler (03 §1).

**Conversions and operators.** `T`, `(T, T)`, `Bounds<T>`, `ValidityPeriod` (for `DateTimeOffset`) convert implicitly;
`(ValueRange<T>)` → `Bounds<T>` is explicit (01 §4). `&` intersects (always one range or `Nothing`); `|` and `!` give a
`RangeSet<T>`.

**`Bounds<T>` stays** (⚑FL15): it is the inclusive guard of rule parameters and input limits (`Contains`, `Clamp`,
`IsValid`), a different job. Relation: implicit `Bounds<T>` → `ValueRange<T>`, explicit back, `TryGetBounds`, and an
extension `&` on `Bounds<T>` so a rule's guard can narrow a user's range: `q.Discount & rule.Guard`.

**Text.** `100..500` (both included), `100..`, `..500`, `>100`, `>=100`, `<500`, `<=500`, `=100` or `100`; exclusive ends
in interval notation `[a..b)`, `(a..b]`; instants also accept the ISO 8601 interval `a/b` (half-open, `..` for an open end,
as `ValidityPeriod` writes it). Values use `T`'s own invariant format. Empties: suffix `|empty`; `empty`; `!empty`.

**JSON** (05 §4). `{ ">=": 100, "<": 500 }`, `{ "between": [100, 500] }`, `100` (exactly), `{ ">=": 100, "empty": true }`,
`{ "empty": "only" }`. Ends are written with `T`'s own JSON converter (Money writes its own shape).

**In memory.** Two `CompareTo` calls at most; partitioned values (`Money`) check `CanCompare` first (01 §6).

**SQL.** `col >= @f0 AND col < @f1`; an open end writes nothing; `exactly` writes `col = @f0`; `OR col IS NULL` when empties
pass. `Money` adds `AND currency_col = @f2` when the mapping has a currency column.

**UI editor.** `YRangeFilterEditor`: operator picker (exactly, at least, more than, at most, less than, between) + one or two
inputs of `T`'s own editor (a `Money` input for money), "include empty" check; the filter row's inline syntax (`>20`,
`5..30`) is the text form above.

**Validation.** `filter.range.inverted` (low > high), `filter.range.empty` (`(5..5)`), `filter.range.incomparable`
(two currencies).

## 2. `ValueSet<T>` — in / not in (⚑FL16)

**What.** A set of values the field must (or must not) be one of, plus the empties bit. Renamed from "OneOf" (the
third-party OneOf library); `FilterOperator.OneOf` keeps its name in core (05 §6).

```csharp
[CollectionBuilder(typeof(ValueSet), nameof(ValueSet.Create))]
public readonly struct ValueSet<T> : IFilter<ValueSet<T>, T>, IReadOnlyCollection<T> where T : notnull
{   // no IEquatable<T> constraint: enums don't implement it; EqualityComparer<T>.Default doesn't box structs or enums
    public bool IsNegated { get; }                       // not in
    public static ValueSet<T> In(params ReadOnlySpan<T> values);
    public static ValueSet<T> NotIn(params ReadOnlySpan<T> values);
}
```

Storage: enums whose codes fit 0..63 use a `ulong` mask (as core `OptionSet` does); other `T` a sorted distinct array
(binary search when `T : IComparable<T>`, otherwise a frozen set built once at construction when there are more than 16
values). `Matches` never allocates.

**Before → after.**

```csharp
// before
public sealed record SalesSearch(IReadOnlyList<long>? StoreIds, bool ExcludeCanceled);
if (q.StoreIds is { Count: > 0 } ids) sales = sales.Where(s => ids.Contains(s.StoreId.Value));

// after
public sealed partial record SalesSearch(ValueSet<StoreId>? StoreId = null, ValueSet<SaleStatus>? Status = null);
new SalesSearch(StoreId: [s1, s2], Status: !ValueSet.In(SaleStatus.Canceled));     // not canceled
sales = sales.Where(q.StoreId, s => s.StoreId).Where(q.Status, s => s.Status);
```

**Conversions and operators.** `T`, `T[]`, collection expressions (01 §4). `&` and `|` are closed: in ∩ in = in (common),
in ∩ not in = in (difference), not in ∩ not in = not in (union), and the duals for `|`. `!` swaps in and not in.

**`OptionSet` stays** (core, untyped `RawValue` set used by `FieldConstraints.Options` and Rules `Grant`). Relation:
`ValueSet<T>` ↔ `OptionSet` when `T` is an enum or `IRawValue<T>`, so a rule that limits the allowed values intersects
with what the user picked: `q.PaymentMethod & decision.Options.ToValueSet<PaymentMethod>()`.

**Text.** `12,15,20`; `!3` not in; a `,` or `%` inside a value is written `%2C` / `%25`; `|empty` suffix.
**JSON.** `[12, 15]` (shorthand for in), `{ "in": [12, 15] }`, `{ "notIn": ["Canceled"] }`, `"empty"` key as in §1.

**SQL.** `col IN (@f0, @f1)`; above a dialect threshold (default 64) one array parameter: PostgreSQL `= ANY(@f0)`, SQL
Server `IN (SELECT value FROM OPENJSON(@f0))`, SQLite `IN (SELECT value FROM json_each(@f0))`, Oracle a collection bind
(request to Data, README#requests). **Not in and `NULL`:** `NOT IN` with a `NULL` in the list matches nothing, so the bridge
writes `col NOT IN (…)` only over non-null parameters and adds `OR col IS NULL` from the empties bit, never from the list.

**UI editor.** `YSetFilterEditor`: checklist with search, *Select all*, *Invert* (not in) and per-value **counts** (facets,
06 §1); enums show their localized names.

**Validation.** `filter.set.too-large` (default 1 000 values, a query may set its own limit, 06 §7).

## 3. `TextMatch` — contains, starts, ends, equals, words (⚑FL17, ⚑FL18, ⚑FL19)

**What.** How a text field must match, how case and accents count, and whether the match is negated.

```csharp
public readonly struct TextMatch : IFilter<TextMatch, string>
{
    public TextMatchMode Mode { get; }       // Contains, StartsWith, EndsWith, Equals, Words (all words, any order)
    public TextFold Fold { get; }            // Folded (default: case and accents ignored), IgnoreCase, Exact
    public bool IsNegated { get; }           // not contains…
    public string Text { get; }
    public static TextMatch Contains(string text); public static TextMatch StartsWith(string text); …
    public static TextMatch Words(string text);    // "joão silva" matches "Silva, João"
}
```

**Before → after.**

```csharp
// before: every handler picks its own matching, usually case-sensitive and accent-sensitive by accident
if (!string.IsNullOrWhiteSpace(q.Customer)) sales = sales.Where(s => s.Customer.Name.Contains(q.Customer));

// after
public sealed partial record SalesSearch(TextMatch? CustomerName = null);
new SalesSearch(CustomerName: "sao paulo");               // finds "São Paulo"
new SalesSearch(CustomerName: TextMatch.StartsWith("NF")); 
sales = sales.Where(q.CustomerName, s => s.Customer.Name);
```

**Folding needs one owner.** Matching "sao" against "São" uses Localization's `TextFolding` today. A core type cannot call
YFex.Localization, and an extension `Matches` in Localization would lose to any instance member and leave `TextMatch`
without a working `IFilter<string>` in core. Recommended (⚑FL18): **move `TextFolding` to core** (`YFex.Text`; three
BCL-only functions, like `StableHash64` in `YFex.Helpers`), with a type forward in YFex.Localization so its callers keep
compiling. Alternatives: keep the user's split (type in core, folded `Matches` as a Localization extension, with the costs
above), or place `TextMatch` itself in YFex.Localization (if the foundation tier is accepted). The same review checks YFex.Search's
`TextNormalization` for the duplicate it may be (⚑DG71 aimed at one folding).

**No regular expressions** (no portable SQL form, denial-of-service risk). Spreadsheet wildcards (`*`, `?`) belong to the
Expressions filter dialect (⚑XS9); a later `Pattern` mode can map to `LIKE` if users ask.

**Text.** `silva` contains; `=silva` equals; `silva*` starts with; `*silva` ends with; `~joão silva` all words; `!silva` not
contains; `:exact` / `:case` suffix changes the folding; `|empty` as elsewhere. Same prefixes as the grid's filter row
(⚑DG106: bare text = contains).
**JSON.** `"silva"` (contains), `{ "contains": "silva" }`, `{ "startsWith": "NF" }`, `{ "equals": "x", "fold": "exact" }`,
`{ "words": "joão silva" }`, `{ "not": { "contains": "teste" } }` (`"fold"`: `"folded"`, `"ignoreCase"`, `"exact"`).

**In memory.** Folds the field once per row into a stack buffer (`FoldKeepingPositions` is reused by `YSearchHighlight` to
mark the match), then ordinal search.

**SQL** (⚑FL19). Always a parameter, `%`/`_`/escape characters escaped in the value with an `ESCAPE` clause. Folded matching
needs the database to fold: recommended is a **folded shadow column** maintained by YFex.Data's generated mapping
(`customer_name_folded`, indexable, the same fold as memory on every engine); fallbacks per dialect (PostgreSQL `unaccent` +
`lower`, SQL Server an accent- and case-insensitive collation, Oracle `NLSSORT(... 'BINARY_AI')`, SQLite a registered
function). `Words` = one `LIKE` per word joined by `AND`.

**Privacy** (⚑FL59). Contains, starts-with and equality on a field the caller sees masked would let them probe the hidden
value one character at a time; such filters are refused (`filter.field.masked`), presence stays allowed (06 §9).

**UI editor.** `YTextFilterEditor`: mode picker + text box; the grid's search box uses `TextMatch.Words` and
`YSearchHighlight` marks the matches with the same folding.

**Validation.** `filter.text.too-short` (cost guard: contains with fewer than N characters on a large source, 06 §7),
`filter.field.masked`.

## 4. `Presence` — empty or not (⚑FL23)

`Presence.Missing`, `Presence.Present`, `Presence.Any` for a field whose type has no richer filter type (a note, a file, a
JSON blob). Every other filter type already carries the empties bit (01 §9), so `Presence` is rarely needed.
Text `empty` / `!empty`; JSON `"empty"` / `"present"`; SQL `IS NULL` (`OR col = ''` for text columns, as
`FilterOperator.IsEmpty` says); UI: a three-way toggle.

## 5. `RangeSet<T>` — several bands, outside, buckets (⚑FL20)

**What.** A normalized list of disjoint ranges (sorted, merged), plus the empties bit. A full Boolean algebra: `&`, `|`, `!`
are closed. It is also the **bucket definition** for histograms and group-by bands.

```csharp
new ProductSearch(Price: [(0m, 50m), (100m, 200m)]);             // collection expression of tuples → ranges → bands
new ProductSearch(Price: !ValueRange.Between(new Money(10), new Money(20)));   // outside 10..20
var bands = RangeSet.Buckets(new Money(0), new Money(50), new Money(100), new Money(500));
// [0, 50), [50, 100), [100, 500), [500, ∞): an Excel-style histogram (06 §2)
var even = RangeSet<Money>.EqualWidth(new Money(0), new Money(1000), bands: 10);   // generic-math extension, T : IAmount<T>
```

Text `0..50,100..200` and `!10..20`; JSON `{ "anyOf": [ { "between": [0, 50] }, { ">=": 100 } ] }` and
`{ "not": { "between": [10, 20] } }`. In memory: binary search over the bands. SQL: `(col >= @a AND col < @b) OR (…)`;
as buckets: `CASE WHEN col < @e1 THEN 0 WHEN col < @e2 THEN 1 … END` for `GROUP BY` (06 §2). UI: a band list editor and the
histogram's own bars (click a bar → that band). Validation: inverted or overlapping bands in input → normalized, not
rejected; empty bands → `filter.range.empty`.

## 6. `FlagsMatch<TEnum>` — `[Flags]` enums (⚑FL21)

**What.** Masks for a flags field: all of, any of, none of, exactly. `TEnum : unmanaged, Enum`, read as a `ulong` without
boxing.

```csharp
new ProductSearch(Traits: FlagsMatch.HasAll(Trait.Refrigerated | Trait.Controlled).HasNone(Trait.Discontinued));
```

`Matches`: `(v & all) == all && (any == 0 || (v & any) != 0) && (v & none) == 0`. `&` merges the masks (conflicts →
`Nothing`), `|` gives any-of, `!` is not offered (the complement of "all of" is not a flags match). Text
`all:Refrigerated+Controlled;none:Discontinued`; JSON `{ "hasAll": [...], "hasNone": [...] }`. SQL needs a bitwise *and*
per dialect (`&`, Oracle `BITAND`; request to Data). UI: a checklist with three states per flag (must, must not, either).

## 7. `SetMatch<T>` — list-valued fields (⚑FL22)

**What.** For a field that holds a list of scalars (tags, roles, a product's categories): contains any, contains all,
contains none, and a count range.

```csharp
new ProductSearch(Tags: SetMatch.ContainsAny<TagId>([promo, summer]));
new UserSearch(Roles: SetMatch.ContainsAll<RoleId>([cashier]).CountAtMost(2));
```

In memory over `ReadOnlySpan<T>`. SQL depends on how the list is stored, which the YFex.Data mapping knows: a child table
(→ `EXISTS`, the same writer as `Related`, 04 §5), a PostgreSQL array (`&&`, `@>`), a JSON array (`OPENJSON`, `json_each`).
Not for child **rows** with several fields: that is `Related<TFilter>` (04 §5). Text `any:a,b` / `all:a` / `none:a`; JSON
`{ "containsAny": [...] }`. UI: the set editor with an any/all/none switch.

## 8. Which type for which field

| Field type | Default filter type | Also fits |
|---|---|---|
| number, `Money`, `Quantity`, `Mass`, `Percentual`, any `IComparable<T>` value object | `ValueRange<T>` | `RangeSet<T>` (bands), `ValueSet<T>` (exact picks) |
| `DateOnly` | `DateFilter` (03 §6) | `ValueRange<DateOnly>`, `Period`, `Aging` |
| `DateTimeOffset`, `DateTime` | `InstantFilter` (03 §6) | `ValueRange<DateTimeOffset>`, `TimeWindow`, `WeekdaySet`, `ChangedSince` |
| `TimeOnly` | `ValueRange<TimeOnly>` | `TimeWindow` (wraps midnight) |
| enum | `ValueSet<TEnum>` | `FlagsMatch<TEnum>` for `[Flags]` |
| id / code value object (`StoreId`, `Sku`) | `ValueSet<T>` | `HierarchyFilter<T>` (04 §4) |
| `string` | `TextMatch` | `ValueSet<string>` (exact codes, ordinal) |
| `bool` | `bool?` | — |
| list of scalars | `SetMatch<T>` | — |
| child rows | `Related<TFilter>` (04 §5) | — |
| actor stamp / actor reference | `ActorFilter` (YFex.Actors, 04 §1) | `ValueSet<ActorReference>` |
| `TenancyPath` | `ScopeFilter` (04 §2) | — |
| anything else | `Presence` | — |
