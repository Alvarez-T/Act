# 01 — The model and how it reads at the call site

Part of the [filter value types design](README.md). Decisions are ⚑FL ([decisions.md](decisions.md)). Compiler facts marked **(checked)** were
compiled on 2026-12-02 with the .NET 11.0.100 SDK, `LangVersion` preview, in a throwaway project.

## 1. The agreed model, restated

A query owns its filters as **typed parameters named after the result field they filter**. The parameter's **type carries
the operator**; the user picks the operator at run time by building a different value of that type. No attribute per
parameter. `null` (or `default`) means "no filter".

```csharp
public sealed partial record SalesSearch(
    DateFilter? Date = null,                 // a range of days, a relative period ("this month") or an aging band
    ValueSet<StoreId>? StoreId = null,       // in / not in
    ValueSet<SaleStatus>? Status = null,
    ValueRange<Money>? Total = null,         // ≥, >, ≤, <, between, exactly, open ends, "or empty"
    TextMatch? CustomerName = null,          // contains / starts / equals / words, accents and case folded
    ActorFilter? Seller = null,              // me, my team, anyone, these people
    bool? IsInvoiced = null,                 // a plain bool stays a plain bool
    TopN? Top = null,                        // result shaping, not a field filter (reserved name, 04 §7)
    int Page = 1, int PageSize = 50)         // paging parameters are not filters and are not checked
    : IQuery<PagedList<SaleRow>>, IFilterOf<SaleRow>;   // IFilterOf: generated Matches/Explain/Covers (⚑FL41)
```

The handler writes one typed line per filter. The field selector is the only place the parameter meets the storage:

```csharp
// EF / IQueryable (YFex.Data.Filtering, 05 §3.3)
var sales = db.Sales
    .Where(q.Date, s => s.Date, calendar)          // DateFilter resolves "this month" with the caller's calendar once
    .Where(q.StoreId, s => s.StoreId)
    .Where(q.Status, s => s.Status)
    .Where(q.Total, s => s.Total)                  // Money: amount and currency, never converted (⚑FL6)
    .Where(q.CustomerName, s => s.Customer.Name)   // folded LIKE through the dialect (⚑FL19)
    .Where(q.Seller, s => s.SellerRef, caller);    // "me" → the caller's actor reference

// YFex.Data SQL (generated column symbols from [DataTable], no column strings; Filter(...) is the bridge's verb)
var sql = SqlQueryBuilder.WithDialect(dialect, selectSales).Filter(f => f
    .Where(q.Date, SaleRow.Columns.Date, calendar)
    .Where(q.Total, SaleRow.Columns.Total)
    .Where(q.CustomerName, SaleRow.Columns.CustomerName));
```

## 2. The same filter, seen from every caller

### 2.1 Developer, in a view model

```csharp
// before (today): the grid's ColumnFilter or a hand-made query with two nullable decimals per amount
var page = await SalesQueries.Search(new(MinTotal: 100m, MaxTotal: null, From: monthStart, To: monthEnd)).Send(ct);

// after
var page = await SalesQueries.Search(new()
{
    Date = Period.ThisMonth,
    StoreId = [CurrentStore],                    // collection expression → ValueSet<StoreId> (checked)
    Total = ValueRange.AtLeast(new Money(100)),
    CustomerName = "silva",                      // string → TextMatch.Contains, folded (checked)
    Seller = ActorFilter.Me,
}).Send(ct);
```

Bindable state in the view model holds the filter values themselves; the editor controls (06 §10) edit them:

```csharp
[Observable] public partial DateFilter? Date { get; set; }          // YFex.State
[Observable] public partial ValueRange<Money>? Total { get; set; }
```

### 2.2 Handler

One line per parameter (§1). access filters (who may see what) are intersected, not added as another `Where` the
developer might forget (04 §3):

```csharp
var stores = q.StoreId & access.VisibleStores;           // null & allowed == allowed (⚑FL3)
if (stores.AllowsNothing) return PagedList<SaleRow>.From([], 0, q.Page, q.PageSize);   // no round trip
```

### 2.3 Studio and the AI

Both see the query through its catalog entry (Cqrs) and its JSON shape. The arguments are JSON with operator keys, in the
style of the Expressions JSON format (05 §4):

```json
{ "Date": { "this": "month" },
  "StoreId": [12, 15],
  "Total": { ">=": 100 },
  "CustomerName": { "contains": "silva" },
  "Seller": "me" }
```

