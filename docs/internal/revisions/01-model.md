# 01 — Model: lifecycle, keys, versions, kinds

## 1. What it is

Whenever people (or an AI) change configuration while the system runs, the change needs one safe road from "edited" to
"in force everywhere": **draft → check → enact → audit → revert → device sync**. Rules.Admin built and tested that road for
rule data (tables, parameters, overrides, dynamic rules); Studio screens, overlays and reactions, user reports and
user-built datasets need the same road. YFex.Revisions is that road, extracted from Rules.Admin (studio ⚑C4: name and the
verb **Enact**), with each artifact plugging in as a *kind*.

| Step | What happens | Owner of the step |
|---|---|---|
| draft | an editable, unnumbered working copy based on a version (02 §4) | Revisions (store), the consumer's editor (edits) |
| check | the kind validates the content against today's catalog; a what-if (`Simulate`) where the kind has one | the kind |
| enact | authorize → validate → canonicalize → append (base version) → audit → apply → notify (02 §1) | `Enactor` |
| in force | the latest version of a stream whose `EffectiveFrom` has arrived, at its scope (§8) | the kind's `Apply` |
| audit | every enact and every rejected attempt, with the diff (02 §7) | YFex.Audit through `IAuditTrail` |
| revert | old content enacted again as a new version (02 §6) | `Enactor` |
| device sync | cache first, then everything after the device's cursor, on event and on reconnect (03 §2) | `YFex.Revisions.Sync` |

