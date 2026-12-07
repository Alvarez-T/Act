# 02 — Projections, process managers, sync, Marten, AoT

## 7. Projections & read models

A projection folds the *same events* into a queryable shape and plugs into CQRS `ICacheable` — so the read side never touches the stream at query time.

```csharp
[MemoryPackable]
public sealed partial record OrderSummary(string OrderId, string Customer, decimal Total, string Status, int Lines);

[Projection]                                     // generator: subscribe to the handled event types
public sealed partial class OrderSummaryProjection : IProjection
{
    private readonly IClientCache _cache;         // or a projection store; ICacheable query reads from here
    public OrderSummaryProjection(IClientCache cache) => _cache = cache;

    private static string Key(string orderId) => $"query:GetOrderSummaryQuery:{orderId}";

    public async ValueTask On(OrderStarted e, CancellationToken ct)
        => await _cache.SetAsync(Key(e.Id.Value),
               new OrderSummary(e.Id.Value, e.Customer.Value, 0m, nameof(OrderStatus.Draft), 0), ct);

    public ValueTask On(ItemAdded e, CancellationToken ct)
        => UpdateAsync(e, s => s with { Lines = s.Lines + 1 }, ct);

    public ValueTask On(OrderPlaced e, CancellationToken ct)
        => UpdateAsync(e, s => s with { Total = e.Total.Amount, Status = nameof(OrderStatus.Placed) }, ct);

    public ValueTask On(OrderShipped e, CancellationToken ct)
        => UpdateByStreamAsync(s => s with { Status = nameof(OrderStatus.Shipped) }, ct);

    public ValueTask On(OrderCancelled e, CancellationToken ct)
        => UpdateByStreamAsync(s => s with { Status = nameof(OrderStatus.Cancelled) }, ct);

    // helpers omitted: resolve the summary key from the event's stream id, apply, write back
}
```

The matching CQRS query is a plain `ICacheable` served from the projection:

```csharp
public sealed partial record GetOrderSummaryQuery(string OrderId) : IQuery<OrderSummary>, ICacheable;
// b.Query<GetOrderSummaryQuery, OrderSummary>().Cacheable();  → read-through hits the projection's cache entry
```

### 7.1 Projection modes (inspired by Marten)

| Mode | Where it runs | Consistency |
|---|---|---|
| **Live** | folded on read (`FetchLatest`) | always current, no stored read model |
| **Inline** | in the same append transaction | read-your-writes, strong (Marten server) |
| **Async** | a background daemon subscribed to committed events | eventually consistent, scalable |

In-house: projections run **async** off the outbox → `IEventBus` (eventually consistent), or **live** by folding on demand. Marten: the projection engine offers all three; `[Projection]` maps onto `options.Projections.Add(...)` with the chosen `ProjectionLifecycle`.

## 8. Process managers & sagas over event-sourced aggregates

The PM/saga runtime is **unchanged** — it still `Correlate`s and `Handle`s `IEventBus` events (see [Orchestration](../../public/orchestration.md)). ES simply becomes a new *source* of those events: committed domain events flow to the bus (in-house outbox, or Marten+Wolverine bridge, §9/§10). A PM coordinates *across* aggregates and never becomes one:

```csharp
[ProcessManager]
public sealed class FulfillmentProcess : ProcessManager<FulfillmentState>
{
    protected override void Correlate(ICorrelation<FulfillmentState> c)
    {
        c.StartsOn<OrderPlaced>(e => /* order id from stream */ ..., (s, e) => s.Total = e.Total);
        c.On<PaymentReceived>(e => ...);
        c.On<OrderShipped>(e => ...);
    }

    public async ValueTask Handle(OrderPlaced e) => await Send(new RequestPaymentCommand(...));
    public async ValueTask Handle(PaymentReceived e) { if (/* paid in full */) await Send(new ShipOrderCommand(...)); }
    public ValueTask Handle(OrderShipped e) { Complete(); return default; }
}
```

