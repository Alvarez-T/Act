# 02 — The definition

What a saved read holds, how a developer writes one in C#, how a user or the AI writes one as data, and the checks every
definition passes before it runs or is enacted. Code is `// (sketch)`: names are proposals until DT-P0.

## 1. What a definition holds (⚑DT24)

One immutable record, the same whether it came from C# or from JSON. The parts, in the order the runner uses them:

| Part | What | Example |
|---|---|---|
| Key | a `DatasetKey` (§1.1); the capability key is `datasets.<key>.run` (04 §1) | `sales.by-store` |
| Parameters | what the person running it fills in: a filter record in C#, a run-time `FormShape` for user-built ones (as [documents 03 §3.1](../documents/03-reports.md)) | `Period` (default "this month") |
| Sources | one or more named row sources (§2) | `sales` = the sales search query |
| Relations | how the rows of two sources meet (§3) | each sale looks up its store |
| Steps | an ordered list: filter, compute, group, total, sort, top N, select (§4) | paid only → margin → by store → sums |
| Output | the shape of one result row: a typed record in C#, a run-time shape for JSON | `StoreRevenue(StoreName, Revenue, Margin, Sales)` |
| Limits | row limit for anything that must load a complete set (⚑DT5), timeout | 20 000 rows, 30 s |

```csharp
// (sketch) the stored model
public sealed record DatasetDefinition(
    DatasetKey Key,
    ParameterShape Parameters,                       // filter record type, or a FormShape
    ImmutableArray<DatasetSource> Sources,
    ImmutableArray<DatasetRelation> Relations,
    ImmutableArray<DatasetStep> Steps,
    OutputShape Output,
    DatasetLimits Limits);

[Union] public readonly partial struct DatasetSource : IUnion   // closed: Query | File | View | Rows
[Union] public readonly partial struct DatasetStep : IUnion     // closed: Filter | Compute | GroupBy | Total | Sort | TopN | Select
```

- Fields are addressed by **field ids** of the row shape (Validation `[Readable]` for typed rows, the run-time shape for
  JSON), never by names in code; JSON shows the field name and binds it to the id once per run (as [documents 03 §3.4](../documents/03-reports.md)).
- Expressions are `YFex.Expressions.Expr`, stored with `ExprJson`; filters are filter values stored with the filter JSON
  of [filters 05 §4](../filters/05-algebra-and-projections.md).
- The canonical JSON of this record is the revision payload of user- and AI-made definitions ([⚑RN6](../revisions/decisions.md))
  and the input of the result-cache hash (⚑DT15).

### 1.1 The key

`DatasetKey` follows the declared-key pattern of core `MessageKey` (YFex.Localization) and `Permission`
(YFex.Authorization): a readonly struct over validated dotted text, equal by its text; a public constructor for keys that
arrive as data (a user-made definition, the AI, the wire); app keys declared once in a catalog class and never typed by
hand elsewhere; the generator supplies the module and index, so the catalog finds an app entry by index. The typed form
carries the parameter and output types, as `MessageKey<T0>` carries its argument types.

```csharp
// (sketch)
[Datasets]
public static partial class SalesDatasets
{
    [Dataset("sales.by-store")] public static partial DatasetKey<SalesPeriod, StoreRevenue> ByStore { get; }
}

var key  = new DatasetKey("sales.by-store");                   // from data: equals SalesDatasets.ByStore
var rows = await runner.RunAsync(SalesDatasets.ByStore, new(Period.ThisMonth), ct);   // typed by the key
```

## 2. Sources (⚑DT25)

