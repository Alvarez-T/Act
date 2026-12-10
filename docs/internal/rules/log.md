# YFex.Rules — Log

## 2026-12-09 · docs · built

- Built: design split out of the [validation design](../validation/README.md): its part files 04, 05, 06, 14, 16, 17 became
  01–06 here; ⚑RX1–RX42, RX-P0–RX-P7, D-P4a, D-P4b, D-P6a, D-P6b and their log entries moved here; ⚑D rows stay in
  [validation](../validation/decisions.md), shared files (layers, pipeline, sale example, phases 13) stay there and are cited

## 2026-12-09 · RX-P7 · pushed

- Commits: YFex.Rules d777ee2, YFex a64cf4b, YFex.Cqrs 062fbce, YFex.Messaging db9c7ce, YFex.Validation ed6491d
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · RX-P6 · pushed

- Commits: YFex.Rules d777ee2, YFex a64cf4b, YFex.Cqrs 062fbce, YFex.Messaging db9c7ce, YFex.Audit cfac94e
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · RX-P5 · pushed

- Commits: YFex.Rules d777ee2, YFex a64cf4b, YFex.Validation ed6491d
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · RX-P4 · pushed

- Commits: YFex.Rules d777ee2, YFex.Rules 4207ab6, YFex a64cf4b, YFex.State b9d9218, YFex.Validation ed6491d
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · RX-P3 · pushed

- Commits: YFex.Rules d777ee2
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · RX-P2 · pushed

- Commits: YFex.Rules 2caa69e
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · RX-P1 · pushed

- Commits: YFex.Rules 265e391, YFex.Cqrs f67b742, YFex.Messaging 93e10c0, YFex 0aca245
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · RX-P0 · pushed

- Commits: YFex.Rules 5c72538
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09

## 2026-12-09 · D-P6b · pushed

- Commits: YFex.Rules 4f40493
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-12-09 · D-P4b · pushed

- Commits: YFex.Rules 4f40493, YFex.Messaging ff0c759
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-12-09 · D-P4a · pushed

- Commits: YFex.Rules 4f40493, YFex.Cqrs c2f625a
- Not verified: the push date (not recorded); every commit above was found on origin/main on 2026-12-09; the D phases were built in the YFex core repository before the 2026-11-05 split and reached the split repositories with their initial imports

## 2026-11-27 · docs · planned

- Built: request from YFex.Studio recorded (extract `YFex.Revisions` from Rules.Admin); now owned by the Revisions design as ⚑RN1, timing in Studio ⚑C25

### Detail

### Requests from YFex.Studio (2026-11-27)

- **Extract `YFex.Revisions` from Rules.Admin** (Studio C4/C5 decided 2026-10-01: `IRevisionStore`, `Enactor`, `RevisionEnacted`, `Revert`, `RevisionDiff`, `.Data`, `.Sync`; Rules.Admin renamed Publish → Enact). Timing is open as Studio ⚑C25: Reactions would be the second consumer. Not started; Rules.Admin keeps its own store until then. Plan: [studio 02 section 11.1](../studio/02-new-screens.md).

## 2026-11-23 · docs · decided

- Decisions: user decided ⚑RX30, ⚑RX32, ⚑RX40, ⚑RX41, ⚑RX42 (RX-P7, shown with code first); ⚑RX28, ⚑RX29, ⚑RX33 (approved as recommended); every ⚑RX row is settled

### Detail

- **2026-11-23 — ⚑RX28, RX29, RX33 decided** (shown with code first; approved as recommended). Every ⚑RX decision is now settled.
  - **RX28 built (YFex.Rules):** `RuleLabels.TierLabel` first formats the key `{situation}.{tier}={value}` (value text invariant;
    a known key is one that does not render as itself) and falls back to the tier field's title + value. Test
    `AppliedRuleTests.Tier_label_uses_the_app_name_of_the_tier_value_when_the_catalog_has_one` ("Rede Centro" / "Empresa t1");
    Rules 147 / 29 / 35 / 19.
  - **RX29:** nothing more in Rules; requests recorded in authorization-consolidation/09 Phase 7 (`Denial.ToWhy`) and
    licensing/10 section 2.3 (unavailable-module text through `IPermissionAvailability.TryExplain`).
  - **RX33:** nothing to build; 06 §2.2 now stores `d.ToStored().Rules` instead of the sketched `RecordLimit`.

