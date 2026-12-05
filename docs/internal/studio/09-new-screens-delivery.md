# 09 — New screens: rendering, security, revisions, AI, compiled tier, roadmap, gaps, risks

Sections 9–17 of [02](02-new-screens.md), moved here on 2026-12-04 to keep 02 under the size limit; 02 keeps a pointer for
each old number (the old section 9 is §1 here, … the old section 17 is §9).

## 1. Rendering — cross-framework

Unchanged: semantic layout tree, YFex.UI tokens, widget kinds + `IWidgetFactory`, renderer-driven
slot binding. New:

- **`RuntimeScreen` implements `IValidationSource`** (constraints = contract ⊕ screen checks ⊕ live
  decision; visible violations; status; `Touch`). The renderer adapters reuse the **constraint
  projection** that validation/08 defines for YFex.Avalonia (attached properties, error presenter).
  So a composed screen and a hand-written VM get identical validation UX, and the adapter writes no
  validation code.
- Built-in widgets gain `DecisionPanel`/`RuleBreakdown` and `ApprovalPrompt`.
- **Shared prerequisite:** the reusable **table/grid design** in YFex.UI. Rules Phase 5 (Avalonia
  table editor) is blocked on it, and Studio's `Grid` widget and the designer's Rules panel need
  it too. Build it once, before Studio P2.

---

## 2. Security — auth, tenancy, policies

Rev 1's table stands (palette filtered by auth; enact-time audience checks; load-time
`Audience`; server CQRS auth + `YFex.Data` RLS authoritative; total expressions; signed Tier-2
artifacts). Additions:

- **Server pipeline is now complete.** Commands dispatched from composed screens pass stage 1
  (shape validation), 2 (auth), 3–4 (rules) like any other caller, so a malicious or broken screen
  can't skip contract validation or business rules.
- **Identity over RPC:** the `CallContext` (D29) carries `IAuthContext` + `ScopeIdentity`
  implicitly, so Studio server handlers (enact, extension store) need no identity parameters.
- **Rule authoring permissions** reuse Rules.Admin's (`rules.dynamic.enact`, per-table enact
  permissions after C5, `IRuleTierGuard`), and **guardrails/caps** (`DynamicRulePolicy` max percent/amount,
  sealed rules) still bound what an end user can author through Studio.
- **Two kinds of scope, kept distinct on purpose:**
  - *Screen audience/override* is **ambient**: Tenancy `ScopeIdentity` resolved most-specific-first
    (user → company → tenant → global) via `ScopeChain`.
  - *Rule data* is **situation-driven**: `RuleTierPath` from app-declared `[RuleTier]` fields (D37).
    A screen enacted for tenant T only *references* rule sets. The rule data in force is chosen by
    the situation's tier path, not by the screen.
  The designer shows both explicitly ("screen visible to: Store 12" vs "rule enacted at:
  Store 12").

---

## 3. Persistence, revisions & distribution

Whenever end users change configuration at runtime, a safe path from "edited" to "in force
everywhere" is needed: draft → validate → immutable numbered revision → in force (from a date, at a
scope) → on every device (offline cache + catch-up) → audited → revertible. Rules.Admin has already
built and tested this for rule data, and Studio screens need exactly the same lifecycle:

| Concern | Rules.Admin (implemented today) | Studio |
|---|---|---|
| Versioned immutable store, optimistic concurrency per stream | `IRuleStore` (`RuleDataKey(Set, Kind, Code, TierPath)`), `InMemoryRuleStore`, `SqlRuleStore` (YFex.Data, 4 dialects) | stream `(ScreenKey, Scope)` |
| Pipeline | `RulePublisher`: authorize → validate → canonicalize → append → apply → notify | same; validate = plan compile against the catalog |
| Canonical form | `Canonicalize` (stable ids, key order) | canonical JSON of the IR (stable `NodeId`s) |
| Audit | `RuleDataDiff` (rows by id, LIS-minimal moves), `IRuleAuditSink` | `ScreenDiff` (nodes by `NodeId`) |
| What-if | `Simulate` over `ISituationSamples` → `SimulationReport` | **Preview**: run the plan over sample records |
| Device cache + incremental sync | `KeyValueRuleDataCache` (`IKeyValueStore`, MemoryPack), `RuleSetSync` (cache first → fetch after last version → apply; on event/reconnect) | same |
| Effective dating | `EffectiveFrom` | `EffectiveFrom` (schedule a screen change) |

