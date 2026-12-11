# 06 — What typed filters make possible

Part of the [filter value types design](README.md). Each section is something a screen, report, job or AI gets once the
filters are values with an algebra (05) instead of `Where` lambdas inside handlers. Most of them need the handler shape
of 04 §10.

## 1. Facets with counts (⚑FL52)

The value checklist shows how many rows each value would give, **with every other filter applied but not its own** (the
standard faceted-search rule, so picking "Paid" does not hide "Open" from the list):

```csharp
var facets = await SalesQueries.Facets(q, SalesSearch.Fields.Status, SalesSearch.Fields.StoreId).Send(ct);
// Status: Open 120 · Paid 4 310 · Canceled 87      StoreId: Loja 7 1 204 · Loja 9 980 …
```

Generated per facet: the query with that parameter cleared, `GROUP BY field COUNT(*)` over the filtered source. Works for
`ValueSet` fields, `FlagsMatch` (per flag), `TenancyFilter`/`HierarchyFilter` (per node, rolled up), `ActorFilter` (per
person, names from `IActorDirectory`) and, through buckets, numbers and dates. `YSetFilterEditor` shows the counts.

**Loaded on demand, never awaited with the rows** (⚑FL52): the grid shows its rows first; a facet query runs only when
its editor opens (or a facet panel is visible), shows a placeholder until it arrives, is cancelled when the filter changes
again, and is cached by the query's stable hash (05 §2.4). A complete loaded list counts in memory with no query.

## 2. Buckets, histograms and aging (⚑FL20, ⚑FL29)

A `RangeSet<T>` or an `Aging` is also a **bucket definition**:

```csharp
var histogram = await SalesQueries.Buckets(q, SalesSearch.Fields.Total, RangeSet.Buckets(0, 50, 100, 500, 1000)).Send(ct);
var aging     = await ReceivableQueries.Buckets(q, ReceivableSearch.Fields.DueDate, Aging.Standard).Send(ct);
// clicking a bar sets q.Total to that band: the bucket and the filter are the same value
```

SQL `GROUP BY CASE WHEN … END` from the bridge; in memory a binary search over the edges. Bucket labels come from the
sentence projection ("R$ 50 to R$ 100", "31–60 days").

## 3. Period comparison (⚑FL53)

```csharp
var now  = await SalesDatasets.Totals.RunAsync(q, ct);
var prev = await SalesDatasets.Totals.RunAsync(q with { Date = q.Date?.Shift(-1) }, ct);          // month over month
var yoy  = await SalesDatasets.Totals.RunAsync(q with { Date = q.Date?.ShiftYears(-1) }, ct);     // year over year
```

- `Period.Shift` moves by whole periods (`Last(30, Day).Shift(-1)` is the 30 days before, ⚑FL109); a fixed
  `ValueRange<DateOnly>` moves by its own length. `ShiftYears` moves any period by years (built: FL-P2 step 4).
- **To-date periods stay aligned**: "month to date" on 15 November compares with 1–15 October, not all of October.
- Datasets turns this into a declared comparison column (⚑DT9).

## 4. Live lists (⚑FL54)

A list that stays open receives events. The generated `q.Matches(in row)` decides, per event:

| Before | After | The list |
|---|---|---|
| not shown | matches | inserts the row (at its sort position, if within the loaded window) |
| shown | no longer matches | removes it ("moved out of this view" toast optional) |
| shown | still matches | updates in place |

Context-relative filters are resolved once and again at `ValidUntil` (midnight for "today"). A paged list inserts only rows
that sort inside the loaded pages and shows "N new rows" for the rest. Narrowing a complete loaded list uses `Covers`
(05 §2.3). Messaging delivers the events; the filter only decides. How a grid shows the change is the grid's concern.

## 5. "Why isn't this row shown?" (⚑FL55)

The generated `Explain(in row)` returns a core `WhyReport`, the same model YFex.Rules' why components show (`YWhyView`):

```
Sale 4521 is not in this list because:
  ✓ Date: this month (12 Nov 2026)
  ✗ Total ≥ R$ 100,00 — the sale is R$ 80,00
  ✓ Customer contains "silva"
  ? Search — the list's handler checks it
```

