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
range or `Nothing`); `|` and `!` give a `RangeSet<T>` (§5). Equality, hash and term use the canonical form (05 §2.4).

**`Limits<T>` stays** (⚑FL15; named `Bounds<T>` until 2026-12-04): it is the inclusive guard of rule parameters and input limits (`Contains`, `Clamp`,
`IsValid`), a different job. Relation: implicit `Limits<T>` → `ValueRange<T>`, explicit back, `TryGetLimits` (two
included ends, no empties, fixed partition). A rule's guard narrows a user's range with no extension operator:
`q.Discount & rule.Guard` and `rule.Guard & q.Discount` compile through the implicit conversion.

**Text.** `100..500` (both included), `100..`, `..500`, `>100`, `>=100`, `<500`, `<=500`, `=100` or `100`; exclusive ends
in interval notation `[a..b)`, `(a..b]`; instants also accept the ISO 8601 interval `a/b` (half-open, `..` for an open end,
as `ValidityPeriod` writes it). Values use `T`'s own invariant format, ISO 8601 (`O`) for `DateOnly`, `TimeOnly`,
`DateTime` and `DateTimeOffset`; instants read only an ISO 8601 date and time, `DateTimeOffset` also with an offset or `Z`
(⚑FL123: `22:00`, `2026-01-05` and `5 Jan 2026` are `Malformed`, as the loose parser filled them in with today's date or the
server's offset); `% | ( ) [ ]` inside an end are `%`-escaped (negative `Money` writes parentheses).
Empties: suffix `|empty`; `empty`; `!empty`; `nothing`. A partitioned `T` writes fixed ends with their partition and ends in
the field's partition bare (⚑FL87): `BRL 10.00..BRL 20.00`, `USD 100.00..`, `10.00..20.00` (the field's currency); a bare end
reads as the field's currency (⚑FL79), and one end with a currency fixes both (`USD 10..20`). `Money`'s wire text is format
`W` (`USD 100.00`), which `Money.TryParse` reads; it and filter amounts keep every decimal place (`5.899..` is not `5.90..`,
user 2026-12-07).

**JSON** (05 §4). `{ ">=": 100, "<": 500 }`, `{ "between": [100, 500] }`, `100` (exactly), `{ "==": 100, "empty": true }`,
`{ ">=": 100, "empty": true }`, `{ "empty": "only" }`, `{ "empty": false }`, `{ "nothing": true }`. Ends are written with
`T`'s own JSON converter (Money writes its own shape: a BRL number, else `{ "amount", "currency" }`); a range in the field's
currency adds `"fieldPartition": true` (⚑FL87).

**In memory.** Two `CompareTo` calls at most, in the threshold form of 09 §3; partitioned values (`Money`) check
`CanCompare` first, and a range in the field's partition compares with `CompareIgnoringPartition` (01 §6). 0 B per row.

**Term and hash** (05 §1, §2.4). `FilterTerm.Range(Low, LowIncluded, High, HighIncluded, AnyPartition, AcceptsEmpty)`, open
end `RawValue.None`; the hash is the header, the flags byte and each end's `RawValue` bytes (type tag 2). `Money`'s raw form
carries its currency as the `RawValue.Unit` (none for BRL, ⚑FL86). Ends with no raw form throw
`FilterTermUnavailableException` (⚑FL78).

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
third-party OneOf library); `FilterOperator.OneOf` keeps its name in core (05 §6). Built in FL-P1 step 4
(`src/YFex/Filters/ValueSet.cs`, `.Text.cs`, `ValueSetJsonConverter.cs`, `SetValue.cs`).