The AI's tool schema says which operators each parameter accepts, because the schema comes from the parameter's type
(⚑FL51). Studio builds the parameter form from the same shape: one editor per filter type (06 §10).

### 2.4 Deep links and saved views

Every filter type has one compact text form (`ISpanFormattable` / `ISpanParsable`), so a link carries the filter, not the
dates it resolved to:

```
app://sales?Date=this-month&StoreId=12,15&Total=100..&CustomerName=silva&Seller=me
```

## 3. Shared contracts (⚑FL2)

```csharp
namespace YFex.Filters;

/// A filter over values of TValue. Matching never boxes, never allocates, never throws.
public interface IFilter<TValue>
{
    bool IsUnrestricted { get; }       // no filter: default(TSelf)
    bool AllowsNothing { get; }        // matches no value and no empty field
    bool AcceptsEmpty { get; }         // an empty field (null, "", IValueObject.IsEmpty) passes
    bool Matches(in TValue value);     // a present value
}

/// The static side every filter type shares, for generic code (generated query code, Datasets, projections).
public interface IFilter<TSelf, TValue> : IFilter<TValue>, IValueObject, IEquatable<TSelf>,
    ISpanFormattable, ISpanParsable<TSelf>, IUtf8SpanFormattable, IUtf8SpanParsable<TSelf>
    where TSelf : struct, IFilter<TSelf, TValue>
{
    static abstract TSelf Unrestricted { get; }
    static abstract TSelf Nothing { get; }

    /// false when the intersection is not one value of TSelf (two text searches); the caller keeps both filters.
    static abstract bool TryIntersect(in TSelf a, in TSelf b, out TSelf result);

    /// Every value `other` accepts, this accepts too (conservative: false when unsure).
    bool Covers(in TSelf other);

    /// One spelling per meaning: sorted sets, normalized ends, resolved empties (05 §2.4).
    TSelf Canonical();

    /// Stable 64-bit hash of the canonical form (core StableHash64): cache keys, saved-view equality, audit.
    void AppendTo(ref StableHash64 hash);

    /// The untyped twin every projection reads (⚑FL12, 05 §1).
    FilterTerm ToTerm();
}
```

- `IValueObject.IsEmpty` is `IsUnrestricted`: a form shows no filter as an empty editor, and `[Required]` on a filter
  parameter means "the user must filter" (the cost guard of 06 §7).
