# 03 — Devices and sites: cache, sync, signing, offline

## 1. Device cache (⚑RN28)

Today `KeyValueRuleDataCache` (`YFex.Messaging/src/YFex.Rules.Admin/RuleAdminSetup.cs:97`) keeps one entry per version over
the device's `IKeyValueStore`: `yfex.rules/{ruleSet}/{version:D19}` → MemoryPack, the signed form beside it
(`yfex.rules.signed/…`), the last 16 versions per stream, re-verified at every load with version floors.

Proposed: `IRevisionCache` with the same behaviour, keys `yfex.rev/{tenant}/{area}/{version:D19}` and
`yfex.rev.signed/{tenant}/{area}/{version:D19}`. The old `yfex.rules/…` keys are dropped and refetched once after the
extraction (no compatibility reader). Every future-dated version is kept beyond the last *K* (02 §11).

## 2. `RevisionSync` and the change cursor (⚑RN3, ⚑RN32)

`RuleSetSync` (`RuleAdminSetup.cs:207`) does three things, and `RevisionSync` keeps them:

1. on start, apply the device cache first: an offline restart works with what the device had;
2. then fetch only what is new and apply it in version order;
3. repeat on every `RevisionEnacted` and on every reconnect (`IServerConnection`); a failed fetch keeps what the device has.

What changes:

- The read is `IRevisionStore.ReadAsync(tenant, area, ChangeCursor after, int maximum)` → `ChangePage<Revision>`
  ([change feeds 03 §1](../change-feeds/03-model.md), [change feeds 04 §6](../change-feeds/04-owners.md)); the cursor is `ChangeCursor(storeEpoch, Version)` (01 §4). A cursor from another epoch (a
  restored or rebuilt store) answers `Reset`: the device drops the area's cache and reads from the start.
- The device's cursor per (tenant, area) lives in Persistence's `ICursorStore` (change feeds ⚑CF13, CF-P2), not in the
  cache keys.
- The remote read is a Cqrs `IChangesQuery<Revision>` (change feeds CF-P3), so `Follow` pages to the end over RPC.
- Fetch retries after a failure use a YFex.Resilience policy (backoff with jitter) instead of waiting only for the next
  event or reconnect.

Change feeds' CF-P7 ("adopters: Revisions sync") is this section; RN-P4 builds it.

## 3. Signing and verification (⚑RN29)

Signed rule data exists today: `IRuleDataSigner` / `IRuleDataVerifier` in YFex.Rules
(`YFex.Rules/src/YFex.Rules/Hosting/RuleDataSigning.cs`), implemented by YFex.Offline.Rules as signed bundles of kind
`rules.data` over Offline's publisher keys and the installation's bundle store
(`YFex.Offline/src/YFex.Offline.Rules/OfflineRulesServiceCollectionExtensions.cs`). The verifier refuses unsigned, tampered,
rolled-back and conflicting versions (`RuleDataCheck`).

Proposed: the hooks move to Revisions as `IRevisionSigner` / `IRevisionVerifier` with the same checks and floors, over
`Revision` instead of `RuleDataRecord`; the signature covers the content hash (01 §6). YFex.Offline implements them for
every area (bundle kind per area, `revisions.<area>`), replacing the rules-only implementation. This is a request to
YFex.Offline (README#requests).

## 4. Sites and the Installations road (⚑RN2)

Studio ⚑C26 asks how revisions reach devices and sites. Proposed:

- **Devices** that reach central (or the site broker) sync with `RevisionSync` (§2).
- **Sites** (a store's broker that runs while central is unreachable) receive the same signed revisions through the
  Installations road: signed bundles to the site, as rule data travels today with YFex.Offline.Rules. Devices on the site
  read from the broker with the same `RevisionSync`.
- One signed form serves both roads, so a revision verified on a site and on a device is the same bytes.
- Sites never enact (§5).

## 5. Offline (⚑RN30)

- Reading: everything a device needs works offline from its cache (§1), including future-dated versions (01 §8).
- Drafting: a draft can be saved offline in the device's Persistence store and submitted when online (02 §4).
- **Enacting needs central**: numbering, the scope guard, approvals and audit run there. An enact attempted offline is
  refused with a clear reason; it is not queued in the offline outbox, because a queued enact could conflict with
  versions enacted meanwhile and would apply on central at an unknown time.

## 6. Several central nodes (⚑RN31)

- Every node applies a new revision when it sees `RevisionEnacted` on the bus, and on start reads after its own cursor
  (the same `RevisionSync` loop as a device, without the cache). Nodes never miss a version for long, and a lost event is
  caught on the next read.
- Numbering is serialized by the store's per-(tenant, area) lock (01 §4), not by a YFex.Cluster lease.
- The pruning job runs once per (tenant, area); with several nodes YFex.Jobs' own single-run guarantee applies.