```csharp
[CollectionBuilder(typeof(ValueSet), nameof(ValueSet.Create))]
public readonly partial struct ValueSet<T> : IFilter<ValueSet<T>, T>, IReadOnlyCollection<T>, ILogValue<ValueSet<T>>
    where T : notnull
{   // no IEquatable<T> constraint: enums don't implement it; EqualityComparer<T>.Default doesn't box structs or enums
    public bool IsNegated { get; }                       // not in; also true for no filter (not in {})
    public int Count { get; }                            // the listed values
    public ValueSet<T> OrEmpty(); public ValueSet<T> WithoutEmpty(); public FilterProblem Check();
}
public static class ValueSet
{
    public const int MaxValues = 1000;
    public static ValueSet<T> In<T>(params ReadOnlySpan<T> values);      // none: Nothing
    public static ValueSet<T> NotIn<T>(params ReadOnlySpan<T> values);   // none: Filter.NotEmpty
    public static ValueSet<T> Create<T>(ReadOnlySpan<T> values);         // collection expressions; [] is no filter
}
```

Storage: distinct values, ascending when `T` is ordered (`IComparable<T>`, enums, `string` ordinally; not a
`IPartitionedComparable<T>` such as `Money`), else in the order given. Enums whose values all fit 0..63 also keep a `ulong`
mask. Lookup: a scan up to 16 values, then binary search when ordered, otherwise a `FrozenSet<T>` built at construction.
`Matches` never allocates. Values are never empty fields: `null`, `""` or an empty value object throw from the factories
(the empties bit says whether those pass).

**Values' text and raw form (⚑FL82).** Chosen once per `T`: BCL values (numbers, `bool`, `Guid`, `string`, dates and times
in ISO 8601), enums by their `[EnumCode]` (else the member name; a value no member has is its number; JSON too, ⚑FL97), other `T` through
`IRawValue<T>` (the invariant text of its storage, not its formatter for people); a partitioned `T` writes each value with
its partition and reads a bare one in `default(T)`'s (`BRL 12.50,USD 100.00`; a bare amount is BRL, a set has no field
partition, ⚑FL87). Raw values are ordered by `RawValue.Unit` first, so a set of several currencies has one term and hash. A `T` with none still matches, combines
and goes through JSON; its text, term and hash throw `FilterTermUnavailableException` (`TryParse` returns false).

**Before → after.**

```csharp
// before
public sealed record SalesSearch(IReadOnlyList<long>? StoreIds, bool ExcludeCanceled);
if (q.StoreIds is { Count: > 0 } ids) sales = sales.Where(s => ids.Contains(s.StoreId.Value));

// after
public sealed partial record SalesSearch(ValueSet<StoreId> StoreId = default, ValueSet<SaleStatus> Status = default);
new SalesSearch(StoreId: [s1, s2], Status: ValueSet.NotIn(SaleStatus.Canceled));     // not canceled
sales = sales.Where(q.StoreId, s => s.StoreId).Where(q.Status, s => s.Status);
```

**Conversions and operators.** Implicit from `T` (in { value }), `T[]` (in; an empty array allows nothing, so a computed
list that turns out empty never widens a filter; `null` is no filter), `EmptyMatch`, and collection expressions (`[]` is no
filter, 01 §5). `&` and `|` are closed: in ∩ in = in (common), in ∩ not in = in (difference), not in ∩ not in = not in
(union), and the duals for `|`; the empties bits combine the same way. `!` is the full complement (⚑FL83): it swaps in and
not in and flips the empties bit, so `!ValueSet.In(x)` is `ValueSet.NotIn(x).OrEmpty()`. `Covers` is exact (subset, an
in-set never covers a not-in set). `Canonical()` is the set itself.

**`OptionSet` stays** (core, untyped `RawValue` set used by `FieldConstraints.Options` and Rules `Grant`). Relation:
`OptionSet.ToValueSet<T>()` (unrestricted → no filter; values that are not a `T` are left out), so a rule that limits the
allowed values intersects with what the user picked: `q.PaymentMethod & decision.Options.ToValueSet<PaymentMethod>()`. The
reverse waits for a caller.