> **Note — correlation key from a domain event.** Domain events carry business ids inside the payload (or the envelope's `StreamId`). The PM's `Correlate` extractor reads whichever the event exposes; if a domain event doesn't carry the aggregate id, include it (e.g. `OrderPlaced(AggregateId Id, Money Total)`), since the correlation key must be derivable from the event alone.

PMs/sagas stay **snapshot-persisted** (via `ISagaStore`) — they're coordinators, not the source of truth. Event-sourcing a PM is possible but rarely worth it (open item).

## 9. Offline-first & sync

The write-model triangle (aggregate → projection → PM) must work offline and reconcile with the server on reconnect. Two models; the first reuses existing infrastructure and is the default.

### 9.1 Model A — command-replay (reuse the outbox) — *recommended*

The local in-house stream is an **optimistic cache**; the server (Marten) is the source of truth. Because the aggregate command is an `IQueueable` CQRS command, the existing `OutboxReplayer` + `IConflictResolver` machinery already carries it (see [Messaging Internals](../messaging-internals.md)).

```
OFFLINE (client, in-house store):
  handle ShipOrderCommand locally:
     append event to local stream (StreamVersion = localHead+1, EventId = new)   → instant read model
     enqueue ShipOrderCommand to IOutbox (idempotency key = EventId)             → durable

RECONNECT (existing OutboxReplayer, oldest-first):
  replay ShipOrderCommand → server dispatcher → Marten FetchForWriting<Order> + append (authoritative version)
     success  → server publishes canonical OrderShipped (GlobalPos assigned) via Wolverine outbox
                client receives it → REBASE local stream: match by EventId, adopt the server version/position
     conflict (server version moved) → IConflictResolver<ShipOrderCommand>:
                Escalate  → ISyncFailureLog (Category = "es-conflict") — same DLQ surface as outbox + sagas
                RetryLater→ re-decide against the rebased aggregate, re-enqueue
                Discard   → drop the optimistic local event, rebase to server truth
```

Guards, both reusing existing patterns:
- **Server idempotency** = the inbox pattern from `YFex.Orchestration.Rpc` (`IInbox` dedup by `EventId`) — a re-sent command/event appends once.
- **Dead-lettering** = the shared `ISyncFailureLog` (`SyncFailure.Category` distinguishes `"es-conflict"` from `"outbox"`/`"saga-*"`/`"broker"`), so ES conflicts surface in the same ack/retry UI.

### 9.2 Model B — event-shipping (true ES sync) — *alternative*

Ship *events*, not commands. A dedicated `IDurableQueue<EventRecord>` drains to a server ingest sink that appends batches under server version assignment and returns canonical `GlobalPosition`s; the client rebases. More ES-native (offline can append many events, server rebases on conflict) but the one place that needs *new* infra beyond the outbox: a client event-queue, a server ingest endpoint, and a rebase step.

```csharp
public interface IEventSyncClient           // provider: in-house(outbox-command) | Marten/Wolverine(event ingest)
{
    ValueTask<SyncResult> PushAsync(StreamId stream, StreamVersion sinceServerVersion,
                                    IReadOnlyList<EventRecord> local, CancellationToken ct);
}
public readonly union SyncResult(SyncResult.Applied, SyncResult.Rebased, SyncResult.Conflicted)
{
    public sealed record Applied(GlobalPosition Through);
    public sealed record Rebased(IReadOnlyList<EventRecord> Canonical);   // client replaces local tail
    public sealed record Conflicted(DomainError Error);
}
```

> **DECIDED — don't pre-split the transport.** Following the orchestration/resilience precedent, keep the in-house store + the `IEventSyncClient` seam inside `YFex.EventSourcing`, ship the command-replay implementation there, and let `YFex.EventSourcing.Marten` provide the server sink. Add a transport package (`.Http`, `.Fusion`) only if a second transport actually appears.

### 9.3 How this compares to sibling libraries

| Concern | Messaging.Rpc | Orchestration(.Rpc) | EventSourcing |
|---|---|---|---|
| Offline write | outbox (`IQueueable` commands) | commands via CQRS | **reuses the outbox (Model A)** |
| Redelivery dedup | idempotency key | `IInbox` (broker) | `IInbox` by `EventId` |
| Conflict | `IConflictResolver` | — | `IConflictResolver` + stream rebase |
| Dead-letter | `ISyncFailureLog` | `IDeadLetterSink` → `ISyncFailureLog` | `ISyncFailureLog` (`Category="es-conflict"`) |
| Server push / resync | Fusion event stream | `IEventBus`/broker | canonical events → rebase |

## 10. Marten provider (server)

`YFex.EventSourcing.Marten` wraps Marten's `IDocumentSession` behind the same seam and involves Wolverine directly for the transactional outbox.

```csharp
sealed class MartenAggregateSession(IDocumentSession session) : IAggregateSession
{
    public async ValueTask<IEventStream<T>> FetchForWritingAsync<T>(AggregateId id, CancellationToken ct)
        where T : class, IEventSourced, new()
        => new MartenStream<T>(await session.Events.FetchForWriting<T>(id.Value, ct));   // aggregate + version

    public ValueTask<T?> FetchLatestAsync<T>(AggregateId id, CancellationToken ct)
        => new(session.Events.FetchLatest<T>(id.Value, ct).AsTask());                    // live/inline projection

    public ValueTask SaveChangesAsync(CancellationToken ct)
        => new(session.SaveChangesAsync(ct));   // atomic append; IntegrateWithWolverine() ⇒ transactional outbox publish
}
```

```csharp
services.AddMarten(o => o.Projections.Add<OrderSummaryProjection>(ProjectionLifecycle.Inline))
        .IntegrateWithWolverine();               // committed events published after commit
services.AddYFexEventSourcing().UseMarten();
```

A thin bridge forwards Wolverine-published domain events onto YFex's `IEventBus`, so PMs/projections react identically to the in-house path — **the only glue**, and the PM code stays untouched:

```csharp
public sealed class DomainEventBridge<TEvent>    // Wolverine cascading handler
{
    public ValueTask Handle(TEvent e, IEventBus bus, CancellationToken ct) => bus.PublishAsync(e, ct);
}
```

> **DECIDED — reuse, don't rebuild.** Marten gives transactional append, a projection daemon, and snapshots; Wolverine gives the transactional outbox and transports. Wrap them behind `IAggregateSession`/`IEventStore`; never reimplement them. The in-house store is the reason to keep the abstraction (client/offline/WASM/AoT, where Marten can't run) — Marten is opt-in, never required.