- Types whose intersection is always one value of the same type also declare `operator &` (§5).
- Context-relative types (`Period`, `ActorFilter`, `TenancyFilter`, `HierarchyFilter`) implement
  `IContextualFilter<TSelf, TContext, TResolved>` instead (⚑FL99): `TResolved Resolve(in TContext context)` plus the
  parse, format, hash and spec members above (`IsUnrestricted`, `Unrestricted`, `Canonical`, `AppendTo`, `TryParse`,
  `ToFilterSpec` as `Rule`, `TryFromFilterSpec`); no `Matches`, `TryIntersect`, `Covers` or `ToTerm`, which the resolved
  filter has (05 §1). Only the resolved value matches: `Matches` is never called on an unresolved "me" or "this month".
  `TContext` names what to fetch (a calendar and now for time filters, the caller's path for `TenancyFilter`), so
  FL-P4's generator writes one `Resolve` per query record taking exactly the contexts its fields need.
- Rejected: an abstract base class (filters are structs, evaluated per row); the BCL `IBitwiseOperators<,,>` (it forces `^`
  and `~`, and union is not closed for ranges).

## 4. Implicit conversions (⚑FL7, ⚑FL8)

The rule: **implicit when the meaning is the only one a reader would guess; explicit or a named factory otherwise.**

| From | To | Kind | Meaning | Status |
|---|---|---|---|---|
| `T` | `ValueRange<T>` | implicit | exactly this value | ✅ checked |
| `(T From, T To)` | `ValueRange<T>` | **no** (⚑FL8) | — | `ValueRange.Between(a, b)`, `ValueRange.From(a).Until(b)` |
| `Limits<T>` | `ValueRange<T>` | implicit | between, both included (a rule guard as a filter) | ✅ checked |
| `ValueRange<T>` | `Limits<T>` | **explicit** | only when both ends are bounded and included; `TryGetLimits` otherwise | throws on open or exclusive ends |
| `ValidityPeriod` | `ValueRange<DateTimeOffset>` | implicit | `[From, Until)`, open end = unbounded | same meaning, no loss |
| `T` | `ValueSet<T>` | implicit | in { value } | same rule as `T` → range |
| `T[]`, collection expression | `ValueSet<T>` (also `ValueSet<T>?`) | implicit / `[CollectionBuilder]` | in { values }; `[]` no filter, an empty `T[]` allows nothing (02 §2) | ✅ built |
| `string` | `TextMatch` | implicit | contains, accents and case ignored (the grid's bare value, ⚑DG106) | ✅ checked |
| `ValueRange<T>` | `RangeSet<T>` | implicit | one band | no loss |
| each case | its union (`DateFilter`…) | implicit | that case | union conversions |
| `(DateOnly, DateOnly)` | `DateFilter` | **no** (⚑FL8) | — | `ValueRange.Between(d1, d2)` converts to the union in one step |
| `string` | any filter | **never implicit** | — | `Parse`/`TryParse` at the boundary (text arrives from links, saved views, the wire) |
| `System.Range` (`1..5`) | `ValueRange<int>` | **no** | — | `Range` holds indexes with "from end"; extension conversions are not allowed anyway |
| `ValueRange<T>` | `T` | **no** | — | a filter is not a value |

Traps found while compiling:

1. **C# never chains two user-defined conversions.** `Total = 100m` does **not** compile for `ValueRange<Money>?`
   (decimal → Money → range), while `Total = new Money(100)` does **(checked)**. Write `ValueRange.Exactly<Money>(100m)` or
   `new Money(100)`. An extension block cannot add the missing conversion: conversion operators are not allowed in
   extension blocks, error CS9282 **(checked)**.
2. **No tuple conversions** (⚑FL8, all-projects § Types): a tuple says nothing about its ends (included? half-open for
   instants?) and converts element by element, so `Total = (100m, 500m)` would compile where `Total = 100m` does not.
   Named factories say what they mean: `ValueRange.Between(a, b)` (both included), `ValueRange.From(a).Until(b)`
   (half-open, the instant default).
3. **A `T`-typed conversion is ignored when `T` is an interface** (language rule). Filter values are value objects or BCL
   structs, so this never bites in practice.

## 5. Operators (⚑FL9)

| Operator | Meaning | Types | Result |
|---|---|---|---|
| `a & b` | intersection: both must hold | `ValueRange`, `ValueSet`, `RangeSet`, `FlagsMatch`, `TenancyFilter` (resolved), `WeekdaySet` | same type; `AllowsNothing` when they cannot both hold |
| `a \| b` | union: either holds | `ValueSet`, `RangeSet`, `FlagsMatch` (any of), `WeekdaySet`; `ValueRange \| ValueRange` | same type; ranges give a `RangeSet<T>` |
| `!a` | complement, empties bit included (⚑FL83) | `ValueSet` (in ↔ not in), `RangeSet`, `TextMatch` (not contains…), `WeekdaySet`; `!ValueRange` | same type; a range gives a `RangeSet<T>` ("outside 10..20") |
| `==`, `!=` | same canonical filter | all | `bool` |

- **"No filter" must not swallow a permission.** With nullable parameters a lifted operator returns `null` when either
  side is `null`, so `q.StoreId & allowed` would become "no filter" for a user who sent none: a security hole. A
  `static T operator &(T? a, T? b)` returning the non-null side fixes it **(checked)**; the recommendation of §5.1 removes
  the case instead, because `Unrestricted & allowed == allowed` with plain operators, so those operators are not built (⚑FL90).
- Empties combine with the values: `&` keeps an empty field only when both accept it, `|` when either does, `!` flips it.
- **No comparison operators on filters** (`<` between two ranges means nothing a reader agrees on).
- **No operator DSL** such as `Total = Its >= 100 & Its < 500`: an operator cannot have its own type parameter and an
  extension block cannot infer `T` from a placeholder, so it cannot be generic, and it reads clever rather than clear.
  Named factories read better: `ValueRange.AtLeast(a).Below(b)`.

### 5.1 "No filter" is `default`, not `null` (⚑FL3)

Recommended: filter parameters are **not nullable**. The `default` of every filter type is its `Unrestricted` value
(01 §3), the identity of `&`. Plain values that are not filters (`bool? IsInvoiced`) stay nullable.

```csharp
public sealed partial record SalesSearch(
    DateFilter Date = default, ValueSet<StoreId> StoreId = default, ValueRange<Money> Total = default,
    TextMatch CustomerName = default, bool? IsInvoiced = null) : IQuery<PagedList<SaleRow>>;   // row type inferred (04 §6.1)
```

| In the handler | Nullable parameters | `default` = no filter |
|---|---|---|
| query | `.Where(q.Total, s => s.Total)` (overload on `T?`) | the same line (overload on `T`) |
| permission | `q.StoreId & allowed`, only safe with an extra `T? & T?` operator per type | `q.StoreId & allowed`, plain operator |
| in memory | `q.Total?.Matches(row.Total) ?? true`, or an extension on `T?` | `q.Total.Matches(row.Total)` |
| is there a filter | `q.Total is not null` and `!IsUnrestricted` (two representations of "none") | `!q.Total.IsUnrestricted` |
| union switch | `null =>` arm (CS8655 when missing); it also matches a non-null empty union | `NoFilter =>` arm (CS8509 when missing) |

Union switches, compiled with the .NET 11.0.100 SDK on 2026-12-03 **(checked)**:

- A non-nullable union whose default is empty (a C# `union` declaration, or a `[Union]` struct whose `HasValue` is false
  at default): a switch without a `null =>` arm compiles **without a warning** and throws `SwitchExpressionException` for
  the default value. Nothing makes the handler deal with "no filter".
- `DateFilter?`: CS8655 without `null =>`; `null =>` then matches both `null` and `new DateFilter?(default)`.
- A `[Union]` struct whose tag 0 is a case type `NoFilter` (`HasValue` always true, a `DateFilter(NoFilter)`
  constructor, since a custom union's cases are its one-parameter constructors; without it CS8121): CS8509 names the
  missing `NoFilter` arm; with every arm, no warning and no `null` arm.

The query builder (`Where` over `IQueryable`, `SqlFilterWriter`) is where the switch is written once per union. The same
builder in the three shapes, after a case `FiscalYear` was added to the union **(checked)**:

| Builder over | Forgot "no filter" | Forgot the new `FiscalYear` | `default` at run time |
|---|---|---|---|
| `DateFilter`, `NoFilter` case 0 | CS8509 naming `NoFilter` | CS8509 naming `FiscalYear` | returns the source unfiltered |
| `DateFilter`, empty default | no warning | CS8509 naming `FiscalYear` | throws `SwitchExpressionException` |
| `DateFilter?`, `null =>` arm | CS8655 | CS8509 naming only `_` | returns the source unfiltered |

Both checks are warnings and YFex builds do not treat warnings as errors; core builds with 0 warnings today, so core and
`YFex.Data.Filtering` add `<WarningsAsErrors>CS8509;CS8655</WarningsAsErrors>` and a forgotten case breaks the build.

So core declares one unit case type, `YFex.Filters.NoFilter`, and every filter union has it as case 0 and default
(03 §6). The handler line stays `.Where(q.Date, s => s.Date, calendar)`; a handler that switches writes:

```csharp
var rows = q.Date switch
{
    NoFilter => sales,
    ValueRange<DateOnly> days => sales.Where(days, s => s.Date),
    Period period => sales.Where(period.Resolve(calendar), s => s.Date),
    Aging aging => sales.Where(aging.Resolve(calendar), s => s.Date),
};
```

- **A parameter may have its own default** (⚑FL3, user 2026-12-03): "this month" on a sales screen, "not canceled" for a
  status. A positional parameter's default must be a constant (`= default` only), so such a parameter is an `init`
  property with an initializer **(checked: `new()` and JSON without the property both give the initializer)**:

```csharp
public sealed partial record SalesSearch(ValueSet<StoreId> StoreId = default, ValueRange<Money> Total = default)
    : IQuery<PagedList<SaleRow>>
{
    public DateFilter Date { get; init; } = Period.ThisMonth;
    public ValueSet<SaleStatus> Status { get; init; } = ValueSet.NotIn(SaleStatus.Canceled);
}
new SalesSearch();                          // this month, not canceled
new SalesSearch { Date = default };         // every date: the caller lifts the default
```

- **Absent means the parameter's default; explicit "no filter" is `default`.** JSON: a missing property → the parameter's
  default, `"Date": null` → `Unrestricted` (the converters set `HandleNull`). Link: no `Date=` → default, `Date=` (empty) →
  `Unrestricted`. Canonical JSON and links omit a parameter equal to its default. The generated `FilterShape` carries each
  parameter's default (read from `new TSelf()`), so the form preselects "this month"; the editor's Reset returns to it and
  "Any" sets `Unrestricted`.
- A conversion from "no input" gives `default`: a `null` or empty string to `TextMatch`, `[]` to `ValueSet<T>` (a cleared
  checklist means "any"). Allowing nothing is only ever written `ValueSet<T>.Nothing`.

## 6. Generic math and value objects (⚑FL5, ⚑FL6)

- **The constraint is `IComparable<T>`**, not `IComparisonOperators<T, T, bool>`: `DateOnly`, `DateTime`,
  `DateTimeOffset`, `TimeOnly` and `TimeSpan` implement neither `IComparisonOperators<,,>` nor `IMinMaxValue<>` in .NET 11
  **(checked)**, and dates are the most filtered field there is. `CompareTo` through a constrained type parameter does
  not box. `ValueRange<T>` also requires `ISpanParsable<T>, ISpanFormattable` (⚑FL77): its text form parses each end, and
  only a constraint reaches `T.TryParse` without reflection. Every filtered type has both (BCL numbers and dates, `Money`,
  `Percentual`, `Quantity`, `Mass`); `string` does not, so `ValueRange<string>` is CS0311 as well as ⚑FL14's CS0619.
- Enums implement only the non-generic `IComparable`: ranges over enums are not offered (use `ValueSet<TEnum>`).
- Features that need arithmetic are **C# 14 extension blocks with a stronger constraint**, so they appear only where they
  make sense **(checked: static extension members on a generic struct with an added `INumber<T>` constraint)**:

```csharp
public static class ValueRangeMath
{
    extension<T>(ValueRange<T> range) where T : IComparable<T>, INumber<T>
    {
        public T? Width => range.HasLow && range.HasHigh ? range.High - range.Low : null;
        public static ValueRange<T> Around(T center, T tolerance) => ValueRange.Between(center - tolerance, center + tolerance);
    }

    extension<T>(RangeSet<T>) where T : IAmount<T>          // Money, Quantity, Mass: YFex generic-math value objects
    {
        public static RangeSet<T> EqualWidth(T min, T max, int bands) => …;   // histogram bands (06 §2)
    }
}
```

- **Values comparable only within a partition.** `Money.CompareTo` throws for two currencies. A filter must never throw
  per row and must never convert. A core interface `IPartitionedComparable<T>` with the instance members
  `bool CanCompare(in T other)`, `CompareIgnoringPartition`, `WithPartitionOf` (⚑FL80, ⚑FL81) and the invariant text with
  or without the partition, `TryFormatInvariant` and `TryParseInvariant` (⚑FL87; an instance member called on
  `default(T)`, since generic code cannot call a static member without the constraint), implemented by `Money` (same
  currency). It has no self constraint, so `ValueRange<T>`
  with any `T` can name it, and generic code tests it with `default(T) is IPartitionedComparable<T>`: constant for a
  value-type `T`, and the cast costs 0 B (09 §3). A range whose ends differ in currency is a violation
  (`filter.range.incomparable`); a row in another currency does not match; the SQL bridge adds the currency condition
  when the mapping stores one.
- **`ValueRange<string>` is not offered** (⚑FL14): `string.CompareTo` is culture-sensitive while SQL compares by
  collation, so memory and database would disagree. Text uses `TextMatch`; ordered codes are value objects with an ordinal
  `CompareTo`.

## 7. C# 14 extension members and other features (⚑FL10)

| Use | Where | Why an extension |
|---|---|---|
| `Where(filter, selector)` on `IEnumerable<T>` | core | a type we don't own |
| `Where(filter, selector)` on `IQueryable<T>`, `Filter(...)` on `SqlQueryBuilder` | YFex.Data.Filtering | types we don't own, engine-specific |
| `Matches(T? value)` for nullable struct fields | core `FilterMatching`, `extension<TFilter, T>(TFilter f) where TFilter : struct, IFilter<TFilter, T> where T : struct` | one body for every filter type; text fields use `TextMatch.Matches(string?)` |
| generic-math helpers (`Width`, `Around`, `EqualWidth`), FL-P7 with `RangeSet<T>` (⚑FL94) | core | constraint stronger than the type's |
| `Limits<T>` with a range: `range & limits` and `limits & range` | core, through the implicit `Limits<T>` → `ValueRange<T>`; no extension needed | `Limits<T>` stays a plain record struct (⚑FL15) |
| `Describe(...)` sentences | YFex.Localization | behaviour owned by another library |
| `ToExpr(...)` | YFex.Expressions | same |

Behaviour of the filter types themselves stays **on the type** (yfex-csharp skill). An instance member always beats an
extension, so a projection in another library is never an extension with the same name as a type member.

Other features used:

- `[CollectionBuilder]` on `ValueSet<T>`, `RangeSet<T>`, `WeekdaySet` and `SetMatch<T>`; collection expressions also target
  the nullable parameter type **(checked)**. `[with(comparer)]` is not offered: equality is the value type's own.
- `readonly struct` everywhere; large members passed by `in`; `Matches(in TValue)`.
- Custom `[Union]` structs for the core union fields (⚑FL11, 03 §6), C# `union` declarations for app unions (resolved once
  per query, so the boxing of a union declaration is off the per-row path).
- `field` keyword for normalization in the few settable members (`TopN.Count`).

## 8. Interfaces every type implements

| Interface | Why |
|---|---|
| `IFilter<TSelf, TValue>` (or `IContextualFilter<…>`) | generic handling (§3) |
| `IEquatable<TSelf>`, `==`/`!=` | canonical equality: saved-view equality, cache keys |
| `IValueObject` | `IsEmpty` = no filter; forms and `[Required]` read it |
| `ISpanFormattable`, `ISpanParsable<TSelf>` | compact text: deep links, saved views, logs (05 §5) |
| `IUtf8SpanFormattable`, `IUtf8SpanParsable<TSelf>` | the same text without transcoding (HTTP query strings, JSON property names) |
| `ILogValue<TSelf>` (YFex.Diagnostics) | logs the compact text formatted on the stack |
| `[JsonConverter]` (hand-written, on the type) | the operator-key JSON (05 §4) |
| not `ICanonicalValue<TSelf>` | filters are hashed (`StableHash64`), never signed; an export's audit entry hashes the JSON (06 §8) |
| not `IComparable<TSelf>` | filters have no meaningful order |

## 9. Empties: one model for every type (⚑FL4)

Every filter is **a constraint on present values** plus **one bit: does an empty field pass?** An empty field is `null`,
`""` for text, or a value object whose `IValueObject.IsEmpty` is true. That covers core `FilterOperator.IsEmpty` /
`IsNotEmpty` without a separate operator.

| Filter | Present values | Empty field | Built with |
|---|---|---|---|
| no filter | all | passes | `default` (01 §5.1) |
| `Total ≥ 100` | ≥ 100 | rejected (SQL's own `NULL` behaviour) | `ValueRange.AtLeast(x)` |
| `Total ≥ 100 or empty` | ≥ 100 | passes | `.OrEmpty()` |
| not empty | all | rejected | `Filter.NotEmpty` |
| empty | none | passes | `Filter.Empty` |
| nothing | none | rejected | `ValueRange<T>.Nothing` |

**No generic argument at the call site** (recommended, ⚑FL4, ⚑FL23): `Filter.Empty` and `Filter.NotEmpty` are values of
the non-generic `EmptyMatch` (02 §4), and every filter type declares an implicit conversion from `EmptyMatch`, so the
target picks the type **(checked)**. Core's unions declare the same conversion by hand, the generator writes it for app unions (union conversions do not
chain, 03 §6.1).

```csharp
Discount = Filter.NotEmpty;                    // any discount at all        (EmptyMatch → ValueRange<Percentual>)
Discount = Filter.Empty;                       // sales without a discount
Discount = ValueRange.AtLeast(new Percentual(10m, 2)).OrEmpty();   // ≥ 10 %, or no discount
Attachment = Filter.Empty;                     // an EmptyMatch parameter: no invoice PDF
```

`EmptyMatch` is a `readonly struct`, not an enum, so a literal `0` never converts into a filter.

## 10. Validation of filter values (⚑FL62)

Core cannot name `Violation` (it lives in YFex.Validation). So:

- core types reject developer errors in factories (`ArgumentException`: `ValueRange.Between(10, 5)`), and expose
  `TryCreate(…, out TSelf, out FilterProblem)` plus `FilterProblem Check()` for values that arrive from people or the wire;
- `FilterProblem` is a closed core enum: `InvertedRange`, `EmptyRange`, `IncomparableEnds`, `TooManyValues`, `TextTooShort`,
  `SpanTooLong`, `UnknownPeriod`, …;
- YFex.Validation validates every member whose type is a filter **by its type** (no attribute), mapping each problem to a
  `RuleCode` (`filter.range.inverted`, `filter.range.empty`, `filter.range.incomparable`, `filter.set.too-large`,
  `filter.text.too-short`, `filter.period.too-long`) with built-in messages; the query's cost guards are fluent verbs
  (06 §7).
- An intersection that allows nothing is **not** a violation: "you asked for store 7, you may see stores 1–3" is an empty
  result, explained by "why isn't this row shown" (06 §5).