- One `WhyItem` per parameter the user set, with one `WhyCondition` (⚑FL160, ⚑FL162). Every parameter is checked:
  `WhyCheck.Passed` or `Failed`, `Unknown` for `Search` (⚑FL161). Texts: compact text and invariant values, and FL-P5a's
  sentences (⚑FL163, ⚑FL176); records with context fields explain through `Resolved` (⚑FL164); generic callers use
  `IRowExplainer<TRow>` (⚑FL165); explaining on the server comes with FL-P6 (⚑FL166).
- access filters (04 §3) explain as "outside what you may see", never the rule's details.
- Typical entry points: "I just saved this sale, where is it?" (a toast with *Why?* after a save that the current filter
  hides), the AI explaining an empty answer, support.

## 6. Subscriptions and alerts (⚑FL56)

A saved filter record is the condition of an alert:

- **On events**: a Studio Reaction "when a new sale matches *Sales above R$ 5 000 in my region*" uses the generated
  `Matches` on each event (Reactions, YFex.Studio) and sends through YFex.Notifications.
- **On a schedule**: a job runs the query with `ChangedSince = lastCursor` (03 §5) and notifies when rows come back; the
  cursor makes "new since the last run" exact.
- The subscription stores the filter's JSON (rule, not dates) and its stable hash (deduplicate identical subscriptions).

## 7. Cost guards (⚑FL57)

A large source must not be read unbounded. The query declares its guards once, in its configuration, as validation verbs
on the filter parameters (Validation's fluent configuration, no attribute per parameter):

```csharp
b.Query<SalesSearch, PagedList<SaleRow>>().Validation(v =>
{
    v.Field(q => q.Date).Required().MaxSpan(days: 366);          // "pick a period of at most one year"
    v.Field(q => q.StoreId).MaxCount(200);
    v.Field(q => q.CustomerName).MinTextLength(3);                // contains with 1 letter = full scan
});
```

Violations: `filter.required`, `filter.period.too-long`, `filter.set.too-large`, `filter.text.too-short`. The form shows the
period editor as required; the AI's schema says it (05 §8); the Datasets runner refuses an unbounded read before sending it
(⚑DT11). A guard that protects the system uses trusted time (03 §1).

## 8. Audit of the filters used for an export (⚑FL58)

An export (CSV, PDF, Interchange file, "print what I see") records **who exported which rows with which filters**: the
filter record's canonical JSON, its stable hash, the resolved ranges (so "this month" is auditable as the dates it meant),
the row count and the sentence ("Sales — this month, store 7, total ≥ R$ 100"). Written through YFex.Audit by the exporter
(Datasets ⚑DT13, Reports). The filters never contain personal values in clear when the field is masked (§9).

## 9. Privacy (⚑FL59)

- A filter on a field the caller sees **masked** is refused, except `EmptyMatch`: contains, starts-with, equality and even
  ranges let a caller probe a hidden value (`CPF starts with 1…`, `salary between 5 000 and 5 001`).
- The generated record shape knows each parameter's field type; a field whose type is `[Sensitive]` is checked against the
  caller's masking (YFex.Privacy's classification). Violation `filter.field.masked`.
- Filter values in logs follow their own value types' classification (`ILogValue`); a `TextMatch` over a sensitive field
  logs as masked.

## 10. UI: one editor per type, and a parameter form that builds itself (⚑FL60)

| Filter type | Editor (YFex.UI) |
|---|---|
| `ValueRange<T>` | `YRangeFilterEditor`: operator + `T`'s own input(s) + include empty |
| `ValueSet<T>` | `YSetFilterEditor`: checklist, search, counts, invert |
| `TextMatch` | `YTextFilterEditor`: mode + text; the grid search box uses `Words` |
| `Period` / `DateFilter` | `YPeriodPicker`: presets, last N, custom range, aging bands |
| `RangeSet<T>`, `Aging` | band list; a histogram whose bars select bands |
| `FlagsMatch<TEnum>` | three-state checklist |
| `TimeWindow`, `WeekdaySet` | 24-hour band, seven toggles |
| `ActorFilter` | Me / My team / Anyone / people picker |
| `TenancyFilter`, `HierarchyFilter<T>` | tree with "include below" |
| `Related<T>` | nested group of the child record's editors |

