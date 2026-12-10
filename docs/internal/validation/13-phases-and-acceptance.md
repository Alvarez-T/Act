# 13 — Implementation phases & acceptance criteria

> Order agreed (D19). "First release" = Phases 0–5 (runtime table editing included, D11).
> Every session: read `README.md` + the files listed for its phase + `11` §1 checklist.
> Use the RoselYn MCP tools for C# exploration (per the user's global instructions) and
> `dotnet build YFex/yfex.slnx` / `dotnet test YFex/yfex.slnx` to verify.
> Add new projects to `yfex.slnx` in a `/Validation/` folder; update `YFex/CLAUDE.md` (solution map,
> dependency layers, generator table) and `docs/internal/source-generators.md` when a phase adds a generator.
> If a phase depends on an open ⚑ row of [decisions.md](decisions.md), ask the user first.

Phase ids: Phase 0–4 are D-P0, D-P1, D-P2, D-P3, D-P4a, D-P4b; Phase 5 is D-P5; Phase 6 is D-P6a (Fiscal),
D-P6b (`YFex.Rules.Dynamic`, Composer) and D-P6c (AI schemas). States: README `## Phases`; history: [log](log.md).

## 1. Phase 0 (D-P0) — Fix YFex.State validation (small, independent)

**Load:** 01 §2. **Touch:** `YFex.State.Generator/ObservableEmitter.cs`, `YFex.State.Tests`.

Tasks
1. Bug 1: pass the property name to `ValidationBag.Set`.
2. Bug 2: call the right helper(s); sync-then-async.
3. Bug 3: replace `async void` with versioned, cancellable Task + error routing + UI-thread marshalling.
4. Add generator emission tests (none exist) — 5 scenarios in 01 §2.

Acceptance
- A `StateObject` using `[ValidateWith]` (sync), `[ValidateAsync]` (async only) and both compiles with zero warnings.
- Race test: latest value's result wins; throwing validator doesn't crash.
- All existing State tests green.

## 2. Phase 1 (D-P1) — YFex.Validation core + generator

**Load:** README (YFex core section), 02, 03 (§1–6, 8, 9), 10 (§2–3), 11, and `Rate`/`RoundingPolicy`/`Bounds<T>` from [rules 01](../rules/01-rules-engine.md).
**Create:** `YFex.Validation/src/YFex.Validation`, `YFex.Validation.Generator`, `YFex.Validation.Tests`,
`YFex.Validation.Generator.Tests`, `YFex.Validation.Testing`, AOT smoke console.

Tasks
0. **YFex core additions** (README "What lives in YFex core"; `YFex/src/YFex`): `ValueKind`, `RawValue`
   (+`Payload16`, direct `Money`/`Percentual`/`Quantity`/`Mass`/`Length`/EnumCode support), `FieldPath`,
   `IndexPath`, `Bounds<T>`, `OptionSet`, `Rate`, `RoundingPolicy`, `StableHash64`,
   `YFex.Localization` (`IMessageSource`, `IMessageCatalog`, `MessageCatalog`) — with tests in the
   core test project (create `YFex.Tests` if none exists). Reuse existing core types; don't duplicate.
1. YFex.Validation types (02 §1–7): `Severity`, `RuleCode`, `FieldId`, `RuleArgs`, `Violation`, origin, `ViolationWriter`, `ViolationCollector`,
   `ViolationList`, `ValidationResult`, `Valid<T>`, `Validated<T>`, `Invalid`, `Validator`,
   `IValidatable<T>`, rule interfaces, `FieldConstraints`, `OptionSet`, `IValidationSource`, `FieldStatus`,
   `IPathMap`, `RuntimeRules<T>`, `ValidationSlot<T>`.
2. Attributes (02 §8) incl. DataAnnotations mapping; built-ins (02 §9).
3. Generator: attribute + DataAnnotations + invariants (03 §2–3); fluent parsing may land in Phase 3
   (it needs the Cqrs API), but the emission model must already support it.
4. Message contracts + built-in catalog `en`/`pt-BR` (10 §2–3) + YFV0040 analyzer (can be Phase 2).
5. `[ModuleInitializer]` emitting `ValidationSlot<T>.Set(&T.Validate)` for validatable types.

Acceptance
- Emission snapshot, diagnostics (every YFV0001–0015, 0030), caching tests green.
- Valid 5-member object: **0 bytes** allocated; invalid: 1 allocation (result array).
- AOT smoke publishes with zero trim/AOT warnings.
- YFex.Validation references **only YFex core**; new core types have no dependency on YFex.Validation.

## 3. Phase 2 (D-P2) — YFex.State migration

**Load:** 07 (§1–8, 10), 03 §7, 01 §3, 10 §5–6.

Tasks
1. YFex.State → references YFex.Validation; obsolete old types/attributes (forwarding).
2. New `ValidationBag`, `ErrorItem`, `FieldState`; INDEI changes in `MvvmStateObject`.
3. State generator: emit `partial void __OnValidate_<Prop>` hooks + `__OnBatchValidated`; delete old emission.
4. Validation generator: implement hooks for VMs (own rules, invariants on instances, `[ValidatesAs]`,
   `[MapsTo]`, `Prefix`, `Profile`, `ToX()`, path maps, `IValidationSource`, YFV0020–24).
5. Timing: `[ValidationOptions]`, `[ValidateOn]`, `ShowErrors`, `[Debounce]` on properties (public `Debouncer`).
6. `ApplyServer` (generated members or YFex.Mvvm extensions — see 07 §7 layering note).

Acceptance
- Phase 0 tests still pass on the new path; all 07 §10 tests green.
- `CustomerFormVm` from 07 §4.1 works end-to-end in a test (borrowed rules, MapsTo both ways, invariant).
- Setting a valid value on a validated property allocates 0 bytes.