**Text.** `12,15,20`; `!3` not in; `|empty` suffix; `empty`, `!empty`, `nothing` with no value listed; `""` no filter.
Inside a value `%`, `,` and `|` are written `%25` / `%2C` / `%7C`, and so are a leading `!`, ASCII white space at either
end and a whole value that reads as a keyword (`%65mpty`). Readers refuse more than `MaxValues` values
(`FilterProblem.TooManyValues`).
**JSON.** `null` no filter, `[12, 15]` (in; `[]` no filter), `{ "in": [12, 15] }`, `{ "notIn": ["Canceled"] }`, plus
`"empty": true`, `{ "empty": "only" }`, `{ "empty": false }`, `{ "nothing": true }` as in §1; values by `T`'s own converter.
**Term.** `FilterTerm.In(Values, Negated, AcceptsEmpty)` with distinct `RawValue`s in `RawValue` order; no value listed is
`All` or `Nothing` (05 §1). **Hash.** Type tag 3, the in and empties bits, the count, then each raw value in order.

**SQL.** `col IN (@f0, @f1)`; above a dialect threshold (default 64) one array parameter: PostgreSQL `= ANY(@f0)`, SQL
Server `IN (SELECT value FROM OPENJSON(@f0))`, SQLite `IN (SELECT value FROM json_each(@f0))`, Oracle a collection bind
(request to Data, README#requests). **Not in and `NULL`:** `NOT IN` with a `NULL` in the list matches nothing, so the bridge
writes `col NOT IN (…)` only over non-null parameters and adds `OR col IS NULL` from the empties bit, never from the list.

**UI editor.** `YSetFilterEditor`: checklist with search, *Select all*, *Invert* (not in) and per-value **counts** (facets,
06 §1); enums show their localized names.

**Validation.** `filter.set.too-large` (default `ValueSet.MaxValues` = 1 000 values, `Check()` reports
`FilterProblem.TooManyValues`; a query may set its own limit, 06 §7).

## 3. `TextMatch` — contains, starts, ends, equals, words (⚑FL17, ⚑FL18, ⚑FL19)

**What.** How a text field must match, how case and accents count, and whether the match is negated.

```csharp
public readonly partial struct TextMatch : IFilter<TextMatch, string>, ILogValue<TextMatch>
{
    public TextMatchMode Mode { get; }       // Contains, StartsWith, EndsWith, Equals, Words (all words, any order)
    public TextFold Fold { get; }            // Folded (default: case and accents ignored), IgnoreCase, Exact
    public bool IsNegated { get; }           // not contains…
    public string Text { get; }              // as typed, trimmed; "" without a text
    public static TextMatch Contains(string? text, TextFold fold = TextFold.Folded);   // StartsWith, EndsWith, EqualTo alike
    public static TextMatch Words(string? text, TextFold fold = TextFold.Folded);     // "joão silva" matches "Silva, João"
    public static TextMatch Create(TextMatchMode mode, string? text, TextFold fold = TextFold.Folded);
    public bool Matches(in string? value);  public bool Matches(ReadOnlySpan<char> value);   // null, "": AcceptsEmpty
    public const int MaxLength = 1000;      // FilterProblem.TextTooLong
}
```

**Before → after.**

```csharp
// before: every handler picks its own matching, usually case-sensitive and accent-sensitive by accident
if (!string.IsNullOrWhiteSpace(q.Customer)) sales = sales.Where(s => s.Customer.Name.Contains(q.Customer));

// after
public sealed partial record SalesSearch(TextMatch CustomerName = default);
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
`YFex.Text`, BCL only: `TextFolding` (with `FoldKeepingPositions(ReadOnlySpan<char>, Span<char>)`, 0 B), `TextMatcher`
(with `Matches(tokens, candidateFolded)`, the yes/no half of `TryScore`, 0 B) and `MatchRange(Start, Length)`, the one
matched-run type. Localization's span `TextMatch` and Search's `TextNormalization.Fold`/`Tokenize` are gone.

The fold (user, 2026-12-07): decompose, drop non-spacing marks, then lowercase (`İ` → `i` in `Fold` and `FoldChar` alike,
09 §2); the one-letter letters without a decomposition fold too (`ø ł đ ħ ı` → `o l d h i`); letters that would become two
(`ß æ œ`, ligatures such as `ﬁ`) stay, so the position-keeping fold keeps the length (`strasse` does not find `Straße`);
surrogates stay as they are, so text with an emoji folds without throwing (⚑LZ71). `FoldChar` reads a table of 256
characters per page, built on first use from `Fold` of the character alone, so the two agree on every character (a Hangul
syllable stays whole; a noncharacter that `Normalize` refuses is only lowercased).

- **`TextMatch.Words` is `TextMatcher.Matches`**: the grid's search box, the filter, suggestion lists and Search agree on
  every row. `Contains`, `StartsWith`, `EndsWith`, `Equals` use the same fold and an ordinal comparison. `IgnoreCase`
  lowercases both sides (invariant), `Exact` compares as typed.
- Text trimmed and folded once; no text is no filter; factories reject empty fields; `!` is the complement (⚑FL83).
  Equal when they match alike (`Contains("São") == Contains("sao")`); `Text` keeps what was typed. Algebra: 05 §2.1.
- **Search keeps ranking**: scores, frecency, format detectors, the orchestrator. A filter is a yes/no test that must also
  become SQL; a score cannot become a `WHERE`.
- Rejected: `TextMatch` in YFex.Search (contracts and the UI cannot reference an engine that pulls in Persistence);
  folded `Matches` as a Localization extension (instance-member trap, incomplete `IFilter` in core); `TextMatch` in
  Localization.

**No regular expressions in `TextMatch`**: patterns are their own type, `TextPattern` (§3.1). Spreadsheet wildcards
(`*`, `?`) belong to the Expressions filter dialect (⚑XS9).

**Text.** `silva` contains; `=silva` equals; `silva*` starts with; `*silva` ends with; `*silva*` contains; `~joão silva`
all words; `!silva` not contains (empty fields still rejected, as `!12`); `:exact` / `:case` (ignore case) suffix changes
the folding; `|empty` as elsewhere: `!=nf*:exact|empty`. `%XX` escapes `%`, `|`, a leading `= ~ ! *`, a trailing `*`, the
colon of a trailing `:exact`/`:case`, a keyword. Same prefixes as the grid's filter row (⚑DG106: bare text = contains).
**JSON.** `"silva"` (contains), `{ "contains": "silva" }`, `{ "startsWith": "NF" }`, `{ "equals": "x", "fold": "exact" }`,
`{ "words": "joão silva" }`, `{ "not": { "contains": "teste" } }` (`"fold"`: `"folded"`, `"ignoreCase"`, `"exact"`, beside
the test); `"empty"` and `"nothing"` beside `"not"` or the test, as for sets: `!TextMatch.Contains("x")` is
`{ "not": { "contains": "x" }, "empty": true }`.

**In memory.** Folds the field once per row into a stack buffer (pooled above 256 characters), dropping combining marks so
decomposed text matches as precomposed, then `TextMatcher.Matches` (`Words`) or an ordinal search (other modes), 0 B;
`YSearchHighlight` marks the same runs with `FoldKeepingPositions` and `MatchRange`.

**SQL** (⚑FL19). Always a parameter, `%`/`_`/escape characters escaped in the value with an `ESCAPE` clause. Folded matching
needs the database to fold: recommended is a **folded shadow column** maintained by YFex.Data's generated mapping
(`customer_name_folded`, indexable, the same fold as memory on every engine); fallbacks per dialect (PostgreSQL `unaccent` +
`lower`, SQL Server an accent- and case-insensitive collation, Oracle `NLSSORT(... 'BINARY_AI')`, SQLite a registered
function). `Words` = one `LIKE` per word joined by `AND`. The `IgnoreCase` and `Exact` folds: ⚑FL84.

**Privacy** (⚑FL59). Contains, starts-with and equality on a field the caller sees masked would let them probe the hidden
value one character at a time; such filters are refused (`filter.field.masked`), presence stays allowed (06 §9).

**UI editor.** `YTextFilterEditor`: mode picker + text box; the grid's search box uses `TextMatch.Words` and
`YSearchHighlight` marks the matches with the same folding.

**Validation.** `filter.text.too-long` (above `MaxLength`), `filter.text.too-short` (cost guard: contains with fewer than N characters on a large source, 06 §7),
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
Text `""` (any), `empty`, `!empty`, `nothing`; JSON as every filter type writes the empties bit (⚑FL89): `null` (any),
`{ "empty": "only" }`, `{ "empty": false }`, `{ "nothing": true }` (the strings `"empty"`, `"present"`, `"nothing"` written
before still read); `FilterSpec`: `IsEmpty`, `IsNotEmpty`, `Rule` `nothing` (05 §6.1); SQL `IS NULL` (`OR col = ''` for text columns, as
`FilterOperator.IsEmpty` says); UI: a three-way toggle.

## 5. `RangeSet<T>` — several bands, outside, buckets (⚑FL20)

**What.** A normalized list of disjoint ranges (sorted, merged, never touching), plus the empties bit. A full Boolean
algebra: `&`, `|`, `!` are closed. It is also the **bucket definition** for histograms and group-by bands. The filter is
built (FL-P2 step 3, ⚑FL100); `Buckets` and `EqualWidth` come with FL-P7.

```csharp
new ProductSearch(Price: [ValueRange.Between(0m, 50m), ValueRange.Between(100m, 200m)]);   // collection expression of ranges → bands
new ProductSearch(Price: !ValueRange.Between(new Money(10), new Money(20)));   // outside R$ 10..20, or empty (⚑FL83)
new ProductSearch(Price: ValueRange.AtMost(10m) | ValueRange.AtLeast(100m));   // a range | a range is a set
RangeSet.AnyOf([.. bandsFromSettings]);                                         // an empty list allows nothing; [] is no filter
rows.Where(r => q.Price.Matches(r.Price));                                      // binary search over the bands, 0 B

// FL-P7:
var bands = RangeSet.Buckets(new Money(0), new Money(50), new Money(100), new Money(500));
// [0, 50), [50, 100), [100, 500), [500, ∞): an Excel-style histogram (06 §2)
var even = RangeSet<Money>.EqualWidth(new Money(0), new Money(1000), bands: 10);   // generic-math extension, T : IAmount<T>
```

- `T` as for `ValueRange<T>` (⚑FL77). `Bands` is a span of the canonical bands, each rejecting empty fields (the set holds
  the empties bit): none = no value, one band without ends = every value. `default` is no filter; conversions from a range,
  a value, `EmptyMatch` and a collection expression of ranges.
- `!` flips the empties bit (⚑FL83); the text `!` and the JSON `"not"` do not. `Covers` is exact (`(a & b) == b`);
  `TryIntersect` always succeeds.
- A partitioned `T` (`Money`) keeps one partition per set, fixed or the field's (⚑FL106): `&` across two fixed partitions
  allows no value, a field set meets a fixed one in the fixed partition (⚑FL81), `|` across partitions throws (read:
  `IncomparableEnds`), `!` stays in the set's partition, and a set of every value or none has no partition.
- Text `0..50,100..200`, each band in 02 §1's text with `,` and `!` also %-escaped in ends; `!10..20` (written when the
  bands start and end open); `|empty` once at the end; `empty`, `!empty`, `nothing`. JSON `{ "anyOf": [band, …] }` (also
  for one band), `{ "not": band }` or `{ "not": { "anyOf": [ … ] } }`, `"empty": true` beside them; the reader takes any
  `ValueRange<T>` JSON as one band and `{ "anyOf": [] }` as no value. Union shape: keys `anyOf`, `not` (05 §4).
- In memory: binary search over the bands. SQL: `(col >= @a AND col < @b) OR (…)`; as buckets: `CASE WHEN col < @e1 THEN 0
  WHEN col < @e2 THEN 1 … END` for `GROUP BY` (06 §2). UI: a band list editor and the histogram's own bars (click a bar →
  that band).
- Validation: unsorted or overlapping bands in input → normalized, not rejected; an inverted band → `filter.range.inverted`
  and an empty one → `filter.range.empty`, as for a range (⚑FL107); more than `RangeSet.MaxBands` (100) →
  `TooManyValues`.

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
