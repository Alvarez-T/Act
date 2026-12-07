# 04 — What each owner adds

All code here is `// (sketch)`.

## 1. YFex.Data: change-tracked tables (⚑CF11)

The piece that makes an ordinary table followable. A row class marked `[ChangeTracked]` gets a position column, a delete
table (§2) and a read that never skips a late commit:

| Engine | Position column | Read of one page | Notes |
|---|---|---|---|
| PostgreSQL | `change_xid xid8`, set to `pg_current_xact_id()` by every insert and update | `change_xid >= @after and change_xid < pg_snapshot_xmin(pg_current_snapshot())`; `Next` = that horizon | every transaction below the horizon has ended; a page is never cut inside one transaction (`Maximum` is a soft limit); a restore or a new cluster is a new epoch |
| SQL Server | `change_rv rowversion` | `change_rv > @after and change_rv < min_active_rowversion()`; `Next` = last `change_rv` read | the documented pattern for this engine |
| SQLite | `change_seq integer`, `max + 1` in the write transaction | `change_seq > @after` | one writer at a time, so write order is commit order |
| Oracle | `ora_rowscn` of a table created `rowdependencies` (commit SCN per row) | `ora_rowscn > @after and ora_rowscn <= @readScn` | **spike in CF-P0**: commit-SCN precision and cleanout; fallback is a log table filled by a single relay |

```csharp
// (sketch) YFex.Data
[Table("products"), ChangeTracked]
public sealed partial class ProductRow { [Key] public long Id { get; set; } public string Name { get; set; } = ""; public long CategoryId { get; set; } }

ChangePage<Change<long, ProductRow>> page = await connection.ReadChangesAsync<ProductRow, long>(after, maximum: 500, ct);
```

**Filtered reads** (⚑CF10): the read takes the query's filter values (`YFex.Data.Filtering`, filters ⚑FL19) and selects
`case when <filter> then 1 else 0 end` beside each changed row, so rows that left the filter return as key-only
tombstones in the same query. Mandatory and permission filters are part of `<filter>`.

Rejected: `updated_at` + id (03 §2); writers serialized with `MAX+1` for busy tables (Rules' pattern is right for config
logs, a bottleneck for sales); engine CDC or logical replication (operations and privileges per engine); triggers into a
log table plus a relay (kept as the Oracle fallback).

## 2. Tombstones and retention (⚑CF12)

- A delete of a change-tracked row writes `<table>_deleted (key, position, deleted_at)` in the same transaction: Data's
  delete for its own writes, an EF Core interceptor for EF apps (beside `RowSecurityInterceptors`).
- A YFex.Jobs job purges tombstones older than the retention (default 30 days) and records the oldest kept position in
  `yfex_change_feeds (table_name, epoch, oldest_position)`; a cursor below it gets `Reset` (03 §3).
- A device offline longer than the retention reloads its snapshot: the same rule as Offline's bundles that outlive their
  history (01 §1 S8).

## 3. YFex.Persistence: cursor store and key-value change log (⚑CF13)

```csharp
// (sketch) YFex.Persistence
public interface ICursorStore
{
    ValueTask<ChangeCursor> GetAsync(string consumer, CancellationToken ct = default);     // Start when unknown
    ValueTask SetAsync(string consumer, ChangeCursor cursor, CancellationToken ct = default);
}

public interface IChangeLog<T>                                     // an append log with positions over IKeyValueStore
{
    Guid Epoch { get; }                                            // new for every new store
    ValueTask<ChangeCursor> AppendAsync(T item, CancellationToken ct = default);
    ValueTask<ChangePage<T>> ReadAsync(ChangeCursor after, int maximum, CancellationToken ct = default);
}
```

- `ICursorStore` over `IKeyValueStore`, scoped per tenant through `YFex.Persistence.Tenancy` like the cache; keys
  `yfex.cursor/{consumer}`. It replaces the private "last version" keys of `RuleSetSync`, `KeyValueMessageTextCache`
  and the audit journal's acknowledged cursors when those owners adopt it.
- `IChangeLog<T>` is the reading side of the durable journal that atlas F09 asks Persistence to design (append, claim,
  acknowledge, deduplicate, retention, durability level). One design, two faces; the change log needs the ordered scan
  of hierarchies ⚑HR38.

## 4. YFex.Messaging.Rpc: event channel (⚑CF14)