- **2026-11-23 — RX-P7 decisions** (shown to the user with code first): ⚑RX30 and RX32 approved as recommended, with three
  findings recorded as new decisions and approved: ⚑RX40 (nothing set `CurrentUICulture` from `CallContext.Culture`; the RPC
  call context now does; explain / what-if queries carry `Culture` as a field because they are cacheable), ⚑RX41 (rejection
  reasons masked, explain answers full), ⚑RX42 (every view model with the Cqrs `ApplyServer` overloads keeps server reasons,
  not only `[ConstraintsFrom]` ones). Both queries return `WhyReport`; 06 §2.4's `WhatIfView` is dropped.

## 2026-11-23 · RX-P7 · built

- Built: core, YFex.Rules, YFex.Cqrs, YFex.Messaging.Rpc, YFex.Validation generator: reasons on server rejections, culture from the call, generic explain / what-if handlers
- Decisions: followed ⚑RX30, ⚑RX32, ⚑RX40, ⚑RX41, ⚑RX42

### Detail

- **2026-11-23 — RX-P7 built** (core, YFex.Rules, YFex.Cqrs, YFex.Messaging.Rpc, YFex.Validation generator; uncommitted):
  - **Core:** `Reasons/WhyReportSet` (struct over `ImmutableArray<WhyReport>`; `TryGet(FieldPath)` by formatted path,
    `FieldPath.Empty` = the whole-decision report; `MapFields(state, map)` rewrites report and item paths, unparsable paths kept).
  - **Rules:** `RejectionReasons` None / Fields / Full and `EnforceOptions.Reasons`; `Decision.WhyFor(reasons, catalog, culture)`:
    one report per distinct violation / approval path that `TryGetWhy` answers, plus the whole decision for Full;
    `SituationPathMap.Map(WhyReportSet)`.
  - **Cqrs:** `ValidationProblem.Reasons`, `ApprovalRequired.Reasons`, `Error.Reasons`; the union keeps the reasons as their
    array in the payload slot (no box). `Error.Validation(result, reasons)`, `Error.ApprovalRequired(…, reasons)`. The rules
    stage builds reasons only on rejection, with `MessageCatalog.Masked` of the DI catalog (else the engine's own texts
    masked: a foreign `IMessageCatalog` cannot mask), in `CurrentUICulture`, through `Options.Paths`. Cqrs now references
    the YFex.Localization runtime (layer below it) for `MessageCatalog`. `ExplainQueries.cs`: `IExplainQuery` (Field,
    Culture), `IWhatIfQuery` (+ WhatIf key), `ExplainFieldHandler` / `WhatIfHandler` reading the query's decision from
    `DecisionContext` (unmasked, ⚑RX41; a field nothing explains → a report without items; a foreign key → NotFound),
    `services.AddExplainQuery<TQuery, TS>()` / `AddWhatIfQuery`.
  - **Messaging.Rpc:** `CallContext.Enter` sets `CultureInfo.CurrentUICulture` from `Culture` and restores it (unknown names
    ignored). Wire **v9**: `ValidationProblem` and `ApprovalRequired` end with their reports; `WhyReportFormatter` for query
    results (registered with the others; `Register<WhyReport>()` for `Result<WhyReport>`). No compatibility branch beyond the
    existing version gate (nothing deployed).
  - **Validation generator (⚑RX42):** `IWhySource` also when the view model has Cqrs `ApplyServer` overloads;
    `__vServerReasons` answered first by `TryGetWhy`; `__ApplyServerError` stores `error.Reasons` mapped contract → VM paths
    (`__MapServerReasons<TContract>` through the generated `__PathMap_n`); `__ApplyServerOk` and `__ApplyDecision_X` clear them;
    `WhyChanged("")` on each change.
  - **Tests:** core 20 Reasons (+3 `WhyReportSetTests`); Rules 146 (+4 `RejectionReasonsTests`: Fields / None, Full, approval
    field, path map); Rpc 92 (+5 `ReasonsWireTests`: validation and approval reasons lossless by JSON, empty when absent, a
    report as `Result<WhyReport>`, call culture set and restored); Messaging 200 (+8 `ServerReasonsTests` on the checkout
    fixture: None, Fields in pt and en, path map, Full, approval reasons, explain query incl. an unexplained field, what-if
    from a report key and a forged key refused, the generated `CheckoutVm` keeps reasons after a rejection and drops them on
    success).
  - **Verification:** core 336; Rules 146 / 29 / 35 / 19; Validation 67; State 387 + 65 + Validation.Generator 50; Cqrs 3 / 11 /
    17 / 26; Messaging 200, Rpc 92, Rules.Admin 33, Approvals 12; downstream Offline 144, Jobs 176 + 20, Capabilities 34 + 10 + 5,
    Orchestration 40, EventSourcing 31, NavigatR 6 + 193 of 196 (the 3 pre-existing `StringRouteTests`), Mvvm and the UI
    solution build (NU1902 / NU1510 not as errors, as before).
  - **Left / follow-ups:** masking of rejection reasons (⚑RX41) is a one-line catalog choice; no Messaging test has a
    `[Sensitive]` situation field, so it is covered by the Rules masked-catalog tests only. A thin client's "Simular" on a
    server reason needs the app (or a later UI helper) to send `IWhatIfQuery`; the generated `TryWhatIf` only runs local
    decisions. RX-P7 was the last RX phase; open: ⚑RX28, RX29, RX33 (decided the same day, next entry).

