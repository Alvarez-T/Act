# 02 — Value filters: ranges, sets, text, presence, bands, flags, lists

Part of the [filter value types design](README.md). Each type follows the same outline: what it is, C# before → after,
conversions and operators, text and JSON, in memory, SQL, UI editor, validation. The shared contracts, conversions table
and empties model are in [01](01-model-and-usability.md); algebra and projections in [05](05-algebra-and-projections.md).
All types live in core, namespace `YFex.Filters` (⚑FL1), unless a section says otherwise.

## 1. `ValueRange<T>` — two ends, each open, included or excluded (⚑FL13)

**What.** One parameter covers `≥`, `>`, `≤`, `<`, between, exactly, open ends and mixes (`> 100 and ≤ 500`), plus the
empties bit. `T : IComparable<T>, ISpanParsable<T>, ISpanFormattable` (⚑FL77, 01 §6). Built in core
`src/YFex/Filters/ValueRange*.cs`.

```csharp
public readonly partial struct ValueRange<T> : IFilter<ValueRange<T>, T>, ILogValue<ValueRange<T>>
    where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
{
    // T _low, T _high, byte flags: has low, low excluded, has high, high excluded, rejects empty, no values, field partition
    public bool HasLow { get; }  public T Low { get; }  public bool LowIncluded { get; }    // Low throws without HasLow
    public bool HasHigh { get; } public T High { get; } public bool HighIncluded { get; }
    public bool IsInFieldPartition { get; }                                     // ⚑FL80
    public bool IsExactly(out T value);
    public ValueRange<T> AtMost(T high);  public ValueRange<T> Below(T high);    // add the high end; throws if one is set
    public ValueRange<T> OrEmpty();       public ValueRange<T> WithoutEmpty();   // the empties bit (01 §9)
    public ValueRange<T> InFieldPartition();                                    // money "in the field's currency" (⚑FL79)
    public bool TryGetLimits(out Limits<T> limits);
    public FilterProblem Check();                                               // always None: every way in validates
}

public static class ValueRange           // non-generic factories, so T is inferred; all reject empty fields
{
    public static ValueRange<T> Exactly<T>(T value);
    public static ValueRange<T> AtLeast<T>(T low);   public static ValueRange<T> Above<T>(T low);
    public static ValueRange<T> AtMost<T>(T high);   public static ValueRange<T> Below<T>(T high);
    public static ValueRange<T> Between<T>(T low, T high);          // both included
    public static RangeStart<T> From<T>(T low);                     // .Until(high) half-open, .To(high) included
    public static bool TryCreate<T>(RangeEnd<T> low, RangeEnd<T> high, out ValueRange<T> range, out FilterProblem problem);
    [Obsolete(error: true)] public static void AtLeast(string low);  // and every other factory: CS0619 (⚑FL14)
}
// RangeEnd<T>.Open, RangeEnd.Included(v), RangeEnd.Excluded(v): one end for TryCreate (editors, readers).
```

Factories throw `ArgumentException` for inverted, empty (`(5..6)` over integers too) or two-currency ends;
`TryCreate`, `TryParse(…, out FilterProblem)` and the JSON reader refuse the same input.

**Before → after.**

```csharp
// before: two parameters per field, the operator fixed by the developer, inclusivity in a comment
public sealed record SalesSearch(decimal? MinTotal, decimal? MaxTotal, DateTimeOffset? From, DateTimeOffset? To);
if (q.MinTotal is { } min) sales = sales.Where(s => s.Total >= min);
if (q.MaxTotal is { } max) sales = sales.Where(s => s.Total <= max);      // < or ≤? the user can't choose

// after: one parameter, the user chooses
public sealed partial record SalesSearch(ValueRange<Money> Total = default, ValueRange<DateTimeOffset> At = default);
sales = sales.Where(q.Total, s => s.Total).Where(q.At, s => s.At);

new SalesSearch(Total: ValueRange.Above(new Money(100)).AtMost(new Money(500)));   // > 100 and ≤ 500
new SalesSearch(At: ValueRange.From(shiftStart).Until(shiftEnd));                  // [start, end)
new SalesSearch(Total: Filter.Empty);                                              // sales with no total yet
```

**Instants and days.** Instants use half-open ranges (`From(a).Until(b)`); `DateOnly` ranges include both days, as people
say them ("1 to 31 January"). A day range filters a timestamp column through the caller's calendar:
`range.ToInstants(calendar)` gives `[first day 00:00 in the zone, day after the last 00:00)`; the `Where` overloads that take
a `CalendarContext` do it for the handler (03 §1).

**Conversions and operators.** `T`, `Limits<T>`, `EmptyMatch`, `ValidityPeriod` (for `DateTimeOffset`, declared on
`ValidityPeriod`) convert implicitly; `(ValueRange<T>)` → `Limits<T>` is explicit (01 §4). `&` intersects (always one
range or `Nothing`); `|` and `!` give a `RangeSet<T>` (FL-P7). Equality, hash and term use the canonical form (05 §2.4).

