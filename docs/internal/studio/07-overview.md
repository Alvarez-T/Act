# 07 — Overview: levels, shared pieces, boundaries, scenarios

The first sections of the README before the format change (2026-12-04).

## 1. In one paragraph

A developer ships pages, commands, queries, events and rule sets. Studio lets **users** change behavior at run time
**without code** and only inside what the developer exposed. Every change is data. It is checked against the catalog,
stored as a revision for a scope (tenant, store, user), enacted by a person, audited and revertible. All of it reuses one
**expression language** (YFex.Expressions), one **flow model** (YFex.UI ⚑LB31) and one **catalog** (YFex.Capabilities).
Studio is not developer code per tenant (that is **YFex.CustomLogic**) and not desktop automation (that is
**YFex.Automation**).

## 2. The levels: go up only when the level below cannot do it

| Level | What the user does | Stored as | Runs on | Document |
|---|---|---|---|---|
| **0. Settings** | defaults, switches | Tenancy scoped settings (Forms ⚑FM22, atlas F27) | everything | — |
| **1. Overlay** | on a developer page, through declared extension points: hide, show, move, relabel, require (stricter only), add extension fields, add buttons to slots, run a flow on page events | overlay revision per scope, applied **on top of** the developer page | everything incl. Native AOT, iOS, Android (interpreted) | [03](03-page-design-mode.md) |
| **2. Copy** | copy the page's generated shape into a composed screen for one scope and restructure it freely; same commands and queries | composed screen revision (02 IR) + a route overlay | everything (interpreted) | [05](05-copy-and-eject.md) |
| **3. Eject** | when level 2 is not enough, the copy becomes C#: a `[CustomLogic]` page and view model a developer finishes and ships | code in a tenant assembly | everything, after a release | [05](05-copy-and-eject.md) |
| **New screen** | a screen that has no developer page (quick-sale form, dashboard) | composed screen revision | everything | [02](02-new-screens.md) |
| **Reaction** | when an event or a schedule fires and a condition holds, run steps on the server | reaction revision per scope | server (central, or site broker ⚑C27) | [04](04-reactions.md) |

```
               developer page (code)          developer commands, queries, events, rule sets (code)
                      │                                          │
   L1 overlay ────────┤ applied on top                           │ catalog (Capabilities, opt-in)
   L2 copy ───────────┘ shape copied once, then owned            ▼
   L3 eject ── C# from the copy ──► CustomLogic         flows (YFex.UI FlowModel) ◄── buttons, page events, reactions
                                                                 │
                                       one invoke path: CQRS validation → authorization → Rules → handler
```

A user never writes code, never loosens a contract, never reaches something the catalog does not list. Business limits
that must always hold stay in **YFex.Rules** (02 principle 4); a screen only makes things stricter or friendlier.

## 3. Shared pieces (designed once)

| Piece | Owner | Used by |
|---|---|---|
| Catalog: commands, queries, events, jobs, routes with `ParametersSchema` and `SideEffect` | YFex.Capabilities (+ Studio catalog adapter, ⚑LB33) | all levels, reactions |
| Read a record by field id, build a command from values (C3) | YFex.Validation `[Readable]` / `[Buildable]` (**built 2026-11-26**, uncommitted) + Cqrs invoker table (**not built**) | everything that invokes or reads |
| Conditions and formulas | YFex.Expressions (+ scope prefixes `trigger.`, `step.`, ⚑LB34) | visible-when, computed columns, reaction conditions |
| Flow model, condition and flow builders | YFex.UI (`FlowModel`, `YConditionBuilder`, `YFlowBuilder`, ⚑LB31–LB40) | buttons, page events, reactions |
| Revisions per scope: draft → check → enact → audit → revert → device sync | `YFex.Revisions` (to extract from Rules.Admin, C4/C5) | overlays, copies, new screens, reactions |
| Extension fields (`ExtensionBag`, `IExtensible`) | Studio.Extensions + Cqrs carrier (09 §3.2) | overlays, copies, reactions (conditions on them) |
| Scope chain, most-specific-first lookup | YFex.Tenancy (09 §8 `ScopedTable`, atlas F27) | overlays, reactions |

## 4. Boundaries

1. **Catalog only.** Only items the developer marks composable appear; the catalog is filtered by the author's permissions
   and tenant.
2. **Stricter only.** A screen or overlay can require, narrow or hide; it cannot loosen a contract constraint
   (`studio.check.looser`, 02 §6.1). Loosening is a Rules decision with its own permission.
3. **Same server path.** Every command from a button, a copy or a reaction passes CQRS stage 1–4 like any caller.
4. **No code at run time.** Level 3 always needs a developer and a release; Native AOT and iOS cannot load code anyway.
5. **Hiding is not security.** Who may *see or change a value* is server-side field access (⚑C19), not an overlay.
6. **Every change is a revision**, enacted by a person with the `*.enact` permission for that scope, with an audit diff.

## 5. Scenarios at a glance

