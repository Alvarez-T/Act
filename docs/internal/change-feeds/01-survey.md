# 01 — Survey: every change position, resume point and cursor in YFex

Read 2026-12-06 from current source; designs marked "(design)". Paths are relative to `C:\Dev\YFex`.

## 1. What exists

| # | Owner | Mechanism | Evidence | Used for |
|---|---|---|---|---|
| S1 | Messaging.Rpc | `EventCursor<TEvent>(long Sequence, Items)`, `GetEventsAsync(filter, sinceSequence)`, `GetHeadAsync`; ring of 10 000 events per host process; client `FusionEventStream` keeps `_lastSequence` | `YFex.Messaging/src/YFex.Messaging.Rpc/EventChannel.cs:15`, `:89`, `:153-171`, `:181-190`, `:262`, `:286`, `:324-337` | pushing events to RPC clients; resume after a reconnect |
| S2 | Messaging.Rpc | `OutboxEntry.Sequence`, monotonic per outbox, persisted | `YFex.Messaging/src/YFex.Messaging.Rpc/IOutbox.cs:17-41`, `StorageBackedOutbox.cs:189` | replay order of queued commands (never read by another party) |
| S3 | Messaging | `[Live]` suspend and resume: `PauseAndRefreshOnResume` (default) sets a dirty flag while suspended and runs the whole query again on resume; a reconnect re-runs every invalidated compute method | `YFex.Messaging/src/YFex.Messaging/LiveAttribute.cs:39`, `:80-89`; `YFex.Messaging.Generator/LiveEmitter.cs:465-575`; `YFex.Mvvm/src/YFex.Mvvm/PageViewModel.cs:21-27` | live properties and lists in view models |
| S4 | Rules, Rules.Admin | `IRuleStore.LoadAsync(ruleSet, afterVersion)`; versions per rule set, `MAX(version)+1` inside the append transaction, the primary key makes a racing writer retry; `GetRuleData` / `GetSignedRuleData(RuleSet, long AfterVersion)`; device side `RuleSetSync._lastVersion` | `YFex.Rules/src/YFex.Rules/Hosting/RuleStore.cs:49-52`; `YFex.Rules/src/YFex.Rules.Data/SqlRuleStore.cs:69-139`; `YFex.Messaging/src/YFex.Rules.Admin/RuleAdmin.cs:47-58`; `RuleAdminSetup.cs:195-243`, `:337-338` | incremental sync of rule data to devices, offline restart, catch-up after reconnect |
| S4b | Rules.Admin | `GetDataChanges(…, long Version)`: the diff of version N against the version before it | `RuleAdmin.cs:65`; `RuleAdminHandlers.cs:232-247` | audit "diff vs N" in the editor; content history, not a feed |
| S5 | Data.Localization, Persistence.Localization | message-text edit log: `revision` per store (same `MAX+1` under primary key), `GetChangesAsync(afterRevision)`; a null text is a removal row; device cache keeps `Revision` | `YFex.Data/src/YFex.Data.Localization/SqlMessageTextStore.cs:12-21`, `:98-120`; `YFex.Persistence/src/YFex.Persistence.Localization/KeyValueMessageTextCache.cs:14` | runtime translations replayed into device caches |
| S6 | Installations | registry event table, `sequence` 1…n without gaps; `ReadEventsAsync(afterSequence, maximum)` pages by number range | `YFex.Installations/src/YFex.Installations.Central/Registry.cs:213`, `:333-335`; `YFex.Installations.Central.Data/SqlInstallationRegistry.cs:194-203` | readers of enrollment and revocation events (⚑I55) |
| S7 | Offline (broker) | `IBrokerPushStore`: per channel an `Epoch` (new store → new epoch) and a sequence; a newer push for the same (topic, stream, audience) replaces the older one; `BrokerCatchUp(Epoch, Pushes, Complete)`; wire v1 golden-pinned | `YFex.Offline/src/YFex.Offline.Broker/BrokerStores.cs:48-66`, `:69-110`; `YFex.Offline/src/YFex.Offline/Broker/BrokerProtocol.cs:84-97` | site terminals catching up with the site broker |
| S8 | Offline (central) | `IOfflinePublicationStore`: versions per bundle stream, newest + kept history, `PruneAsync` | `YFex.Offline/src/YFex.Offline.Central/OfflinePublications.cs:37-62` | signed bundles to sites; reconciliation reads the cited version |
| S9 | Offline | `OfflineSequencePosition(Sequence, Head)`: gap-free installation sequence plus hash chain; site custody journal `LastSequenceAsync` + 1 | `YFex.Offline/src/YFex.Offline/Envelopes/OfflineSequence.cs:8-40`; `YFex.Offline/src/YFex.Offline.Broker/SiteCustody.cs:27-31`, `:302` | integrity of facts sent upstream: forks and gaps detected by central |
| S10 | EventSourcing | `StreamVersion` per stream (optimistic append), `GlobalPosition` server total order from a single-writer counter; `IEventStore.ReadAsync(stream, from)` per stream only; `ProjectionHost` subscribes projections to the event bus at start, no stored position | `YFex.EventSourcing/src/YFex.EventSourcing/Primitives/GlobalPosition.cs:11`; `Sync/EventIngest.cs:55-75`, `:119`; `Store/IEventStore.cs:26-40`; `Projections/ProjectionHost.cs:10-42` | write model, event shipping, read models |
| S11 | Audit (design) | node `AuditJournal`: `ReadFromAsync(afterSequence, max)`, `AcknowledgeAsync(receivedThrough, sealedThrough)`, cursor keys `audit:cursor:received` / `sealed` | `YFex/docs/internal/audit/05-write-path-and-durability.md:85-100` | upload of the device journal to the server |
| S12 | Authentication (design) | revoked-session "change feed": poll `authentication_sessions` every 5 s, or the app's feed | `YFex/docs/internal/authentication/12-storage.md:10`, `:63-66` | revocation reaching every API node |
| S13 | Authorization | per-subject permission version (`IPermissionVersions`), snapshot `Version` = issue time; signals invalidate | `YFex/docs/internal/authorization-consolidation/05-snapshots-versions-signals.md` §1, §4 | cache keys and invalidation, not catch-up |
| S14 | Persistence, Web.Data | FusionCache adapter: `RemoveAsync`, `ExpireAsync`, `RemoveByTagAsync`; token store | `YFex.Persistence/src/YFex.Persistence/FusionCacheAdapter.cs:57-85`; `YFex.Web/src/Web/YFex.Web.Data/Tokens/FusionCacheTokenStore.cs:50` | invalidation by key and tag; FusionCache's backplane carries it between nodes |
| S15 | Data | `yfex_schema_history (module, version)` | `YFex/docs/internal/data-schema/04-migrations-and-versioning.md` §1-§2; `YFex.Data/docs/SCHEMA.md` §9 | which migrations ran |
| S16 | State.History | undo stack of deltas in memory, serialized for restore | `YFex/docs/internal/state-history-internals.md` | undo and redo; no positions |
| S17 | Revisions (design) | `IRevisionStore` "load after N", `RevisionSync` device cache, extracted from Rules.Admin | `YFex/docs/internal/studio/09-new-screens-delivery.md` §3, §3.1; studio ⚑C4, ⚑C25, ⚑C26 | rules, screens, reactions, report definitions to devices |
| S18 | Jobs | job history (`AppendHistoryAsync`); no "last processed position" of a job | `YFex.Jobs/docs/05-persistence-guide.md` | run history and notifications |
| S19 | Logging, Networking, Licensing, Search | record `Sequence` per process, Ylog checkpoint frames; beacon `Sequence`; license document `Sequence`; `SearchContext(…, long Sequence)` for stale answers | `YFex.Logging/src/YFex.Logging/Engine/LogSlot.cs:69`; `YFex.Logging.Format/YlogWriter.cs:162`; `YFex.Networking/src/YFex.Networking/Discovery/Beacons.cs:58`; `YFex.Licensing/src/YFex.Licensing/Documents/License.cs:83`; `YFex.Search/src/YFex.Search.Public/ISearchProvider.cs:31` | ordering and freshness of one producer's output; not read "after N" |
| S20 | Filters (design) | `ChangedSince` (⚑FL31) and "new since the last run" alerts (⚑FL56) | `YFex/docs/internal/filters/03-time-filters.md` §5; `06-side-effects.md` §6 | the request that started this design |
| S21 | Hierarchies, chat (designs) | `TreeChange` live updates of trees; chat unread divider ("read up to") | `YFex/docs/internal/hierarchies/README.md` (⚑HR25); `YFex.UI/docs/plans/chat/01-messages.md` §2.5 | trees and conversations following changes |