**`Limits<T>` stays** (⚑FL15; named `Bounds<T>` until 2026-12-04): it is the inclusive guard of rule parameters and input limits (`Contains`, `Clamp`,
`IsValid`), a different job. Relation: implicit `Limits<T>` → `ValueRange<T>`, explicit back, `TryGetLimits` (two
included ends, no empties, fixed partition). A rule's guard narrows a user's range with no extension operator:
`q.Discount & rule.Guard` and `rule.Guard & q.Discount` compile through the implicit conversion.

**Text.** `100..500` (both included), `100..`, `..500`, `>100`, `>=100`, `<500`, `<=500`, `=100` or `100`; exclusive ends
in interval notation `[a..b)`, `(a..b]`; instants also accept the ISO 8601 interval `a/b` (half-open, `..` for an open end,
as `ValidityPeriod` writes it). Values use `T`'s own invariant format, ISO 8601 (`O`) for `DateOnly`, `TimeOnly`,
`DateTime` and `DateTimeOffset`; `% | ( ) [ ]` inside an end are `%`-escaped (negative `Money` writes parentheses).
Empties: suffix `|empty`; `empty`; `!empty`; `nothing`. Money text with no currency reads as BRL until step 6 spells the
field's currency (⚑FL79, ⚑FL80).

**JSON** (05 §4). `{ ">=": 100, "<": 500 }`, `{ "between": [100, 500] }`, `100` (exactly), `{ "==": 100, "empty": true }`,
`{ ">=": 100, "empty": true }`, `{ "empty": "only" }`, `{ "empty": false }`, `{ "nothing": true }`. Ends are written with
`T`'s own JSON converter (Money writes its own shape).

**In memory.** Two `CompareTo` calls at most, in the threshold form of 09 §3; partitioned values (`Money`) check
`CanCompare` first, and a range in the field's partition compares with `CompareIgnoringPartition` (01 §6). 0 B per row.

**Term and hash** (05 §1, §2.4). `FilterTerm.Range(Low, LowIncluded, High, HighIncluded, AnyPartition, AcceptsEmpty)`, open
end `RawValue.None`; the hash is the header, the flags byte and each end's `RawValue` bytes (type tag 2). Ends with no raw
form throw `FilterTermUnavailableException` (⚑FL78).

**SQL.** `col >= @f0 AND col < @f1`; an open end writes nothing; `exactly` writes `col = @f0`; `OR col IS NULL` when empties
pass. `Money` adds `AND currency_col = @f2` when the mapping has a currency column, except for a range in the field's
partition (`AnyPartition`, ⚑FL80).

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

**Folding and matching have one owner** (⚑FL18). One algorithm decides what "matches" means wherever a person types text:
`TextFolding` (lowercase, no accents) and `TextMatcher` (every typed word must occur in the text; whole text > word start >
inside a word scores higher; matched runs for highlighting). Its users: Search (`FuzzyScorer`, `QueryAnalyzer`, the
capability catalog), the UI's `SuggestionEngine` and `YSearchHighlight`, YFex.Domain's `CodeTable`. The data grid's quick
search states the same rule ("each word anywhere in the row; case and accents ignored"). A core `TextMatch` cannot call
Localization, and an extension `Matches` there would lose to any instance member. So **both are in core**, namespace
`YFex.Text`, BCL only (moved from YFex.Localization in FL-P1). A type forward cannot change a namespace, so callers change
their `using`:

| In core | From | Change |
|---|---|---|
| `TextFolding` | YFex.Localization | adds `FoldKeepingPositions(ReadOnlySpan<char>, Span<char>)`, folding into a caller's buffer with 0 B (the `Matches` gate) |
| `TextMatcher` | YFex.Localization | adds `Matches(tokens, candidateFolded)`, the yes/no half of `TryScore` without the score, 0 B |
| `MatchRange(Start, Length)` | YFex.Search.Public | the one matched-run type |
| ~~Localization's `TextMatch(Start, Length)`~~ | YFex.Localization | removed: the same thing as `MatchRange`, and its name is the filter's; `TryScore` fills a `List<MatchRange>` (breaking) |
| ~~Search's `TextNormalization.Fold`, `Tokenize`~~ | YFex.Search | removed: copies of `TextFolding.Fold` and `TextMatcher.Tokenize`; `DigitsOnly` stays in Search |