```csharp
// (sketch) before
Task<EventCursor<TEvent>> GetEventsAsync(EventFilter filter, long sinceSequence, CancellationToken ct = default);
// after
Task<ChangePage<TEvent>> GetEventsAsync(EventFilter filter, ChangeCursor after, CancellationToken ct = default);
```

- `EventChannelHost` takes a new epoch per process: a client resuming after a restart, or on another node of a farm,
  gets `Reset` instead of a silent skip (fixes 01 §3 D1, D3).
- A client behind the ring's oldest event gets `Reset` (fixes D2).
- `FusionEventStream` on `Reset` publishes a local `EventStreamReset<TEvent>` so subscribers reload what they show.
- A farm that must lose nothing backs the channel with a shared `IChangeLog<TEvent>` (§3) or a change-tracked table
  instead of the ring; optional.
- Breaking: `EventCursor<TEvent>` and the `GetEventsAsync` signature change on the wire; clients and servers update
  together (Messaging.Rpc already versions its contracts as a unit).

## 5. `[Live]` catch-up (⚑CF15)

```csharp
// (sketch) YFex.Messaging attribute, generator in YFex.Messaging.Generator
[Live(SuspendBehavior = LiveSuspendBehavior.CatchUpOnResume, Changes = nameof(SalesChangesAsync))]
private Task<PagedList<SaleRow>> SalesAsync(CancellationToken ct) => Sales.Queries.Search(Filter, ct);
private Task<ChangePage<Change<long, SaleRow>>> SalesChangesAsync(ChangeCursor after, CancellationToken ct)
    => Sales.Queries.Changes(Filter, after, ct);
```

- The generated code keeps `PagedList<T>.Cursor` (03 §5). On resume and on reconnect it reads the changes and applies them
  to the bound `ObservablePagedCollection<T>` by key (core `Apply`): update in place, remove tombstones, insert new rows
  where the sort puts them (or as "N new rows" per the UI's choice).
- It re-fetches as today on `Reset`, or when the changes exceed one page (catching up would cost more than reloading).
- Opt-in: `PauseAndRefreshOnResume` stays the default; small lists gain nothing.
- The list controls' behaviour while rows move (selection, scroll anchor, "new rows" marker) is YFex.UI's
  (data-and-logic request, Requests table).

## 6. YFex.Revisions and Rules.Admin (⚑CF16, ⚑CF17)

- `IRevisionStore.LoadAsync(area, ChangeCursor after, int maximum)` answers `ChangePage<Revision>`; the store has an
  epoch; `RevisionSync` keeps one cursor per area in `ICursorStore`. Per-stream versions for optimistic appends
  (`baseVersion`) stay `long`: they are guards, not positions (01 §2).
- Rules.Admin's `GetRuleData(AfterVersion)` and `RuleSetSync` stay as they are until the Revisions extraction moves
  them, so rules migrate once.

## 7. YFex.EventSourcing (⚑CF18)

- `GlobalPosition` stays ES's own type, with `ToCursor(epoch)` / `FromCursor`; the store's epoch is written when the store
  is created.
- `IEventStore.ReadAllAsync(GlobalPosition after, int maximum)`: the in-house key-value store needs the ordered scan
  (⚑HR38); the Marten provider uses Marten's own async daemon, which already stores positions.
- `ProjectionHost` keeps a checkpoint per projection in `ICursorStore`: on start it reads all events after the checkpoint,
  then switches to the bus; it stores the checkpoint after each batch (fixes 01 §3 D4).

## 8. Other feeds and later consumers (⚑CF19, ⚑CF23, ⚑CF24)

| Owner | Adoption |
|---|---|
| Installations registry events (S6) | `ReadEventsAsync(ChangeCursor after, int maximum)` when the registry API next changes; the table keeps its gap-free sequence (⚑I55) |
| Data.Localization message texts (S5) | `GetChangesAsync(ChangeCursor after)` and the device cache's cursor in `ICursorStore` when next changed |
| Offline broker (S7) | the client API speaks `ChangeCursor` (epoch and sequence map one to one); wire v1 stays golden-pinned |
| Authentication revoked sessions (S12) | the revoked-session set follows `authentication_sessions` as a change-tracked table instead of the 5 s poll |
| Audit journal (S11) | keeps its node sequences (they are part of the chain); an export "entries after" may print `ChangeCursor` |
| Search | providers that keep an index re-index from a change-tracked table's feed |
| Hierarchies | tree feeds page `TreeChange` items as `ChangePage<TreeChange>` (⚑HR25) |
| Chat, Notifications | "read up to" markers are cursors of a conversation's or inbox's feed |