## 2026-11-22 · docs · decided

- Decisions: user decided ⚑RX13, ⚑RX15 (RX-P3); ⚑RX17, ⚑RX23 revised, ⚑RX25, ⚑RX27, ⚑RX35 (RX-P4); ⚑RX18, ⚑RX19, ⚑RX36, ⚑RX37 (RX-P5); ⚑RX20–RX22, ⚑RX31, ⚑RX38; changed ⚑RX39 (RX-P6)

### Detail

- **2026-11-22 — RX-P6 decisions** (shown to the user with code first): ⚑RX20–RX22, RX31 and the new ⚑RX38 (`ToAuditDecision`
  in YFex.Cqrs) / ⚑RX39 (audit encoding) approved as recommended, with one caveat: **no data is in use or stored yet, so
  nothing keeps compatibility with old layouts** (⚑RX39 therefore extends `0x12` instead of adding a `0x13` section). ⚑RX22 is
  still built for its runtime case (a device that pruned a data version), not for legacy data.

- **2026-11-22 — RX-P5 decisions** (shown to the user with code first): ⚑RX18 copy + re-evaluate (not "assume the rule
  applies"), ⚑RX19 nearest satisfying value, new ⚑RX36 (no what-if on derived fields: 04 §5.3 had assumed `Total` could be
  changed in a copy) and new ⚑RX37 (typed request, report key, `IWhySource.TryWhatIf`), all as recommended.