The fold (user, 2026-12-07): decompose, drop non-spacing marks, then lowercase (`İ` → `i` in `Fold` and `FoldChar` alike,
09 §2); the one-letter letters without a decomposition fold too (`ø ł đ ħ ı` → `o l d h i`); letters that would become two
(`ß æ œ`, ligatures such as `ﬁ`) stay, so the position-keeping fold keeps the length (`strasse` does not find `Straße`);
surrogates stay as they are, so text with an emoji folds without throwing (⚑LZ71). `FoldChar` reads a table of 256
characters per page, built on first use.

- **`TextMatch.Words` is `TextMatcher.Matches`**: the grid's search box, the filter, suggestion lists and Search agree on
  every row. `Contains`, `StartsWith`, `EndsWith`, `Equals` use the same fold and an ordinal comparison.
- **Search keeps ranking**: scores, frecency, format detectors, the orchestrator. A filter is a yes/no test that must also
  become SQL; a score cannot become a `WHERE`.
- Rejected: `TextMatch` in YFex.Search (contracts and the UI cannot reference an engine that pulls in Persistence);
  folded `Matches` as a Localization extension (instance-member trap, incomplete `IFilter` in core); `TextMatch` in
  Localization.

**No regular expressions in `TextMatch`**: patterns are their own type, `TextPattern` (§3.1). Spreadsheet wildcards
(`*`, `?`) belong to the Expressions filter dialect (⚑XS9).

**Text.** `silva` contains; `=silva` equals; `silva*` starts with; `*silva` ends with; `~joão silva` all words; `!silva` not
contains; `:exact` / `:case` suffix changes the folding; `|empty` as elsewhere. Same prefixes as the grid's filter row
(⚑DG106: bare text = contains).
**JSON.** `"silva"` (contains), `{ "contains": "silva" }`, `{ "startsWith": "NF" }`, `{ "equals": "x", "fold": "exact" }`,
`{ "words": "joão silva" }`, `{ "not": { "contains": "teste" } }` (`"fold"`: `"folded"`, `"ignoreCase"`, `"exact"`).

**In memory.** Folds the field once per row into a stack buffer, then `TextMatcher.Matches` (`Words`) or an ordinal
search (other modes); `YSearchHighlight` marks the same runs with `FoldKeepingPositions` and `MatchRange`.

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

### 3.1 Regular expressions: a type of their own (⚑FL67)

`TextMatch` stays without regular expressions; a query that accepts patterns says so in the parameter's type, as every
other operator does: `TextPattern Code`, or a union `partial struct CodeFilter : IFilterUnion<TextMatch, TextPattern>` (03 §6.1).

| Why not a `TextMatch` mode | |
|---|---|
| cost | no index can serve a pattern: a full scan in memory and in SQL; a mode would open every text parameter to it |
| safety | catastrophic backtracking; in memory `TextPattern` runs with `RegexOptions.NonBacktracking` (linear time) and a length cap |
| portability | every engine has its own flavor: a pattern must mean the same in .NET and in each dialect |
| audience | power users, Studio, Datasets, data cleaning; a cost guard (06 §7) can still refuse it per query |

- **A portable subset, validated when parsed** (`FilterProblem` `filter.pattern.unsupported`): literals, `.`, classes
  (`[a-z]`, `\d`, `\w`, `\s`), quantifiers `* + ? {n,m}`, anchors `^ $`, alternation, groups. No backreferences,
  lookaround, lazy or possessive quantifiers, which `NonBacktracking` refuses anyway. Options: ignore case; folded (runs
  on the folded text, as `TextMatch`).
- **SQL**: PostgreSQL `~` / `~*`, Oracle and MySQL 8 `REGEXP_LIKE`, SQL Server 2025 `REGEXP_LIKE`, SQLite a function
  registered by YFex.Data (each to confirm in FL-P3). An engine without one gets a leftover: filtered in memory under the
  declared row limit, or refused (05 §6).
- **Text** `/^NF-\d{6}$/`, **JSON** `{ "pattern": "^NF-\\d{6}$" }`. Spreadsheet wildcards (`*`, `?`) stay in the Expressions
  filter dialect (⚑XS9).

### 3.2 Which columns get a folded copy, and names (⚑FL19, ⚑FL68, ⚑FL69)

**The folded copy is chosen by the column's type**, never by hand (⚑FL68): YFex.Data's generated mapping adds
`<column>_folded` (and its migration) for every column whose type implements core `ISearchableText`, and writes it on
insert and update from the value's `SearchText`.

| Column type | Folded copy | Why |
|---|---|---|
| `string` | only with `.Searchable()` in the mapping | most strings are codes, notes, JSON |
| a value object implementing `ISearchableText` | yes, automatically | names, trade names, product descriptions are what people search |
| `FullName`, `LegalName`, `TradeName`, `BusinessName`, `PartyName` (YFex.Domain) | yes: they implement it | — |

- The filter-record generator sees each field's type: a `TextMatch` or `NameMatch` parameter on a field with no folded
  copy is a warning ("dialect fallback, no index").
