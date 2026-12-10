# YFex.Rules — Log archive

## 2026-11-21 · RX-P2 · built

- Built: YFex.Rules: condition checklists (`ConditionState`, `ConditionCheck`, `RuleConditions`), table cells, dynamic-rule operands
- Decisions: followed ⚑RX8–RX12, ⚑RX26

### Detail

- **2026-11-21 — RX-P2 built** (⚑RX8–RX12, RX26; YFex.Rules only, uncommitted):
  - **Checklist (⚑RX8, RX9):** `ConditionState` (Passed, Failed, NotChecked, WouldPass, WouldFail, Unknown), `ConditionCheck`,
    `RuleConditions` (`Rule`, `LineIndex`, `Row`, `Checks`, `AllPassed`, `FailedIndex`, `Format(i, catalog, culture)`,
    `FormatCondition`), built by an internal `Checklist` (`Tracing/RuleConditions.cs`). `Decision.Conditions(RuleKey, line)`
    (code rule, table or runtime-rule key; null for another rule set's key, a line rule without its line, or an unknown rule)
    and `Decision.Conditions(in RuleRef, line)` (an explanation line's or adjustment's rule; a table row by its row id). Recomputed
    from `Situation` on demand; a trace entry for the rule (NotApplicable → its failing index; Applied / Superseded / Capped /
    Blocked → all passed) is used when present, so a Full trace makes `$base` conditions exact.
  - **States:** operands before the failing one Passed, the failing one Failed; after it, only "field op value" templates
    (`rules.cond.eq/neq/lt/lte/gt/gte/true/false` with a field) are compared, by YFex.Rules with `RawValue.TryCompareTo` on the
    value read through `TS.Read` / `TS.ReadLine` → WouldPass / WouldFail; anything else NotChecked (a guard such as
    `s.Lines.Length > 0 && s.Lines[0]…` is never run). Code rules the generator could not split run their own `Applies` on
    demand unless it takes the `RuleContext` (then `Unknown`).
  - **Actual / missing:** actual = the field by name through the schema (`IsLineField` picks the line schema), None for a member
    that is not a field. Missing for Failed / WouldFail on ordering templates over numbers or amounts of one type: ≥ / > →
    value − actual, ≤ / < → actual − value, typed as the operands (Money stays Money). Texts: `Missing` ("faltam {0}"),
    new `MissingStrict` ("faltam mais de {0}"), `Excess` ("excede em {0}"), `ExcessStrict` ("precisa baixar mais de {0}"; also
    a band's exclusive top), `CheckWithActual` ("{0} ({1})"), `CheckWithMissing` ("{0} ({1} · {2})"), `CondIn`
    ("requer {field} em {0}"), en + pt. The 12x check reads "requer Total ≥ R$ 1.000,00 (atual R$ 940,00 · faltam R$ 60,00)".
  - **`IsLineField` (⚑RX10):** `ConditionInfo` gains `IsLineField` and `ReadsBase` as init members (the positional shape is
    unchanged); the generator's splitter knows which parameter a member is read from and emits `{ IsLineField = true }`; the
    Dynamic compiler marks `{"line": …}` reads outside aggregates. Condition texts of line fields now use the line schema's
    field key (`sale.line.Category`), which was also wrong in RX-P1's not-applied lines.
  - **Tables (⚑RX11 as revised):** a table key gives the row the evaluation selected (all Passed) or the closest row; a row ref
    gives that row. One check per `[When]` cell that is not `Any`: Value / `Is` → `=`, `Not` → `≠`, `In` → `CondIn` with the
    list, bands → between / ≥ / <; later cells compared with the cell's own semantics (half-open band). `TableInstance` gains
    internal `MatchRow` / `ConditionOf`.
  - **Dynamic rules (⚑RX12):** `RuleExplainFn<TS>(in TS s, int line, in RuleContext c)`; the evaluator passes the running
    context (built inside `NoteNotApplicable`, so trace Off does not build it), and Rules.Dynamic's explain uses its base and date:
    a `$base` condition that holds is no longer reported failed. The compiler emits a program for the non-literal side of a
    comparison (`sum(Lines.Quantity) >= 10`) and the descriptor gains an optional `RuleOperandFn<TS>` that runs it, so the check
    shows "atual 7". `ReadsBase` marks conditions that read `$base` (`RuleExpressions.BaseName`, declared once).
  - **Explanation:** not-applied lines whose conditions were false carry `ExplanationLine.Conditions` (built with the trace's
    failing index) and their `Detail` is the failing check's `Format` with actual and distance. One existing expectation changed:
    "requires Category ≠ services" → "requires Category ≠ services (currently services)".
  - **`[Sensitive]` (⚑RX26):** no new code path: actual values are `RawValue`s of the field's type, formatted through the catalog,
    so the UI catalog shows them and `MessageCatalog.Masked` (⚑LZ25) writes their mask, in `RuleConditions.Format` and in
    `Explain` details alike. The AI form (`WhyReport` JSON, RX-P4) will format with the masked catalog.
  - **Generator:** `ConditionModel` gains `IsLineField` / `ReadsBase`; the explain lambda takes the context; a non-split
    `Applies` that takes the context emits `ReadsBase = true`.
  - **Tests:** Rules 105 (+10 `ConditionTests`: the 12x checklist in pt and en; an applied rule all Passed; guarded operand
    NotChecked; same-named line / situation `Category` by `IsLineField` + strict `>` "mais de"; table closest row with a Value
    and a Band cell, below and above the band; `In` cell of the doc-12 table's selected row; hand-written table explains the
    column; not-applied line carries the checklist; `[Sensitive]` actual shown with the UI catalog and masked with
    `catalog.Masked`; foreign / unknown handles → null. Fixtures in their own rule sets `sale.why`, `why.order`, `why.member`,
    so the pinned `SaleRules` fingerprints did not move), Dynamic 25 (+4: `$base` condition Passed with a Full trace and on the
    traced on-demand checklist; Unknown + WouldFail without a trace; aggregate actual 7; dynamic line rule `IsLineField` and
    "6 short"), Generator 30 (+2: `IsLineField` / `ReadsBase` / explain-with-context emission; `GetCondition` emission for Value and
    Band cells and no `TryDescribeWhen`), Data 19.
  - **Allocations / benchmark:** the allocation test is unchanged and green; checklists are cold path. `TraceLevelBenchmarks`,
    committed code (`git archive HEAD` copy) and RX-P2 run back to back, 15 iterations, 5 warm-up. A first build that created
    the explain context in `ProcessGroup` measured Off 3.20 → 3.45 µs and 3.00 → 3.16 µs in both orders; after moving it into
    `NoteNotApplicable`, two old/new pairs: Off 3.14 → 3.09 µs and 3.10 → 3.46 µs (± 0.28 µs, noisy), Applied 3.82 → 4.02 /
    3.83 → 3.88 µs, Full 4.49 → 4.62 / 4.76 → 4.49 µs; allocated identical in every run (2.96 / 8.72 / 12.06 KB).
  - **Dependents:** Cqrs (17 + 3 + 26 with 1 skipped + 11), Jobs 176 + Hub.Worker 20 + AOT smoke (published win-x64, 0 IL warnings,
    runs "AOT smoke OK"), Rules.Admin builds, Rules.Admin.Tests 29, Messaging.Tests 192 (2 skipped), Offline.Rules builds
    (NU1510 off), `_ignore/SaleScenario` builds and runs (not-applied lines now read "Pix — requer Payment = Pix (atual
    CreditCard)").
  - **Left / follow-ups:** the code-rule splitter still rejects operands that read the `RuleContext` (`s.Total >= c.Get(Min)`), so
    such rules stay one custom condition; letting it split them (with `ReadsBase` for `c.Base`) is a small follow-up. A strict
    `>` that misses by zero reads "faltam mais de 0" (correct, unusual). `ExplanationLine.WhatIf` is RX-P5. Next RX-P3 (per field).

## 2026-11-21 · docs · decided

- Decisions: user decided ⚑RX1, ⚑RX2, ⚑RX3, ⚑RX23, ⚑RX34 (RX-P0); ⚑RX4–RX7, ⚑RX16, ⚑RX24 with ⚑LZ40 (RX-P1); ⚑RX8–RX10, ⚑RX12, ⚑RX26; changed ⚑RX11 (RX-P2); ⚑RX14 settled by ⚑LZ28

### Detail

- **2026-11-21 — RX-P2 decisions:** ⚑RX9, RX10, RX11, RX12, RX26 approved as recommended; ⚑RX8 approved on condition that a union
  be weighed for the check model first. Before building, the user was shown both shapes and chose:
  - **⚑RX8: enum `ConditionState` + flat `readonly record struct ConditionCheck(Info, State, Actual, Missing)`** over a `closed`
    record hierarchy (one case per state). Reasons: `Actual` / `Missing` stay optional inside `Failed` anyway (an expression
    operand has no actual, an `=` has no distance), so the hierarchy would only remove the fields where they can never apply;
    `RawValue.None` is the existing "no value" convention; no object per check; it would have been YFex's first `closed` type.
    (A `union` declaration was not a candidate: the cases are related types of one assembly, which the skill models as a closed
    hierarchy.)
  - **⚑RX11 revised: reuse the generated `GetCondition(row, column)` → `ConditionCell`** (Match kind / values / band bounds, built
    for the `Complete` gap check in Phase 3) instead of adding `TryDescribeWhen` + `CellCondition`, which would have described
    the same cell twice. 04 §1 was wrong that a row's cell could not be read. Hand-written tables keep the default `Unknown` cell
    and explain the column ("requer outro {field}").

- **2026-11-21 — RX-P1 decisions approved** as recommended: ⚑RX4 sealed-record `ExplanationLine`; ⚑RX5 `RuleRelation` list,
  Stack cap as `CappedByGroup` + `GroupRef`, `StackedWith` derived by the explanation, the never-produced `StackedWith` /
  `ClampedByGuardrail` note cases deleted; ⚑RX6 `CompileNote` gains rule/table index and requested/clamped values (and the
  trace entry its real rule code, group and stage — today it uses the parameter key); ⚑RX7 tier label = tier field title +
  value, depth 0 `RuleText.TierCode`, row label `RuleText.Row`; ⚑RX16 `PathSegment(Kind, WhyKey, Text)`; ⚑RX24 + ⚑LZ40 one
  `[Messages] RuleText` class in YFex.Rules with en + pt-BR files replacing the `RuleMessages` switch (`rules.decision.mismatch`
  to YFex.Cqrs); ⚑WH1 = core `src/YFex/Reasons`, RX-P1 adds only `WhyKey`. RX-P1 built in its own session.

## 2026-11-21 · RX-P1 · committed

- Built: core `WhyKey`; YFex.Rules explanation lines with groups, paths, tiers, relations, guardrail notes, `RuleText` messages; YFex.Cqrs `CqrsText`
- Commits: YFex.Rules 265e391, YFex.Cqrs f67b742, YFex.Messaging 93e10c0, YFex 0aca245
- Decisions: followed ⚑RX4–RX7, ⚑RX16, ⚑RX24, ⚑RX34

### Detail

- **2026-11-21 — RX-P1 built** (⚑RX4–RX7, RX16, RX24 + ⚑LZ40, ⚑WH1 `WhyKey`, the ⚑RX34 `GroupRef` part; committed: YFex.Rules 265e391, YFex.Cqrs f67b742, YFex.Messaging 93e10c0):
  - **Core (⚑WH1):** `YFex.Reasons.WhyKey`, a value object over `{scheme}:{id}` (scheme `a-z0-9-`, id without white space;
    `Create(scheme, id)`, `Scheme` / `Id` spans, `HasScheme`, `TryCreate`, `ISpanFormattable`, `IUtf8SpanFormattable`,
    `ISpanParsable`, `ILogValue`, `[JsonConverter]` writing the text). Nothing else of the reason model yet (RX-P4).
  - **Lines (⚑RX4):** `ExplanationLine` is a `sealed record` with init members (Title, Detail, Description, Kind, Rule,
    Stage, Group, GroupTitle, Field, LineIndex, Amount, Direction, TierLabel, Related, Path; `Conditions` / `WhatIf` left for
    RX-P2 / RX-P5). Kinds `Options` and `Denied` added. `Explanation` gains `Violations` (one line per decision violation,
    Denied / Warning by severity, with `SourceOf`'s rule and the field); blocked candidates no longer appear in `NotApplied`.
    Limit lines and the new options lines (`rules.explain.options`, plural) carry `Field`; approval lines carry the reason's
    field and the permission title (`perm.{id}`).
  - **Groups (⚑RX34):** `GroupRef(RuleSetRef RuleSet, string Name)`; `RuleGroup.RuleSet` (set by the definition builder) and
    `RuleGroup.Ref`, so `line.Group == SaleRules.Installments.Ref`.
  - **Relations (⚑RX5):** `RuleRelation(Kind, Other, Text, Group, From, To)`, kinds SupersededBy, Supersedes, CappedByGroup,
    CappedByRule, StackedWith, ClampedByGuardrail, DisabledByTier, LimitedAlsoBy. A Stack cap is now `CappedBy(default, …)`
    (no rule owns it; no `RuleRef(groupName, …)` is produced anywhere); `CappedBy.IsGroupCap(adjustedRule)` reads both that and
    the group-name form of adjustments stored before, and the explanation takes the group from the rule's own group.
    `StackedWith` is derived (other applied adjustments of the same Stack group and line); `Supersedes` / `SupersededBy` and
    `LimitedAlsoBy` come from the trace (Full / Applied). The never-produced `StackedWith` / `ClampedByGuardrail` note cases
    are deleted (re-checked: nothing in `C:\Dev\YFex` created them); `ResolutionNoteKind` keeps `CappedBy = 1`, `ApprovedBy = 4`.
  - **Guardrails (⚑RX6):** `CompileNote` gains `Source` (`RuleSource` of the code rule / table), `Requested` and `Clamped`
    (parameter values with a raw form). Parameter notes now carry the rule code in `Code` and the parameter key in `Detail`
    (was the key in `Code`). The Full-trace entry of a compile note names the real rule (`RefOf(source)`: version, data
    version; a rejected row's id), its group and stage. Explanation: `ClampedByGuardrail` on that rule's lines ("limitado pela
    trava de 15%", From/To), no trace needed (notes live in the compiled set); the `Overridden(0)` guard entries are no longer
    shown as "not applied".
  - **Texts (⚑RX7):** tier label = `RuleText.Tier` ("{field} {0}", field key = the tier field) with the situation's value at
    that depth ("Loja s1"), depth 0 → `RuleText.TierCode` ("Padrão" / "Default"); a code rule's depth is the most specific tier
    of its parameter values in force (its `RuleRef.Tier` stays 0, as `RuleRef` documents); row label `RuleText.Row` (1-based
    position in the version in force). Stage, group and rule-set titles from the LZ10 keys with the humanized last segment as
    fallback; description `{code}.description` or null. Rule titles outside applied lines render their `{0}` empty and trimmed
    ("Pix {0}" → "Pix"), which also fixes the raw `{0}` the not-applied lines showed before.
  - **Paths (⚑RX16):** `PathSegment(Kind, WhyKey Key, Text)`, `ExplanationPath` (≤ 7, `Segments`, `Find`, `Contains`, value
    equality; `ToString` joins with " › " for diagnostics). Order: rule set › stage › group › line › rule › row. Keys
    `ruleset:sale`, `stage:sale/limits`, `group:sale/Installments`, `line:0`, `rule:sale.installments`,
    `rule:sale.installments#{row id N}` (schemes declared once in `WhyScheme`). Doc-12 sale:
    "Venda › Limites › Parcelamento › Tabela de parcelamento › linha 2".
  - **Messages (⚑RX24, ⚑LZ40):** `[Messages] RuleText` (public, `Tracing/RuleText.cs`) with `Messages/texts.json` (en) +
    `texts.pt.json`; the generated module keeps the name apps chain (`YFexMessagesClass` = `YFex.Rules.RuleMessages`), so
    `RuleMessages.Instance` still works. It replaces the hand-written switch and `RuleEngineCodes` (callers use
    `RuleText.X` / `RuleText.Keys.X`): limit and table codes, `rules.sealed`, condition templates, trace and explain phrases,
    and the new Between, Missing, Actual, WouldPass, Row, Line, Tier, TierCode, relation texts (AlsoLimited, Stacked,
    Guardrail, …) and WhatIfSummary, all with typed arguments. Engine literals moved to it: evaluator `[Requested]` codes,
    `FrozenTable`, `TableGaps`, `ApplicabilityIndex`, Rules.Dynamic `RuleCompiler`. An app overrides a phrase through its own
    `messages` entry (test). `rules.decision.mismatch` → `[Messages] CqrsText.DecisionMismatch` in YFex.Cqrs (`MessageKey<long,
    long>`, en + pt files, module `CqrsMessages`; Cqrs now references the Localization generator).
  - **Allocations / benchmark:** explanations are cold path; nothing on the evaluation path allocates more (the Stack cap note
    lost a `RuleRef` built from the group name, no object). Allocation test unchanged and green. `TraceLevelBenchmarks`, committed
    code and RX-P1 built side by side and run back to back (15 iterations, 5 warm-up): Off 3.25 → 3.19 µs, Applied 4.27 →
    3.91 µs, Full 4.73 → 4.88 µs (noise both ways); allocated identical, 2.96 / 8.72 / 12.06 KB.
  - **Tests:** Rules 95 (+14: `ExplanationLineTests` — Exclusive loser ↔ winner, group / stage / tier / description in pt and
    en, code-rule path and keys, table-row path ending with the row, line-rule path with the item, tier labels depth 0 and 2,
    disabled at a tier, guard-clamped parameter, also-limited, options lines, violation and approval lines, app override;
    `StackExplanationTests` — CappedByGroup, StackedWith both ways, no group `RuleRef`, stored group-name notes still read as a
    group cap; the guard test of `EngineScenarioTests` now expects the rule code, group and stage instead of the parameter key),
    Dynamic 21, Generator 28, Data 19; core `WhyKeyTests` 14. Dependents: Cqrs (4 test projects: 17 + 3 + 26 + 11), Rules.Admin
    29, Messaging 192, Jobs 176 + AOT smoke (published win-x64, 0 IL warnings, runs), Offline.Rules builds (NU1510 off),
    `_ignore/SaleScenario` builds and prints every line with path, group, tier and relations.
  - **Left / follow-ups:** `RulePublishCodes` (`rules.publish.*`) still have no texts and stay constants; the Rules generator
    still emits the `rules.cond.*` strings into generated descriptors (data, matched by the module); next RX-P2 (conditions).

## 2026-11-21 · RX-P0 · built

- Built: YFex.Rules: limit and violation sources, generated rule keys
- Decisions: followed ⚑RX1, ⚑RX2, ⚑RX3, ⚑RX23, ⚑RX34

### Detail

- **2026-11-21 — RX-P0 built** (⚑RX1, RX2, RX3, RX23, RX34; YFex.Rules):
  - **Handles (⚑RX34):** `RuleKey(RuleSetRef, RuleSourceKind, Index, Code)`; the generator emits `SaleRules.Rules.X` (one per
    code rule, next to `RuleIds`, with `///` docs); `TableRef<TRow>` gains `Index`, `Key` and an implicit conversion to
    `RuleKey`, so `source.Is(SaleRules.Tables.InstallmentTable)` builds. `RuleRef.Is(RuleKey)` compares the stored code (works
    for stored adjustments). `GroupRef` is left for RX-P1, where explanation lines use it.
  - **Sources (⚑RX1, RX2):** `RuleSource` (8 bytes: kind in the top 2 bits of the index, row, line; `default` = none) with
    `Is(RuleKey)`. Kinds `CodeRule` / `Table` / `RuntimeRule` instead of one owner number: the compiled set numbers tables after
    the runtime rules (`Rules.Length + t`) while the generated `RuleIds` number them after the code rules, so a single owner id
    would compare wrong as soon as a tenant publishes a dynamic rule. `FieldLimit` gains `MinSource`, `MaxSource`,
    `OptionsSource`, `OptionsMerged` (grants combined, saturating at 255), `MinExceed`, `MaxExceed` and one
    `ApprovalPermission` (the maximum's when both bounds need approval). `Decision` keeps the compiled set instead of the rule
    array: `LimitOf(field)` (an `[Output]` handle converts to the field ref), `RefOf(in RuleSource)`.
  - **Violations (⚑RX3):** `Decision.SourceOf(i)` from a source array parallel to `Violations`, allocated only when there are
    violations: Deny / Warn directives and `[Requested]` checks (the limit's winner) record theirs.
  - **Fingerprint (⚑RX23):** unchanged; a golden test pins three sale fingerprints captured on the code before the change.
  - **Also:** explanation limit lines now carry the `RuleRef` of the bound's source (was `default`); the engine's ref helpers
    moved to `CompiledRuleSet` (`RuleRefOf`, `TableRowRef`, `SourceOf`, `RefOf`), shared by the evaluator and the decision.
  - **Generator bug fixed (found by the new benchmark):** a condition with a type in a type-only position
    (`s.Total >= new Money(1000)`, a cast) crashed the Rules generator with `InvalidCastException` (CS8785, no output at all);
    the splitter now rewrites type names as `TypeSyntax`. Generator test added. The 06 §1.1 rule hit it.
  - **Allocations:** a decision without violations allocates no new object; `FieldLimit` grows from 104 to 160 bytes (the plan
    estimated ~40 per limit; the nullable permission is 24). The allocation test's sale: 2 496 → 2 672 bytes (budget 2 500 →
    2 750, arithmetic in the test).
  - **Benchmark** (new `TraceLevelBenchmarks`: two groups, a stack cap, a table with two limits, three lines; in-process
    BenchmarkDotNet, 15 iterations; old and new code measured back to back because the machine drifted ~1 µs between
    sessions): trace Off 4.08 → 4.30 µs (+5 %), Applied 5.30 → 5.59 µs (+5 %), Full 6.37 → 6.88 µs (+8 %); allocated
    2.84 → 2.96 KB, 8.60 → 8.72 KB, 11.95 → 12.06 KB.
  - **Tests:** Rules 81 (+10 `RuleSourceTests`: keys, table row source, most-restrictive winner across a rule and a table,
    output limit, exceed and permission, violation sources, LeastRestrictive winner, grant count, golden fingerprints, empty
    limit), Dynamic 21 (+1 runtime-rule source and tier), Generator 28 (+1), Data 19. Dependents build and pass: Cqrs,
    Rules.Admin 29, Messaging 192, Jobs 176, Offline.Rules (built with NU1510 off: an existing restore warning-as-error in
    Installations/Networking), `_ignore/SaleScenario` runs; Jobs AOT smoke publishes with 0 IL warnings and runs.
  - **Next:** RX-P1 (lines: ⚑RX4–RX7, RX16, RX24 with ⚑LZ40).

## 2026-11-19 · docs · built

- Built: 14 proposed (explanations for the UI "why" component, ⚑RX1–RX42), asked for by the YFex.UI why-component plan (⚑WH1–WH12)

## 2026-10-15 · D-P4b · built

- Built: signed rule data hooks (offline Phase 2, F6), additive: `IRuleDataSigner`, `IRuleDataVerifier`, `GetSignedRuleData`, verifying sync and cache; by the YFex.Offline session
- Tests: Rules.Admin.Tests 30/30

### Detail

Done by the YFex.Offline Phase 2 session (no Rules session was running; additive only, offline 11 section 1). Purpose: rule data a device
loads offline must be what central published (offline 05 section 2.1, scenario 09 S4). Rules.Admin gains hooks only; the signing and the
verification with version floors live in `YFex.Offline.Rules` (signed bundles of kind `rules.data`), so Rules references no
Installations/Offline code.

| Change | Where |
|---|---|
| `IRuleDataSigner` (central, signs a version once), `IRuleDataVerifier` (device, batch, `received` vs cached), `RuleDataCheck`, `SignedRuleData` — in **YFex.Rules** so an implementation needs no RPC/MemoryPack (AOT-clean) | new `YFex.Rules/Hosting/RuleDataSigning.cs` |
| `ISignedRuleDataCache`, wire `SignedRuleDataPayload` | new `YFex.Rules.Admin/RuleDataSigning.cs` |
| Query `RuleAdmin.Queries.GetSignedRuleData(RuleSet, AfterVersion)` + `GetSignedRuleDataHandler` (NotFound without a signer), baseline (view requirement, cacheable, invalidated by every publish), local invoker | `RuleAdmin.cs`, `RuleAdminHandlers.cs`, `RuleAdminSetup.cs`, `RuleAdminAuthorization.cs` |
| `RulePublisher(..., IRuleDataSigner? signer = null)` signs each new version after the store append | `RuleAdminHandlers.cs` |
| `RuleSetSync(..., IRuleDataVerifier? verifier = null)`: with a verifier it fetches `GetSignedRuleData`, applies/caches only `Valid` versions, lists the rest in `Refused` | `RuleAdminSetup.cs` |
| `KeyValueRuleDataCache(..., IRuleDataVerifier? verifier = null)` implements `ISignedRuleDataCache`: signed forms under `yfex.rules.signed/{set}/{version:D19}`, re-verified at every `LoadAsync` (refused → `Refused`), pruned together; `AddYFexRuleSetSync` passes a registered verifier | `RuleAdminSetup.cs` |

Without a signer/verifier nothing changes (same queries, same cache keys). Tests: Rules.Admin.Tests 27 → **30** (`SignedRuleDataTests`:
sign once + serve, sync refuses a bad version, cache re-verifies after an on-disk edit); `AdminFixture` takes an optional signer.

## 2026-09-30 · D-P6b · built

- Built: `YFex.Rules.Dynamic` (JSON rules with arithmetic, built-in / app / contract functions) and the engine hook
- Decisions: user decided D-P6b and D-P6c now, Fiscal (D-P6a) deferred (⚑D45); JSON-only authoring; runtime rules join opt-in groups
- Next: D-P5 (Avalonia) last, after a reusable table/grid design (the user's order)

### Detail

User decisions (2026-09-30): do `YFex.Rules.Dynamic` and the AI schema export now; **Fiscal migration (6A) deferred**. Rules are
authored as **JSON only** for now (a simpler end-user syntax comes later). Runtime rules may join a group only when the group
**opts in** (`RuleGroup.Dynamic` policy). The language **includes arithmetic and functions** — built-ins, app/domain functions
written in C#, and **abstract (contract) functions** a library declares and a domain implements. **YFex.Capabilities
integration included.** Specs persist like tables (IRuleStore / device cache over YFex.Persistence) and compile once per version.

**B1 — engine hook (YFex.Rules).** `RuleDataKind.Rule = 4`; `IRuntimeRuleCodec<TS>` (Validate / Canonicalize / Decode) plugged
with `host.UseRuntimeRules(codec)`; `RuntimeRuleSnapshot<TS>` carries an ordinary `RuleDescriptor<TS>` template.
`CompiledRuleSet` now owns a merged rule list: code rules (same indices), then the runtime rules in force for the tier path /
date (per code: most specific tier allowed by the group's policy; `MaxRules` per group; code collisions ignored), with per-rule
tier + data version; table owner ids = `Rules.Length + t`. Overrides (Disable/Enable) work on runtime rules. `Decision` keeps the
compiled rule list (explanations of runtime rules). `RuleGroup.Dynamic = new DynamicRulePolicy(editableAt, DynamicDirectives
allow, maxPercent, maxAmount, maxRules)`. `IRuleSetHost.ValidateRule/AcceptsRuntimeRules`; `Canonicalize(Rule)`; simulation and
sync decode runtime rules through the host's codec. New `CompileNoteKind.RuntimeRuleIgnored`. The applicability index covers
code rules only.

**B2 — `YFex.Rules.Dynamic`** (new, layer 1.5: → YFex.Rules + YFex.Persistence):
- Model: `Expr` (literal, var, line, + − × ÷ neg, comparisons, and/or/not, in, between, isSet, if, coalesce, aggregates over
  lines sum/count/any/all/minOf/maxOf, function calls), `DirectiveSpec` (deny, warn, limit, grant, decrease, increase, approval —
  values may be expressions), `RuleSpec` (code, group, priority, when, then, messages per culture, description).
  `RuleSpecJson` (JsonLogic-like, hand-written reader/writer, canonical key order), `ExprText` (readable text for traces/AI).
- Types: `DynType` = RawType (+ enum field). Literals take the type they are compared/combined with (`"Pix"` → enum value,
  `500` → Money 500). Arithmetic: numbers; amounts + − same type; amount × ÷ number; amount ÷ amount = ratio. Specials
  `$base` (rule set amount), `$effectiveDate`, `$lineIndex`. A line field outside an aggregate makes it a per-line rule.
- Functions: `RuleFunction` (name, parameters, return, generics T/U with `Comparable/Numeric/Amount` constraints, description,
  category, implementation) + `FunctionCatalog` (layered, `With`, `Implement`, `Unimplemented`, `Version` hash). Built-ins: abs, min,
  max, clamp, round, floor, ceiling, percentOf, lower, upper, trim, length, contains, startsWith, endsWith, year, month, day,
  dayOfWeek (ISO), addDays, daysBetween, date. Null in → null out; never read clocks.
- `[RuleFunctions]`/`[RuleFunction]` (YFex.Rules.Generator `FunctionGen`): a static partial class → `All`; a partial interface of
  `static abstract` methods → `Contracts` + `Implement<TImpl>()` (static dispatch, no reflection). Diagnostics YFR0040–0044.
- Binder (publish checks with JSON paths, e.g. `then[0].decrease.percent`, `when.==[1]`): unknown/unexposed fields, enum
  literals, types, arity, generic constraints, nested aggregates, closed group, tier not allowed, directive family not allowed,
  literal over cap, unimplemented contract, size limits (500 nodes, depth 32, 20 directives). Codes `rules.dynamic.*`.
- Compiler → postfix `DynProgram<TS>` (constants, short-circuit jumps, per-line sub-programs for aggregates) interpreted over a
  pooled `RawValue` stack and `TS.Read/ReadLine`; total (÷0/overflow → null). One program per top-level `and` operand → trace
  "why not" names the failing condition (`rules.cond.<op>` templates for "field op literal", else `rules.cond.expr`).
  Adjustments are clamped to the policy caps at evaluation; negative/null sizes emit nothing.
- `DynamicRules<TS>` (the codec): validate, canonicalize, decode; in-memory compile cache keyed by (rule set code version,
  situation schema hash, function catalog version, payload) — a code/function change never reuses a stale compilation;
  `DynamicRuleMessages` (`IMessageSource` of the specs' messages; key "name" = the rule code).
- Measured (Release): compile ≈ 60 µs per rule (parse ≈ 15 µs) once per version; a dynamic rule whose condition is false adds
  ≈ 0.4 µs to an evaluation; applied simple rule ≈ +2.6 µs (engine adjustment/allocation); complex (sum over lines + 2 functions)
  ≈ +9.5 µs vs 3.5 µs baseline. **Not built: a persisted compiled-program cache** — the specs are already persisted (store +
  device cache); recompiling 500 rules costs ≈ 30 ms at startup, not worth a second binary format.

**B3 — Admin.** `RuleAdmin.Commands.PublishRule(RuleSet, RuleCode, TierPath, BaseVersion, EffectiveFrom, Spec, Note)`,
permission `RuleAdminOptions.RulePublishPermission` (default `rules.dynamic.publish`); Simulate/diff/audit/sync work for the new
kind unchanged; `GetRuleDefinition` returns the stored spec for runtime-rule refs.

**B4 — authoring catalog.** `dynamic.CatalogJson(set)`: fields (+ enum options), line fields, specials, operators, functions
(signature, description, category, implemented), open groups (stage, tiers, directive families, caps, max rules).

**C1 — JSON Schema of validatable types (YFex.Validation).** Generated `IValidatable<T>.Shape` (`TypeShape`/`MemberShape`: JSON
kind, nullable, app value type, enum codes+values, nested shape, array element, CLR type via `typeof`). `JsonSchemaWriter`
(draft 2020-12): Required → `required` (Warning-only and conditional requirements are not), lengths, bounds (dates:
`formatMinimum`), step → `multipleOf`, options → `enum`, format → `format`/`x-format`, `x-type`; `Merge(static, live)` (most
restrictive — e.g. a command's rules + the current decision); `JsonSchemas` registry by CLR type (`TryGet`, `TryGetShape`) filled by
the module initializer. Not exported: `[Pattern]` regexes (not in FieldConstraints).

**C2 — situations and rule sets (YFex.Rules).** `SituationJsonSchema.ToJson<TS>(decision?)` (exposed, non-derived fields; lines as
an array; decision limits/options as minimum/maximum/enum). `RuleSetDescription.ToJson(set, compiled?, catalog?, culture?)` —
stages → groups (resolve, runtime-rule policy) → rules (code/runtime, display name, sealed, tier, readable conditions) and tables.

**C3 — rule-spec JSON Schema.** `dynamic.SpecJsonSchema(set)`: `$defs` expr/var/line/op/call/directive specialized to the rule
set (field-name enums, implemented functions with arity, open groups, allowed directive families) — LLM structured output; the loop
is generate → `dynamic.Check` (violations with JSON paths) → Simulate → a person publishes.

**C4 — YFex.Capabilities** (other repo; additive): `CapabilityDescriptor.ParametersSchema` / `ActionDescriptor.ParametersSchema`
(optional, appended); `CqrsCapabilitySource` fills them from `JsonSchemas` and builds `ParameterDoc`s from the generated shape
(declared types, required from the rules) instead of reflection; messages without validation keep the reflected parameters.
The Capabilities.Cqrs test project references the Validation generator. (YFex.Capabilities had unrelated uncommitted work from
2026-09-25 — not touched beyond these appends.)

Deviations / open:
- Dynamic messages: the latest decoded version of a rule wins ([validation 10 §4](../validation/10-messages-localization.md) asks for versioned texts per decision) — keep old specs
  addressable via `GetRuleDefinition` meanwhile.
- Rule-set derived fields (`DerivedField.After`) are not readable from dynamic rules (situation `[Derived]` fields are); limit/grant
  target situation fields only.
- "Why not" of dynamic rules evaluates `$base` as null (the explain delegate has no running base).
- End-user text syntax, Composer authoring UI, versioned function catalogs per tenant: later. Fiscal (6A): deferred by the user.

Tests (all green): Rules 64, Rules.Generator 27 (+6 functions), Rules.Admin 22 (+3 PublishRule), Rules.Data 15, Rules.Dynamic 19
(new: spec → evaluation, trace/explanation, line rules, arithmetic + functions + aggregates, cap clamping, publish checks with
paths, tiers + overrides, effective dates, contracts, compile-once + canonical JSON, text, null-safe division, generated
functions ×3, AI schemas ×4), Validation 62 (+4 JSON Schema), Validation.Generator 50, Capabilities 28 + Cqrs 7 (+2) + Generator 5.

## 2026-09-30 · D-P4b · built

- Built: runtime rule editing: SQL store in `YFex.Rules.Data`, audit, what-if simulation, device cache, 4a leftovers

### Detail

Baseline = the counts at the end of "Domain-agnostic refactor". User decisions for this step (2026-09-30): the SQL store lives in
a new **`YFex.Rules.Data`** project (→ YFex.Rules + `C:\Dev\YFex\YFex.Data`); do the 4a leftovers, the what-if simulation and
the audit now. Event sourcing for rule data was discussed: kept as an optional future `IRuleStore` adapter (YFex.EventSourcing
references Cqrs/Messaging/Rpc — layer-1 YFex.Rules can't; its offline sync targets client-authored events, while rule data flows
server → device and devices prune; its concurrency is per stream = per rule set, publishing is per table/tier).

**Already built before this step, never logged (4b work of an earlier session):**
- `YFex.Rules/Hosting/RuleStore.cs` — `IRuleStore` (immutable versions, numbered per RULE SET, optimistic concurrency per stream
  `RuleDataKey(RuleSet, Kind, Code, TierPath)`), `InMemoryRuleStore`, `RuleTierPaths` (stored tier-path text), `RuleDataCodec`
  (parameter / override JSON documents).
- `RuleSetHost` hot swap (`Publish`, `Apply(record)`, `LoadAsync(store)`, last-N `RuleData.With(snapshot, keepPerCode)`) and the
  non-generic admin view `IRuleSetHost` (`ValidateTable/Parameters/Override`, `DefaultRowsJson`).
- `YFex.Rules.Admin` (D33): `RuleAdmin` commands `PublishTable/PublishParameters/SetRuleOverride/ApproveDecision`, queries
  `GetRuleData/GetDataVersions/GetDataVersion/GetRuleDefinition`, event `RulesetPublished`; `RulePublisher` (authorize →
  validate → append → apply → notify), `IRuleTierGuard`, `RuleSetRegistry`, `RuleSetSync` (client), `RuleAdminBaseline`,
  `AddYFexRuleSet/AddYFexRulesAdmin/AddYFexRuleSetSync`, `LocalHandlerInvokerRegistryBuilder.AddRuleAdmin()`. 10 tests.

**Store contract.** `IRuleStore.LoadAsync(ruleSet, afterVersion, ct)` (ascending; replaces `LoadAsync(ruleSet)`) and
`GetByVersionAsync(ruleSet, version)` (versions are unique per rule set; `GetRuleDefinition` no longer loads everything).

**Bug fixed — unstable row ids.** Payloads were stored as the editor sent them; rows without an `"id"` (every newly added row)
got a NEW random id on every decode, so server and clients disagreed on `RuleRef.RowId` and "rule as applied" could not find
the row. `IRuleSetHost.Canonicalize(kind, code, payload)` parses + re-writes a validated payload (ids assigned once, codec key
order); `RulePublisher` stores the canonical form.

**Audit (02 §4 "diff vs N").** `RuleDataDiff` (YFex.Rules, JSON-level, no typed rows needed): table rows matched by id,
`RowChangeKind` flags Added/Removed/Changed/Moved (moves = minimal set via longest increasing subsequence, so an insert doesn't
flag the rows it shifts), cells + row metadata compared by canonical JSON text (`ValueChange`); parameters/overrides compared
as flat objects. `IRuleAuditSink` (Admin, optional): `OnPublishedAsync(RulePublishAudit(info, diff))` for every accepted
version (diff vs the base version, or vs the code rows for a table's first version) and `OnRejectedAsync(key, actor, error)` for
every rejected attempt (unauthorized, invalid, conflict). Query `GetDataChanges(RuleSet, Kind, Code, TierPath, Version)` →
`RuleDataChanges` (diff vs the previous version of the stream; cacheable — versions are immutable).

**What-if (02 §4 (simulation before publishing)).** `ISituationSamples` (app: canonical situation bytes it stored, 03 §2) + `IRuleSetHost.Simulate(kind, code,
tierPath, draft, situations, maxExamples)` → `SimulationReport` (Evaluated; Changed = fingerprint differs — includes changed
limits/options, not only verdicts; VerdictChanged, NewlyDenied, NewlyNeedingApproval, FinalDelta in the amount type,
Unreadable, examples with before/after `DecisionSummary`). The draft replaces ONLY its own stream (`RuleData.Without`) and is in
force on every date; more specific tiers keep their versions. Query `Simulate(...)` (Admin): needs the same permission as
publishing that item, validates the draft first, reads samples from DI.
- Open: `RequireSimulation` table flag (02 §4 (simulation before publishing) "mandatory for flagged tables") not implemented; examples carry summaries, not
  explanations (the client can re-evaluate the situation bytes).

**Device cache + incremental sync (02 §4.4, [validation 11 §2.3](../validation/11-performance-aot-and-pitfalls.md)).** `GetRuleData(RuleSet, AfterVersion = 0)`. `IRuleDataCache` +
`KeyValueRuleDataCache` over the device `IKeyValueStore` (key `yfex.rules/{set}/{version:D19}` → MemoryPack `RuleDataPayload`;
prunes to the last N per stream but always keeps the version in force today). `RuleSetSync` rewritten: start = apply the
cache FIRST (offline restarts keep their versions) → fetch only versions after the last known one → cache → apply; every
`RulesetPublished` (ignored when already applied) and every reconnect (`INetworkStatus`, optional) repeats the incremental fetch,
so missed versions are caught up in order; one sync at a time (semaphore); `LastVersion(set)`, `SyncErrors`.
`AddYFexRuleSetSync(deviceCache = true, keepVersions = 16)` registers the cache over the app's `IKeyValueStore`.
- Note: the host's in-memory `RuleData.With(keepPerCode)` still prunes by count only (a long run of future-dated versions can
  evict the one in force); the device cache handles it — align if it matters.

**SQL store — new `YFex.Rules.Data`** (`YFex.Validation`, refs YFex.Rules + `../YFex.Data/src/YFex.Data`): `SqlRuleStore :
IRuleStore` over `YFexConnectionFactory` with plain ADO.NET commands (no Dapper/reflection in this code; the dialect gives the
parameter prefix + identifier casing). Table `yfex_rule_data`: PK `(rule_set, version)` (concurrent appends race for the number
→ the loser's insert fails and is retried, re-checking its base version → conflict if it was the same stream), `stream_hash`
(`StableHash64` of kind + code + tier path) + index `(rule_set, stream_hash, version)` (SQL Server index key limit), exact
columns still compared; dates as ISO text. `RuleStoreDatabase { Sqlite, Postgres, SqlServer, Oracle }` selects DDL/types;
`CreateTableScript(db)`, `EnsureSchemaAsync()`. Apps register it: `services.AddSingleton<IRuleStore>(new SqlRuleStore(factory,
new() { Database = RuleStoreDatabase.Postgres }))`.
- Tests: `YFex.Rules.Data.Tests` — one `RuleStoreContract` suite (numbering, conflicts, incremental loads, lookups, lossless
  round trip incl. typed tier values, concurrent appends on different streams / on one stream) run against `InMemoryRuleStore`
  AND SQLite, + DDL test = 15. Postgres/SQL Server/Oracle: DDL written, not executed here. YFex.Data row-level security is not
  applied to the rule table.

**Pre-existing bug fixed (Messaging.Rpc).** `LocalDispatcher.QueryAsync` let an `ErrorResultException` thrown by a QUERY handler
escape to the caller (commands already mapped it). It now returns the typed error (never cached) — the RuleAdmin read handlers
reject this way (`DemandView`, not found).

**4a leftovers.**
- `RowsJson`: was already done in 4a step 2 (generated `WriteRow/ReadRow` + `TableJson`) — the "open" note was stale.
- `Complete` gap check (02 §1.3): `ConditionCell` (untyped condition cell) + `IDecisionTable.GetCondition(row, column)` /
  `ConditionDomain(column)` (static VIRTUAL, defaults Unknown/null → hand-written tables still compile and get a warning),
  emitted by the generator (enum members / bool as closed domains). `TableGaps.Check` (called by `DecisionTable.Check` when
  `Schema.Complete`): per column the points that matter (closed domain, or listed values + "any other value"; band columns =
  intervals between all edges), points grouped by the rows covering them (a column no row distinguishes disappears from the
  message), odometer over groups with row bitsets, ≤ 1 000 000 combinations (else warning), ≤ 5 gaps reported.
  Codes `rules.table.gap` (error, path `Rows`, args: the input as text — e.g. `Channel = Store, Amount ≥ $100.00` — and the
  total) and `rules.table.complete-unverifiable` (warning); messages en/pt. Row effective windows are not considered.
- `SituationPathMap` (01 §14, YFex.Rules): immutable renames by template prefix on segment boundaries (`"Total"` doesn't touch
  `"TotalTax"`), longest match wins, indices kept (same number of `[]` required), `Map(FieldPath)` / `Map(ViolationList)`.
  `EnforceOptions.Paths`; `.MapSituationPaths(m => m.Path("Total", "Amount").Path("Lines[]", "Items[]"))` on both command
  builders (not queries — they never reject); `RulesStage` maps denied violations, approval-required violations and approval
  reasons.
- Applicability index (01 §12.1): `ApplicabilityIndex<TS>` built once per definition (`RuleSetDefinition.Index`). Conservative:
  situation-level rules only; split conditions `rules.cond.eq` / `.true` / `.false` on situation fields stored as
  EnumCode/Bool/Int32/Int64 with the SAME value kind as the constant; per field a `constrained` mask + value → allowed mask (two
  different constants on one field = never applies). The evaluator skips non-candidates and notes them exactly like a false
  `Applies`. Test switch `ApplicabilityIndex<TS>.Enabled`; equivalence test (400 random sales, full traces identical).
- Not done (by design, after v1): per-rule read masks for incremental UI evaluation (01 §12.3).

**Acceptance status (13 Phase 4, 4b part):** publish a new table version at runtime → next evaluation uses it (Admin tests);
old decisions keep their `RuleRef` versions (row ids now stable); offline: device cache + incremental catch-up (Admin tests);
server replay policies were covered in 4a.

Tests (all green): Rules 64 (+19: gaps 8, path map 9 incl. theory rows, applicability 2), Rules.Generator 21, Rules.Admin 19 (+9:
canonical ids, audit diff + rejection, `GetDataChanges`, minimal moves, simulate ×2, offline restart from cache, missed versions
caught up, cache pruning), Rules.Data 15 (new), Messaging 150 (+1 path map; +2 skipped), Messaging.Rpc 41, Validation 58,
Validation.Generator 50, State 358, YFex.Tests 65; Messaging.Rpc.AotSample builds.

Open after 4b: `RequireSimulation`; optional `EventSourcedRuleStore` adapter; SQL store only exercised on SQLite; Wolverine
handler discovery still doesn't know `IValidatedCommandHandler`/`IRuledCommandHandler` (from Phase 3/4a). Next: Phase 6
(Fiscal, `YFex.Rules.Dynamic`, AI schemas) — the user moved Phase 5 (Avalonia) to last because the table editor needs a
reusable table/grid design first.

## 2026-09-30 · D-P4a · built

- Built: YFex.Rules engine, generator, Cqrs rules stages, `YFex.Rules.Admin`
- Decisions: user decided ⚑D31–D34

### Detail

Decisions D31–D34 (README). Baseline = Phase 3 final counts + Messaging.Rpc.Tests 40 (after D29/D30).

**Step 1 — `YFex.Rules` runtime (4a tasks 2–7, engine side) — DONE.** New `YFex.Rules/src/YFex.Rules` (+ `YFex.Rules.Generator`
stub, `YFex.Rules.Tests`; all in `yfex.slnx` `/Validation/`). Folders: `Situations/` (attributes, `ISituation<T>`, schema, field
handles, canonical `SituationWriter/Reader`, `ScopeKey`, loaders/sanitizer), `Rules/` (`IRule` markers, `[Rule]`/`[Effective]`/
`[Sealed]`/`[RuleSet<T>]`, `RuleContext`, `RuleParameter<T>`), `Definition/` (stages, groups, `Resolve`, `Allocation` (D32),
`DerivedField`, `RuleDescriptor`, `TableBinding`, `RuleSetDefinition` + builder, `RuleCatalog`), `Directives/`, `Decisions/`
(`Decision`, `Verdict`, adjustments/allocations, approvals, `RuleRef`), `Tracing/` (trace, `Explanation`, `RuleMessages` en/pt),
`Tables/` (cells, attributes, `IDecisionTable`, versions, `FrozenTable`, publish checks), `Hosting/` (`RuleData` snapshots,
overrides, `CompiledRuleSet`, `RuleSetHost`), `Approvals/` (D34 tokens, `IDecisionBound`, `DecisionMismatchPolicy`, `EnforceOptions`),
`Engine/Evaluator.cs` (01 §7). YFex core gained `RawValueConvert` (generic non-boxing T ↔ RawValue, D20).
Proven first with hand-written generator-shaped code (`Rules.Tests/HandWritten/*`, the doc-12 sale) → 22 tests.

Deviations / decisions taken while implementing (all small; revisit if the user disagrees):
- `IRule<TS>` / `IRule<TS,TLine>` are **marker interfaces**: static abstract members can't accept the two documented method
  shapes (with/without `RuleContext`); the generator validates the shapes (YFR0010) and emits static-lambda adapters.
- `DirectiveWriter.Limit(field, min:, max:)` takes `LimitBound<T>` (implicit from `T`) — an unconstrained `T?` can't tell "no min"
  from `0`. Untyped variant for tables/dynamic rules: `LimitRaw`.
- `AdjustTarget.Named(key)` dropped (no base semantics defined); only `Line` and `Subtotal`. Positive amount = reduction,
  negative = increase (fees); never below zero.
- Line base / situation base are **declarative per rule set**: optional `static Money LineBase(in TS, in TLine)` /
  `static Money Base(in TS)` (engine stays business-agnostic — no built-in `Quantity × UnitPrice`).
- Trace case "Denied" is named **`Blocked`** (`Denied` is the Verdict case type; union cases must be distinct types).
- Hit policies `CollectMax/CollectMin` not implemented (Collect + the group strategy covers them); `Complete = true` gap analysis
  **deferred** (overlap + unreachable checks are implemented).
- `RuleOverrideAction` gained **`Enable`** (a store can cancel a tenant's Disable).
- `IDecisionBound.Approvals` is a list (one token per required permission) instead of a single `OverrideToken? Approval`.
- MostRestrictive/LeastRestrictive groups with several adjusting candidates keep only the smallest/largest adjustment; the
  others' non-adjust directives still apply.
- Fingerprint also hashes **derived field values** (two decisions differing only in `InstallmentValue` were equal — found by the
  determinism test).
- `DefaultRows` of a table: `ReadOnlySpan<Row> => [...]` of a non-primitive struct does not compile (CS9203, as 02 §1 warned) →
  convention `public static readonly Row[] DefaultRows = [...]`; the generator emits the explicit `IDecisionTable.DefaultRows` forwarder.
- D34 offline approvals: `DeviceOverrideTokenIssuer` (ECDSA P-256 device key) + `DeviceOverrideTokenVerifier` (device public keys
  via `IDeviceKeyStore`, per-permission `OfflineApprovalCap` on the requested value (arg {1} of the limit violation) + max age;
  always `Flagged`). Explicit `RequireApproval` directives (no requested value) are not approvable offline. **Security review still
  required.**

**Step 2 — `YFex.Rules.Generator` (4a tasks 1, 3, 6-conditions, 7) — DONE.** `[Situation]` → `ISituation<T>` (+ `Fields`,
`FieldIds` consts (cross-assembly binding), `Schema` with enum options, `Read`, `TryGetFieldId`, `ReadLine`, `AsOf`, `Scope`,
`AppendTo`/`Serialize`/`Deserialize`, `DiffMask`, `Hash`/`WriteTo`/`ReadFrom`); supported field types = scalars, enums, core value
types, single-scalar ids (`TenantId(string)`), `Nullable<>` of those, one `ImmutableArray<TLine>`. `[RuleSet<TS>]` + `[Rule]` +
`[DecisionTable<TS>]` → `Set` (Lazy), `Evaluate` (code-only / host), `CreateHost`, `Catalog`, `RuleIds`, rule adapters (both method
shapes), condition splitting with **fully-qualified rewrite** of each `&&` operand (`ConditionSplitter`; operands touching the
`RuleContext`/locals/private members → rule not splittable, YFR0016 info), tables (`Match`/`Band`/value cells, situation / line
(`"Lines[].X"` → line table) / rule-set derived field binding, row `[Validatable]` + guardrail in `CheckRow`, cell constraints in
the schema for the editor). Diagnostics YFR0001–0006, 0010–0017, 0020–0021, 0101–0106 (in-source locations → `#pragma` works).
Tests: `Rules.Tests/Generated/*` (the doc-12 sale written with attributes only; outcomes asserted identical to the hand-written
set) + `YFex.Rules.Generator.Tests` (15: clean emission, every error id, caching).
- Bugs found & fixed: enum-typed attribute arguments arrive as their underlying `byte` (DirectiveKind/HitPolicy/Exceed/ScopeKind
  were silently read as 0); pooled evaluation scratch nested in `Evaluator<TS>` broke when one thread evaluated two situation types.
- Rule-set conventions (additions): optional `static Money LineBase(in TS, in TLine)` / `static Money Base(in TS)`, optional
  `Allocation` / `Rounding` static members. Derived-field names are read from the `DerivedField.After(stage, "Name", …)` literal.
- Not done yet in the generator: `RowsJson` (row JSON for store/files/wire — lands with 4b's store), applicability index (01 §12.1,
  optimization), per-rule read masks for incremental UI evaluation (01 §12.3, after v1 per design).
- Counts: Rules.Tests 31, Rules.Generator.Tests 15.

**Step 3 — Cqrs stages 3–4 (4a task 8, D33, D34) — DONE.** `YFex.Cqrs` → `YFex.Rules`. Verbs on the command/query builders:
`.UseSituation<TS, TLoader>()` (loader from DI, else constructed) → `.Enforce(ruleSet, EnforceOptions?)` → `.OnDecisionMismatch(p)`
(typed: `Enforce` without a matching `UseSituation` throws at registry build). `Runtime/RulesStage.cs`: `RulesStage<TMsg,TS>` —
gather → evaluate through a DI-registered `RuleSetHost<TS>` for the same definition (else code-only) → Denied = `Error.Validation`,
NeedsApproval = every required permission needs a verified `OverrideToken` bound to the fingerprint (`IOverrideTokenVerifier` from DI;
**device tokens also need `IApproverDirectory`** to re-check the approver, else rejected) else `Error.ApprovalRequired`, fingerprint
mismatch per `DecisionMismatchPolicy` (Reject → `rules.decision.mismatch` violation; Escalate → `ErrorType.Conflict`; AcceptAndFlag →
`IDecisionAuditSink.OnFlaggedAsync`; UseServer). Queries run the stage but never reject (thin clients read decisions).
Wired in `LocalDispatcher` (queries + both command shapes), `ValidatingHandlerInvoker` (server/RPC/replay) and
`WolverineLocalDispatcher`, between authorize and context rules. Hand-off to handlers without touching the registration generator:
`DecisionContext` (AsyncLocal, pinned to the message instance, cleared for nested dispatches); the typed invokes of
`LocalHandlerInvokerRegistryBuilder` prefer `IRuledCommandHandler<TCmd,TResult,TS>` / `<TCmd,TS>` (declared in YFex.Cqrs);
other handlers read `IDecisionAccessor<TS>` (`DecisionAccessor<TS>` singleton). `Error` gained `Approvals` + `DecisionFingerprint` +
`Error.ApprovalRequired(...)`, `ErrorType.ApprovalRequired`; `RpcResultFormatters.Version` = **2** (v1 payloads still read).
Tests: `Messaging.Tests/Cqrs/RulesStageTests.cs` (+8: order gather→context→handler, deny, approval round trip incl. token reuse for
another outcome, mismatch policies, query + sanitizer, server invoker path, classic fallback, config error) → 149 (+2 skipped);
`Messaging.Rpc.Tests/WireFormatTests` (+1 approvals over MemoryPack) → 41. AotSample builds clean.
- Deviations: situation→message path mapping (`SituationPathMap`, 01 §14) not implemented — violations keep situation paths (name
  them like the message fields); Wolverine's handler discovery still doesn't know `IRuledCommandHandler` (use `IDecisionAccessor`).

**Step 4 — VM side (4a task 9, D31) + allocation budget — DONE.**
- `[ConstraintsFrom]` (YFex.Rules attribute, recognized by name in YFex.Validation.Generator — no reference): on an
  `[Observable] Decision<TS>` property the VM emitter (a) merges `decision.TryGetConstraints(path)` (situation or rule-set derived
  field NAMED like the VM property; new `Decision.TryGetConstraints(ReadOnlySpan<char>)`) into `IValidationSource.TryGetConstraints`,
  most restrictive with the static constraints; (b) implements the property's State hook: `Validation.ReplaceAll(Rule, 0,
  decision.Violations)` + `ConstraintsChanged("")` (`""` = re-read everything). `ConstraintsFrom` added to the generator's syntax
  pre-filter. Mapping by name only ([MapsTo] for situations not implemented).
- `[SituationSource<TS>]` (D31) in YFex.Rules.Generator (`SituationSourceGen`): per stored situation field — user method
  `__Situation_<F>()` (non-partial, or `private partial` → declaration emitted) › same-named member (implicit conversion, else
  YFR0031) › generated `private partial T __Situation_<F>();` that the VM must implement (CS8795 names it). Lines: same-named
  `ImmutableArray<TLine>`, or a collection of element VMs carrying `[SituationSource<TLine>]` (their `BuildSituation()`).
  Deviation from the chat sketch: partial methods with a return type need an explicit accessibility → users write
  `private partial TenantId __Situation_Tenant() => …;`.
- Tests: `Rules.Tests/Generated/SaleVmTests.cs` (+3, StateObject VM: build by name + lines + partials; decision → constraints,
  violations (source Rule) replaced on the next decision; approval warning), `AllocationTests` (+1: < 2.5 KB per evaluation of the
  sale — fixed two hidden allocations: a capturing sort lambda per partition and `Guid.ToString` in the fingerprint),
  `Rules.Generator.Tests` (+2: YFR0031, unimplemented field is a compile error). Counts: Rules 35, Rules.Generator 17.

**4a acceptance status:** doc-12 sale scenario passes as tests (breakdown amounts, approval, Pix/Boleto limits, stacking cap,
exclusive promo, exact per-line allocation), determinism ×1000, allocation budget, as-of selection, sealed/guardrail/layer tests,
Cqrs stages, VM projection. Still open in 4a: `RowsJson` (moves to 4b with the store), `Complete` gap analysis, applicability index
(optimization), `SituationPathMap`.

## 2026-09-29 · D-P4a · planned

- Built: D-P4a handoff written at the end of the D-P3 session

### Detail

Start protocol: read README (D1–D28), this file's Phase 3 log above, 04, 05, 06, [validation 09 §6](../validation/09-cqrs-messaging.md) + §8 (rules stage, fingerprints,
`DecisionMismatchPolicy`), [validation 11 §2.3](../validation/11-performance-aot-and-pitfalls.md)/§2.6/§2.10/§2.11. Baseline = the final counts above. Ask ⚑D31 (`[SituationSource]`) and ⚑D32
(subtotal discount allocation) before coding.

Open items carried from Phase 3 (decide before/while doing Phase 4):
1. ~~Server authorization (stage 2) not performed server-side~~ — **RESOLVED by D29** (2026-09-30, see "D29/D30 implementation
   log"): stage 2 runs in `CallContextMiddleware` (RPC, outside the compute cache) and in every dispatcher; the caller + tenant are
   an implicit `CallContext`.
2. ~~Pipeline C vs Fusion 13 compile-time proxies~~ — **RESOLVED by D30**: the CQRS generator emits the proxies (golden-tested
   against ActualLab.Generators 13.0.12); `ShopRpc.cs` is gone. Re-run `ProxyGoldenTests` on any Fusion upgrade.
3. ProblemDetails mapping ([validation 09 §5](../validation/09-cqrs-messaging.md)) — belongs with the ASP.NET host (YFex.Web repo).
4. `.UseFluentValidator<V>()` call site — restore when the compiler resolves generic extension-block members with explicit type args.
5. Wolverine handler discovery does not know `IValidatedCommandHandler` (and will not know `IRuledCommandHandler`).
6. Where Phase 4 plugs in: stages 3–4 go between authorize and `CheckContextAsync` in `LocalDispatcher`,
   `ValidatingHandlerInvoker` (after its stage-2 block — for RPC calls stage 2 already ran in `CallContextMiddleware`),
   `WolverineLocalDispatcher.ValidateAsync` (returns `Error?`) and client-side in `FusionMessageBus` if decisions are evaluated
   locally. Situation loaders get the caller/tenant implicitly (`CallContext.Current`, `IPrincipalAccessor`, `IScopeContext`) — but
   [validation 09 §10](../validation/09-cqrs-messaging.md) still applies: `[Scope]` fields are copied into the situation so decisions stay replayable. `ErrorType.ApprovalRequired` +
   `Error.Approvals` extend `RpcResultFormatters` (bump `Version`); a middleware rejection of a new result type needs
   `RpcErrorResults<T>` (automatic for `Result<T>`/`QueueableResult<T>`).
7. D29/D30 open items: see the end of "D29/D30 implementation log" above.