Nothing in YFex follows changes of an ordinary domain table (products, sales, customers): no row position, no tombstones,
no "changed after" query. Every feed above is an append-only log that its library writes itself.

## 2. Classification

| # | Position | Scope | Gap-free | Commit order = position order | Deletes | Detects a reset | Retention |
|---|---|---|---|---|---|---|---|
| S1 | sequence | per host process | yes, in memory | yes (one lock) | n/a (events) | no | ring of 10 000, silent |
| S2 | sequence | per outbox | yes | yes (local) | n/a | n/a | entries removed on replay |
| S3 | none | — | — | — | refetch | — | — |
| S4 | version (sequence) | per rule set | yes | yes (writers serialized by the key) | a new version | no | kept |
| S5 | revision (sequence) | per store | yes | yes (same) | removal row | no | kept |
| S6 | sequence | per registry | yes | yes | events | no | kept |
| S7 | sequence + epoch | per channel | no (compacted) | yes (one lock) | replaced by newer state | yes (epoch) | capacity, compaction |
| S8 | version per stream | per bundle stream | yes | yes (serialized per stream) | n/a | n/a | history 64, prune |
| S9 | sequence + hash chain | per installation | yes, gaps recorded | yes (one writer) | n/a | forks detected | central's receipts |
| S10 | stream version; global position | per stream; per server | yes; yes (single writer) | yes; yes | n/a (events) | no | kept |
| S11 | sequence + acknowledged cursors | per node | yes | yes (one writer) | n/a | n/a | after sealed + retention |
| S13 | per-entity version | per subject | no | n/a | n/a | n/a | n/a |
| S15 | module version | per module | yes | n/a | n/a | n/a | kept |

