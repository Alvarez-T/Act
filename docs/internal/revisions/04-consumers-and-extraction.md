# 04 — Consumers, packages, extraction from Rules.Admin, phases

## 1. Requests from other designs (⚑RN1–RN8)

Before this design, Revisions lived only as [studio 09 §3](../studio/09-new-screens-delivery.md) and its subsection 3.1, and its open questions sat in the designs that
need it. Each becomes a row here; the original rows keep their state until the user answers (⚑RN8).

| Origin | Asks | Row here |
|---|---|---|
| studio ⚑C25 | when to extract `YFex.Revisions` from Rules.Admin | ⚑RN1 |
| studio ⚑C26 | how revisions reach devices and sites | ⚑RN2 (03 §4) |
| change-feeds ⚑CF16, studio ⚑C56 | read "revisions after" as `ChangePage<Revision>` with a store epoch; cursor in `ICursorStore` | ⚑RN3 (01 §4, 03 §2) |
| change-feeds ⚑CF17 | Rules.Admin's `GetRuleData(AfterVersion)` and `RuleSetSync` migrate once, at the extraction | ⚑RN4 (§4) |
| documents ⚑RP23 | report definitions as a revision kind | ⚑RN5 (§5) |
| datasets ⚑DT7 | user- or AI-created dataset definitions as a revision kind | ⚑RN6 (§5) |
| YFex.UI ⚑UI258, studio-design-mode ⚑DZ46 | diff and checks for the enact dialog through `IRevisionKind` | ⚑RN7 (01 §7) |

⚑C4 (name, verb Enact) and ⚑C5 (Rules.Admin rename) are decided in studio and hold here as written (§3).

## 2. Packages and layers (⚑RN9)

Rules.Admin lives in the **YFex.Messaging** repository (`YFex.Messaging/src/YFex.Rules.Admin`), Rules.Data and
Rules.Dynamic in YFex.Rules; YFex.Rules does not reference Messaging. Revisions must not create a repository cycle
(00-start-here §2): if Rules.Admin (Messaging repository) references Revisions, the Revisions repository may not reference
Messaging. Proposed:

| Package | Repository | References | Holds |
|---|---|---|---|
| `YFex.Revisions` | YFex.Revisions | core, Validation, Authorization.Public, Cryptography | model (01), `IRevisionStore`, `InMemoryRevisionStore`, `IRevisionKind`, `Enactor`, `Revert`, `RevisionDiff`, drafts contract, signer/verifier hooks, store contract test suite |
| `YFex.Revisions.Data` | YFex.Revisions | `YFex.Revisions`, YFex.Data | `SqlRevisionStore`, `SqlRevisionDraftStore` (four dialects, `[DataTable]` rows as `SqlRuleStore`) |
| `YFex.Revisions.Cqrs` | YFex.Messaging | `YFex.Revisions`, Cqrs, Messaging.Rpc | commands `Enact`, `Revert`, `SaveDraft`, `SubmitDraft`; queries (history, payload, changes, read after a cursor); `RevisionEnacted`; handlers |
| `YFex.Revisions.Sync` | YFex.Messaging | `YFex.Revisions.Cqrs`, Persistence | `IRevisionCache`, `KeyValueRevisionCache`, `RevisionSync` |

Layers ([studio 02 §4](../studio/02-new-screens.md) as it stands): `YFex.Revisions` at L1, `.Data` at L1.5, `.Cqrs` at L2, `.Sync` at L3, Rules.Admin at
L3 above them.

## 3. Extraction from Rules.Admin and the rename (⚑C5, ⚑RN34)

Done in one change (hard replace, all in-repo), decided by studio ⚑C5:

| Today | After |
|---|---|
| `RuleAdmin.Commands.PublishTable / PublishParameters / PublishRule` (and `SetRuleOverride`) | `EnactTable / EnactParameters / EnactRule` (`SetRuleOverride` keeps its name; it is an enact of the override kind) |
| `RulePublisher` | rule kinds plugged into `Enactor` |
| `RulesetPublished` | `RevisionEnacted` filtered by area `rules.<ruleSet>` (02 §8) |
| permission `rules.dynamic.publish`, per-table `….publish` | `rules.dynamic.enact`, `….enact` |
| `RuleAdminOptions.RulePublishPermission` (and `ParameterPublishPermission`, `TablePublishPermission`) | `RuleEnactPermission` (and `ParameterEnactPermission`, `TableEnactPermission`) |
| `IRuleStore` / `InMemoryRuleStore` / `SqlRuleStore` (`yfex_rule_data`) | `IRevisionStore` / `InMemoryRevisionStore` / `SqlRevisionStore` (`yfex_revisions`) |
| `IRuleAuditSink`, `RulePublishAudit` | YFex.Audit entries (02 §7) |
| `IRuleDataSigner`, `IRuleDataVerifier`, `ISignedRuleDataCache` | `IRevisionSigner`, `IRevisionVerifier`, the signed cache (03 §3) |
| `KeyValueRuleDataCache`, `RuleSetSync` | `KeyValueRevisionCache`, `RevisionSync` (03 §1, §2) |
| `GetRuleData(RuleSet, AfterVersion)`, `GetSignedRuleData` | the read after a cursor (03 §2) |
| validation docs 05, 09, 13 | wording updated to Enact |

