# 02 — What a shared form brings, what it costs, and the verdict

## 1. Value, one use at a time

| Use | Today | With the shared types and owner pieces | Gain |
|---|---|---|---|
| No gaps or duplicates on reconnect | each feed decides; EventChannel loses events after a restart or a long gap (01 §3 D1, D2) | an epoch in every cursor and a `Reset` answer when the feed cannot continue (03 §3) | **high**: turns silent loss into a defined resync |
| Live list catches up instead of re-fetching | `[Live]` re-runs the whole query after suspend or reconnect (01 §1 S3) | the list keeps the cursor read with its page; on resume it applies the changed rows by key, and re-fetches only on `Reset` (04 §5) | **medium**: large lists and slow links; small lists gain nothing |
| Offline sync pull of reference data | written per library (rules, message texts); a domain table (products, prices) has no feed | `[ChangeTracked]` tables give any table a changes query; the device keeps one cursor per table (05 §2) | **high** for POS and handheld apps; this is where most new code would otherwise be hand-written |
| "New since the last run" alerts | a time window (`Period.Since(lastRun)`) skips late commits and repeats equal timestamps (01 §3 D6) | a job keeps a cursor in `ICursorStore` and reads the changes query (05 §4) | **medium**: exact alerts with five lines in a job |
| Projections and read models after a restart | async projections miss events committed while the host is down (01 §3 D4) | projection checkpoints in `ICursorStore`, read-all after a global position (04 §7) | **high** for EventSourcing users |
| One text and JSON form | positions are bare `long`s with four names (`sinceSequence`, `AfterVersion`, `afterRevision`, `afterSequence`) | `ChangeCursor` prints and parses as one string, so it fits a saved subscription, a job parameter, a log line and a URL (03 §1) | **low**, but free |
| One Cqrs and RPC shape | each query spells its own "after" field and paging | `IChangesQuery<T>` and one `Follow` loop; one RPC contract; one generated client pattern (03 §6) | **medium**: one helper written and tested once |
| Cache invalidation | FusionCache invalidates by key and tag; its backplane carries removals; a node that was away recovers through FusionCache itself | nothing new (⚑CF22) | **none**: FusionCache already solves it |
| Audit | Audit chains its own entries; its journal reads after a node sequence | the journal may print positions as `ChangeCursor`; no change to the chain (⚑CF24) | **low** |

The gain is concentrated in three places: correctness of the existing event channel, any domain table becoming
followable (offline pull, alerts, live lists), and projections. The shared type alone gives little; the owner pieces
(Data's change-tracked tables, Persistence's cursor store, Messaging's channel) give the value, and the type keeps them
speaking one shape.

## 2. Cost

| Piece | Size | Risk |
|---|---|---|
| core types (`ChangeCursor`, `ChangePage<T>`, `Change<TKey, T>`, `IChangeFeed<T>`, `PagedList<T>.Cursor`, `ObservablePagedCollection<T>.Apply`) | small: five types and two members, no I/O, AOT-safe | low |
| Cqrs `IChangesQuery<T>` and `Follow` | small | low |
| Persistence `ICursorStore` and key-value change log | small to medium; the log shares its storage rules with the F09 journal | medium: wants the ordered scan of ⚑HR38 |
| Data `[ChangeTracked]` tables | **the largest piece**: a position column and a safe-horizon read per engine, tombstones, retention, generator output, tests on four engines | **high**: commit order differs per engine; Oracle needs a spike (04 §1) |
| Messaging EventChannel and `[Live]` catch-up | medium; `EventCursor<T>` changes on the wire | medium: breaking for RPC clients |
| moving existing feeds (S4, S5, S6, S7) | medium each; breaking public APIs; broker wire v1 is golden-pinned | high churn for no visible gain, so not proposed (⚑CF19) |

## 3. Verdict

**Not a new library.** A repository for five types and two interfaces would be a package every adopter must version in
lockstep, while the real work lands in Data, Persistence, Messaging and EventSourcing anyway.

**Worth it as a core type family plus owner pieces**, built in the order of their gain:

1. core `YFex.Changes` types (⚑CF1–CF8), because Filters' `ChangedSince` (⚑FL31) needs a type now and Filters' types
   live in core;
2. Data `[ChangeTracked]` tables (⚑CF11, ⚑CF12): the only way any domain table becomes followable without a time cursor;
3. Messaging EventChannel epoch and reset (⚑CF14): fixes D1–D3;
4. Persistence `ICursorStore` (⚑CF13), then the adopters: Revisions sync, EventSourcing checkpoints, alerts, `[Live]`
   catch-up (opt-in).

Existing feeds that work (rules, message texts, installations registry, broker) stay as they are until their owner
changes them (⚑CF17, ⚑CF19). Ordering, integrity and invalidation numbers never become cursors (⚑CF20).

## 4. Out of scope

- A change-data-capture engine reading database logs (logical replication, SQL Server CDC): engine operations, not a
  library concern; ⚑CF11 lists it as a rejected alternative.
- Multi-master sync, vector clocks, conflict merge: Offline is central-authoritative by design; conflicts stay with
  Messaging's `IConflictResolver` and Offline's reconciliation.
- Keyset paging of one query (the "next page" token of a sorted list): a different thing; a page token orders by the
  sort key, a change cursor by commit order.
- Content history and revert: YFex.Revisions (01 §4).
