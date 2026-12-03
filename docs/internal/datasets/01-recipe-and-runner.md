# 01 — Recipe and runner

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
after result fields; see [filters](../filters/README.md)). In order, it sends every step the query accepts; from the first
step the query cannot take, everything else runs in the runner. The runner itself runs on the client, or on the server for
thin clients (a generic query `RunDataset(definition, arguments)` in a Cqrs bridge package). Computed fields made by users
run in the runner (unless a later Expressions → SQL translation, ⚑DT8, allows more). A filter with no matching query
parameter is never applied to a single server page: either the whole set is small enough to fetch, or the filter is
refused.

## 5. Boundaries

1. No database access, no writes, no entities, no business rules: definitions are the app's content, the library stays
   neutral.
2. Sources are catalog items only (queries opened to the caller, Studio's `UserBuilt`, the AI's audience).
3. A user's computed field is for analysis and presentation; business values (taxes, prices, margins the business
   defines) come from the source. A computed field cannot shadow a source field.
4. Field access is generated (Validation `[Readable]`), never by hand-written switches over field names
   (`all-projects.md` § API shape).

## 6. Not designed yet

Definition model and builder API, relations, the runner's planner and streaming, grouping and totals engine (and its
place relative to core `GroupSummary`, ⚑DG20), result shape, security checks against the catalog,
ecosystem fit table, requests to other libraries, phases.
