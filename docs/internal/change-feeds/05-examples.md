# 05 — Before and after

All code here is `// (sketch)`: the "before" parts are today's shapes, the "after" parts the proposal.

## 1. A live list after a reconnect

```csharp
// (sketch) before — the page was suspended (or the connection dropped) for 20 minutes while 30 of 5 000 sales changed
public sealed partial class SalesPageViewModel : PageViewModel
{
    [Live]                                    // PauseAndRefreshOnResume: dirty → the whole query runs again
    private Task<PagedList<SaleRow>> SalesAsync(CancellationToken ct) => Sales.Queries.Search(Filter, ct);
}
// on resume: 1 query of 5 000 rows, the grid rebinds, selection and scroll position are lost
```

```csharp
// (sketch) after
public sealed partial class SalesPageViewModel : PageViewModel
{
    [Live(SuspendBehavior = LiveSuspendBehavior.CatchUpOnResume, Changes = nameof(SalesChangesAsync))]
    private Task<PagedList<SaleRow>> SalesAsync(CancellationToken ct) => Sales.Queries.Search(Filter, ct);

    private Task<ChangePage<Change<long, SaleRow>>> SalesChangesAsync(ChangeCursor after, CancellationToken ct)
        => Sales.Queries.Changes(Filter, after, ct);
}
// on resume: 1 query returning 30 changes (2 of them key-only: sales moved to another store), applied by key;
// selection and scroll stay. A server restored from backup answers Reset → the generated code re-fetches as before.
```

Cons: each followed list needs a changes query and a `[ChangeTracked]` table behind it; sorted inserts can move rows
under the user's eyes (the UI decides: insert or show "30 new rows").

## 2. Offline sync pull (products to a POS)

```csharp
// (sketch) before — the pattern of RuleSetSync, written again for every table that a device needs
long last = await kv.GetInt64Async("pos/products/last", ct);
var rows = await bus.Query(new ProductQueries.ChangedAfter(last), ct);         // own "after" field, own paging
foreach (var row in rows) await local.UpsertAsync(row, ct);                      // deletes never arrive
await kv.SetInt64Async("pos/products/last", rows.Max(r => r.Version), ct);       // a server restore → silently stuck
```

```csharp
// (sketch) after
ChangeCursor after = await cursors.GetAsync("pos/products", ct);
await foreach (var page in dispatcher.Follow(new ProductQueries.Changes { After = after, Maximum = 500 }, ct))
{
    if (page.Reset) await local.ClearProductsAsync(ct);          // too old or another epoch: start over
    foreach (var c in page.Items)
        await (c.Deleted ? local.DeleteProductAsync(c.Key, ct) : local.UpsertProductAsync(c.Value!, ct));
    await cursors.SetAsync("pos/products", page.Next, ct);       // after applying: a crash replays one page
}
```

Server side: `[ChangeTracked]` on `ProductRow` and a handler that returns `connection.ReadChangesAsync<ProductRow, long>(…)`.
Cons: tombstones cost a table and a purge job per followed table.

## 3. Filters: `ChangedSince` (⚑FL31)

```csharp
// (sketch) before — filters 03 §5 today: the cursor type is undecided
var changes = await ProductQueries.Changed(new() { Changed = ChangedSince.After(lastCursor), IncludeDeleted = true }).Send(ct);
lastCursor = changes.Cursor;
```

```csharp
// (sketch) after — ChangedSince holds a core ChangeCursor; the query is an IChangesQuery
public sealed partial record ProductChanges(ChangeCursor After, int Maximum = 500)
    : IChangesQuery<Change<long, ProductRow>>
{
    public ValueSet<long>? Category { get; init; }                  // other filters keep working
}

var page = await new ProductChanges(lastCursor) { Category = [3, 7] }.Send(ct);
lastCursor = page.Next;          // deletes, and products moved out of categories 3 and 7, come back as key-only items
```

Whether `ChangedSince` remains a filter value type (`ChangedSince.After(cursor)`) or the query simply takes `After` is
Filters' call (⚑FL31); either way the position is a `ChangeCursor` and `(instant, tie-break id)` is dropped.

## 4. A scheduled "new since the last run" alert

```csharp
// (sketch) before — a time window: late commits skipped, equal timestamps repeated, lastRun kept by hand
var since = await settings.GetAsync<DateTimeOffset>("alerts/big-sales/last-run", ct);
var now = time.GetUtcNow();
var rows = await new SalesSearch { Date = Period.Between(since, now), Total = ValueRange.AtLeast(5_000m) }.Send(ct);
if (rows.Count > 0) await notify.SendAsync(new BigSalesNotice(rows), ct);
await settings.SetAsync("alerts/big-sales/last-run", now, ct);
```

```csharp
// (sketch) after
[Job, Cron("*/15 * * * *")]
public sealed partial class BigSalesAlert(ICursorStore cursors, INotifier notify)
{
    public async Task RunAsync(CancellationToken ct)
    {
        const string key = "alerts/big-sales";
        ChangeCursor after = await cursors.GetAsync(key, ct);
        if (after.IsStart) { await cursors.SetAsync(key, await new SalesHead().Send(ct), ct); return; }  // first run: from now
        var page = await new SalesChanges(after) { Total = ValueRange.AtLeast(5_000m) }.Send(ct);
        var hits = page.Items.Where(c => !c.Deleted).Select(c => c.Value!).ToList();
        if (hits.Count > 0) await notify.SendAsync(new BigSalesNotice(hits), ct);
        await cursors.SetAsync(key, page.Next, ct);
    }
}
```

Cons: an edited sale that still matches is reported again (it changed); an alert that wants "new rows only" filters on
the row's creation time inside the page, or the feed offers inserts only. A `Reset` (retention passed while the job was
off) skips to the head and says so in the notice.
