# 03 — The runner

How a definition runs: the entry point, the plan, the three ways of running, grouping and totals, the result, live
results and errors. Code is `// (sketch)`.

## 1. The entry point

```csharp
// (sketch) the one public way to run a dataset; Reports, Studio, jobs and the AI call it
public interface IDatasetRunner
{
    ValueTask<DatasetResult<TOut>> RunAsync<TArgs, TOut>(Dataset<TArgs, TOut> dataset, TArgs args,
                                                         DatasetRun run = default, CancellationToken ct = default);
    ValueTask<DatasetResult> RunAsync(DatasetKey key, string argsJson,
                                      DatasetRun run = default, CancellationToken ct = default);    // user-built, AI
    IAsyncEnumerable<DatasetChunk> StreamAsync(DatasetKey key, string argsJson,
                                               DatasetRun run = default, CancellationToken ct = default); // reports, exports
    ValueTask<LiveDataset<TOut>> OpenAsync<TArgs, TOut>(Dataset<TArgs, TOut> dataset, TArgs args,
                                                        CancellationToken ct = default);           // screens (§6)
}

public readonly record struct DatasetRun(DatasetMode Mode = DatasetMode.Auto, bool RowsWanted = true, bool Explain = false);
```

Three implementations, one contract: the local runner (in process: server, rich client), the remote runner (thin client;
sends the internal query, ⚑DT6), and the in-memory test runner over `Rows` sources.

## 2. The plan

Before reading anything the runner makes a `DatasetPlan`, in this order:

