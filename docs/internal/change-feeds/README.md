# Change feeds — positions, catch-up and where I stopped — Design

> Status: proposed 2026-12-06 · prefix ⚑CF1–CF26 · open 26 · next CF-P0
> Kind: infrastructure (core types + packages in owner libraries) · Repos: YFex, YFex.Data, YFex.Persistence, YFex.Messaging, YFex.Cqrs, YFex.Filters · Origin: 2026-12-06, the user (filters ⚑FL31) asked whether change feeds and resume cursors, written in many libraries, should become one library, what it brings and how it fits the earlier versioning plan

## Now

- next: CF-P0 — decisions; spikes: safe-horizon reads on four engines under concurrent writers (Oracle ora_rowscn), filtered reads with…
- waiting on user: ⚑CF1–CF26
- blocked: CF-P1 by ⚑CF1
- blocked: CF-P2 by ⚑CF13
- blocked: CF-P3 by ⚑CF9
- blocked: CF-P4 by ⚑CF10
- blocked: CF-P5 by ⚑FL31 (filters)
- blocked: CF-P6 by ⚑CF14
- blocked: CF-P7 by ⚑CF17

## Goal

One way to say "what changed after the point I reached" and to resume from it without gaps or duplicates: a commit-ordered
`ChangeCursor` with an epoch, a `ChangePage<T>` that can answer `Reset`, changed rows with tombstones, a cursor store,
and owner pieces that make any table, event channel, projection or revision store followable. It fixes silent event loss
in Messaging.Rpc's channel and missed events in async projections (01 §3), and gives Filters' `ChangedSince` (⚑FL31),
offline pulls, alerts and `[Live]` lists one shape. Verdict: core types plus owner pieces, not a new library (02 §3).
Not: content history and revert ([YFex.Revisions](../revisions/README.md), 01 §4); ordering, integrity and invalidation numbers (⚑CF20); cache
invalidation (FusionCache, ⚑CF22); database CDC, multi-master merge, keyset page tokens (02 §4).

## Files

| File | Answers |
|---|---|
| [01-survey.md](01-survey.md) | every change position, resume point and cursor in YFex with evidence; classification; defects D1–D6; the versioning plan (Revisions) |
| [02-value-and-verdict.md](02-value-and-verdict.md) | value per use, cost per piece, verdict, out of scope |
| [03-model.md](03-model.md) | `ChangeCursor`, commit order, `ChangePage<T>` and `Reset`, tombstones and filtered feeds, snapshot plus follow, Cqrs shape, delivery guarantee |
| [04-owners.md](04-owners.md) | Data change-tracked tables per engine, tombstones, Persistence cursor store and log, Messaging channel, `[Live]` catch-up, Revisions, EventSourcing, other feeds |
| [05-examples.md](05-examples.md) | before/after: live list reconnect, offline pull, `ChangedSince`, scheduled alert |
| [decisions.md](decisions.md) | every ⚑CF decision |
| [log.md](log.md) | what was built, when, commits, tests |

## Phases