## 4. Phase 3 (D-P3) — YFex.Cqrs & YFex.Messaging

**Load:** 09 (§1–5, 7, 9–11), 03 §4, 01 §3.

Tasks
1. Replace `YFex.Cqrs.ValidationResult`/`ValidationError`; fix `Error` (null-safe, `Violations`, `ApprovalRequired`).
2. Fluent `.Validation(...)`, `.Validate<TContextRule>()`, inline context rules; generator fluent parsing (03 §4).
3. Typed stages in `LocalDispatcher`/`FusionMessageBus`/Wolverine adapter; remove `Func<object>` validate.
4. MemoryPack formatters; ProblemDetails mapping (`errors` + `violations`).
5. Queries: coerce before cache key; invalid never cached.
6. Offline: shape validation before enqueue.
7. Move `UseFluentValidator` to `YFex.Cqrs.FluentValidation`; drop the package from YFex.Cqrs.
8. Handler interfaces `IValidatedCommandHandler`, registration generator support.

Acceptance
- 09 §11 tests (except rules/approval parts) green; YFex.Cqrs has no FluentValidation reference.
- A `CreateCustomer` with fluent rules round-trips a structured violation through RPC and lands on
  the right VM field via `ApplyServer`.

## 5. Phase 4 (D-P4a, D-P4b) — YFex.Rules (4a engine, 4b runtime editing — both in the first release)

**Load:** [rules 01](../rules/01-rules-engine.md), [rules 02](../rules/02-decision-tables-and-dynamic-rules.md), [rules 03](../rules/03-trace-and-explanation.md), 09 §6 + §8, 12.

4a Tasks
1. Situation generator (schema, Read, Hash, WriteTo/ReadFrom, DiffMask, `[AsOf]`, `[Scope]`,
   `[Requested]`, `[Derived]`, lines).
2. Rules (`IRule<TS>`, line rules, `RuleContext`, `[Rule]`, `[Effective]`, `[Sealed]`, `RuleParameter`).
3. Rule sets (stages, groups, strategies, rounding, derived fields), generated `Set`/`Evaluate`/`Catalog`.
4. Directives, `DirectiveWriter`, evaluation algorithm ([rules 01 §7](../rules/01-rules-engine.md)), allocation to lines, guardrails.
5. `Decision`, `Verdict`, totals, constraints for UI, fingerprint.
6. Trace (levels, outcomes, condition splitting), `Explanation`, applied adjustments.
7. Typed decision tables ([rules 02 §1–3](../rules/02-decision-tables-and-dynamic-rules.md)): cells, `[When]/[Then]`, hit policies, `Freeze`, `Check`, JSON rows.
8. Cqrs stage 3–4 (`UseSituation`, `Enforce`, mismatch policy, approvals/`OverrideToken`), `IRuledCommandHandler`.
9. VM side: `[ConstraintsFrom]`, decision → bag/constraints (07 §9), optional `[SituationSource]`.

4b Tasks (runtime editing)
1. `IRuleStore` contract + SQL implementation (YFex.Data) + client cache (Messaging.Rpc storage).
2. `RuleAdmin` commands/queries (publish table/parameters/overrides, versions, definitions).
3. Publish pipeline: validation, guardrails, table checks, permissions, optimistic concurrency, audit.
4. `RuleSetHost` hot-swap, as-of resolution, last-N cache; `RulesetPublished` distribution + invalidation.

Acceptance
- The sale scenario of **12** passes as tests: breakdown amounts, approval, Pix/Boleto limits,
  stacking cap, exclusive promo, allocation per line sums exactly.
- Determinism (fingerprint stable ×1000), allocation budget, as-of selection, sealed/guardrail tests.
- Publish a new installment table version at runtime → next evaluation uses it; old decisions keep
  their `RuleRef` versions; offline replay scenarios of 11 §2.3 behave per policy.

## 6. Phase 5 (D-P5) — Avalonia (YFex.UI repo)

**Load:** 08, 07 §5–9, [rules 03 §5](../rules/03-trace-and-explanation.md), 10 §6.

Tasks: `YValidation` attached behavior, `IConstraintTarget` on inputs (constraint props, generic-math
bound conversion), `Platform.ApplyBinding` path extraction, `{y:Field}` extension, `ErrorItem` template
& pseudo-classes, `YValidationSummary`, `YRuleBreakdown`, `YDecisionTableEditor` + parameter editor,
approval dialog flow, gallery pages, headless tests.

Acceptance
- Gallery page with the `SaleVm` of 12 running against in-memory rules: constraints update live,
  breakdown renders, approval flow works, table editor publishes a version.
- 08 §11 tests green; no external package added to YFex.UI.

The table/grid it waited for exists now (`YDataGrid`, `YFex.Avalonia/Controls/DataGrids`); the user put this phase last.

## 7. Phase 6 (D-P6a–D-P6c) — Fiscal, Composer, AI (after the first release)

**Load:** 01 §3.1–3.2, [rules 01 §11](../rules/01-rules-engine.md), [rules 02 §8](../rules/02-decision-tables-and-dynamic-rules.md), `YFex/docs/internal/studio/02-new-screens.md` (was `composer-design.md`).

Tasks: `ResultadoValidacao` facade + `IRegraNFe` → `IRule<NFeSituation>` migration; `XsdValidation.ToViolation`;
`YFex.Rules.Dynamic` (spec, compiler to postfix, interpreter, publish validation) + Composer authoring;
`FieldConstraints`/`SituationSchema` → JSON schema for AI tools (YFex.Capabilities/Brain).

Acceptance: fiscal tests unchanged in behavior; a Composer-authored rule participates in a group with
trace/explanation identical in shape to code rules.
