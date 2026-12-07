# 03 — Model: the core types

All code here is `// (sketch)`: names to be checked against source when built (CF-P1).

## 1. `ChangeCursor` (⚑CF2, ⚑CF3, ⚑CF7)

```csharp
// (sketch) core YFex, namespace YFex.Changes
public readonly record struct ChangeCursor(Guid Epoch, long Position)
    : IComparable<ChangeCursor>, ISpanFormattable, IUtf8SpanFormattable, ISpanParsable<ChangeCursor>
{
    public static ChangeCursor Start => default;          // "I have nothing": read from the oldest kept change
    public bool IsStart => Position == 0;
    // text: "<position>.<epoch, 32 hex digits>", e.g. "18342.0193a4f2c1d87e3b9f0a6c2e4b5d7f19"; Start prints "0"
    // JSON: that string; MemoryPack: 24 bytes
}
```

- **Epoch** names one instance of a log: a new in-memory host, a restored database, a rebuilt broker store. A cursor from
  another epoch cannot be compared and gets `Reset` (§3). Feeds whose log never restarts keep one epoch for life (a
  table's epoch is written once with its schema).
- **Position** is commit-ordered inside the epoch (§2). It need not be gap-free: a page answers "everything committed
  after `Position` up to `Next`".
- **No authority.** A cursor grants nothing: the server applies the query's filters, the caller's permissions and
  mandatory filters on every read. That is why it is plain text, not a signed token.

## 2. One position kind: commit order (⚑CF4)

A cursor works only if no change can later appear *behind* it. That is the property a time cursor lacks:

```
writer A: begins 10:00:00.100, stamps updated_at = 10:00:00.100, commits 10:00:02
writer B: begins 10:00:01,     stamps updated_at = 10:00:01,     commits 10:00:01.2
reader at 10:00:01.5 sees B, stores cursor (10:00:01, B) → A commits later with an earlier stamp → A is never read
```

Raw row versions (SQL Server `rowversion`, PostgreSQL transaction ids) have the same flaw: the number is taken at write,
the row becomes visible at commit. Every working feed in YFex avoids it by numbering in commit order (01 §2). The rule:

- a position is either taken by a single writer in commit order (in-memory lock, `MAX+1` under a key, a single relay), or
- read only below the engine's **safe horizon**, the oldest position a still-running transaction might write
  (04 §1).

`(instant, tie-break id)` therefore never becomes a cursor; "changed between two dates" stays an ordinary `Period`
filter on a time column, with its known imprecision.

## 3. `ChangePage<T>` and `Reset` (⚑CF5)

```csharp
// (sketch)
public sealed record ChangePage<T>(ImmutableArray<T> Items, ChangeCursor Next, bool HasMore, bool Reset = false);

public interface IChangeFeed<T>
{
    ValueTask<ChangePage<T>> ReadAsync(ChangeCursor after, int maximum, CancellationToken ct = default);
    ValueTask<ChangeCursor> HeadAsync(CancellationToken ct = default);    // "from now", for a first alert run
}
```

A feed answers `Reset = true` when it cannot continue from `after`:

- `after.Epoch` is not the feed's epoch (restart, restore, new store), unless `after` is `Start`;
- `after.Position` is older than the oldest change the feed still keeps (ring overflow, tombstone retention).

The consumer then drops what it derived from the feed and continues from `Next`:

- a **compacted** feed (the broker's latest-state pushes, a config log kept whole) puts its kept items in the same answer,
  so following it rebuilds the state;
- an **append** feed whose old items are gone answers with no items; the consumer reloads its snapshot (§5) and follows
  from the snapshot's cursor.

## 4. Changed rows, tombstones and filtered feeds (⚑CF6, ⚑CF10)

```csharp
// (sketch)
public readonly record struct Change<TKey, T>(TKey Key, T? Value, bool Deleted);   // Deleted → Value is default
```

- Row feeds return `Change<TKey, T>`; event feeds (EventChannel, EventSourcing) return their events as `T` directly.
- Applying a change is **by key and idempotent**: upsert or delete. That makes "at least once from the stored cursor"
  safe (§7).
- **Filtered feeds.** A feed with filters (`ChangedSince` plus `Category = …`, a scope, a mandatory filter) sees only
  current values. A row that changed and no longer matches, or that the caller may no longer see, comes back as a
  key-only tombstone; the consumer removes it if it has it. Without that, a sale moved to another store stays forever in
  a list that follows "my store". The key alone reveals only that a row the caller had seen changed.

## 5. Snapshot plus follow (⚑CF8)

A list that wants to follow its changes needs a cursor that matches its first page with no gap:

```csharp
// (sketch) server side of a list query
ChangeCursor head = await feed.HeadAsync(ct);        // 1. read the head FIRST
var rows = await LoadPageAsync(filter, page, ct);    // 2. then the page
return new PagedList<SaleRow>(rows, total, page) { Cursor = head };   // core PagedList<T> gains Cursor
```

A change committed between 1 and 2 is in the page *and* in the next read; applying it twice is harmless (§4). Reading the
head after the page would lose it.

## 6. Cqrs shape (⚑CF9)

```csharp
// (sketch) YFex.Cqrs
public interface IChangesQuery<T> : IQuery<ChangePage<T>>
{
    ChangeCursor After { get; }
    int Maximum { get; }                                   // validated: 1–1000
}

// dispatcher extension: pages until HasMore is false
await foreach (ChangePage<Change<long, ProductRow>> page in dispatcher.Follow(new ProductChanges { After = cursor }, ct)) { … }
```

A changes query is an ordinary query: authorization, validation, RPC and the query cache need nothing new. It must not be
`[Cacheable]` across positions unless its result for one `After` is immutable (Rules' versions are).

## 7. Delivery guarantee

At least once, in order, per feed: the consumer applies a page, then stores `Next` (`ICursorStore`, 04 §3). A crash
between the two replays the page. Exactly-once is never promised; idempotent apply (§4) makes it unnecessary.