Contents in 02 §3 and 04.

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| CF-P0 | planned | — | decisions; spikes: safe-horizon reads on four engines under concurrent writers (Oracle `ora_rowscn`), filtered reads with key-only tombstones | spike notes in this folder; 04 §1 table confirmed or corrected per engine |
| CF-P1 | blocked 2026-12-06 by ⚑CF1 | CF-P0, ⚑CF1, ⚑CF2, ⚑CF3, ⚑CF4, ⚑CF5, ⚑CF6, ⚑CF7, ⚑CF8 | core `YFex.Changes`: `ChangeCursor`, `ChangePage<T>`, `Change<TKey, T>`, `IChangeFeed<T>`; `PagedList<T>.Cursor`, `ObservablePagedCollection<T>.Apply` | text, JSON and MemoryPack round trips; `Apply` keeps selection by key; AOT smoke |
| CF-P2 | blocked 2026-12-06 by ⚑CF13 | CF-P1 | Persistence `ICursorStore` and `IChangeLog<T>` | per-tenant cursors; log reads after a restart and across epochs answer `Reset` |
| CF-P3 | blocked 2026-12-06 by ⚑CF9 | CF-P1, ⚑CF9 | Cqrs `IChangesQuery<T>`, `Follow` | `Follow` pages to the end over RPC; validation of `Maximum` |
| CF-P4 | blocked 2026-12-06 by ⚑CF10 | CF-P1, ⚑CF10, ⚑CF12, ⚑CF26 | Data `[ChangeTracked]`: position column, safe-horizon read, tombstones, purge job, filtered reads | no late commit skipped under concurrent writers on four engines; purge then old cursor answers `Reset` |
| CF-P5 | blocked 2026-12-06 by ⚑FL31 | CF-P3, CF-P4 | Filters `ChangedSince` over `ChangeCursor` | a filtered follow returns rows that left the filter as tombstones |
| CF-P6 | blocked 2026-12-06 by ⚑CF14 | CF-P3 | Messaging EventChannel epoch and `Reset`; `[Live]` `CatchUpOnResume` | restart, other node and ring overflow each answer `Reset`; a list resumes with only the changed rows |
| CF-P7 | blocked 2026-12-06 by ⚑CF17 | CF-P2, CF-P3, ⚑CF17, ⚑CF21 | adopters: Revisions sync, EventSourcing read-all and projection checkpoints, alert sample | a projection host stopped during appends catches up on start; `RevisionSync` resumes from `ICursorStore` |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used, lacks cursor on lists | home of `YFex.Changes`; `PagedList<T>.Cursor`, `ObservablePagedCollection<T>.Apply` | ⚑CF1, ⚑CF8 |
| YFex.Filters (core types + repo) | used | `ChangedSince` holds a `ChangeCursor`; filtered reads through `YFex.Data.Filtering` | ⚑CF4, ⚑CF10, [⚑FL31](../filters/decisions.md) |
| YFex.Data | lacks change-tracked tables | `[ChangeTracked]` position column, safe horizon per engine, tombstones, filtered reads | ⚑CF11, ⚑CF12 |
| YFex.Data.Localization | fits later | message-text log adopts the cursor when next changed | ⚑CF19 |
| YFex.Persistence | lacks cursor store and change log | `ICursorStore`, `IChangeLog<T>`, with the F09 journal and the ordered scan of ⚑HR38 | ⚑CF13 |
| YFex.Cqrs | lacks changes-query shape | `IChangesQuery<T>`, `Follow`; caching rules unchanged | ⚑CF9 |
| YFex.Messaging (Rpc, `[Live]`) | lacks epoch and reset, catch-up | event channel speaks `ChangePage<TEvent>`; `CatchUpOnResume`; outbox order stays its own | ⚑CF14, ⚑CF15, ⚑CF20 |
| YFex.Rules, Rules.Admin | fits later | rule sync moves once, with the Revisions extraction | ⚑CF17 |
| [YFex.Revisions](../revisions/README.md) (design) | used | biggest consumer: "revisions after" and `RevisionSync`; lifecycle stays Revisions' | ⚑CF16, [⚑C25](../studio/decisions.md) |
| YFex.EventSourcing | lacks read-all and checkpoints | `GlobalPosition` converts to a cursor; projections resume from `ICursorStore` | ⚑CF18 |
| YFex.Offline | used, not migrated | broker client speaks `ChangeCursor`, wire v1 kept; installation chain is not a cursor | ⚑CF19, ⚑CF20 |
| YFex.Installations | fits later | registry events adopt the cursor when the API next changes | ⚑CF19 |
| YFex.Jobs | used | runs alert jobs and tombstone purges; no new trigger | ⚑CF21, ⚑CF12 |
| YFex.Notifications | used | sends alerts; in-app "read up to" later | ⚑CF21, ⚑CF24 |
| YFex.Backup, databases-and-backups (design) | lacks new epoch on restore and move | a restore or tenant move writes a new epoch for change-tracked tables | ⚑CF26 |
| YFex.Tenancy | used | cursor store and feeds scoped per tenant; a tenant move is a new epoch | ⚑CF13, ⚑CF26 |
| YFex.Authentication | fits later | revoked sessions followed as a change-tracked table | ⚑CF23 |
| YFex.Authorization | used | mandatory and permission filters apply before tombstones; permission versions stay invalidation counters | ⚑CF10, ⚑CF20 |
| YFex.Audit | not used | its chain keeps node sequences; exports may print cursors | ⚑CF24 |
| YFex.Search | fits later | incremental indexing from a table's feed | ⚑CF24 |
| YFex.UI | lacks list behaviour on catch-up | grids apply pages by key, keep selection and scroll, show "new rows" | ⚑CF15 |
| YFex.State, YFex.Mvvm | not used | undo history is not a feed; `PageViewModel` lifecycle already calls the generated resume code | ⚑CF20 |
| YFex.NavigatR | not used | — | — |
| Hierarchies (design) | fits later | tree feeds page `TreeChange` | ⚑CF24 |
| YFex.Logging | not used | record sequences and Ylog checkpoints are not cursors | ⚑CF20 |
| YFex.Persistence caches (FusionCache) | not used | invalidation stays on FusionCache's backplane | ⚑CF22 |
| YFex.Cluster (design) | fits later | a lease for the single relay of the Oracle fallback | ⚑CF11 |
| YFex.Time | not used | positions are commit order, not time; `Period` stays for dates | ⚑CF4 |
| YFex.Validation | used | `Maximum` range on changes queries; no new feature | — |
| YFex.Localization | not used | — | — |
| YFex.Tenancy.Registry, Data.Placement (designs) | used | placement moves raise the epoch through ⚑CF26 | ⚑CF26 |
| YFex.Orchestration, YFex.Resilience | not used | a follow loop is a job step; retries are Resilience's as usual | — |
| YFex.Cryptography | not used | cursors carry no authority, nothing to sign | ⚑CF3 |
| YFex.Privacy | not used | key-only tombstones reveal no values | ⚑CF10 |
| YFex.Studio (design) | used through Revisions | reactions on events stay on the bus; scheduled reactions may use alert jobs | ⚑CF16 |
| YFex.Capabilities, YFex.Expressions, YFex.CustomLogic | not used | — | — |
| YFex.Licensing, YFex.Networking, YFex.Devices, YFex.System, YFex.Profiling, YFex.Security | not used | their sequences are freshness numbers | ⚑CF20 |
| YFex.Actors | not used | — | — |
| YFex.Web | not used | remote APIs with their own change tokens map at the app's adapter | — |
| YFex.Files, YFex.Documents, YFex.Reports (designs) | not used | — | — |
| YFex.Xml, YFex.Barcodes, YFex.Interchange, YFex.Datasets | not used | — | — |
| YFex.Hosting, YFex.Provisioning, YFex.Installer (designs) | not used | — | — |
| YFex.Automation, YFex.AgentTelemetry | not used | — | — |
| Outside libraries | not used | Debezium-style CDC and logical replication rejected (⚑CF11); FusionCache stays as is | ⚑CF11 |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑CF4 | YFex.Filters | [⚑FL31](../filters/decisions.md) | `ChangedSince` holds core `ChangeCursor`, commit-ordered positions only; `(instant, tie-break id)` dropped; rows that leave the filter return as key-only tombstones (⚑CF10) | no (not built) | CF-P5 |
| ⚑CF11 | YFex.Data | [⚑DS47](../data-schema/decisions.md) | `[ChangeTracked]` tables: position column and safe-horizon read per engine, `<table>_deleted`, purge, `yfex_change_feeds`, filtered reads; in [data-schema 12](../data-schema/12-overview.md) §5.3, ⚑DS47 | no (additive) | CF-P4 |
| ⚑CF13 | YFex.Persistence | — | `ICursorStore` and `IChangeLog<T>`, designed with the F09 journal; in the [YFex.Persistence README](../../../../YFex.Persistence/README.md) requests section | no (new types) | CF-P2 |
| ⚑CF9 | YFex.Cqrs | ⚑CQS1 | `IChangesQuery<T>` and `Follow`; in [cqrs 02 §1](../cqrs/02-requests.md) | no (new types) | CF-P3 |
| ⚑CF14 | YFex.Messaging | — | event channel over `ChangeCursor` with epoch and `Reset`; `CatchUpOnResume`; in [messaging-internals](../messaging-internals.md) pending requests | yes (`EventCursor<T>` and `GetEventsAsync` on the wire) | CF-P6 |
| ⚑CF15 | YFex.UI (data-and-logic) | [⚑DG134](../../../../YFex.UI/docs/plans/data-and-logic/decisions.md) | grids and lists apply a `ChangePage` by key: selection and scroll kept, inserts placed by sort or shown as "N new rows" | no | CF-P6 |
| ⚑CF16 | [YFex.Revisions](../revisions/README.md) | [⚑C56](../studio/decisions.md) | "revisions after" as `ChangePage<Revision>` with a store epoch; `RevisionSync` cursor in `ICursorStore` | no (not extracted) | CF-P7 |
| ⚑CF18 | YFex.EventSourcing | — | `IEventStore.ReadAllAsync(after, maximum)`, projection checkpoints; in [event-sourcing 02](../event-sourcing/02-projections-sync-marten.md) §16 | no (new members; providers implement them) | CF-P7 |
| ⚑CF26 | YFex.Backup, databases-and-backups | [⚑DB34](../databases-and-backups/decisions.md) | a restore or a tenant move writes a new epoch into `yfex_change_feeds` for each change-tracked table | no | CF-P4 |
| ⚑CF19, ⚑CF23 | YFex.Installations, YFex.Data.Localization, YFex.Offline, YFex.Authentication | — | adopt `ChangeCursor` at the public API when next changed; revoked sessions as a change-tracked table; listed here only: these owners get the request when the ⚑ is accepted | yes when adopted (public signatures) | — |
