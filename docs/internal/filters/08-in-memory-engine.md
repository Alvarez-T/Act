# 08 — The in-memory engine: `YFex.Filters`

Part of the [filter value types design](README.md): the library that works on rows already in memory (views, live
changes, indexes, many saved filters against one row), its YFex.State adapter, and where it stops.

## 1. What it is and where it sits (⚑FL65)

The filter types stay in core (⚑FL1): contracts and the UI name them and they hold no state. Work that keeps state and
indexes over rows does not belong in core and has several users, so it gets a library:

| Holds | Where |
|---|---|
| filter types, algebra, per-value `Matches`, text and JSON | core, namespace `YFex.Filters` |
| per-record `Matches`, `Covers`, `FilterShape`, field access | the filter-record generator (⚑FL41) |
| views over loaded rows, live changes, indexes, saved-filter index | **`YFex.Filters`** (own repository, same namespace as the core types, as core and YFex.Localization share theirs) |
| SQL, sentences, expressions, editors | Data.Filtering, Localization, Expressions, UI (00 §1) |

Packages: `YFex.Filters` (core + generated row access only), `YFex.Filters.Generator` (filter records, 04 §6.1), `YFex.Filters.State` (§3), `YFex.Filters.Cqrs` (an
in-memory `IFilteredSource`, §2 example 5). It references neither Avalonia nor Persistence nor Datasets.

The same work exists today inside YFex.UI's Avalonia `DataViewSource` (`Items`, `SearchText`, `GroupBy`,
`CustomFilters`, `FollowsItemChanges`, `ViewItems`, `Groups`), shared by the grid, kanban, calendar and card views, and
Datasets ⚑DT3 planned to move it into Datasets. With the engine, `DataViewSource` becomes an Avalonia adapter and Datasets
uses the engine.

## 2. Examples

API sketch, names open:

```csharp
// 1. grid, kanban, calendar over loaded rows: the Avalonia adapter only binds
var view = RowView.Over(rows)                       // IReadOnlyList<SaleRow> or StateList<SaleRow>
    .Filter(search)                                 // SalesSearch: generated Matches per row
    .Search(TextMatch.Words("joão silva"), SaleRow.Columns.CustomerName, SaleRow.Columns.Notes)
    .OrderBy(SaleRow.Columns.Date, descending: true)
    .GroupBy(SaleRow.Columns.Status);
view.Count; view.Groups;                            // "Open (12) · Invoiced (40)"
view.Facets(q => q.StoreId);                        // count per store, the store filter itself cleared (06 §1)

// 2. narrowing without a round trip: "this month" is loaded complete, the user adds "store 7"
if (view.Covers(newSearch)) view.Filter(newSearch); else await Reload(newSearch);

// 3. live list: a row changes
view.Apply(RowChange.Added(sale));                  // enters only if it matches; groups and counts follow
// "today" moves at midnight: re-filtered when the period's ValidUntil passes (06 §4)

// 4. offline point of sale: 50 000 products cached on a weak device
var catalog = RowView.Over(products).IndexBy(ProductRow.Columns.CategoryId).IndexBy(ProductRow.Columns.Price);
catalog.Filter(new ProductSearch { CategoryId = [drinks], Price = ValueRange.AtMost(new Money(20)), Name = "coca" });
// ValueSet → lookup, ValueRange → binary search, then Matches over the candidates only

// 5. fakes and design mode that behave like the real query
services.AddInMemorySource<SalesSearch, SaleRow>(SampleSales.Rows);
// the same query with paging, facets and totals in tests, the gallery and Studio design mode (Cqrs IQueryFaker)

// 6. Datasets and Reports: rows of two queries joined, then filtered, grouped, totalled
dataset.Rows.Filter(q).GroupBy(SaleRow.Columns.Seller).Sum(SaleRow.Columns.Total);

// 7. many saved filters against one row (§5)
var alerts = new FilterIndex<SalesSearch, SaleRow>(savedAlerts);   // 10 000 saved filters
foreach (var hit in alerts.MatchesFor(sale)) Notify(hit.Owner);
```