- Each editor edits the filter **value** (two-way binding to `ValueRange<Money>` on the view model); the chip text is the
  sentence projection; the filter row's inline syntax is the compact text.
- **The parameter form builds itself** from the record's generated `FilterShape` (04 §6): one editor per filter parameter,
  labels from the row's display names, required marks and limits from Validation (§7). Studio and the AI's "show me the
  form" reuse it.
- **Existing UI types** (⚑FL60): YFex.UI.Public's `ColumnFilter` (operator + `object? From/To` + `DatePeriod`) and
  `DatePeriod` do today, untyped, what these types do. Proposal: the grid's column filter holds a core filter value,
  `YColumnFilterEditor` becomes the host that picks the editor by type, `DatePeriod` is replaced by `Period`, and the
  grid's server mode sends a typed query through the translator (05 §6) instead of `FilterSpec`s with resolved dates
  (which loses "last 7 days" in saved views today). Breaking for `YFex.UI.Public`: request to the data grid plan.
- `YSearchHighlight` marks matches with the same `TextMatch` and fold as the filter.

### 10.1 Editors are built from the value inputs, and carry what the filter knows

Each editor is generic over the field's value type and hosts the input that `YFormEditors` already registers for it
(value inputs plan, YFex.UI): `YRangeFilterEditor<Money>` shows two `YMoneyInput`s, `YSetFilterEditor<Cpf>` searches with
`YCpfInput`'s mask, `YRangeFilterEditor<Mass>` keeps the unit picker. A value type with an input gets every filter editor
for it with no new control. Because the bound value is a filter, not a pair of loose values, the editor gets these styled
properties:

| Property | What it does | Comes from |
|---|---|---|
| `Value` (two-way) | the filter; Clear sets `default` | the view model (01 §5.1) |
| `Modes` | which operators are offered (only "at least" and "between", only "contains") | the developer, or the parameter's validation |
| `Limits` | out-of-range or too-long choices disabled (`MaxSpan` one year) | `Limits<T>`, the cost guards (§7) |
| `Allowed` | options the caller may not see are not offered | the access filter (04 §3) |
| `Presets` | "this month", "last 30 days", aging bands, saved ranges | `Period`, `Aging` |
| `Calendar` | the resolved preview ("this month = 1–31 Dec") and week start | `CalendarContext` (03 §1) |
| `Facets` | counts beside each option or band | facet queries (§1) |
| `ShowEmpty` | the "or empty" toggle | the empties bit (01 §9) |
| `Display` | full editor, inline compact text (`100..500`) or chip | compact text (05 §5.1), sentence (05 §5.2) |
| `Problem` | the inline error (inverted range, mixed currency) | `FilterProblem` (01 §10) |

## 11. Deep links and saved views (⚑FL61)

- **Deep link**: the query record's parameters as compact text in the route (05 §5.1); NavigatR parses each with
  `ISpanParsable` at the boundary; an invalid one is a violation on the page, not an exception.
- **Saved view** = the client `ViewSpec` (columns, sort, client filters, quick search) **plus** the query arguments as
  filter JSON (server filters, rules not dates) **plus** a format version tag (a persisted format changes only with a new
  version and a golden test). Equality of two saved views uses the canonical hash.
- "My open tasks" saved with `Assignee = me` opens correctly for whoever uses it; "this month" stays this month.

## 12. Cheapest source first (⚑FL75)

Every filtered read takes the cheapest place that can answer it completely, and says which one answered:

| Order | Source | Answers when | Cost |
|---|---|---|---|
| 1 | rows already loaded | they are the **complete** result of a filter that covers the new one (05 §2.3), or the row searched is among them | memory only |
| 2 | local cache (Persistence, offline) | an entry for the same canonical hash (05 §2.4) whose `ValidUntil` has not passed, or a complete cached result that covers it | local read |
| 3 | server result cache (Cqrs) | the same hash, not expired, same caller access | one network call, no database |
| 4 | database | always | one network call and a query |

- Steps 1 and 2 never skip the access filters: they ran when those rows were loaded for the same caller.
- Offline, step 4 is unavailable: a result from 1 or 2 is shown as "as of <time>"; a read nothing local can answer
  becomes a `filter.offline` result, not an exception.
- Live changes (§4) keep 1 and 2 current, so they stay valid longer.