Not: a document store, a general event store (⚑RN17), the change feed itself ([change
feeds](../change-feeds/README.md): Revisions reads and syncs through it, ⚑RN3), approvals of business operations
(Rules `NeedsApproval`), or the editors (each consumer's designer).

## 2. Vocabulary

"Publish" is avoided: it clashes with `dotnet publish` and `IDispatcher.PublishAsync` (⚑C4).

| Concept | Name |
|---|---|
| Immutable numbered version of an artifact | `Revision` (header §5 + `Payload`) |
| Stream key | `RevisionKey(Area, Kind, Code, Scope)` inside a tenant partition (§3, ⚑RN10) |
| Store (append with base version, read after a cursor, get by version) | `IRevisionStore`, `InMemoryRevisionStore`; SQL `SqlRevisionStore` in `YFex.Revisions.Data` (today's `SqlRuleStore`) |
| Per-kind plug-in, implemented by each consumer | `IRevisionKind` (§7): `Validate`, `Canonicalize`, `Diff`, `Apply`, optional `Simulate` |
| Pipeline | `Enactor.EnactAsync(...)` (02 §1) |
| Unnumbered working copy | `RevisionDraft` (02 §4, ⚑RN18) |
| Event | `RevisionEnacted` (02 §8, ⚑RN23) |
| Rollback | `Revert`: old content enacted again as a new revision (02 §6, ⚑RN21) |
| Audit | `RevisionDiff`; entries through YFex.Audit (02 §7, ⚑RN22) |
| Device side | `IRevisionCache` (over `IKeyValueStore`), `RevisionSync`, in `YFex.Revisions.Sync` (03) |
| Permission suffix | `*.enact` (`rules.dynamic.enact`, `studio.screen.enact`; 02 §2, ⚑RN19) |

## 3. Stream key, areas, tenants and scope (⚑RN10)

`RevisionKey(Area, Kind, Code, Scope)` ([studio 09 §3](../studio/09-new-screens-delivery.md), as written before this design) leaves three things unsaid: what an area
is, where the tenant is, and what Scope means. Proposed:

- **Area** is the unit of numbering, of sync and of the event filter: one ordered log per (tenant, area). Its name is
  dotted and starts with the owning library: `rules.<ruleSet>` (today a rule set is the unit of `LoadAsync` and of
  `RulesetVersion.DataVersion`), `studio.screens`, `studio.overlays`, `studio.reactions`, `reports`, `datasets`.
- **Kind** names the plug-in inside an area (`table`, `parameters`, `override`, `rule`; `screen`; `definition`).
- **Code** is the artifact's stable code inside its kind (a table code, a screen key, a dataset key).
- **Scope** stays opaque ordinal text formatted by the kind: Rules stores its tier path (`RuleTierPaths.Format`: `code`,
  `tier:<v1>|<v2>`), Studio a `ScopeIdentity`. Tiers are app-declared fields (`[RuleTier]`, validation D37), not tenancy
  levels, so a typed scope would not fit Rules.
- **Tenant partition**: every revision also carries the owning tenant (core `TenancyPath` root of the scope chain;
  `TenancyPath.Root` for vendor-wide data). It is the store's partition key, the backup and restore unit (YFex.Backup), the
  pruning unit (02 §11) and a mandatory filter on every read: a cursor grants nothing ([change feeds 03 §1](../change-feeds/03-model.md)).

Today `RuleDataKey(RuleSet, Kind, Code, TierPath)` (`YFex.Rules/src/YFex.Rules/Hosting/RuleStore.cs:12`) maps onto it
one to one: `Area = "rules." + RuleSet`, `Kind = RuleDataKind` in lower case, the same `Code` and the formatted tier path.

## 4. Version numbering and positions (⚑RN11, ⚑RN3)

Today a rule-data version is **unique and increasing per rule set**, while the optimistic check compares the latest version
of one stream (`InMemoryRuleStore.AppendAsync`, `RuleStore.cs` lines 60–75). That one number does three jobs:

1. the guard: an append names `baseVersion`, the latest version of its stream it was based on;
2. the read position: devices ask for everything after the last version they hold (`GetRuleData(RuleSet, AfterVersion)`);
3. an identity: a decision records `DataVersion`, and "rule as applied" finds the record by it (`GetByVersionAsync`).

Proposed (⚑RN11): keep it. `Version` stays unique per (tenant, area), assigned under a per-(tenant, area) lock inside the
append transaction, so versions are also **commit-ordered**: no reader can see version 12 before version 11 commits. Then the
change-feed position is simply `ChangeCursor(storeEpoch, Version)` (⚑RN3, change feeds ⚑CF16): no second number, and
`DataVersion` lookups keep working after the extraction. The base version stays a plain `long` (a guard, not a position;
[change feeds 04 §6](../change-feeds/04-owners.md)).

The cost is that appends in one area of one tenant serialize. Enacting is a human-paced action (a few per minute at most),
so the lock is not a hot path; the spike in RN-P0 confirms the commit order on the four engines `SqlRuleStore` supports.

## 5. The revision header (⚑RN12)

```csharp
// (sketch) YFex.Revisions
public sealed record RevisionInfo(
    RevisionKey Key,
    TenancyPath Tenant,          // partition (§3)
    long Version,                // unique and commit-ordered per (tenant, area) (§4)
    long BaseVersion,            // the stream's version this one replaced (0 = first)
    DateOnly EffectiveFrom,      // in the scope's calendar (§8)
    Hash256 ContentHash,         // §6
    string Actor,                // YFex.Actors text form, never a display name
    DateTimeOffset EnactedAt,    // trusted time (YFex.Time)
    long? RevertOf,              // the version whose content this one re-enacts (02 §6)
    string? Note);

public sealed record Revision(RevisionInfo Info, ReadOnlyMemory<byte> Payload);
```

Against today's `RuleDataInfo(Key, Version, EffectiveFrom, PublishedBy, PublishedAt, Note)`: `PublishedBy` (a
`string?` subject) becomes the Actors text form (the actor kind is kept, so `reaction:{key}` and job actors read
correctly); `PublishedAt` becomes `EnactedAt` on trusted time; `Tenant`, `BaseVersion`, `ContentHash` and `RevertOf` are new.

## 6. Canonical form and content hash (⚑RN13, ⚑RN15)

- The **payload** is the kind's canonical bytes: `IRevisionKind.Canonicalize` gives equal bytes for equal content (stable
  ids assigned once, fixed key order, codec formatting), as `IRuleSetHost.Canonicalize` does today. Definitions are
  canonical JSON (rules: `RuleSpecJson` style; Studio: the IR with stable `NodeId`s; datasets: the Expressions JSON format).