Three kinds of thing share the word "version" or "sequence":

- **Feed positions** (read "after N"): S1, S4, S5, S6, S7, S10 global position, S11, S17, and the wished-for S12, S20,
  S21. They answer *what happened after the point I reached*.
- **Ordering and integrity numbers** (never read "after N" by another party): S2 replay order, S9 chain, S19 record
  numbers, S10 stream version and S4 base version as optimistic-concurrency guards.
- **Content versions and invalidation counters**: S4b and S8 (which version of one artifact), S13 (has my cached copy
  aged), S15 (which migration ran), S16 (undo).

Only the first kind can share a cursor type. No YFex mechanism uses `(instant, tie-break id)` or a raw row version:
every feed that works numbers its entries in commit order.

## 3. Defects and duplications found

| # | What | Evidence | Effect |
|---|---|---|---|
| D1 | `EventChannelHost._sequence` restarts at 0 with the process; the client keeps `_lastSequence` and drops every cursor whose sequence is not above it | `EventChannel.cs:118-130`, `:330` | after a server restart, clients skip new events silently until the new head passes their old position |
| D2 | the ring keeps 10 000 events; a client further behind gets what is left with no sign of the loss | `EventChannel.cs:121`, `:181-190` | a long disconnect loses events silently |
| D3 | the sequence and the ring are per process | `EventChannel.cs:118-130` | in a farm, a client that reconnects to another node resumes with the wrong node's number |
| D4 | async projections fold events from the bus while the host runs; no position is stored and no store-wide read exists | `ProjectionHost.cs:10-42`; `IEventStore.cs:26-40` | events committed while a projection host is down are never folded |
| D5 | "append with `MAX+1` under the primary key, read `> after` ordered" written three times; "client keeps the last number" written four times | S4, S5, S6; `RuleSetSync`, `KeyValueMessageTextCache`, `FusionEventStream`, broker client | each copy re-decides paging, retention and reset; only S7 handles a reset |
| D6 | a time cursor for alerts and sync is the natural first attempt (filters 03 §5 still offers it) | `filters/03-time-filters.md` §5 | rows committed late with an earlier timestamp are skipped; equal timestamps repeat or skip |

D1–D3 and D4 are recorded as owner requests (04 §4, 04 §7); D5 is atlas finding F55 (⚑CF25), next to F09 (durable
journals), which covers the write side of the same logs.

## 4. The earlier versioning plan

The user's versioning design is **`YFex.Revisions`** (`YFex/docs/internal/studio/09-new-screens-delivery.md` §3.1, ⚑C4 decided; timing ⚑C25 and device road ⚑C26
open): draft → validate → immutable numbered revision → enact (from a date, at a scope) → devices (cache and catch-up) →
audit → revert, extracted from Rules.Admin.

| Part of Revisions | Relation to change feeds |
|---|---|
| immutable numbered revisions per stream, base version on append | separate: content history and optimistic concurrency (the second kind of §2) |
| diff, audit, revert, effective dating | separate |
| "load after N" per area and `RevisionSync` (cache first, fetch after the last version, on event and reconnect) | **overlap**: this is a change feed with a cursor. Revisions is its biggest planned consumer (rules, screens, reactions, report definitions) |

So the two fit together without merging: Revisions keeps the lifecycle; its "after N" read and its device sync use the
change-feed types (⚑CF16), and Rules.Admin moves once, at the extraction (⚑CF17). The other "versioning" designs are
unrelated: schema migrations (S15), permission versions (S13), the History tab of a record (data-and-logic ⚑DG12, filled
by Audit).