## 11. Snapshotting

`[Snapshot(every: N)]` generates a fold of the aggregate's state into a `[MemoryPackable]` snapshot plus a cadence. In-house: written to `es-snap:{stream}`; `FetchForWriting` reads the snapshot then `ReadAsync(from: snapshot.Version)`. Marten: maps onto Marten's inline/snapshot lifecycle. Purely an optimization — correctness never depends on snapshots (they're a fold of the same events).

## 12. `union` catalog

Payload-bearing exhaustive outcomes → `union`; closed payload-less sets → `enum`.

- **Domain events:** `OrderEvent(OrderStarted, ItemAdded, …)` — one per aggregate.
- **Domain errors:** `DomainError(NotDraft, EmptyOrder, Overpaid, …)`.
- **Sync outcome:** `SyncResult(Applied, Rebased, Conflicted)`.
- **Decision outcome (if no-throw chosen):** `Decision(Accepted(events), Rejected(DomainError))`.
- **Enums (no payload):** `OrderStatus`, `Currency`, `ProjectionLifecycle { Live, Inline, Async }`.

## 13. AoT verification plan

`YFex.EventSourcing.AotSmoke` sets `<IsAotCompatible>true>` + `<TreatWarningsAsErrors>true>` and exercises: an `[EventSourced]` aggregate (start → decisions → fold), an `[AggregateCommandHandler]` routed through a real `LocalDispatcher`, an in-house `IEventStore` append/read/rehydrate over `MemoryKeyValueStore`, a `[Projection]` fold, and a `[Snapshot]` restore — asserting **0 `IL2xxx`/`IL3xxx`**. `YFex.EventSourcing.Marten` is server-only and *not* AoT (isolated behind the seam, like `.Rpc.Wolverine`).

## 14. (removed, see decisions.md ⚑ES1–ES9)

## 15. (removed, see README `## Phases`)

## 16. Requests from other designs (pending)

| From | Request | Breaking | Blocks |
|---|---|---|---|
| Hierarchies ([hierarchies](../hierarchies/README.md), ⚑HR39, 2026-12-05) | Trees in event-sourced models: guidance and a sample for **one structure aggregate per tree** whose fold state is core `HierarchyIndex<TKey>` (cycle check in the decision, MemoryPack snapshot), node details in their own streams; projections calling core `IHierarchyWriter<TKey>` (implemented by YFex.Data.Hierarchies); the generator recognizes events implementing core `IHierarchyEvent<TKey>`. No tree package in this library (hierarchies 03 §2, §3) | no | hierarchies HR-P7 |
| Change feeds ([change-feeds](../change-feeds/README.md), ⚑CF18, 2026-12-06) | **Projection catch-up**: `IEventStore.ReadAllAsync(GlobalPosition after, int maximum)` (the in-house key-value store needs the ordered scan of hierarchies ⚑HR38; Marten keeps its async daemon); `GlobalPosition` converts to and from core `ChangeCursor` with the store's epoch; `ProjectionHost` keeps a checkpoint per projection in Persistence `ICursorStore`, reads all events after it on start, then follows the bus, so events committed while the host was down are folded (change-feeds 01 §3 D4, 04 §7) | no (new members; providers implement them) | change-feeds CF-P7 |
