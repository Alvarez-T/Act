# 02 — Enact: pipeline, rights, drafts, approvals, revert, audit, retention

## 1. The enact pipeline

`Enactor.EnactAsync` is today's `RulePublisher.PublishAsync`
(`YFex.Messaging/src/YFex.Rules.Admin/RuleAdminHandlers.cs:87`) made kind-neutral:

| Step | Today (`RulePublisher`) | Revisions |
|---|---|---|
| authorize | message gate checks the permission (`RuleAdminRequirements`); in the pipeline only "authenticated" and `IRuleTierGuard.CanPublishAt` | the same split: the Cqrs gate checks the kind's `EnactPermission`; the pipeline runs the scope guard (§2) |
| validate | `validate(host, tierPath)` delegate per command | `IRevisionKind.Validate` (01 §7) |
| canonicalize | `host.Canonicalize(kind, code, payload)` | `IRevisionKind.Canonicalize`, then the content hash (01 §6); unchanged content is refused (⚑RN15) |
| append | `IRuleStore.AppendAsync(key, baseVersion, …)`; conflict → `Conflict` | `IRevisionStore.AppendAsync` (§3) |
| audit | `IRuleAuditSink.OnPublishedAsync` with `RuleDataDiff`; `OnRejectedAsync` for rejections | `IAuditTrail` entries (§7) |
| sign | `IRuleDataSigner.SignAsync` once per version | `IRevisionSigner` once per version (03 §3) |
| apply | `host.Apply(record)` | `IRevisionKind.Apply` on this process; other processes on the event (03 §6) |
| notify | `IEventBus.PublishAsync(RulesetPublished)` after apply | `RevisionEnacted` through the outbox (§8) |

The outcome is a value, not an exception (§9).

## 2. Permissions and scope guard (⚑RN19)

- Each kind declares its typed, catalog-checked enact permission ([authorization-consolidation 04 §2.5](../authorization-consolidation/04-gates-messages-routes-capabilities.md)):
  `rules.dynamic.enact`, a table's own `….enact`, `studio.screen.enact`, `reports.definition.enact`,
  `datasets.definition.enact`. A view permission per kind reads history and payloads.
- **Revert is an enact**: same permission, same checks (§6). No separate revert permission.
- Drafting needs no enact permission; submitting a draft for approval needs the kind's draft permission (§4, §5).
- The **scope guard** (`IRevisionScopeGuard.CanEnactAt(user, key)`) generalizes `IRuleTierGuard`: the actor must belong to
  the scope the key names (the app's membership model, or YFex.Tenancy's scope chain when the scope is a tenancy scope).
  Without one, the permission alone decides, as today.

## 3. Concurrency (⚑RN14)

- Optimistic per stream: an append names the version its content was based on (`BaseVersion`, 0 for a new stream); a
  different latest version answers `Conflict` with both numbers, as `RuleStoreConflictException` does today.
- Revisions does not merge. The editor reloads, shows what changed since its base (the kind's `Diff` between the base and
  the latest), and the person re-applies or discards. A kind may later offer a rebase for its own content.
- Drafts record their base version, so the conflict is visible before enacting ("someone enacted v14 since your draft").

## 4. Drafts (⚑RN18)

Studio's bar has *Save draft* and *Enact* (studio-design-mode 00 overview); report and dataset designers need the same.
Proposed:

- A `RevisionDraft` is **not** a revision: no version, not synced, not in force, not in the change feed. It holds the key,
  the base version, the payload as edited (not yet canonical), the author, the last check result and a state
  (`editing`, `submitted`, `withdrawn`).
- Stored by `IRevisionDraftStore` next to the revision store (same SQL package, table `yfex_revision_drafts`), one draft per
  (key, author) by default; a kind may allow several named drafts.
- Enacting a draft runs the full pipeline; on success the draft is removed. Drafts older than the area's draft retention
  (default 90 days) are pruned with revisions (§11).
- Editing offline on a device keeps drafts in the device's Persistence store and submits them when online (03 §5).

## 5. Approvals (⚑RN20)

Rules.Admin's `ApproveDecision` approves a business operation's decision; it is unrelated to enacting and stays in
Rules.Admin ([studio 09 §3.1](../studio/09-new-screens-delivery.md) as it stood). Enacting itself may need a second person:

- The kind (or the app per area) answers whether an enact needs approval through a Rules verdict (`NeedsApproval`) on the
  `Enact` command, which is a Cqrs `IDecisionBound` command; approval tokens come from YFex.Authorization, as for any
  decision-bound command.
- Without a token the draft moves to `submitted`; an approver with the kind's enact permission enacts it (the approver is
  the revision's actor, the author is recorded in the note and the audit entry).
- No workflow engine: an approval is a draft state and a token, not a durable process (YFex.Orchestration not needed).

## 6. Revert (⚑RN21)

- `Revert(key, version)` enacts the content of `version` again as a new revision with `RevertOf = version`; the stream's
  history stays append-only and devices sync it like any other version.
- The old content is **checked again** against today's catalog: a screen that names a field removed since, or a rule
  table whose columns changed, is refused with the kind's violations instead of breaking at run time.
- A pointer move ("make v7 current") is not offered: it would make the log mutable and devices could not tell what changed.

## 7. Audit (⚑RN22)

- Every enact, revert and rejected attempt (scope guard, invalid, conflict, unchanged, approval missing) becomes one
  YFex.Audit entry through `IAuditTrail` (YFex.Audit.Public; `NullAuditTrail` when Audit is not installed): targets = the
  key and version, actor = the revision's actor, outcome and code, and the `RevisionDiff` written as change rows.
- Callers without the permission never reach the pipeline and are reported by the gate as
  `AuthorizationEvents.Denied`, as today.
- The diff is also kept queryable beside the revision ("what changed in v14", `GetDataChanges` today), so history screens
  do not need the audit store.
- `IRuleAuditSink` and `RulePublishAudit` go away with the extraction.

## 8. Events (⚑RN23)

- One event: `RevisionEnacted(Tenant, Area, Kind, Code, Scope, Version, EffectiveFrom, ContentHash)`, raised through the
  Messaging outbox in the append's transaction, so a crash after the append still announces it.
- Subscribers filter by area; `RulesetPublished` becomes `RevisionEnacted` as studio ⚑C5 decided, with no rules-specific
  event beside it.
- Devices and other central nodes treat the event as a hint only: they read after their cursor (03 §2), so a lost or
  duplicated event changes nothing.

## 9. The outcome (⚑RN24)

```csharp
// (sketch) YFex.Revisions — a cold path, so a C# union declaration
public partial union EnactOutcome(Enacted, Rejected);
public sealed record Enacted(RevisionInfo Info, RevisionDiff Diff);
public sealed record Rejected(RevisionRejection Reason, ViolationList Violations, long? ActualVersion);
public enum RevisionRejection : byte { Invalid = 1, Conflict = 2, Unchanged = 3, ScopeDenied = 4, NeedsApproval = 5 }
```

The Cqrs handlers map `Rejected` to `Error` (`Conflict`, `Validation`, `Forbidden`); rejection codes
(`revisions.conflict`, `revisions.unchanged`…) are typed Localization keys with built-in messages.

## 10. AI (⚑RN27)

Datasets ⚑DT7 and Studio's AI phase let an AI create definitions. Proposed: AI tools (through YFex.Capabilities) may create
and edit drafts, run `Validate`, `Diff` and `Simulate`, and submit a draft; **enacting is never an AI capability**. A person
with the enact permission enacts or approves; the audit entry names both the AI actor (author) and the person.

## 11. Retention, pruning and restore (⚑RN25, ⚑RN26)

- **Server**: revisions are kept by default: they are the evidence behind recorded decisions (`DataVersion`) and audit
  entries. An area may set a retention policy: payloads of versions that are neither in force nor among the last *N* of
  their stream, and older than both the audit and the backup retention, are pruned to their header and content hash.
  A pruned version answers "pruned" to `GetByVersion`; it still verifies against audit evidence.
- **Devices** keep the last *K* versions per stream (today `keepVersions = 16`) and every future-dated one (03 §1).
- Pruning and draft expiry run as a YFex.Jobs job per (tenant, area).
- **Restore**: a store restored from a backup gets a new epoch, so every device cursor answers `Reset` and re-reads the
  area ([change feeds 03 §3](../change-feeds/03-model.md)). Erasure replay after restore (YFex.Backup) does not touch revisions, which hold no personal
  data (⚑RN36).