| Example | Today | Users |
|---|---|---|
| 1–3 | hand-written in `DataViewSource` | UI views, Datasets' client pipeline, Reports previews |
| 4 | nothing: linear scans | Offline terminals, lookups (`CodeTable`), large client lists |
| 5 | hand-written fakes per query | Cqrs `IQueryFaker`, gallery, tests, Studio design mode |
| 6 | Datasets runner (designed) | Datasets, Reports |
| 7 | nothing | alerts (⚑FL56), server-side live lists (⚑FL54), filtered event subscriptions |

## 3. YFex.State integration (⚑FL66)

What State offers (read 2026-12-03): `StateList<T>` (pooled array; `INotifyChanged` handlers without event args or boxing;
relays item property changes; `ChangeKind` `ItemsAdded`, `ItemsRemoved`, `ItemReplaced`, `PropertyChanged` with a
`PropertyId`; `IActivatable`; one owner thread), `BatchScope`, `StateTimer`. The adapter `YFex.Filters.State`:

| State tells | The view does |
|---|---|
| `ItemsAdded` | tests only the new rows; inserts them in sort position and group |
| `ItemsRemoved` | drops them; counts and facets go down |
| `ItemReplaced` | tests one row again |
| an item's `PropertyChanged` | tests the row again only when a filter, sort or group key reads that property (generated map `PropertyId` → field); moves it between groups |
| the view model's filter property changes | narrows over the shown rows when the new filter is covered by the old one, else filters the source again |
| a `BatchScope` ends | one recompute for the whole batch |
| `Activate` / `Deactivate` | subscribes only while active |
| a `StateTimer` fires | re-resolves relative filters at `ValidUntil`; debounces the search text |

- **The view is a state object**: `Items`, `Count`, `Groups`, `Facets` raise State notifications, so view models and every
  UI (Avalonia, Blazor through YFex.State.Blazor) bind them.
- **Same thread rule as State**: the view changes on the thread that owns the source list.
- Needs from State: a read-only observable list contract the view can expose for `Items`, unless State has one
  (request, not breaking).

```csharp
public partial class SalesViewModel : MvvmStateObject                 // sketch
{
    public StateList<SaleRow> Sales { get; } = new();
    [Observable] public partial SalesSearch Search { get; set; }        // the editors bind the filter values (06 §10)
    public RowView<SaleRow> View => field ??= RowView.Over(Sales).FilterFrom(this, vm => vm.Search).GroupBy(SaleRow.Columns.Status);
}
```

## 4. Where it stops

| Library | Does | Meets the engine |
|---|---|---|
| YFex.Persistence | stores and restores bytes: view-model snapshots, small local documents, durable queues; no rows, queries or indexes ("app-state, not database access") | stores the rows Datasets caches (⚑DT12); the engine filters them again once loaded. `[Persist]` filter values in view models hit YFPER0001 (MemoryPack only): request |
| YFex.Data | queries on disk or a server, SQLite included | a query over many stored rows goes to SQL through `YFex.Data.Filtering`, never to a "queryable" Persistence store or to the engine |
| Datasets | recipes: which queries, joins, computed fields | runs its in-memory steps on the engine |
| YFex.UI | controls and binding | `DataViewSource` adapts a `RowView` |
| YFex.Search | ranks free text across providers | none: a view's `Search` is a filter (`TextMatch.Words`), not a ranking |

The engine never stores and never writes; Persistence never filters.

## 5. Many saved filters against one row

Checking 10 000 saved filters one by one per event does not scale. `FilterIndex<TRecord, TRow>` indexes the saved filter
records by parameter: `ValueSet` → buckets per value, `ValueRange` → sorted ends (an interval tree), `TextMatch.Words` →
postings per folded word, `Unrestricted` → a wildcard list. A row's candidates are the intersection; only candidates run
the full generated `Matches`. Relative filters ("today") are indexed resolved and re-indexed at their `ValidUntil`.
Users: alerts (⚑FL56), server-side live lists (⚑FL54), filtered event subscriptions (Messaging's `EventFilter` filters by
audience only today), a kitchen display that shows only its station's orders.