### 3.1 `YFex.Revisions` (C4, C5)

**When:** extracted from Rules.Admin when Studio reaches **P3**. Rules.Admin becomes its first
consumer and Studio its second. Until then, Studio P0–P2 uses a file store whose contracts copy
these shapes, so the merge is mechanical.

**Vocabulary** ("publish" avoided: it clashes with `dotnet publish` and `IDispatcher.PublishAsync`):

| Concept | Name |
|---|---|
| Immutable numbered version of an artifact | `Revision` (`Version`, `Key`, `EffectiveFrom`, `Payload`, `Actor`, `Note`, `EnactedAt`) |
| Stream key (scope is opaque text: Rules stores its tier path, Studio a `ScopeIdentity`) | `RevisionKey(Area, Kind, Code, Scope)` |
| Store (append with base version, load after N, get by version) | `IRevisionStore`, `InMemoryRevisionStore`; SQL in `YFex.Revisions.Data` (today's `SqlRuleStore`) |
| Per-kind plug-in implemented by each library | `IRevisionKind`: `Validate`, `Canonicalize`, `Diff`, `Apply` (hot swap), optional `Simulate` |
| Pipeline: authorize → validate → canonicalize → append → apply → notify | `Enactor.EnactAsync(...)` |
| Event | `RevisionEnacted` |
| Rollback (old content enacted again as a new revision) | `Revert` |
| Audit | `RevisionDiff`, `IRevisionAuditSink` (enacted + rejected attempts) |
| Device side | `IRevisionCache` (over `IKeyValueStore`), `RevisionSync`, in `YFex.Revisions.Sync` |
| Permission suffix | `*.enact` (`rules.dynamic.enact`, `studio.screen.enact`) |

**What stays in each library:** Rules.Admin keeps the rule kinds (tables, parameters, overrides,
dynamic rules), tier guards, approvals (`ApproveDecision` — unrelated to enacting) and
rule-definition queries. Studio.Store keeps the screen kind, plan-compile validation and preview.

**Rules.Admin rename (C5)**, done in the same change (hard replace, all in-repo):

| Today | After |
|---|---|
| `RuleAdmin.Commands.PublishTable / PublishParameters / PublishRule` | `EnactTable / EnactParameters / EnactRule` |
| `RulePublisher` | rule kinds plugged into `Enactor` |
| `RulesetPublished` | `RevisionEnacted` (filtered by area `rules`), or `RulesetEnacted` if a rules-specific event is kept |
| permission `rules.dynamic.publish`, per-table `….publish` | `rules.dynamic.enact`, `….enact` |
| `RuleAdminOptions.RulePublishPermission` | `RuleEnactPermission` |
| `IRuleStore` / `InMemoryRuleStore` / `SqlRuleStore` (`yfex_rule_data`) | `IRevisionStore` / `InMemoryRevisionStore` / `SqlRevisionStore` (`yfex_revisions`). Rules data is days old; provide a one-shot copy script rather than a compatibility layer |
| `KeyValueRuleDataCache`, `RuleSetSync` | `IRevisionCache` impl, `RevisionSync` (device keys `yfex.rev/{area}/{…}`; old `yfex.rules/…` keys dropped and refetched) |
| validation docs 05/09/13 | wording updated to Enact |

Acceptance for the extraction: all Rules.Admin (22), Rules.Data (15, contract suite now against
`IRevisionStore`) and Rules.Dynamic tests green after the rename; the offline-restart and
missed-versions sync tests unchanged in behavior.

**Formats.** The IR is stored as canonical JSON (diff/review/AI, same style as `RuleSpecJson`), and
the device cache holds MemoryPack payloads. Plans aren't persisted; they're recompiled per version
(Rules.Dynamic made the same call: ≈ 30 ms for 500 rules isn't worth a second binary format), with
an in-memory compile cache keyed by *(definition hash, catalog fingerprint, function catalog
`Version`)*, like `DynamicRules`' cache.

### 3.2 Extension fields

Unchanged recommendation: one extension-bag column per aggregate, with optional "promote to
indexed" later. Updates:
- `ExtensionBag` entries are `(FieldId, RawValue)` with `RawType` ids, using the same wire encoding
  rules as `SituationWriter` v2 (type id per value).
- Extension field definitions carry `FieldConstraints`, so the CQRS behavior validates the bag with
  the **same violation model** (code + `FieldPath` `Extensions.<key>`) and the server error maps
  back to the screen like any field.
- Extension fields can be **exposed to rule sets** as situation fields (`Exposed`) only through a
  generated situation member that reads the bag. This is a dev decision per rule set, never
  automatic (situations are static by design).

---

## 4. AI integration (P4)

The Rules work has already established the loop and most schemas. Studio copies the pattern:

| Step | Rules (implemented) | Studio |
|---|---|---|
| Discover | `CatalogJson(set)` (fields, functions, open groups, caps) | `studio.catalog` (objects, commands + `ParametersSchema`, rule sets, functions, widgets) |
| Output schema for structured generation | `SpecJsonSchema(set)` specialized to the rule set | `ScreenSpecJsonSchema(catalog subset)` specialized to the chosen object/command (field-name enums, allowed widgets/steps) |
| Check | `dynamic.Check` → violations with JSON paths | `ScreenEditor.Apply` / plan compile → violations with IR paths |
| Simulate | `Simulate` over samples | `Preview` over sample records |
| Enact | a person enacts (`EnactRule`, C5) | a person enacts the screen revision; embedded rules go through `EnactRule` |

Because screen expressions and rule expressions share `YFex.Expressions`, a single prompt like
"VIP customers get 10% off above R$1000, and show the discount on the order screen" produces **one
dynamic rule + one screen edit**, both validated by their own checkers, both previewed, and both
approved by the user. Exposed via MCP + `Microsoft.Extensions.AI` as in rev 1. The AI always acts
with the user's `IAuthContext`.

---

## 5. Tier 2 — compiled screens (P5, benchmark-gated)

Unchanged from rev 1 (C# emitter → eject → server build job with the real YFex generators → signed
artifact → collectible ALC with fallback → differential tests). Two refinements:
- The emitter works from the **bound expression tree** of `YFex.Expressions`, so the same emitter
  can later compile hot *dynamic rules* to C# too, if ever needed.
- The **differential test** compares `ViolationList`s, slot traces and decision fingerprints
  (`StableHash64`) between tiers, reusing the fingerprint machinery instead of writing a new
  comparer.

---

## 6. Library shortlist (updated)

| Need | Choice |
|---|---|
| Values, paths, hashing, option sets, bounds | **YFex core** (`RawValue`/`RawType`/`IRawValue`, `FieldPath`, `StableHash64`, `OptionSet`, `Limits<T>`) |
| Constraints, violations, contract shapes, JSON Schema | **YFex.Validation** |
| Expressions & functions | **YFex.Expressions** (extracted from YFex.Rules.Dynamic) |
| Business rules, decisions, approvals, trace | **YFex.Rules**, **Rules.Dynamic**, **Rules.Admin**, **Rules.Data** |
| Messages | **YFex.Localization** catalogs (dynamic layer for screen texts) |
| Binary cache format | MemoryPack (via YFex.Persistence, as Rules' device cache) |
| JSON | `Utf8JsonWriter`/reader, hand-written canonical codecs (as `RuleSpecJson`) |
| Tier 2 | Microsoft.CodeAnalysis.CSharp (server project only) |
| AI | Microsoft.Extensions.AI, ModelContextProtocol C# SDK |
| Benchmarks | BenchmarkDotNet |
| Rejected | NCalc, DynamicExpresso, RulesEngine, Jint, Power Fx as a dependency (semantic reference only), FluentValidation (only via the `YFex.Cqrs.FluentValidation` adapter, as decided in D18) |

Prior art is as in rev 1 (JSON Forms, Dynamics/Power Apps model-driven, Power Fx, Odoo view
inheritance, Appsmith/ToolJet, Lightning App Builder), plus DMN (decision tables), which Rules
already follows.

---

## 7. Phased roadmap (re-sequenced)

| Phase | Deliverable | Depends on | Exit criterion |
|---|---|---|---|
| **X — Expression extraction** | `YFex.Expressions` (+ generator) out of Rules.Dynamic: `ExprSchema`, `IFieldReader` generic program, pluggable specials, named collections; Rules.Dynamic re-pointed | — | All Rules/Rules.Dynamic/generator tests green, unchanged traces; benchmark parity |
| **P0 — Catalog & access** | `[Readable]` / `[Buildable]` + `IBuildableRecord<T>` in YFex.Validation (+ generator tests, AOT smoke), invoker table in YFex.Cqrs.SourceGenerator (C3); `Studio.Public` (IR as `[Union]`s, `ScreenEdit`, `DisplayHints`), `Studio.Catalog` over Capabilities + JsonSchemas + rule sets, `.Composable()` opt-in | X (for function catalog) | Catalog lists commands with constraints + `ParametersSchema`; a command is built from a `RawValue` source and dispatched with no reflection; AOT smoke clean |
| **P1 — Forms MVP** | Plan compiler, `ScreenState`, `RuntimeScreen : StateObject, IValidationSource`, flows (Validate/Confirm/Command/Toast/Navigate), scaffold-from-command, Avalonia renderer reusing the validation/08 projection, file store | P0; validation/08 projection (part of Rules Phase 5) | Scaffold → run a form whose required/length/range UX comes from the contract; server violations map back to fields |
| **P2 — Behavior, data, grids** | Behavior + input checks (`YFex.Expressions` text syntax), data sources, **grids** (shared YFex.UI table design), Blazor renderer, headless designer + Avalonia views | **YFex.UI table/grid design** | Master-detail with computed totals + multiple collections, identical on Avalonia + Blazor |
| **P3 — Rules & governance** | Live decisions (02 §8.6, needs `ISituation.Build<TReader>` + non-generic `Evaluate`), Approval/Explain steps, **Rules panel** (dynamic rules, tables, parameters via Rules.Admin; promote-to-rule), scoped definitions, **`YFex.Revisions` extraction + Rules.Admin Enact rename** (C4/C5, §3.1), screen revision kind, extension fields, IR upgraders, device sync, composed screens as capabilities, WPF renderer | P2; Rules.Admin | A tenant authors a screen *and* a dynamic discount rule. The rule is enforced server-side, previewed client-side, and audited; tenant B is unaffected |
| **P4 — AI** | `ScreenSpecJsonSchema`, MCP tools, generate → check → preview → approve; combined rule + screen proposals | P3 | Natural-language request → validated, previewed, user-approved screen + rule |
| **P5 — Compiled tier** | Emitter, eject, server build, signing, ALC loader, differential tests (fingerprints) | Benchmarks | Justified by measurements; differential tests green |
| **P6 — Automations** | Event/schedule-triggered flows (a `studio.flow.run` Jobs template, YFex.Jobs Plan D), compensation via Orchestration | P3 | Scheduled flow runs under tenant scope with audit. **2026-11-25:** designed in [04-reactions](04-reactions.md) and moved before P1 by the proposed order (⚑C25) |

Rules' remaining Phase 5 (Avalonia) and Studio P1/P2 share their UI prerequisites. Schedule them
together so the projection and grid are built once.

---

## 8. Required changes in existing libraries (gap table, updated)

| Library | Gap | Status / suggested change |
|---|---|---|
| ~~YFex.State~~ | ~~Validation coupled to MVVM~~ | ✅ **Closed** by YFex.Validation (D2/D4) |
| ~~YFex.Capabilities~~ | ~~`ParameterDoc.Type` not serializable~~ | ✅ **Closed**: `ParametersSchema` + shape-based `ParameterDoc` (Phase 6 C4) |
| **YFex.Rules.Dynamic** | Expression engine bound to `ISituation<TS>`; one lines collection; no text syntax | Extract **`YFex.Expressions`** (Phase X, 02 §8.2) |
| **YFex.Rules** | No runtime construction of a situation; no non-generic evaluation | `static abstract TS Build<TReader>(ref TReader)` on `ISituation<TS>` (generated); `IRuleSetHost.Evaluate(bytes)` → `DecisionSummary` |
| | Dynamic messages: latest version wins (open deviation) | Versioned texts per decision. Studio texts have the same need, so solve it once |
| **YFex.Validation** | No generated member *access/construction* by id | `[Readable]` / `[Buildable]` → `IReadableRecord<T>` / `IBuildableRecord<T>` (Read/TryCreate, shared `FieldIds`) (C3) |
| **YFex.Cqrs** | No dispatch by capability key | Invoker table emitted by YFex.Cqrs.SourceGenerator (C3) |
| **YFex.UI** | No reusable table/grid design (blocks Rules Phase 5) | Design it once; Studio grid + Rules table editor + designer use it. **Designed 2026-11-23** (all ⚑DG decided): [YFex.UI data-and-logic plans](../../../../YFex.UI/docs/plans/data-and-logic/README.md). Per ⚑LB4 ✅ (user, 2026-11-23) Studio reuses `YDataGrid`, `YConditionBuilder`, `YExpressionEditor` and `YFlowDiagram`, and its stored description names these controls instead of its own editors. **2026-11-25, ⚑LB31–LB40 (LB31, LB32, LB34, LB36 decided by the user; LB33, LB35, LB37–LB40 pending) in [07-logic-flows](../../../../YFex.UI/docs/plans/data-and-logic/07-logic-flows.md)):** action flows (02 §8.5) are edited by `YFlowBuilder` over a neutral `FlowModel`; Studio would own the `ActionSet` ↔ `FlowModel` adapter, an `ILogicCatalog` built over Capabilities (commands, queries, events, jobs, routes), the locked `Confirm`/`Approval` steps and flow test runs |
| **YFex.Capabilities** | Registry built once at startup | Overlay registry (`IDynamicCapabilitySource` + atomic swap) so enacted screens appear in search/AI |
| | No composition opt-in | `CapabilityFlags.Composable`, `.Composable()`; kinds `ComposedScreen`, `ComposedFlow` |
| **YFex.Authorization** | Compile-time permission catalog | Runtime-registered permissions in a reserved namespace (`studio.screen.<key>.open`). Rules.Admin's configurable `RuleEnactPermission` (C5) shows the minimal version |
| **YFex.Tenancy** | Scoped most-specific lookup still lives in `CustomLogicRegistry` (Rules doc 04 §1 also asked for `ScopedTable<TKey,TEntry>`; not found in source; the `ScopedTableBuilder` in YFex.Data.Tenancy is RLS, a different concern) | Extract the generic scoped lookup into Tenancy; CustomLogic + Studio use it |
| **Rules.Admin / Rules.Data** (+ Studio) | Revision lifecycle is rules-specific; "publish" naming clashes | Extract **`YFex.Revisions`** (+ `.Data`, `.Sync`) at Studio P3 and rename Publish → Enact (C4/C5, §3.1) |
| **YFex.Cqrs** | Extension-field carrier | `IExtensible` + pipeline behavior hook (validated with the Validation violation model) |
| **YFex.Jobs** | ~~Static, generator-registered jobs~~ Plan D templates exist (built 2026-11-03) | Studio registers one template `studio.flow.run` (parameters: flow key + args from the flow's input schema; permission `studio.flow.<key>.run`); admins schedule instances. No one-off `ComposedFlowJob`; AI access via `YFex.Jobs.Capabilities` |

---

## 9. Risks & open questions

**Risks**
1. **Scope creep into a full low-code platform.** Mitigated by the non-goals and principle 4.
2. **Extraction churn.** `YFex.Expressions` touches freshly built Rules.Dynamic code. Mitigate with
   the regression guard (02 §8.2) and by doing it before more consumers appear.
3. **Catalog drift.** Stable keys, IR upgraders, and CI that compiles every enacted definition
   against the new catalog (Rules.Dynamic's compile cache keyed by schema hash + catalog version
   already detects staleness).
4. **Two scope models** (ambient tenancy vs situation tiers) confusing admins. Mitigated by explicit
   designer UX (§2).
5. **.NET 11 preview union lowering** is still moving. The `[Union]` struct pattern isolates us.

**Open questions**
1. Which platforms must run composed screens? (NativeAOT/iOS → Tier 2 never applies there.)
2. Is there always a server for enacting/extension fields, or must offline desktop apps author too?
3. Who are the end users: admins/power users (Rules panel, text formulas) or operators (templates only)?
4. Should tenant screens override developer screens (Odoo-style seams) in P3, or only add new screens? **2026-11-25:** proposed yes, through extension points the developer declares (overlays) and per-tenant copies: [03](03-page-design-mode.md), [05](05-copy-and-eject.md), ⚑C15.
5. ~~Approve Phase X?~~ → **C1: approved.**
6. ~~Where is record access generated?~~ → **C3: YFex.Validation generator, `[Readable]` / `[Buildable]` opt-in.**
7. ~~Shared lifecycle library and its name?~~ → **C4: `YFex.Revisions` + Enact, extracted at P3;
   C5: Rules.Admin renamed to match.**
8. ~~Promote-to-rule automatic or explicit?~~ → **C2: explicit, with "never" for users without rule
   permission.**