- The **content hash** is SHA-256 (`Hash256`, YFex.Cryptography) over a domain-separated canonical envelope written with
  Cryptography's `CanonicalWriter` (`MessageDomain` "yfex.revisions.content"): tenant, area, kind, code, scope, effective
  date and the payload. Key fields that are value objects (`TenancyPath`) implement core `ICanonicalValue<T>` already.
- It serves: signing for devices and sites once per version (03 §3), the "unchanged content" check (⚑RN15), compile-cache
  keys of consumers (Studio's definition hash, datasets ⚑DT15), and evidence in audit entries.
- Never `StableHash64` here: it is not cryptographic (cryptography 01, defect C5).

## 7. Kinds: `IRevisionKind` (⚑RN7)

```csharp
// (sketch) YFex.Revisions
public interface IRevisionKind
{
    string Area { get; }                       // "rules.sales", "studio.screens", "datasets"
    string Kind { get; }                       // "table", "screen", "definition"
    Permission EnactPermission { get; }        // 02 §2
    ValidationResult Validate(in RevisionKey key, ReadOnlySpan<byte> payload);                 // check against today's catalog
    byte[] Canonicalize(in RevisionKey key, ReadOnlySpan<byte> payload);                       // §6
    RevisionDiff Diff(in RevisionKey key, ReadOnlySpan<byte> before, ReadOnlySpan<byte> after); // rows/nodes by stable id
    void Apply(Revision revision);                                                             // hot swap in this process
    ValueTask<SimulationReport>? SimulateAsync(in RevisionKey key, ReadOnlyMemory<byte> payload, CancellationToken ct) => null;
}
```

- `Validate` and `Diff` are what design sessions call for the enact dialog: the UI's design mode shows the change list and
  the violations from them, while headless edit checks stay in each owner's editor (`ScreenEditor.Apply`, report edits;
  YFex.UI ⚑UI258, studio-design-mode ⚑DZ46). The UI never names Revisions; the Studio or Reports designer view model does.
- `RevisionDiff` generalizes `RuleDataDiff` (rows by id, LIS-minimal moves, `YFex.Rules/src/YFex.Rules/Hosting/RuleDataDiff.cs`)
  to entries keyed by a stable id with a path; Studio's `ScreenDiff` (nodes by `NodeId`) is a kind's implementation.
- `Simulate` stays optional: Rules has `SimulationReport` over `ISituationSamples`; Studio calls it Preview.
- Kinds are registered per process (`AddYFexRevisions(r => r.Kind<RuleTableKind>()…)`); a generated registry replaces
  today's `RuleSetRegistry` lookup by name, without reflection.

## 8. Effective dating (⚑RN16)

`EffectiveFrom` stays a `DateOnly` (as `RuleDataInfo` today), read in the scope's calendar (core `CalendarContext`, time
⚑T18) against a trusted "now" (YFex.Time). A stream's revision in force on a day is its latest version whose
`EffectiveFrom` ≤ that day. Future-dated revisions sync to devices ahead of time, so a device switches at midnight
offline. Enacting with an earlier `EffectiveFrom` than the version in force does not rewrite the past: decisions already
taken keep the `DataVersion` they recorded.

## 9. Formats

- Stored payloads: the kind's canonical bytes (§6), JSON for definitions (diff, review, AI).
- Device cache: MemoryPack payloads with the signed form beside them (03 §1).
- Compiled plans are not persisted: they are recompiled per version, with an in-memory compile cache keyed by (content hash,
  catalog fingerprint, function catalog `Version`), like `DynamicRules`' cache (≈ 30 ms for 500 rules is not worth a second
  binary format).
- The store's wire records (headers, payloads, pages) are versioned formats: a change needs a new version tag and a golden
  test (infrastructure rules, Stored and wire formats).
