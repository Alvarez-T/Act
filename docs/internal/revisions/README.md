# YFex.Revisions — Design

> Status: proposed 2026-12-07 · prefix ⚑RN1–RN37 · open 37 · next user
> Kind: infrastructure library · Repos: YFex.Revisions · Origin: 2026-12-07, the user asked for an own design while reviewing Datasets ⚑DT7

## Now

- waiting on user: ⚑RN8–RN37
- blocked: RN-P1 by ⚑RN9
- blocked: RN-P2 by ⚑RN3
- blocked: RN-P3 by ⚑RN1
- blocked: RN-P4 by ⚑RN28
- blocked: RN-P5 by ⚑RN18
- blocked: RN-P6 by ⚑RN25
- blocked: RN-P7 by ⚑RN2
- blocked: RN-P8 by ⚑RN35
- incoming: ⚑RN1 ← ⚑C25, ⚑RN2 ← ⚑C26, ⚑RN3 ← ⚑CF16, ⚑C56, ⚑RN4 ← ⚑CF17, ⚑RN5 ← ⚑RP23, ⚑RN6 ← ⚑DT7, ⚑RN7 ← ⚑UI258, ⚑DZ46

## Goal

The lifecycle every run-time change of configuration goes through: draft → check → enact → audit → revert → device sync.
Immutable numbered revisions per stream, kept per tenant and area; each artifact (rule data, Studio screens, overlays and
reactions, user reports, user-built datasets) plugs in as a kind that validates, canonicalizes, diffs and applies its own
content. Extracted from Rules.Admin, which built and tested this road for rule data (studio ⚑C4, ⚑C5), so every consumer
gets the same enact, audit, revert and offline sync instead of a private version store (01 §1).
Not: a document or event store (EventSourcing, ⚑RN17), the change feed (core `YFex.Changes`, used by ⚑RN3), approvals of
business operations (YFex.Rules), or the editors (each consumer's designer).

## Files

| File | Answers |
|---|---|
| [01-model.md](01-model.md) | what it is, vocabulary, stream key and tenant, version numbering and positions, header, canonical form and hash, `IRevisionKind`, effective dating, formats |
| [02-enact.md](02-enact.md) | the enact pipeline, permissions and scope guard, concurrency, drafts, approvals, revert, audit, events, outcome, AI, retention and restore |
| [03-devices-and-sites.md](03-devices-and-sites.md) | device cache, `RevisionSync` over the change cursor, signing, sites over Installations, offline, several central nodes |
| [04-consumers-and-extraction.md](04-consumers-and-extraction.md) | requests from other designs, packages and repositories, extraction and rename of Rules.Admin, data migration, consumer kinds, placements considered, phase notes |
| [decisions.md](decisions.md) | every ⚑RN decision |
| [log.md](log.md) | how the design came about; what was built, when, commits, tests |

## Phases

Notes in 04 §7.

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| RN-P0 | planned | — | decisions; spike: per-(tenant, area) numbering under concurrent appends on the four engines `SqlRuleStore` supports | spike notes in this folder; 01 §4 confirmed or corrected per engine |
| RN-P1 | blocked 2026-12-07 by ⚑RN9 | RN-P0, ⚑RN9, ⚑RN10, ⚑RN11, ⚑RN12, ⚑RN13, ⚑RN14, ⚑RN15, ⚑RN16, ⚑RN19, ⚑RN21, ⚑RN22, ⚑RN24 | `YFex.Revisions`: model, `IRevisionStore`, `InMemoryRevisionStore`, `IRevisionKind`, `Enactor`, `Revert`, `RevisionDiff`, content hash, Audit entries, store contract test suite | contract suite green on the in-memory store; a sample kind enacts, conflicts, reverts and is refused when unchanged; AOT smoke with zero IL warnings |
| RN-P2 | blocked 2026-12-07 by ⚑RN3 | RN-P1, ⚑RN3, ⚑RN17, [CF-P1](../change-feeds/README.md) | `YFex.Revisions.Data`: `SqlRevisionStore` with epoch and the read after a cursor, four dialects | the contract suite green on four engines; a restored store answers `Reset` |
| RN-P3 | blocked 2026-12-07 by ⚑RN1 | RN-P2, ⚑RN1, ⚑RN4, ⚑RN23, ⚑RN33 | `YFex.Revisions.Cqrs`; Rules.Admin on `Enactor` with the ⚑C5 rename; rule kinds; copy script; `RevisionEnacted` through the outbox | every Rules.Admin, Rules.Data, Rules.Dynamic and Offline.Rules test green after the rename; a copied store serves the old `DataVersion`s |
| RN-P4 | blocked 2026-12-07 by ⚑RN28 | RN-P3, ⚑RN28, ⚑RN31, ⚑RN32, [CF-P2](../change-feeds/README.md), [CF-P3](../change-feeds/README.md) | `YFex.Revisions.Sync`: `IRevisionCache`, `RevisionSync` on the cursor in `ICursorStore`, retries | the offline-restart and missed-versions tests pass unchanged; a device resumes from its stored cursor; a restored store makes it re-read |
| RN-P5 | blocked 2026-12-07 by ⚑RN18 | RN-P1, ⚑RN18, ⚑RN20, ⚑RN27, ⚑RN30 | drafts (`IRevisionDraftStore`), submit and approve, AI draft capabilities | a draft based on v3 reports the conflict after v4; an enact that needs approval waits as `submitted` and an approver enacts it; an AI tool cannot enact |
| RN-P6 | blocked 2026-12-07 by ⚑RN25 | RN-P2, ⚑RN25, ⚑RN26 | retention policy, pruning and draft-expiry job, restore epoch | a pruned version keeps header and hash; versions in force and recorded `DataVersion`s within retention keep payloads |
| RN-P7 | blocked 2026-12-07 by ⚑RN2 | RN-P4, ⚑RN2 | `IRevisionSigner` / `IRevisionVerifier`; sites receive signed revisions over Installations | a site applies a screen revision while central is down; a tampered or rolled-back version is refused on site and device |
| RN-P8 | blocked 2026-12-07 by ⚑RN35 | RN-P1, ⚑RN35 | export and import of revisions between installations | an exported screen imports into staging through the enact pipeline; a field missing in the target is refused |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used | `Hash256`, `ICanonicalValue<T>` keys, `TenancyPath`, `ChangeCursor` / `ChangePage<T>` (change feeds), Diagnostics probes | ⚑RN3, ⚑RN10, ⚑RN13 |
| YFex.Changes (change feeds) | used | the read after a cursor, `Reset`, device cursors | ⚑RN3, ⚑RN4 |
| YFex.Persistence | used | device cache over `IKeyValueStore`; device cursors in `ICursorStore`; offline drafts | ⚑RN3, ⚑RN28, ⚑RN30 |
| YFex.Data | used | `SqlRevisionStore` and drafts, four dialects; rule-data copy script | ⚑RN9, ⚑RN33 |
| YFex.Backup | used | revisions are tenant data in backup sets; restore gives a new epoch | ⚑RN26 |
| YFex.Tenancy | used | tenant partition; scope chain for the scope guard | ⚑RN10, ⚑RN19 |
| YFex.Validation | used | `Validate` answers `ValidationResult` / `ViolationList`; commands are `[Validatable]` | ⚑RN7 |
| YFex.Rules (+ Rules.Dynamic, Rules.Admin) | used | first consumer; rule kinds; `NeedsApproval` verdicts for approvals of an enact | ⚑RN20, ⚑RN33, ⚑RN34 |
| YFex.Cqrs | used | admin commands and queries, `IDecisionBound` enact, `IChangesQuery<Revision>` | ⚑RN9, ⚑RN20 |
| YFex.Messaging | used | `RevisionEnacted` through the outbox; RPC for device reads; hosts `.Cqrs` and `.Sync` | ⚑RN9, ⚑RN23 |
| YFex.Authorization | used | typed `*.enact` and view permissions, scope guard, approval tokens | ⚑RN19, ⚑RN20 |
| YFex.Actors | used | the revision's actor in the Actors text form; AI and reaction actors | ⚑RN12, ⚑RN27 |
| YFex.Audit | used | every enact, revert and rejected attempt with the diff | ⚑RN22 |
| YFex.Cryptography | used | SHA-256 content hash over `CanonicalWriter` with a message domain | ⚑RN13 |
| YFex.Time | used | `EnactedAt` and "now" on trusted time; scope calendar for `EffectiveFrom` | ⚑RN12, ⚑RN16 |
| YFex.Offline | used | signed revisions and floors on devices and sites (today signed rule data) | ⚑RN29, ⚑RN30 |
| YFex.Installations | used | signed bundles to sites | ⚑RN2 |
| YFex.Jobs | used | pruning and draft-expiry job per (tenant, area) | ⚑RN25 |
| YFex.Resilience | used | backoff for failed device fetches | ⚑RN32 |
| YFex.Cluster | not used | numbering is serialized by the store; nodes catch up through the cursor | ⚑RN31 |
| YFex.Capabilities | used | AI tools for drafts, checks and submit; never enact | ⚑RN27 |
| YFex.Localization | used | typed keys for rejection codes; runtime message texts stay there | ⚑RN24, ⚑RN37 |
| YFex.Privacy | used | kinds refuse classified fields in payloads | ⚑RN36 |
| YFex.Studio | used | second consumer: screens, overlays, reactions; designer calls `Validate` and `Diff` | ⚑RN1, ⚑RN7 |
| YFex.Reports | used | report definitions as a kind | ⚑RN5 |
| YFex.Datasets | used | user- and AI-built dataset definitions as a kind | ⚑RN6 |
| YFex.UI | used | the design-mode bar's *Save draft* and *Enact* show the kind's diff and checks through Studio | ⚑RN7 |
| YFex.Interchange | fits later | export and import files of revisions | ⚑RN35 |
| YFex.EventSourcing | not used | revisions are snapshots, not events | ⚑RN17 |
| unions (core) | not used | the outcome is a cold path: a C# `union` declaration | ⚑RN24 |
| YFex.Orchestration | not used | an approval is a draft state and a token, not a durable process | ⚑RN20 |
| YFex.Notifications | not used | `RevisionEnacted` is enough; apps or Studio reactions send messages | — |
| YFex.Expressions, YFex.Filters, filter value types | not used | kinds use them for their content; history queries take fixed parameters | — |
| YFex.CustomLogic | not used | code-level variants per scope, not data | — |
| YFex.Logging | not used | diagnostics probes through core only, as every library | — |
| YFex.Documents, YFex.Barcodes, YFex.Xml, YFex.Files, YFex.Web | not used | no document, file or outbound call in the lifecycle | — |
| YFex.State, YFex.Mvvm, YFex.NavigatR | not used | designers use them; Revisions has no UI state | — |
| YFex.Authentication, YFex.Licensing, YFex.Search | not used | identity through Authorization and Actors; licensing of customization is Studio's (⚑C28); finding definitions is each consumer's catalog | — |
| core YFex.Hierarchies, core YFex.Geography | not used | scopes come from Tenancy or the kind; no spatial data | — |
| YFex.Profiling, YFex.System, YFex.Security, YFex.Devices, YFex.Networking, YFex.Automation | not used | no telemetry, device or network concern | — |
| YFex.Hosting, YFex.Provisioning, YFex.Installer | not used | hosted pieces register through `Add…`; no deployment concern | — |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑RN29 | YFex.Offline | — | implement `IRevisionSigner` / `IRevisionVerifier` for every area (bundle kind `revisions.<area>`), replacing `RuleDataBundleSigner` / `RuleDataBundleVerifier` | yes (Offline.Rules' rule-data hooks replaced) | RN-P7 |
| ⚑RN34 | YFex.Rules | — | new package `YFex.Rules.Revisions` with the rule kinds | no (new package) | RN-P3 |
