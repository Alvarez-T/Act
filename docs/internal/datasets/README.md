# YFex.Datasets — saved recipes for a read — Stub

> **Status:** STUB 2026-12-02, from the user's review discussion of 2026-12-01/02. No design detail, no code. Decisions
> ⚑DT1–DT18 are all pending; prefix `⚑DT` checked unused on 2026-12-02.
> **Origin:** the documents/reports/Studio review found that Reports' data part (⚑RP2) and Studio's `DataSourceSet`
> describe the same thing, that the client data pipeline (`DataViewSource`) is Avalonia-only, and that dashboards,
> reports, jobs, alerts and the AI each repeat the same "query, then filter, group and total" code.
> **Filter value types** (design written 2026-12-02, ⚑FL1–FL64 pending: `ValueRange<T>`, `ValueSet<T>`, `TextMatch`, `Period`, …) in
> [`../filters/README.md`](../filters/README.md), whose §7 "Requests to Datasets" is folded into
> ⚑DT3–DT5, DT9–DT11, DT13 and DT15–DT18 below.

## 1. In one paragraph

A dataset is a **recipe for a read**, not a view model, not a layer every call goes through, and not a domain: which
Cqrs queries to call (as the caller), how their rows relate, which computed fields to add, how to filter, sort, group and
total. A runner executes the recipe and returns rows, groups and totals. It **never touches the database**: it calls
queries through the Cqrs invoker, so authorization, tenancy and masking apply. It sends the database every step the
query's typed parameters accept and does the rest in memory, on the client or on the server. Defined once (C# builder or
JSON), the same recipe feeds a dashboard, a report, a scheduled job, an alert, an AI answer and an export.

## 2. Where it sits

```
 Edit page VM ─────────────────────────────► Cqrs queries and commands ──► handlers ──► YFex.Data ──► database
                                                    ▲
 Dashboard VM ─┐                                    │ invoked as the caller
 Report runner ┤                                    │
 Job / alert ──┼──► dataset runner ─────────────────┘
 AI capability ┤        │
 Studio screen ┘        └── in-memory part: filter, compute, group, total (also used alone by grids, cards, Kanban)
```

- **Use Cqrs directly:** edit pages, one record, commands.
- **Use a dataset:** the same shaped read feeds several outputs; the read is defined as data (Studio, AI); it combines
  queries with grouping and totals.

## 3. Examples (from the discussion)

```csharp
[Dataset("sales.by-store")]
public static partial class SalesDatasets
{
    public static Dataset<SalesPeriod, SaleRow> ByStore { get; } = Dataset.For<SalesPeriod, SaleRow>()
        .From(SalesQueries.Search, p => new() { Date = p.Period, Status = SaleStatus.Paid })   // typed parameters: run in SQL
        .Compute("Margin", s => s.Total - s.Cost)                                               // Expressions; in the runner
        .GroupBy(s => s.StoreName)
        .Total("revenue", Aggregate.Sum, s => s.Total);
}

// view model
Sales = await datasets.RunAsync(SalesDatasets.ByStore, new(From, To), ct);   // rows + groups + totals
```

```json
{ "source": { "query": "sales.search", "args": { "Date": { "this": "month" }, "Status": { "in": ["Paid"] } } },
  "groupBy": [ { "var": "StoreName" } ],
  "totals":  [ { "key": "revenue", "sum": { "var": "Total" } } ] }
```

The same definition serves: the report's PDF (`.Data(SalesDatasets.ByStore)`), the 08:00 summary job, an alert
(`when totals.revenue < 5000`), an AI capability (`datasets.sales-by-store.run`), a Studio dashboard tile, a CSV export
through YFex.Interchange. Other situations: master–detail with a relation (order + lines → invoice PDF and e-mail);
"print or export what I see" (`Dataset.FromView(query, grid.CurrentView)`); board columns on any platform
(`Dataset.InMemory(rows).GroupBy(...)`); offline snapshots for dashboards and reprints.

## 4. What runs where

The runner reads, from the query's catalog entry, which **typed filter parameters** it has (filter value types named
after result fields; see `../filters`). In order, it sends every step the query accepts; from the first step the query
cannot take, everything else runs in the runner. The runner itself runs on the client, or on the server for thin clients
(a generic query `RunDataset(definition, arguments)` in a Cqrs bridge package). Computed fields made by users run in the
runner (unless a later Expressions → SQL translation, ⚑DT8, allows more). A filter with no matching query parameter is
never applied to a single server page: either the whole set is small enough to fetch, or the filter is refused.