- `ISearchableText` (core): `string SearchText { get; }`, the text that is folded: "given middle family" for a person,
  "legal trade" for a company with a trade name. Writes that bypass the mapping need a trigger (YFex.Data's job).

**Name types** (⚑FL69, request to YFex.Domain), each formatting and parsing per culture through its `IFormatProvider`:

| Type | Today (YFex.Domain) | Proposed |
|---|---|---|
| `FullName` (pessoa física) | `Given`, `Middle`, `Family`, `Display`, `Sortable`, `Initials`; parses "Given … Family" and "Family, Given" | particles (da, de, do, das, dos, e; van, von, de la) kept lower case and skipped in initials and search; `FirstName`; `ShortName` ("João S."); `Abbreviate(maxLength)` ("João P. A. da Silva", NF-e's 60 characters); title case from all-caps input; suffixes (Filho, Neto, Júnior, Jr., III) |
| `CompanyName` | one string, `WithoutSuffix` (LTDA…) | split into `LegalName` (nome empresarial / razão social; legal name) with a parsed `LegalForm` (Ltda, S.A., SLU, MEI; Inc., LLC, Corp.), `TradeName` (nome fantasia; "doing business as"), and `BusinessName { Legal, Trade }` whose `Display` is the trade name when present |
| `PartyName` | union `FullName` \| `CompanyName` | union `FullName` \| `BusinessName` |
| `Salutation` | — | Sr., Sra., Srta., Dr., Dra., Prof.; Mr., Mrs., Ms., Mx., Dr.: chosen per person, not derived from the name; texts per language from YFex.Localization; `FormalName(name, salutation)` → "Sr. João da Silva", "Mr. Smith" |

Interfaces on each: `IValueObject`, `IEquatable`, `IComparable` on `Sortable` with the culture's collation, span and
UTF-8 parse/format with format letters (`D` display, `S` sortable, `I` initials, `F` first name, `A` abbreviated, `L` legal,
`T` trade), a `[JsonConverter]`, `ILogValue` and `[Sensitive]` for person names (personal data, ⚑FL59), `IRawValue` for
rules, `ISearchableText`.

**Filters for names:**

- `TextMatch` works unchanged over the folded copy.
- **`NameMatch`** (core, over `ISearchableText`): words in any order; particles and legal forms ignored ("silva ltda" finds
  "Padaria Silva Ltda"); initials ("j silva", "JS"); legal or trade name; later "sounds like" (Luiz/Luis, Souza/Sousa,
  Thiago/Tiago, Felipe/Filipe: a Brazilian phonetic key, Metaphone for English) through a `<column>_phonetic` copy.
  Text `~joao silva`; JSON `{ "name": "joao silva" }`.
- `ValueSet<PartyNameKind>`: persons or companies only.
- Grouping by the first letter of `Sortable` (the UI's section index).

## 4. `EmptyMatch` — empty or not (⚑FL23)

`EmptyMatch.Any` (default), `EmptyMatch.Empty`, `EmptyMatch.NotEmpty`, also written `Filter.Empty` / `Filter.NotEmpty`. Two
jobs: the filter type of a field with no richer filter type (a note, a file, a JSON blob), and the shortcut every other
filter type converts from (01 §9). Named like `TextMatch`, `FlagsMatch`, `SetMatch`; formerly `Presence`, which read as
"attendance" rather than "has a value".
`Empty & NotEmpty` is `EmptyMatch.Nothing`. Not an `IFilter<TSelf, TValue>`: it tests presence and has no value type, so it has
the same members without the interface, and `Matches(bool hasValue)`.
Text `""` (any), `empty`, `!empty`, `nothing`; JSON `null` (any), `"empty"`, `"present"`, `"nothing"`; SQL `IS NULL` (`OR col = ''` for text columns, as
`FilterOperator.IsEmpty` says); UI: a three-way toggle.

## 5. `RangeSet<T>` — several bands, outside, buckets (⚑FL20)

**What.** A normalized list of disjoint ranges (sorted, merged), plus the empties bit. A full Boolean algebra: `&`, `|`, `!`
are closed. It is also the **bucket definition** for histograms and group-by bands.

```csharp
new ProductSearch(Price: [ValueRange.Between(0m, 50m), ValueRange.Between(100m, 200m)]);   // collection expression of ranges → bands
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
| name types (`FullName`, `BusinessName`, `PartyName`) | `NameMatch` (§3.2) | `TextMatch` |
| `bool` | `bool?` | — |
| list of scalars | `SetMatch<T>` | — |
| child rows | `Related<TFilter>` (04 §5) | — |
| actor stamp / actor reference | `ActorFilter` (YFex.Actors, 04 §1) | `ValueSet<ActorReference>` |
| `TenancyPath` | `TenancyFilter` (04 §2) | — |
| anything else | `EmptyMatch` | — |