| Kind | Rows from | Pushed to the source | Who may use it |
|---|---|---|---|
| `Query` | a Cqrs query by capability key; arguments bound from parameters (filter JSON or `Expr`) | every step its typed parameters or its filtered source accept (03 §2) | developers; users and the AI when the query is open to their use (04 §2) |
| `File` | a file read as rows through YFex.Interchange, stored in YFex.Files (⚑DT23) | nothing | anyone who may read that file: YFex.Files' permission, checked as the caller at every run (⚑DT25) |
| `View` | the rows a data view shows now: a `ViewSpec` over a query (`Dataset.FromView`, ⚑DT5) | what the query accepts; leftovers under the row limit | everyone who sees the list |
| `Rows` | rows the caller hands in (a page's record and its lines, a test, design-mode samples) | nothing | developers, the designer's sample mode |

Not a source: SQL text. Datasets never touches the database (01 §5); Reports' developer-only `Sql` kind stays a Reports
source kind outside Datasets (request to Reports, README#requests).

## 3. Relations (⚑DT26)

`DatasetRelation(Parent, Child, ParentKey, ChildKey, RelationKind Kind)`:

| Kind | Meaning | Result |
|---|---|---|
| `Lookup` | each parent row takes fields of at most one child row | flat rows (sale + store name) |
| `Nest` | each parent row owns the child rows with its key | a parent row with a collection (order + lines) |

**Which fields link the two.** The keys are part of the definition, never guessed at run time: in C#
`.Lookup((Store.Queries.SearchQuery q) => q.Id, sale => sale.StoreId)`, in JSON `parentKey`/`childKey`, in a designer a
choice. No markup is needed to suggest them, because YFex rows use typed ids (`CustomerId`, `StoreId`, domain rules): a
parent field of type `StoreId` matches a child query whose `FilterShape` has a parameter of `ValueSet<StoreId>`.

| Parent row | Child query | Suggestion |
|---|---|---|
| `SaleRow.StoreId : StoreId` | stores search, parameter `Id : ValueSet<StoreId>` | one match: proposed, the author confirms |
| `SaleRow.SellerId`, `SaleRow.ApprovedById`, both `PersonId` | people search, `Id : ValueSet<PersonId>` | two matches: the author picks one (or both, as two lookups) |
| a raw `Guid` or `int` field | any | none: the author names both fields |

The check `dataset.relation-key` (§7) refuses keys whose types differ.

How the child is read, cheapest first:

1. The child query has a filter parameter for the child key (`ValueSet<OrderId> OrderId`): the runner calls it with
   `In(parent keys)`, in batches of a fixed size (default 500 keys), as the caller.
2. Otherwise the child source is read complete under the row limit and matched in memory; over the limit the run is
   refused with `dataset.row-limit`.

A relation never becomes a SQL join: each source keeps its own authorization, tenancy and masking.

A relation joins two **different** sources (a sale and its store, an order and its lines). A tree inside one source
(categories, chart of accounts, org units) is core YFex.Hierarchies' job: grouping by tree level and subtree totals are
a `GroupBy` bucket (⚑DT22), "products below Beverages" is a `HierarchyFilter` parameter of the query (filters ⚑FL37).

## 4. Steps

| Step | Holds | Notes |
|---|---|---|
| `Filter` | a filter record or a filter JSON object over the current row shape | pushed when it is the leading step and the source accepts it (⚑DT4) |
| `Compute` | `(FieldId New, Expr Value)` | adds a field; cannot shadow a source field (01 §5, item 3) |
| `GroupBy` | levels; each a field, an `Expr`, or a bucket: `RangeSet`/`Aging` (⚑DT9), place (⚑DT21), hierarchy level (⚑DT22) | nested levels |
| `Total` | `TotalDefinition(Key, Aggregate, Expr Value, TotalScope Scope, Expr? When)`; scopes `Group(level)` and `All` | page and carried totals are Reports layout scopes, not dataset steps (⚑DT30) |
| `Sort` | a core `SortSpec` | pushed when the source accepts it |
| `TopN` | per group or overall, through Filters' `TopN` (⚑DT18) | |
| `Select` | the output row: fields, computed fields, a group's totals | the C# builder's `Select(g => new StoreRevenue(…))` |

## 5. The C# builder (⚑DT27)

A developer ships ready-made entries (01 §3). The builder is typed end to end: the parameters are a filter record, each
lambda reads the row type, and the output is a record. **A source generator reads the lambdas at compile time** and emits
the `DatasetDefinition` (the same model JSON produces) plus a typed reader of the result, as YFex.Validation compiles its
builder verbs. Nothing builds expression trees at run time (AOT).

```csharp
// (sketch) master–detail with a lookup, computed field, two group levels and totals
[Datasets]
public static partial class SalesDatasets
{
    [Dataset("sales.by-region-and-store")]                                          // the key, §1.1
    public static partial DatasetKey<SalesPeriod, StoreRevenue> ByRegionAndStore { get; }

    [DatasetDefinition(nameof(ByRegionAndStore))]                                   // its definition; nameof, checked by the compiler
    static Dataset<SalesPeriod, StoreRevenue> ByRegionAndStoreDefinition() => Dataset
        .From((SalesPeriod p) => new Sale.Queries.SearchQuery(p.Period, ValueSet.In(SaleStatus.Paid)))
        .Lookup((Store.Queries.SearchQuery q) => q.Id, sale => sale.StoreId)           // relation, §3
        .Where(r => r.Total - r.Cost < r.Total * 0.1m)                                // compute + filter (Expressions)
        .GroupBy(r => r.Region).ThenBy(r => r.StoreName)
        .Select(g => new StoreRevenue(g.Key, g.Sum(r => r.Total), g.Sum(r => r.Total - r.Cost), g.Count()))
        .Limit(rows: 50_000);
}
```

- The lambdas accepted are a subset: member access, arithmetic and comparison, `?:`, null checks, calls the Expressions
  function catalog knows, and the aggregates of 03 §4. Anything else is a compile-time diagnostic naming the expression
  (`YFDS0001`), never a silent run-time fallback.
- A `[Datasets]` class is not a revision: it ships with the app. Users may copy it into a scope (Studio level 2), and the
  copy is a revision ([⚑RN6](../revisions/decisions.md)).

## 6. The JSON form

The same definition, as a user or the AI stores it (field names shown; bound to ids when the run starts):

```json
{ "key": "sales.by-region-and-store",
  "parameters": { "Period": { "type": "Period", "default": { "this": "month" } } },
  "sources":   [ { "name": "sales",  "query": "sales.search", "args": { "Date": { "var": "$Period" }, "Status": { "in": ["Paid"] } } },
                 { "name": "stores", "query": "stores.search" } ],
  "relations": [ { "lookup": "stores", "from": "sales", "parentKey": "StoreId", "childKey": "Id" } ],
  "steps": [ { "compute": "Margin", "value": { "-": [ { "var": "Total" }, { "var": "Cost" } ] } },
             { "groupBy": [ { "var": "stores.Region" }, { "var": "stores.Name" } ] },
             { "total": "Revenue", "sum": { "var": "Total" } },
             { "total": "Margin",  "sum": { "var": "Margin" } },
             { "total": "Sales",   "count": true } ],
  "limits": { "rows": 50000 } }
```

## 7. Checks (⚑DT35)

`DatasetChecks.Validate(definition, catalog, use) → ViolationList`, with `FieldPath`s into the definition
(`steps[2].groupBy[0]`), the same shape Studio's screen checks use, so the designer, the AI and Revisions'
`IRevisionKind.Validate` show errors alike.

| Check | Code |
|---|---|
| every source exists in the catalog and is open to the definition's use (04 §2) | `dataset.source-not-allowed` |
| every field exists in its row shape; computed fields do not shadow source fields | `dataset.field-unknown`, `dataset.field-shadows` |
| every expression binds and type-checks; aggregates fit the value type (Sum over a number, `Money` or a quantity) | `dataset.expr-invalid`, `dataset.aggregate-type` |
| relation keys have the same type | `dataset.relation-key` |
| a definition that may load a complete set (leftovers, relation fallback, in-memory grouping of a plain handler) declares a row limit | `dataset.limit-missing` |
| parameters pass the source queries' cost guards (⚑DT11) | the query's own codes |

The checks run when a definition is saved or enacted and again at each run (the catalog may have closed a query since).