| User wants | Level | Where |
|---|---|---|
| Hide "Discount" on the order page for store 12 | 1 | 03 §4 |
| Require "Delivery window" for ACME and add it as a new field | 1 | 03 §4 |
| Cashiers cannot see "Cost" | field access, not an overlay | 03 §6, ⚑C19 |
| Each user hides grid columns for themselves | 1 (personal layer) | 03 §5 |
| "Send by WhatsApp" in the orders row menu | 1 (slot + flow) | 03 §4, 01 |
| After saving a quote above R$10k, notify the manager | 1 (page event + flow) or reaction | 03 §4 / 04 |
| ACME gets a completely different order screen | 2, then 3 if needed | 05 |
| A quick-sale screen that does not exist | new screen | 02 |
| WhatsApp me when ACME orders more than 5k | reaction | 04 §2 |
| Daily summary of yesterday's orders | reaction (schedule) | 04 §3 |
| VIP discount cap, approval above a limit | Rules.Dynamic (authored in the Rules panel) | 02 §8.3 |

## 6. New screens: verdict (was section 0 of 02)

The idea is good, and now even cheaper to build. The parts that rev 1 planned to write from scratch
already exist and are tested:

| Rev 1 planned to build | Now reuse (implemented) |
|---|---|
| `IFieldValue<TSelf>`, `ValueKind`, `Value` union | **YFex core** `IRawValue<TSelf>` + `RawType` + `RawValue` (32 B, typed, non-boxing) — D35 |
| `FieldFacets` | **`FieldConstraints`** (required, lengths, min/max/step as `RawValue`, `OptionSet`, format) + `Limits<T>`/`OptionSet` in core |
| Own Excel-like formula language | **`YFex.Rules.Dynamic` expression core**: `Expr` AST (JsonLogic-like JSON), type binder with JSON-path diagnostics, `FunctionCatalog` (+ `[RuleFunctions]` generator, contracts), postfix `DynProgram`, totality, size limits, `ExprText` |
| Validation of composed inputs | **`YFex.Validation`**: `Violation` (code + `FieldPath` + `RawValue` args), `IValidatable<T>` static constraints, `IValidationSource` (the UI constraint channel), `ValidationBag` |
| Message/label localization | **`YFex.Localization`** message catalog layers (dynamic → tenant → app → module → built-in) |
| Business logic in screens | **`YFex.Rules`** (situations, directives, decisions, tiers, guardrails, approvals, trace) + **`Rules.Admin`** (enact, versions, audit diff, what-if, device sync) |
| Parameter schemas for AI | `IValidatable<T>.Shape` → **`JsonSchemaWriter`**, `JsonSchemas` registry, Capabilities **`ParametersSchema`**, `SituationJsonSchema`, `SpecJsonSchema` |
| Server-side enforcement & identity | CQRS stages 1–4 (`IValidatedCommandHandler`, `IRuledCommandHandler`), **`CallContext`** over RPC (auth + `ScopeIdentity`) — D24/D29/D33 |

The three rev-1 recommendations stand, with sharper wording:

1. **The product is the IR, not the DLL.** Interpreter first, compiled DLL as an optional,
   benchmark-gated tier. Dynamic rules measure about 0.4–10 µs per rule evaluation and about 60 µs
   per compile, which weakens the case for Tier 2 even further.
2. **The end user composes catalog items; they don't code.** One **expression language** serves
   both screen formulas *and* business rules, so the user and the AI learn one dialect.
3. **Every designer action is an edit op on the IR.** That gives one validator, one diff, one audit
   log, and the same `generate → check → simulate → a person enacts` loop that Rules.Dynamic
   already uses.

And one new principle that Validation/Rules makes possible:

4. **A screen can make things stricter or friendlier, never more permissive.** Anything that *must*
   hold (limits, discounts, approvals) is a **Rule** (server-enforced, tiered, audited). Screens hold
   UI behavior and extra input checks only. The designer can *author* rules, but they are enacted
   into YFex.Rules, not into the screen.

### 6.1 Revision 2 delta

| § | Change |
|---|---|
| 5–6 | Value system = core `RawType`/`RawValue`/`IRawValue<T>`; field type = `RawType` + `FieldConstraints` + UI-only `DisplayHints`. `IFieldValue`/`Value` removed. |
| 6.4 | Unions follow the ecosystem rule from validation/README "Hard constraints" #2: **`[Union]` tagged struct everywhere**, no native `union` keyword (also on cold paths, for consistency). |
| 7 | Generated shapes: the *descriptive* half exists (`TypeShape`, `TryGetConstraints`, JSON Schema). Studio's generator now only adds **field access + construction + invokers**. |
| 8 | Logic split into **three kinds** (behavior / input checks / business rules). Formula language = extracted **`YFex.Expressions`** (from Rules.Dynamic), not a new language. |
| 8.1 | Slot store simplified to `RawValue[]` (the engine's currency) instead of typed SoA columns. |
| 8.6 | New: live **Decisions** in composed screens (limits/options/approvals from rule sets). |
| 9 | Renderers bind constraints/violations through **`IValidationSource`** (same projection as validation/08 Avalonia). |
| 11 | Store/lifecycle mirrors **Rules.Admin** (`RulePublisher`, `IRuleStore`, audit diff, device cache), extracted into a shared **`YFex.Revisions`** (verb **Enact**) at Studio P3 (C4/C5). |
| 12 | AI loop aligned with Rules.Dynamic (`CatalogJson`, `SpecJsonSchema`, `Check`, `Simulate`). |
| 15–16 | Roadmap re-sequenced. Gap table: two gaps closed, several new ones (expression extraction, runtime situations, record field access, grid). |

### 6.2 Decisions log

⚑C1–C6, first logged here (2026-10-01, 2026-11-18), are rows of [decisions.md](decisions.md); the full text of ⚑C1 is
[08 §1](08-decision-details.md).