1. **Context** (⚑DT17): one `FilterContext`: the caller (the job's actor for scheduled runs) and the scope's calendar.
   Relative filters are resolved here ("this month" → 2026-12-01..2026-12-31).
2. **Checks** (02 §7) against the catalog as it is now.
3. **Cheapest path** (⚑DT15): a cached or loaded complete result of the same definition and caller scope that covers the
   request answers it in memory; the plan ends here.
4. **Per source, what goes to the query** (⚑DT4, ⚑DT16): leading filter steps whose fields have a typed parameter →
   arguments; sort → the sort parameter; when the handler is a filtered source (filters ⚑FL43), also group, totals,
   top N and paging; the first step it cannot take, and everything after it, runs in the runner.
5. **Relations** (02 §3): batched `In(keys)` calls, or a complete child read under the row limit.
6. **Mode** (§3) and the row limit check: a plan that must load a complete set larger than the limit is refused before
   any query runs when the source reports a count, else when the limit is reached.

```
 sales.by-region-and-store, Period = this month, caller = manager of region Sul
 ─ sales.search   ← Date 2026-12-01..31, Status In(Paid)         [SQL]   access filter: region Sul [Cqrs]
                  ← group Region, StoreName; Sum Total, Sum Total-Cost, Count   [SQL: filtered source]
 ─ stores.search  ← Id In(24 store ids)                           [SQL, 1 batch]
 ─ memory         lookup store name · Margin filter                [runner]
 → 24 group rows; 0 detail rows (RowsWanted = false)
```

The plan is part of the result (`Explain`), what the designer shows as "what runs where", and the "how" of the audit entry
(⚑DT13).

## 3. Three ways to run (⚑DT28)

| Mode | For | Memory | How |
|---|---|---|---|
| `Totals` | dashboard tiles, alerts, AI answers: groups and totals, no detail rows | groups only | pushed to SQL when the handler is a filtered source; else one pass over the rows, nothing kept but the accumulators |
| `Stream` | reports and exports: every row once, in order, with group breaks | one group at a time | asks the source to sort by the group keys; one pass over the sorted stream emitting `DatasetChunk`s (rows, group start, group end with totals); a source that cannot sort falls back to `Buffer` under the row limit |
| `Buffer` | screens: the result stays, can be narrowed, regrouped and kept live | all rows | rows loaded into a Filters `RowView` (⚑DT20), which groups, sorts and filters them |

`Auto` picks `Totals` when `RowsWanted` is false, `Stream` for `StreamAsync`, `Buffer` for `OpenAsync`.

## 4. Grouping and totals (⚑DT29, ⚑DT30)

- **Where it runs:** in SQL when pushed (§2, step 4); in `Buffer` mode by `RowView`; in `Totals` and `Stream` modes by a
  one-pass accumulator in Datasets (RowView holds rows; a one-pass accumulator holds none). Both give the same numbers;
  the dataset tests run every definition in all three modes and compare.
- **Aggregates:** `Sum`, `Count`, `CountDistinct`, `Average`, `Min`, `Max`, `First`, `Last`, each with a running variant,
  and a `When` condition. Implemented once with generic math (`IAdditionOperators`, `IDivisionOperators`, `IComparisonOperators`),
  so `Money`, quantities and percentages total without conversion to `decimal`, and a `Sum` over two currencies is an error
  (`dataset.aggregate-type`), not a silent mix.
- **Group result:** core `GroupSummary` (key, count, aggregates; UI ⚑DG60), so a grid's server grouping, a report's group
  footer and a dataset group are one shape. Nested levels are a tree of `GroupSummary`.
- **Not here:** page totals and carried totals ("a transportar") depend on where a page breaks, so they stay Reports
  layout scopes ([documents 03 §3.6](../documents/03-reports.md)).

## 5. The result (⚑DT31)

```csharp
// (sketch)
public sealed class DatasetResult<TOut>                  // C# definitions: typed
{
    public IReadOnlyList<TOut> Rows { get; }             // the output rows (StoreRevenue per store)
    public GroupTree Groups { get; }                     // GroupSummary tree, when the definition groups
    public TotalSet Totals { get; }                      // grand totals by TotalKey (typed accessors generated)
    public DatasetPlan Plan { get; }                     // what ran where (§2)
    public bool Truncated { get; }                       // a top N or a row limit cut it (with the reason)
    public DateTimeOffset? ValidUntil { get; }           // earliest ValidUntil of its relative filters
}
public sealed class DatasetResult { … }                  // user-built and AI: same members, rows as run-time records (RawValue fields)
```

- The typed result has generated accessors (`result.Totals.Revenue`), so no total is read by a string.
- Over RPC (⚑DT6) the result travels as MemoryPack; the remote runner returns the typed form when the caller holds the
  C# definition, the run-time form otherwise.

## 6. Live results (⚑DT34)

`OpenAsync` returns a `LiveDataset<TOut>`: a `Buffer`-mode result whose `RowView` stays subscribed.

Datasets owns no invalidation rules. What makes a result stale is already declared where the data lives: a command's
`Invalidates`/a query's `InvalidatedBy` in Cqrs (carried to clients over RPC), row change events from the module, and the
`ValidUntil` of Filters' relative filters. Datasets only listens to them and reacts:

- A row change of a source arrives as an event; `Matches` decides whether it joins, and groups and totals follow (⚑DT10).
- When a source query is invalidated (Cqrs `InvalidatedBy`), the affected sources are read again and the cache entry
  drops (⚑DT15).
- At the earliest `ValidUntil` ("today" at midnight) the relative filters resolve again and the result refreshes.
- Disposing the live dataset ends the subscriptions.

## 7. Errors and limits (⚑DT35)

Errors are `Violation`s with codes, never exception text to a user:

| Code | When |
|---|---|
| `dataset.not-found` | no definition with that key for the caller's scope |
| `dataset.not-allowed` | the caller may not run this dataset (04 §2) |
| `dataset.source-not-allowed` | a source is closed to the definition's use, or to this caller |
| `dataset.row-limit` | a complete read would pass the limit |
| `dataset.timeout` | the run passed its timeout |
| `filter.not-supported`, `filter.not-allowed` | from Filters (leftover refused; restricted parameter, ⚑FL74) |

Cancellation stops every source call. A failed source fails the run; there are no partial results.

## 8. What is kept after a run (⚑DT15, ⚑DT12)

Three layers, each with its own job; the mode decides what is worth keeping:

| Layer | Owner | Keeps | Lives |
|---|---|---|---|
| result cache | Datasets (DT-P5) | `Totals` results (24 store totals are a few hundred bytes) and the complete results of `Buffer` runs, keyed by definition, resolved filters and caller scope | in memory until a source query is invalidated or the earliest `ValidUntil` passes |
| live result | the `LiveDataset` itself | the rows of a screen while it is open | until disposed |
| snapshot | Persistence, asked by the caller (⚑DT12) | a result saved for offline dashboards and reprints | until replaced; filters re-applied on load |

- **`Totals`:** the second request for the same tile, by a caller of the same scope, is answered from the result cache
  without a query; a narrower one ("store 7 only") is narrowed from it when it covers the request.
- **`Stream`:** not cached: a 300 000-row report would fill memory, and a reprint uses the report's own snapshot
  ([documents 03 §8](../documents/03-reports.md), the run's optional snapshot).
- **Below all three,** each source query may have its own Cqrs cache (`.Cacheable()`); Datasets uses it as any caller
  does and adds nothing to it.
- Offline is not a separate cache: an offline dashboard opens the Persistence snapshot and runs the same steps on it.