## 5. Boundaries

1. No database access, no writes, no entities, no business rules: definitions are the app's content, the library stays
   neutral.
2. Sources are catalog items only (queries opened to the caller, Studio's `UserBuilt`, the AI's audience).
3. A user's computed field is for analysis and presentation; business values (taxes, prices, margins the business
   defines) come from the source. A computed field cannot shadow a source field.
4. Field access is generated (Validation `[Readable]`), never by hand-written switches over field names
   (`all-projects.md` § API shape).

## 6. Pending decisions

| ⚑ | Topic | Proposal (recommended first) |
|---|---|---|
| DT1 | Name and home | `YFex.Datasets`, own repository; references core, Expressions, Validation's record shape and the filter value types; Cqrs, Capabilities, Data and Interchange only through bridge packages |
| DT2 | One data part for Reports and Studio | Reports' `DataPart` (⚑RP2) and Studio's `DataSourceSet` become a dataset definition (requests to record in documents 03 and studio 02 when this design is detailed) |
| DT3 | The client pipeline | the neutral half of YFex.UI's `DataViewSource` (filter, search, sort, group over loaded rows) moves here and filters with the filter value types, not `ColumnFilter`; `DataViewSource` becomes the Avalonia adapter (request to the data views plan, data-and-logic 08) |
| DT4 | How the runner knows what a query accepts | the query record's generated `FilterShape` (filters 04 §6: parameter, field, filter type), read from its catalog entry, no attributes; a step is pushable when the parameter's type can carry it (a range → `ValueRange`, "this month" → `DateFilter`/`Period`); the result reports what it applied, the runner does the rest |
| DT5 | `ViewSpec` | client-side only (loaded rows, saved views, "what I see", quick search); `Dataset.FromView` uses the generated `FromView(view, out leftovers)`; a leftover is never applied to one server page: load the complete result under a declared row limit, or refuse |
| DT6 | Remote runs | a generic `RunDataset` query in `YFex.Datasets.Cqrs`; the only place a Cqrs query returns a dataset result |
| DT7 | Definitions as data | JSON with the Expressions JSON format for expressions; stored as a `YFex.Revisions` kind when users or the AI create them |
| DT8 | Computed fields in SQL | later: Expressions → SQL through YFex.Data dialects for a safe subset |
| DT9 | Facets, buckets, period comparison | on the filter types (filters 06 §1–§3): counts per `ValueSet` option, `RangeSet`/`Aging` as group-by buckets, `Shift`/`ShiftYears` with to-date alignment |
| DT10 | Live lists and narrowing | `Matches` on incoming events decides whether a new row joins a loaded result; `Covers` refines a **complete** loaded result without a round trip; relative filters are re-resolved at their `ValidUntil` |
| DT11 | Cost guards | the query's own validation verbs (filters 06 §7, for example a `Period` of at most one year); the runner validates the arguments before sending and refuses unbounded reads of large sources |
| DT12 | Offline | dataset results cached as snapshots (Persistence) for dashboards and reprints; filters re-applied on cached rows |
| DT13 | Audit | exports and AI runs record the definition plus, per filter, canonical JSON, stable hash, resolved ranges and the sentence (filters 06 §8) |
| DT14 | When to build | with Reports RP-P0 (its first second consumer), not before |
| DT15 | Result cache | key = definition hash + the canonical hash of the **resolved** filters; expiry at the earliest `ValidUntil` among relative filters |
| DT16 | Pushing more than filters | the `IFilteredSource<TQuery, TRow>` handler shape (filters ⚑FL43) is where paging, grouping, totals and top N could go into the query; decide together with DT4 |
| DT17 | Run context | one `FilterContext` per run (the scope's calendar, the caller); scheduled runs use the job's actor (Actors) and the scope's calendar, never the server's local time zone |
| DT18 | In-memory steps and shaping | known row type → generated `Matches(in TRow)`; JSON definitions over a `[Readable]` row → `FilterTerm` matching over `RawValue`; computed-field and field-vs-field filters are Expressions steps (filters ⚑FL39); top N per group and samples reuse `TopN`/`Sample` (`Sample` may live here, filters ⚑FL25) |

## 7. Not designed yet

Definition model and builder API, relations, the runner's planner and streaming, grouping and totals engine (and its
place relative to core `GroupSummary`, ⚑DG20), result shape, security checks against the catalog,
ecosystem fit table, requests to other libraries, phases.