- **2026-11-22 — RX-P4 decisions** (the user asked for code examples of each recommendation first): ⚑RX17 as recommended,
  with the per-call catalog and culture of 04 §6.1 item 5 (not the WH1 sketch's catalog on the view model); `WhyKind` /
  `WhyCheck` are **enums**, not a union or a closed `WhyItem` hierarchy (asked by the user: the kinds are labels over the same
  fields, a renderer draws every kind the same way, new producers reuse the kinds, the JSON stays flat; same choice as ⚑RX8);
  breadcrumbs are a neutral core `WhyStep(WhyKey, Text)` and Rules keeps its typed `ExplanationPath` and maps it (core never
  names stages or rows); ⚑RX25 (generated `IWhySource`) and ⚑RX27 (source-generated JSON in core, now) approved. New ⚑RX35,
  found while reading the code for ⚑RX23: State setters return early for an `Equals` value, so a new decision with the same
  fingerprint was dropped and the view model kept the old decision (its "why" could name a rule that no longer sets the
  limit). Approved fix: the State same-value hook below.

- **2026-11-22 — RX-P3 decisions:** ⚑RX13 (typed-handle scan + `[Rule(Affects)]` + YFR0026) and ⚑RX15 (lazy Full on demand)
  approved as recommended. Weighed for ⚑RX15 at the user's question: Full on every evaluation with State's `[Debounce]` on the
  view-model properties. Rejected: debounce lowers how many evaluations run, not what each costs, so it helps both options
  equally; discrete changes (a payment pick, a scanned line, a checkbox) are not debounced and would each pay the Full trace;
  debouncing more fields to hide the cost delays limits and denials the user acts on; State's `[Debounce]` today only delays
  validation and has open timer bugs (state/01 B1, B12). Debounce stays a State/Forms concern for typed fields.

## 2026-11-22 · RX-P6 · built

- Built: YFex.Rules, YFex.Rules.Admin, YFex.Cqrs, YFex.Audit: rule as applied, audit refs, replay of stored decisions
- Decisions: followed ⚑RX20, ⚑RX21, ⚑RX22, ⚑RX31, ⚑RX38, ⚑RX39

### Detail

- **2026-11-22 — RX-P6 built** (YFex.Rules, YFex.Rules.Admin, YFex.Cqrs, YFex.Audit; uncommitted):
  - **Rules — view:** `AppliedRuleView` (title, description, kind CodeRule / TableRow / RuntimeRule, stage / group titles, tier
    label, version label "v1 · dados v42 · publicado em … por ana", row label, conditions, values, note, publisher,
    `DataAvailable`, `CodeChanged`, `Notice`) + `AppliedRuleValue`; `AppliedRules.Describe(decision | compiled set, ref, catalog,
    culture[, published])` (`Tracing/AppliedRules.cs`). Built from the **compiled set the decision ran on**, not from one store
    record as 04 §5.2 sketched (a code rule's parameters can come from several tiers): parameter values in force or defaults
    (`RuleParameter.RawOf`), a row's output cells (new generated `IDecisionTable.GetOutput`, `TableInstance.OutputOf`),
    conditions through a situation-free checklist (`Checklist.Static` + `RuleConditions.FormatCondition`, so bands and In lists
    read as in the explanation). ⚑RX22: when the set holds another data version than the ref's, data texts are dropped and
    `Notice` = `rules.applied.unavailable` ("disponível online"); a ref with another code `Version` → `CodeChanged` +
    `rules.applied.code-changed`. Shared labels moved to `RuleLabels` (Explanation delegates to it).
  - **Rules — host:** `IRuleSetHost.DescribeAppliedAsync(store, ref, tierPath?, date?, catalog, culture)`: the record of the
    ref's data version, the data ≤ that version, compiled on the given path / date or the record's; null when nothing has the code.
  - **Rules — refs and replay (⚑RX21, RX31, RX33):** `DecisionRuleRef(RuleRef, DecisionRuleRole, Field, Value)` and
    `Decision.RuleRefs()` (adjustments, limit min / max / options winners, violation and approval sources);
    `StoredDecision(Situation bytes, RulesetVersion, Fingerprint){Rules}` + `Decision.ToStored()`; `DecisionReplay.LoadDataAsync`
    (versions ≤ the stored data version; undecodable records skipped) / `Evaluate` / `ReplayAsync` → `DecisionReplayResult`
    (`Matches` = same fingerprint and code version); fallback `StoredDecisions.ToWhy(set, refs, field, catalog, culture)` →
    `WhyReport` opening with an Info item `rules.applied.from-record`. Seven new keys, en + pt.
  - **Rules.Admin (⚑RX20):** `RuleAdmin.Queries.DescribeAppliedRule(RuleSet, Code, Version, Tier, DataVersion, RowId, Culture,
    TierPath?, EffectiveDate?)` + `For(RuleSetRef, RuleRef, culture?, tierPath?, date?)` → `AppliedRulePayload` (MemoryPack wire
    form, `From` / `ToView`). **Culture is a query field** (not the call's `CurrentUICulture` as 06 §3.1 sketched) because the
    query is cacheable. `DescribeAppliedRuleHandler` (catalog from DI, else the rule engine's own texts);
    `RuleAdminOptions.AppliedRulePermission` (null = any signed-in user), `RuleAdminAppliedRuleRequirement`, new catalog
    permission `rules.applied.view` (`RuleAdminPermissions.AppliedView`).
  - **Cqrs (⚑RX38):** references `YFex.Audit.Public`; `RuleAuditing.ToAuditDecision(decision, flagged)` and
    `AuditDecision.ToRuleRefs()`.
  - **Audit (⚑RX21, RX39):** `AuditDecision.CodeVersion` + `Rules` (`AuditDecisionRule`, `AuditRuleRole`), value equality over
    the list; written inside `0x12`.
  - **Tests:** Rules 142 (+10 `AppliedRuleTests`: code rule with a tenant rate, code default, table row of version 1 after
    version 2 from the store, the same view from the decision, unavailable version, older code version, rule refs incl.
    approvals, replay to the fingerprint after a later publish, fallback after a `CodeVersion` change, generated outputs),
    Dynamic 29 (+1: spec messages and conditions), Data 19, Generator 35; Rules.Admin 33 (+4: view, NotFound, open while
    `ViewPermission` locks raw data, `AppliedView` enforced); Audit 28 (+1 golden bytes of the decision section).
  - **Verification:** rules.slnx, audit.slnx, cqrs.slnx and messaging.slnx build and pass (Rules.Admin 33, Messaging 192,
    Rpc 87, Approvals 12; `Rpc.AotSample` NU1902 as before). Downstream: Mvvm builds; NavigatR 6 + 193 of 196 (the 3
    pre-existing `StringRouteTests`); Jobs 176 + 20; Capabilities 34 + 10 + 5; Offline 144, Orchestration 40 and EventSourcing
    31 pass when built with NU1510 / NU1902 not as errors (the same NuGet noise as before; no compile error).
  - **Left / follow-ups:** no Cqrs test hosts a rule set, so `ToAuditDecision` is covered through `RuleRefs` and the Audit
    round trip only. A runtime rule whose data version is gone returns null (NotFound), not an "unavailable" view.
    Next RX-P7 (server and thin clients, ⚑RX30, RX32).

## 2026-11-22 · RX-P5 · built

- Built: core, YFex.Rules, YFex.Validation: what if (copy + re-evaluate), typed what-if requests and keys
- Decisions: followed ⚑RX18, ⚑RX19, ⚑RX36, ⚑RX37

### Detail

- **2026-11-22 — RX-P5 built** (⚑RX18, RX19, RX36, RX37; core, YFex.Rules, YFex.Validation; uncommitted; continued in a
  side session after the original session handed it over):
  - **`ISituation.TryWith`** (static virtual, default false): the situation generator emits it after `Deserialize`, through the
    same constructor of the non-derived fields; scalars and `IRawValue` types through `RawValueConvert.TryGet`, enums through
    `TryGetEnum`, wrappers rebuilt around their inner value, nullable fields accept None; a line index sets that line's field
    with the line type's `TryWith` and `ImmutableArray.SetItem`; derived and lines fields, values that do not convert and
    missing lines → false. A first emission left CS8600 warnings for text wrappers and `string?` fields (fixed: `string?` reads,
    nullable locals).
  - **Requests:** `WhatIfChange`, `WhatIfRequest`, `WhatIfResult<TS>` (`Decisions/WhatIf.cs`). `RuleConditions.WhatIf`, built with
    the checklist: one change per Failed / WouldFail check; = / ≥ / ≤ → the literal, > / < → ± one step (integers 1, decimals
    and amounts 10^−d of the rule set's `Rounding.Decimals`: R$ 49,99 for `< R$ 50`), true / false conditions → the boolean;
    table cells: Is / value → the value, In → its first value, Not → none, band → its From, else below its exclusive To. Null when
    a failing check has no field, is on a `[Derived]` or lines field, compares with ≠ or is an expression (⚑RX36).
  - **Decision:** `TryWhatIf(in request, out after)` (copy, then `Evaluator.Evaluate` on the same compiled set, trace Off);
    `WhatIf(in request, field, catalog, culture)` → summary `RuleText.WhatIfSummary` with the changes (`rules.whatif.change`
    "{field} = {0}", joined by `rules.whatif.and`) and the field's result after (`rules.whatif.max/min/range/options`, a
    violation's text, else `rules.whatif.final`), `rules.whatif.no-change` when before and after read the same: "Com Pagamento =
    CreditCard e Categoria = Gold: até 12". `TryGetWhatIf(WhyKey)` reads `whatif:{code}[#row][@line]` and rebuilds the request
    from this decision's checklist; `TryWhatIf(WhyKey, in FieldPath, catalog, culture, out WhyReport)` = the changed decision's
    field report titled with the summary. Eight new keys, en + pt.
  - **Core:** `WhyItem.WhatIf` (`WhyKey`, empty when none); `IWhySource.TryWhatIf`. `Explanation.ToWhy` sets the key on items
    whose checklist has a request (`WhyScheme.WhatIfKey` / `TryReadWhatIf`). No hand-written `IWhySource` existed to update.
  - **Validation generator:** `IWhySource.TryWhatIf` asks each `[ConstraintsFrom]` decision in order.
  - **Tests:** Rules 132 (+11 `WhatIfTests` with the rule set `sale.whatif`: `TryWith` on a field, an enum, a line field, a
    derived field followed by the copy, and refusals; hand-written `HSale` → false; Payment and Tier set together; > 6 → 7;
    line `UnitPrice < R$ 50` → R$ 49,99 on line 0; ≠, applied rules, the derived 12x and its band table → none; counterfactual
    with the original untouched; pt and en summaries; "sem mudança"; key round trip and JSON `whatIf`; line key `@0`;
    report by key; the generated `SaleVm` simulates Boleto: "Com Pagamento = Boleto: até 1"), Generator 35 (+1: `TryWith` for
    every shape, no warnings, no case for lines or derived).
  - **Verification:** same as RX-P4 apart from the new tests: core 333 + Authorization 106 + 12, State 65 + 387 + Validation.Generator 50, Validation 67, Rules 132 / 28 / 35 / 19, Mvvm builds, Persistence 34 + 5 + 9 + 18, NavigatR 6 + 193 of 196 (the 3 pre-existing `StringRouteTests`), UI Drawing 75 + SourceGenerator 18 + Avalonia 437 of 438 (the same `GeometryEditorTests` failure), Cqrs, Messaging (Rules.Admin 29, Messaging 192, Rpc 87; `Rpc.AotSample` NU1902), Offline 144 (NU1510 noise), Jobs 176 + 20, `_ignore/SaleScenario` to phase 11, Jobs AOT smoke OK.
  - **Left / follow-ups:** none for RX-P5. Next RX-P6 (rule as applied): ⚑RX20–RX22 and RX31 are pending; show the user code
    for each recommendation before building.

## 2026-11-22 · RX-P4 · built

- Built: core, YFex.Rules, YFex.State, YFex.Validation: reason model (`ToWhy`, `TryGetWhy`), generated `IWhySource`, `WhyJson`, State same-value hook
- Decisions: followed ⚑RX17, ⚑RX23, ⚑RX25, ⚑RX27, ⚑RX35

### Detail

- **2026-11-22 — RX-P4 built** (⚑RX17, RX23, RX25, RX27, RX35; core, YFex.Rules, YFex.State, YFex.Validation; uncommitted):
  - **Core `YFex.Reasons`** (`WhyReport.cs`, `WhyJson.cs`): `WhyKind` (Info, Applied, NotApplied, Limit, Options, Warning,
    Denied, NeedsApproval), `WhyCheck` (Passed, Failed, NotChecked, WouldPass, WouldFail, Unknown), `WhyStep`, `WhyCondition`
    (Text, State, Actual, Missing), `WhyLink` (Text, `WhyKey` Target), `WhyItem` (Title, Kind + Detail, Description, Amount,
    Field, Stage, Reference, Path, Conditions, Links, Key), `WhyReport` (Title, Items + Field, Value, Initial, Final, computed
    `Worst` for one icon per field), `IWhySource.TryGetWhy(in FieldPath, IMessageCatalog, CultureInfo, out WhyReport)` +
    `WhyChanged`. Texts only; every identity a `WhyKey`. `WhyJson.Serialize` / `Write` / `Deserialize` / `TypeInfo` over a
    source-generated context (camelCase names, enum names as strings, defaults left out, `Worst` not written).
  - **Rules:** `Explanation.ToWhy()` (items: violations, approvals, limits / options, applied, not applied; amounts signed
    with new `RuleText.WhyDecrease` / `WhyIncrease`; `Reference` = `RuleText.WhyReference` "code · v{n} · tier"; values,
    initial and final through `RuleText.WhyValue` so a masked catalog masks them; checklist conditions with
    `RuleConditions.FormatActual` / `FormatMissing` (new public helpers); links keyed by the other rule or the group; item key =
    the innermost path segment; field paths as view-model paths, `Lines[1].Quantity`). `Decision.TryGetWhy(in FieldPath, …)`:
    `FieldPath.Empty` → the whole decision; a field nothing affects → false (no "?"). Four new keys in `texts.json` /
    `texts.pt.json`.
  - **State (⚑RX35):** for a reference-type `[Observable]` with default equality (not `string`, no `[EqualityComparer]`) the
    setter is `if (ReferenceEquals) return; if (Equals) { __OnSameValue_X(in value, ref field); return; }` and declares
    `partial void __OnSameValue_X(in T value, ref T field)`; unimplemented, the compiler removes the call, so other view
    models behave as before (test: the old instance is kept). The dead `ReferenceType` arm of the equality switch was removed.
  - **Validation generator (⚑RX25, RX23):** a view model with a `[ConstraintsFrom]` member also implements `IWhySource`
    (`TryGetWhy` asks each decision member in order; explicit `WhyChanged` event). `__ApplyDecision_X` raises `WhyChanged("")`;
    `__OnSameValue_X` (emitted only when State declares it, same rule) stores the newer decision and raises `WhyChanged("")`
    only — constraints, violations and `PropertyChanged` stay quiet.
  - **Tests:** core 17 Reasons tests (+3 `WhyReportTests`: worst kind, JSON round trip, missing collections), State +3
    `SameValueHookTests`, Rules 121 (+8 `WhyModelTests`: field report with limit, key, reference, path schemes and the 12x
    checklist with actual and missing; receipt with signed amounts and initial / final; a line field path; `TryGetWhy`
    true / false / whole; masked AI JSON never carries the CPF; the generated `SaleVm` answers per culture without a catalog
    and with no decision; same-situation recompute keeps the newer decision, raises `WhyChanged`, no `Policy` change; a
    `[ConstraintsFrom]` with its own `[EqualityComparer]` builds and answers).
  - **Verification:** core 333 + Authorization 106 + 12 (the core solution's restore misses a `YFex.System.Tests` project, unrelated), State 65 + 387 + Validation.Generator 50, Validation 67, Rules 121 / 28 / 34 / 19, Mvvm and Persistence build (Persistence 5 + 9 + 34 + 18), NavigatR 6 + 193 of 196 (3 `StringRouteTests` fail the same way with the State change removed: pre-existing route parsing), UI builds (Drawing 75, SourceGenerator 18, Avalonia 437 of 438: `GeometryEditorTests.Renderer_FallsBackWhenThemeBrushesAreTransparent`, a theme brush colour in a repo with other uncommitted work; not investigated), Cqrs, Messaging, Offline, Jobs as in RX-P3, `_ignore/SaleScenario`, Jobs AOT smoke OK.
  - **Left / follow-ups:** a derived view model that adds its own `[ConstraintsFrom]` re-implements `IWhySource` and does not
    ask the base class's decisions (no virtual chain yet; rare, noted). The State emitter's `Custom` equality calls
    `.Default` although `[EqualityComparer]` documents "Default or Instance" (`ReferenceEqualityComparer` has only
    `.Instance`) — pre-existing, not changed. Next RX-P5 (what if).

## 2026-11-22 · RX-P3 · built

- Built: YFex.Rules: per-field explanations, static `affects`, lazy Full trace
- Decisions: followed ⚑RX13, ⚑RX14, ⚑RX15

### Detail

- **2026-11-22 — RX-P3 built** (⚑RX13–RX15; YFex.Rules only, uncommitted):
  - **Static affects (⚑RX13):** new `RuleAffect(SituationFieldRef Field, bool IsLineField)`. `RuleDescriptor.Affects` /
    `AdjustsAmount` (new optional `affects` / `adjustsAmount` on `Create` / `CreateLine`), `TableBinding.Affects` /
    `AdjustsAmount` (resolved from the output columns when the definition is built), and the public resolver
    `RuleSetDefinition.TryGetAffect(nameOrPath, lineField, out RuleAffect)` (situation field, output, `Lines[].X` or a line
    field) that tables and Rules.Dynamic use. Per compiled set an internal `AffectIndex` (bool arrays for situation, line and
    output ids; rules / tables disabled at a tier left out), built on first use.
  - **Generator:** `AffectScanner` reads `Evaluate` **by syntax**, because `SaleSituation.Fields.X` and `SaleRules.Outputs.X`
    are emitted by the same generator and have no symbol while it runs (a first `IOperation` version found nothing): for each
    call on the writer parameter, the `field` / `path` argument (named or positional; `RequireApproval`'s second) must be
    `T.Fields.X` with T the situation or line type (checked against T's members) or `R.Outputs.X` with R a `[RuleSet]` that
    has an `[Output]` X; conditionals take both sides, casts and parentheses are skipped. `Decrease` / `Increase` / `Adjust`
    → `adjustsAmount`. A local, a helper receiving the writer, or `d.Add` → **YFR0026** (warning; the rule still builds).
    `[Rule(Affects = [nameof(…)])]` (new `RuleAttribute.Affects`) replaces the scan and silences YFR0026; a name that is no
    situation / line field is matched to the rule set's outputs at assembly, **YFR0027** (error) when it is none. Emitted as
    `affects: [new(global::Ns.SaleSituation.Fields.Installments), new(Outputs.Each), new(…Line.Fields.Qty, true)]`. Both ids in
    `AnalyzerReleases.Unshipped.md`.
  - **Dynamic rules:** `RuleCompiler` derives affects from the compiled directives (limit / grant fields; deny / warn /
    approval paths through `TryGetAffect`, a line rule's bare path as its line's field first; decrease / increase →
    `adjustsAmount`) and passes them to the descriptor.
  - **`Decision.Affects` (⚑RX13):** `Affects(SituationFieldRef)`, `Affects(RuleOutput)`, `Affects(SituationFieldRef lineField,
    int line)`, `Affects(in FieldPath)`: the static index, else a limit, violation or approval on the field. Allocation-free
    (test: 200 calls, 0 bytes). A handle is classified by id **and** name, so a line handle passed to the one-argument
    overloads is recognised as a line field when only the line schema has that id and name. Violation targets: `Lines[].X`
    with its index, or a bare name written by a line rule (its source line) when the line type has it — the engine does not
    prefix line paths.
  - **Narrowing (⚑RX14 as approved in ⚑LZ28):** `Explanation.ForField(field)`, `ForField(lineField, line)`,
    `ForOutput(RuleOutput)`, `ForObject()`, `ForPath(in FieldPath)`. A narrowed explanation keeps the field's limit / options
    lines, violations and approvals on it, and the not-applied lines whose rule's static affects contain it (each with its
    checklist); no adjustments. `ForObject()` keeps Applied, Initial, Final and the not-applied rules that adjust the amount.
    New `Explanation.Field`, `IsLineField`, `LineIndex`, `Value` (the situation value or the computed output). Lines carry
    internal `Target` / `TargetLine` / `Affects` / `AdjustsAmount` for the match (internal: no public surface before RX-P4
    decides the reason model).
  - **Lazy Full (⚑RX15):** `Decision.Explain` uses an internal `ExplainTrace()`: the requested trace when Full, else one
    re-evaluation with `TraceLevel.Full` on the same compiled set (Debug-asserted same fingerprint), kept in the existing
    `Extras` slot (field set once with `Interlocked.CompareExchange`; `_extras` lost `readonly`, the decision object did not
    grow). `Decision.Trace` still returns only the requested trace. Checklists read the cached Full trace when present
    (`KnownTrace`). `Explain` therefore always has the not-applied list and "also limited by", whatever the evaluation's trace
    level; no existing test expectation changed.
  - **Tests:** Rules 113 (+8 `PerFieldTests`: generated and table affects incl. outputs and a line field; `Affects` true via a
    not-applied rule with no limit in the decision, false for unrelated fields, allocation-free; `ForField` = first-line limit
    + not-applied 12x with its failing check + card-band table, nothing for `Payment`; `ForOutput(InstallmentValue)` = the
    table row's `LimitMin`, "also limited by" the guardrail on an Off decision, the output's value; `ForObject` receipt; a line
    field per line, without a line, and by `ForPath("Lines[].Quantity", 1)`; lazy Full computed once, same fingerprint and
    entry count as an explicit Full evaluation, a Full decision not re-evaluated; new fixture rule set `why.order.lines`),
    Dynamic 28 (+3 `DynamicAffectsTests`), Generator 34 (+4: affects from fields, outputs, line fields and a conditional;
    YFR0026 for a helper and a local with in-source locations; `[Rule(Affects)]` with an output; YFR0027), Data 19.
  - **Benchmark:** `TraceLevelBenchmarks` gains "Off + Explain (Full on demand)", "Full + Explain" and "Affects (one field)"
    (benchmark project now references YFex.Localization for the catalog). In-process, 15 iterations, 5 warm-up: Off 3.08 µs / 3 032 B, Applied 3.82 µs / 8 937 B, Full 4.65 µs / 12 361 B — the evaluation path did not change (RX-P2: Off 3.09–3.46 µs, 3.03 KB); Off + Explain (Full on demand) 18.6 µs / 60.9 KB against Full + Explain 15.4 µs / 57.8 KB, so opening "why" on an Off decision costs about one Off evaluation more than evaluating Full up front; `Affects` 3.7 ns, 0 B. The allocation test is unchanged and green.
  - **Dependents:** Cqrs (11 + 3 + 17 + 26 with 1 skipped + 12 Approvals), Messaging (Rules.Admin.Tests 29, Messaging.Tests 192 with 2 skipped, Rpc 87; the solution's `Rpc.AotSample` fails restore on NU1902 MessagePack, unrelated), Offline.Tests 144 and Offline.Rules builds (NU1510 off, as before), Jobs 176 + Hub.Worker 20 + AOT smoke (published win-x64, no IL warnings, "AOT smoke OK"), `_ignore/SaleScenario` runs to phase 11.
  - **Left / follow-ups:** none for RX-P3. The scan does not follow helper methods (by design: YFR0026 asks for
    `[Rule(Affects)]`). `ExplanationLine` exposes no affects publicly; RX-P4 decides what the reason model carries. Next RX-P4,
    which waits on ⚑WH1 (core `Reasons`).
