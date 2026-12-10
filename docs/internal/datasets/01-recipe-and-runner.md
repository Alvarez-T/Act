# 01 — Recipe and runner

## 1. In one paragraph

A dataset is a **read saved under a name, as data**: "sales, only paid ones, this month, grouped by store, total summed"
saved as `sales.by-store`. Its users are the libraries whose reads are made by people or the AI rather than written in
C#: a report a user designs, a Studio screen tile an admin adds, a question the AI answers, a scheduled e-mail or alert.
Each uses the saved definition by name instead of writing the read again, and a user can build one without a developer.
A runner executes it and returns the result rows. It **never touches the database**: it calls Cqrs queries as the caller,
so authorization, tenancy and masking apply; it sends the database every step the query's typed parameters accept and
does the rest in memory. Ordinary app code does not use datasets: it calls the query directly (§2).

## 2. Where it sits

```
 Edit page VM ─────────────────────────────► Cqrs queries and commands ──► handlers ──► YFex.Data ──► database
                                                    ▲
 Report runner ┐                                    │ invoked as the caller
 Job / alert ──┼──► dataset runner ─────────────────┘
 AI capability ┤        │
 Studio screen ┘        ├── here: sources, relations, computed fields, totals, the planner
                        └── YFex.Filters `RowView`: filter, search, sort, group over loaded rows (⚑FL65; also used alone by grids, cards, Kanban)
```

Which engine runs the in-memory steps is ⚑DT20 (it would supersede ⚑DT3).

- **Use Cqrs directly:** every read a developer writes in C#: view models, edit pages, handlers (a query, then LINQ).
- **Use a dataset:** the read is saved as data (report designer, Studio, the AI) or one saved read feeds several outputs by
  name (report, e-mail job, alert). A developer may ship ready-made entries the users then pick (§3).

## 3. Examples (from the discussion)

A ready-made entry a developer ships (sketch). No field names as strings: the result is a typed record, and a generator
reads the lambdas at compile time and emits the same definition the JSON below holds (no expression trees at run time).

```csharp
public sealed partial record StoreRevenue(string StoreName, decimal Revenue, decimal Margin, int Sales);   // one row per store

[Datasets]
public static partial class SalesDatasets
{
    [Dataset("sales.by-store")] public static partial DatasetKey<SalesPeriod, StoreRevenue> ByStore { get; }   // key: 02 §1.1

    [DatasetDefinition(nameof(ByStore))]
    static Dataset<SalesPeriod, StoreRevenue> ByStoreDefinition() => Dataset
        .From((SalesPeriod p) => new Sale.Queries.SearchQuery(p.Period, ValueSet.In(SaleStatus.Paid)))   // typed parameters: SQL
        .GroupBy(r => r.StoreName)                                                                        // in the runner
        .Select(g => new StoreRevenue(
            StoreName: g.Key,
            Revenue:   g.Sum(r => r.Total),
            Margin:    g.Sum(r => r.Total - r.Cost),
            Sales:     g.Count()));
}
```

The same entry built by a user in the report designer or Studio, stored as data (⚑DT7):

```json
{ "source": { "query": "sales.search", "args": { "Date": { "this": "month" }, "Status": { "in": ["Paid"] } } },
  "groupBy": [ { "var": "StoreName" } ],
  "totals":  [ { "key": "revenue", "sum": { "var": "Total" } } ] }
```

The same definition serves: the report's PDF (`.Data(SalesDatasets.ByStore)`), the 08:00 summary job, an alert
(`when Revenue < 5000` for a store), an AI capability (`datasets.sales-by-store.run`), a Studio dashboard tile, a CSV export
through YFex.Interchange. Other situations: master–detail with a relation (order + lines → invoice PDF and e-mail);
"print or export what I see" (`Dataset.FromView(query, grid.CurrentView)`); board columns on any platform
(`Dataset.InMemory(rows).GroupBy(...)`); offline snapshots for dashboards and reprints.

## 4. What runs where

The runner reads, from the query's catalog entry, which **typed filter parameters** it has (filter value types named
after result fields; see [filters](../filters/README.md)). In order, it sends every step the query accepts; from the first
step the query cannot take, everything else runs in the runner. The runner itself runs on the client, or on the server for
thin clients: libraries call the public runner, whose remote form sends one **internal** query of `YFex.Datasets.Cqrs` to
the server (⚑DT6); app code never calls that query. It is still reachable over RPC, so the server checks the dataset's run
permission and passes the caller's identity and remote flag on to the source queries (filters ⚑FL74). Jobs, alerts and
the AI on the server call the runner in process.

Grouping, totals, paging and top N go into the query's SQL when its handler is a filtered source (⚑DT16); otherwise the
runner does them in memory. Before reading at all, the runner takes the cheapest path: a cached or already loaded
**complete** result of the same definition and caller scope that covers the request is narrowed in memory (⚑DT15). Computed fields made by users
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

## 6. Where the rest is

The definition, sources, relations, builder, JSON and checks: 02. The runner, its plan, modes, grouping and totals,
result, live results and errors: 03. The catalog, security and each using library: 04. Requests to other libraries and
the phases: README.