What stays with Rules: tier guards (as the scope guard's Rules implementation), approvals of decisions
(`ApproveDecision`), rule-definition queries (`GetRuleDefinition`, `DescribeAppliedRule`), `Simulate` over
`ISituationSamples`. Where the rule **kinds** live is ⚑RN34: proposed `YFex.Rules.Revisions` in the YFex.Rules repository
(→ Rules, Revisions), so a Rules.Dynamic host can apply rule revisions without Cqrs; Rules.Admin keeps the commands.

Acceptance: every test of Rules.Admin, Rules.Data (its contract suite now against `IRevisionStore`), Rules.Dynamic and
Offline.Rules green after the rename; the offline-restart and missed-versions sync tests unchanged in behaviour.

## 4. Migration of Rules.Admin data (⚑RN4, ⚑RN33)

- Rules move once: `GetRuleData(AfterVersion)` and `RuleSetSync` stay as they are until RN-P3, which moves them straight to
  the cursor read (change feeds ⚑CF17, here ⚑RN4).
- Server data: a one-shot copy script `yfex_rule_data` → `yfex_revisions`, keeping each version number (area
  `rules.<ruleSet>`), so `DataVersion` recorded in decisions still finds its revision. The tenant comes from a script
  parameter per database. Content hashes are computed during the copy; versions are re-signed once.
- The new store gets a new epoch, so devices answer `Reset`, drop `yfex.rules/…` and refetch (03 §1).
- No compatibility layer: rule data is days old ([studio 09 §3.1](../studio/09-new-screens-delivery.md) as it stood).

## 5. Consumer kinds

| Consumer | Area / kind | Validate | Diff | Apply | Built in |
|---|---|---|---|---|---|
| Rules (tables, parameters, overrides, dynamic rules) | `rules.<set>` / `table`, `parameters`, `override`, `rule` | today's per-command checks | `RuleDataDiff` | `IRuleSetHost.Apply` | RN-P3 |
| Studio screens, overlays, reactions | `studio.screens`, `studio.overlays`, `studio.reactions` | plan compile against the catalog | `ScreenDiff` by `NodeId` | scoped resolution, router index | studio C-P1 (reactions), later Studio phases |
| Reports (⚑RN5, documents ⚑RP23) | `reports` / `definition` | fields exist, expressions bind, totals valid ([documents 03 §9](../documents/03-reports.md)) | sections and fields by stable id | the report registry per scope | documents RP-P4 |
| Datasets (⚑RN6, datasets ⚑DT7) | `datasets` / `definition` | sources exist and are open to `UserBuilt`, expressions bind | steps by stable id | the dataset registry per scope | a datasets phase not yet planned |
| Design mode (⚑RN7) | — | calls the kind's `Validate` | calls the kind's `Diff` | — | studio-design-mode, through Studio's designer |

Code-defined artifacts (a `[Dataset]` in C#, a developer report, a rule set compiled from code) are not revisions: a
revision is what someone changed at run time. Overlays and copies of a code-defined artifact are.

## 6. Placements considered

- **EventSourcing** (⚑RN17): a revision stream looks like an event stream with an expected version, but a revision is a whole
  immutable snapshot read by key and by area, numbered per area for `DataVersion`; storing it as events would add replay for
  nothing. Proposed: own store.
- **Runtime message texts** (⚑RN37): Data.Localization's message-text log ([change feeds 01 §1](../change-feeds/01-survey.md), S5) is also "edited at run
  time, numbered, synced to devices". Texts are high-volume rows edited one by one, without checks, enact or approvals.
  Proposed: they stay in Localization and adopt the change cursor only.
- **Export and import** (⚑RN35): moving definitions between installations or environments (staging → production, one
  tenant to another) as a file of canonical revisions with their hashes, imported through the same pipeline (checked
  against the target's catalog). Fits YFex.Interchange's JSON syntax later.
- **Personal data** (⚑RN36): definitions hold no personal data; a kind refuses classified fields in a payload, and the
  actor is kept as an Actors subject, resolved to a name at read time.

## 7. Phases

- RN-P0 settles the decisions and spikes the per-(tenant, area) numbering under concurrent appends on the four engines
  (01 §4).
- RN-P1 and RN-P2 build the library and its SQL store; RN-P3 moves Rules.Admin onto it (the first consumer), which is what
  studio ⚑C25 times (⚑RN1). Studio's C-P0 lists "`YFex.Revisions` extraction"; under ⚑RN1 that work is RN-P3.
- RN-P4 replaces `RuleSetSync` with `RevisionSync` on the change cursor (change feeds CF-P7 names it as an adopter).
- RN-P5 to RN-P8 add drafts and approvals, retention, sites, and export/import; consumers build their kinds in their own
  designs' phases (§5).
