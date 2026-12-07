# 14 — Explanations a UI can show ("why is this field like this?")

> Asked for by the YFex.UI "why" component plan ([`YFex.UI/docs/plans/why-component-plan.md`](../../../../YFex.UI/docs/plans/why-component-plan.md), ⚑WH1–WH12).
> This document covers the **YFex.Rules side**: ⚑WH2 (owner changes), ⚑WH7 (rule as applied), ⚑WH8 (what if) and ⚑WH10
> (trace cost), plus what Rules needs from ⚑WH1 (where the neutral reason model lives) and ⚑WH3 (the generated per-field source).
> **Load for:** any work on `Explanation`, the trace, condition reporting, `[ConstraintsFrom]` explanations or the "why" UI.
> Read 04 §4–§8, 05 §1–§2 and 06 first. Every current-state claim below was checked against the code on 2026-11-19.
> Decisions: ⚑RX1–RX42 in [decisions.md](decisions.md); phases RX-P0–RX-P7 in the README and [16 §1](16-explanations-phases-and-examples.md);
> usage examples in [17](17-explanations-usage.md); the build history in [log](log.md).

The UI never interprets rules (06 §5, ⚑WH2). So everything a "why" view shows — which rule set a limit, which conditions
passed, what is missing, what would change — must come out of YFex.Rules already resolved, with display text from the
message catalog and stable keys for links and actions.

## 1. Current state (code, 2026-11-19)

| Area | What exists | Where |
|---|---|---|
| Limits | `FieldLimit(Field, Min, Max, Options)` per field, sorted by field id. No source rule, no `Exceed`, no approval permission. | `Decisions/Decision.cs` |
| Limit merging | The engine **already tracks** the winning candidate per bound and options (`LimitState.MinCandidate`, `MaxCandidate`, `OptionsCandidate`, plus `MinExceed/MaxExceed/MinPermission/MaxPermission`) and uses them for `[Requested]` violations — then **drops them** when it builds `FieldLimit`. Options merged by intersection keep only the first grant's candidate. | `Engine/Evaluator.cs` `MergeLimit`, `MergeGrant`, `MergeState`, `Build` (lines 538–594, 712–718) |
| Explanation | `Applied` (from adjustments), `NotApplied` (Full trace), `Limits` (from `Decision.Limits`, `RuleRef` = default, `Stage` = default), `Approvals`, `Initial`, `Final`. `ExplanationLine` is a positional `record struct` (Title, Detail, Rule, Stage, LineIndex, Amount, Kind, Direction). | `Tracing/Explanation.cs` |
| Related rules | Only inside `Detail` text: "exclusive with {0}", "capped from {0} to {1}", "disabled by {tier}". | `Explanation.Build`, `RuleMessages` |
| Resolution notes | `ResolutionNote` declares `CappedBy`, `StackedWith`, `ClampedByGuardrail`, `ApprovedBy`; the engine produces **only `CappedBy`**. No code anywhere in `C:\Dev\YFex` creates the other three. A Stack-group cap is recorded as `CappedBy(new RuleRef(group.Name, 0, 0, 0))` — a fake rule ref whose "code" is the group name. | `Decisions/Adjustments.cs`; `Evaluator.ApplyAdjust` line 455 |
| Guardrails | Clamping happens at compile time (`CompileNote.ParameterClamped`, `RowRejected`, `SealedOverrideIgnored`); the Full trace lists them as `Overridden(0)` entries with an empty group and stage, unlinked to the adjustment they changed. | `Hosting/CompiledRuleSet.cs`; `Evaluator.NoteCompileNotes` |
| Trace | `TraceEntry(Rule, Stage, Group (name), LineIndex, Outcome, Directives)`; outcomes Applied, NotApplicable(ConditionId), Superseded(by), Capped(from, to), Overridden(tier), Blocked(violation), NotEffective(date). `Applied` level keeps applied/capped/blocked candidates; `Full` adds the rest. | `Tracing/Trace.cs`; `Evaluator.BuildTrace` |
| Conditions | `ConditionInfo(Index, Text, MessageKey, Field, Value)` per split `&&` operand (generator `ConditionSplitter`; Dynamic `RuleCompiler.Info`). `Field` is a member name of the situation **or** the line (no flag says which). The explain delegate returns the first false index; operands after it are never evaluated. `Decision.Rules` is `internal`. | `Definition/RuleDescriptor.cs`; `Generator/ConditionSplitter.cs` |
| Tables | `Select` reports the closest row (the one whose first failing `[When]` column is furthest right) and that column. No way to get the row's cell as text or value. | `TableInstance.Select`; `Tables/TableContracts.cs` |
| Dynamic rules | One program per top-level `and` operand. Explain runs with `$base` = null, so a `$base` condition can be reported as failed when it is not (13, Phase 6 "open"). | `Rules.Dynamic/Runtime/CompiledRule.cs` |
| Violations | `Violation.Origin = (ViolationSource.Rule, OwnerId)`; owner = rule index or `Rules.Length + table index`. The table **row** is lost. | `Directives/Directive.cs`; `Evaluator.Exceeded` |
| Per-field query | None. `Decision.TryGetConstraints(name)` exists for constraints only. | `Decision.cs` |
| Hierarchy | Stage and group exist on entries; rule set name on the decision; no path, no display names for stages or groups. | — |
| Rule as applied | **Built** as `RuleAdmin.Queries.GetRuleDefinition(RuleSet, Code, Version, Tier, DataVersion, RowId)` → `RuleDefinitionView` (catalog entry + the raw JSON of the row / parameters / dynamic spec, published by/at/note). Guarded by `RuleAdminOptions.ViewPermission` (null by default = any signed-in user; apps that set it, e.g. to `RuleAdminPermissions.View`, make it admin-only, together with the other history queries); server-side; tested (`PublishTests`, `DynamicRuleAdminTests`). Not a display model. | `YFex.Messaging/src/YFex.Rules.Admin/RuleAdmin.cs:87`, `RuleAdminHandlers.cs:299` |
| What if | `IRuleSetHost.Simulate` replays **past situations** against **draft data** (publish-time what-if). Nothing evaluates a **changed situation** against the current data. Situations have no generated "with field" member. | `Hosting/Simulation.cs`; `Situations/ISituation.cs` |
| In view models | `[ConstraintsFrom] Decision<TS>`: generated `__ApplyDecision_X` replaces the bag's Rule violations; `__vTryGetConstraints` merges `TryGetConstraints(path)`. Matched by attribute name, no reference to Rules. | `YFex.Validation.Generator/Emitter.Vm.cs:166, 343` |
| Consumers of `Explanation` | Only YFex.Rules tests (`GeneratedScenarioTests`, `EngineScenarioTests`, `DynamicRuleTests`). | — |
| Handles (re-checked 2026-11-21, after LZ-P4) | `SaleRules.Ref` (`RuleSetRef`), `SaleRules.Tables.InstallmentTable` (`TableRef<TRow>`), `SaleRules.Outputs.X` (`RuleOutput<TS, T>`), `SaleSituation.Fields.X` (`SituationField<TS, T>` → `SituationFieldRef`), `SaleRules.RuleIds.X` (`const ushort`, the owner id of every rule and table — same numbering as `ViolationOrigin.OwnerId` and 14 §3.1's `RuleSource.Owner`). **No handle for a code rule**: a rule is named by its code string (`RuleRef.Code`). | `Definition/RuleRefs.cs`; `Generator/RuleSetGen.cs` |
| Typed decision reads | `d.Max(SaleSituation.Fields.Installments)`, `d.ConstraintsFor(field)`, `d.Value(SaleRules.Outputs.X)`, `d.ConstraintsFor(output)`; `TryGetConstraints(ReadOnlySpan<char>)` stays for the generated view-model code (matched by name). | `Decisions/Decision.cs` |
| Texts | Rule, table, rule-set, stage, group and situation-field titles and rule descriptions come from the language files (`ruleSets.sale.stages.items`, `rules.promo.blackfriday.description`, `situations.sale.Installments`; ⚑LZ10). The engine's own phrases are still the hand-written `RuleMessages` switch. | `Messages/texts.pt-BR.json`; `Tracing/RuleMessages.cs` |

## 2. Goals and non-goals

- **Goals:** every limit, option set, violation, adjustment and approval names its source rule (and table row); every line
  carries group, field, related rules as data, tier label, description and a hierarchy path; a public condition checklist
  per rule; a per-field query; "rule as applied" as a display model; a counterfactual "what if"; a projection to the
  neutral reason model.
- **Hot path unchanged:** `TraceLevel.Off` evaluations allocate exactly what they allocate today (same number of objects; the
  `FieldLimit` array grows by a few bytes per field). Everything else is computed **on demand from the decision** or with the
  trace on.
- **Non-goals:** UI layouts and triggers (YFex.UI), the Forms "why read-only" reasons (⚑WH9), Authorization and Licensing
  reasons (⚑RX29).

## 3. Design per gap: sources and lines

### 3.1 Sources of limits and options (gap 1) — ⚑RX1, RX2, RX3

> **Built 2026-11-21 (log)** with two refinements of the sketch below: a source records a kind (`CodeRule` / `Table` /
> `RuntimeRule`) and an index instead of one owner number, and the approval permission is one `ApprovalPermission`.

The decision keeps a compact source per bound. A source is resolved to a `RuleRef` on demand, through the compiled rule set the
decision now keeps (it already keeps its `RuleSetDefinition` and the rule array; the compiled set is cached by the host).

```csharp
/// Compact reference to the candidate that produced a value (no strings, no allocation). Resolve with Decision.RefOf.
public readonly record struct RuleSource(ushort Owner, int Row = -1, short Line = -1)
{
    public static RuleSource None => new(ushort.MaxValue);
    public bool IsNone => Owner == ushort.MaxValue;
    // Owner = rule index in the compiled set, or Rules.Length + table index — the same numbering as ViolationOrigin.OwnerId.
}

/// After (⚑RX1): sources and the exceed behaviour of each bound travel with the limit.
public readonly record struct FieldLimit(SituationFieldRef Field, RawValue Min, RawValue Max, OptionSet Options)
{
    public RuleSource MinSource { get; init; }
    public RuleSource MaxSource { get; init; }
    public RuleSource OptionsSource { get; init; }          // the first grant; see OptionsMerged
    public byte OptionsMerged { get; init; }                // how many grants were intersected (0 or 1 = only OptionsSource)
    public Exceed MinExceed { get; init; }
    public Exceed MaxExceed { get; init; }
    public Permission? ApprovalPermission { get; init; }    // when a bound's Exceed is RequireApproval
    public bool HasOptions => !Options.IsEmpty;
}

public sealed class Decision<TSituation>
{
    // was: RuleDescriptor<TSituation>[] _rules  →  now the compiled set (rules, tables, tiers, data versions)
    public RuleRef RefOf(RuleSource source);                  // code rule or table row, with tier and data version
    public RuleRef RefOf(in ViolationOrigin origin);          // rule-sourced violations (no row; see ⚑RX3)
    public RuleSource SourceOf(int violationIndex);           // ⚑RX3: with the row for table-issued Deny/Warn/[Requested]
}
```

Before / after for a sale with the installments table (row 3: Payment = Card, Total 500–999.99 → max 6) and the
`installments.card.12x` rule not applying:

```csharp
// before: the limit is known, its origin is not
var l = d.Limits[0];                       // FieldLimit(Installments, None, 6, Unrestricted)
explanation.Limits[0].Rule;                // default(RuleRef)

// after (typed lookups: ⚑RX34)
var l = d.LimitOf(SaleSituation.Fields.Installments);   // FieldLimit, default when nothing limits the field
d.RefOf(l.MaxSource);                      // RuleRef("sale.installments", 1, Tier: 1, DataVersion: 42, RowId: 7f3c…)
l.MaxSource.Is(SaleRules.Tables.InstallmentTable);      // true — compares the owner id, no string
l.MaxExceed;                               // Exceed.RequireApproval
l.ApprovalPermission;                      // SalePermissions.DiscountOverride (for the manual-discount table)
```

- When several rules limit the same field, the bound keeps the **winner** (the most restrictive one, or the least restrictive
  inside a `LeastRestrictive` group, as today). The other contributors ("also limited by…") come from the trace's `Limit` and
  `Grant` directives, which already record them at `TraceLevel.Applied` and above (14 §5.4 makes that trace available on demand).
- The fingerprint does **not** include sources (04 §8: it hashes the outcome). Two decisions with the same limits from
  different rules compare equal — see ⚑RX23 for what that means for view-model refreshes.
- Cost: `FieldLimit` grows by roughly 40 bytes (three 8-byte sources, the exceed bytes and the permission); no new object.
  `Decision` swaps one reference for another. RX-P0 measures it.

### 3.2 Richer explanation lines (gap 2) — ⚑RX4, RX5, RX6, RX7

`ExplanationLine` becomes a `sealed record` (cold path: building it already allocates strings). The only consumers are
YFex.Rules tests, so the break is cheap (⚑RX4).

```csharp
public enum ExplanationKind : byte { Applied, NotApplied, Limit, Options, Approval, Warning, Denied }

public sealed record ExplanationLine
{
    public required string Title { get; init; }              // "Parcelamento" / "Cliente Gold 5%"
    public string? Detail { get; init; }                      // "Parcelas: até 6x" / "exclusiva com Black Friday"
    public string? Description { get; init; }                 // catalog "{code}.description" (⚑RX7)
    public required ExplanationKind Kind { get; init; }
    public RuleRef Rule { get; init; }                        // now also set on limit, option and violation lines
    public StageRef Stage { get; init; }
    public GroupRef Group { get; init; }                      // handle (⚑RX34): rule set + group name, e.g. SaleRules.Installments.Ref
    public string? GroupTitle { get; init; }                  // display, e.g. "Parcelamento"
    public SituationFieldRef Field { get; init; }             // the field it acts on (limit, grant, deny, warn, approval)
    public int? LineIndex { get; init; }
    public RawValue Amount { get; init; }
    public AdjustDirection Direction { get; init; }
    public string? TierLabel { get; init; }                   // "Loja 12" / "Padrão" (⚑RX7, ⚑RX28)
    public ImmutableArray<RuleRelation> Related { get; init; } // as data, for links (⚑RX5)
    public ExplanationPath Path { get; init; }                // 14 §5.1
    public RuleConditions? Conditions { get; init; }          // 14 §4.1 (not-applied lines; applied lines on request)
    public WhatIfRequest? WhatIf { get; init; }               // 14 §5.3, when a counterfactual exists
}

public enum RuleRelationKind : byte
{
    SupersededBy,        // lost an Exclusive/First resolution to Other
    Supersedes,          // the winner's side of the same pair
    CappedByGroup,       // Stack group cap (Group is set, Other is default) — replaces CappedBy(RuleRef(groupName,…))
    CappedByRule,        // the directive's own Max
    StackedWith,         // same Stack group, both applied
    ClampedByGuardrail,  // a sealed guard clamped the parameter / row value (⚑RX6)
    DisabledByTier,      // an override published at a tier disabled or replaced it
    LimitedAlsoBy,       // another rule limited the same field less strictly (from the trace)
}

/// One related rule as data. Text is pre-formatted; the UI turns Other into a link to that rule's line.
public readonly record struct RuleRelation(RuleRelationKind Kind, RuleRef Other, string Text,
    GroupRef Group = default, RawValue From = default, RawValue To = default);
```

Fixes that come with it (all in YFex.Rules):

- A Stack-group cap records `CappedByGroup` (group name in `Group`), not a fake `RuleRef` (⚑RX5). The persisted
  `ResolutionNote.CappedBy.CapOwner` keeps today's bytes for stored adjustments; the explanation reads the group from
  `AppliedAdjustment.Stage` + the rule's group.
- `StackedWith` is **derived** by the explanation (other applied adjustments of the same Stack group and line); the engine
  does not write it into `ResolutionNote` (an adjustment can be stacked *and* capped, and the note holds one case). Remove the
  unused `StackedWith` and `ClampedByGuardrail` note cases, or keep them reserved (⚑RX5).
- Guardrail clamps (⚑RX6): `CompileNote` gains the rule/table index and the requested/clamped values; the explanation attaches
  `ClampedByGuardrail` to the lines of that rule ("limitado pela trava de 20%"), and the trace entry gets the rule's real group
  and stage instead of `""`/default.
- Display texts (⚑RX7, **revised 2026-11-21**: the first five rows are settled by ⚑LZ10 and already read from the
  language files; only the last two are still open), each with a fallback so nothing is ever blank:

| Text | Source (language-file entry) | Fallback | State |
|---|---|---|---|
| rule / table title | `rules.{code}` / `tables.{code}` (string, or `{ "title": … }`) | the code | ✅ LZ10 |
| rule description | `rules.{code}.description` | none (null) | ✅ LZ10 |
| rule set | `ruleSets.{ruleSet}.title` | `MessageCatalog.Humanize(ruleSet)` | ✅ LZ10 |
| stage | `ruleSets.{ruleSet}.stages.{stageCode}` | humanized stage code | ✅ LZ10 |
| group | `ruleSets.{ruleSet}.groups.{groupName}` | humanized group name | ✅ LZ10 |
| tier | the tier field's title (`situations.{situation}.{tierField}`, ⚑LZ9) + the situation's value at that depth: "Loja 12"; depth 0 → declared key `RuleText.TierCode` ("Padrão" / "Default") | `Schema.TierName(depth)` | ⚑RX7 |
| table row | declared key `RuleText.Row` ("linha {0}") with the 1-based row position in its version | — | ⚑RX7 |

## 4. Design per gap: conditions and the per-field query

### 4.1 Condition checklist (gap 3) — ⚑RX8, RX9, RX10, RX11, RX12

> **Built 2026-11-21 (log)** as sketched below, with two choices the user made before building: the check stays the enum +
> flat record struct (no closed hierarchy, ⚑RX8), and table cells come from the generated `GetCondition` → `ConditionCell` that
> already existed for the gap check, so there is no `TryDescribeWhen` / `CellCondition` (⚑RX11). `ConditionInfo` also gained
> `ReadsBase` (the `$base` conditions an on-demand checklist reports `Unknown`).

A public, on-demand checklist per rule (and per line for line rules). It is recomputed from the decision's situation —
conditions are pure — so it needs **no trace** and costs nothing until asked for (⚑RX9).

```csharp
public enum ConditionState : byte
{
    Passed,        // evaluated true (it came before the failing one)
    Failed,        // the first false operand
    NotChecked,    // after the failing one; && never evaluated it
    WouldPass,     // NotChecked, but a "field op literal" comparison we can evaluate safely: it holds   (⚑RX8)
    WouldFail,     // same, and it does not hold
    Unknown,       // a $base / custom condition that can't be recomputed outside the evaluation
}

public readonly record struct ConditionCheck(
    ConditionInfo Info,
    ConditionState State,
    RawValue Actual,       // the field's value in this situation (None when the operand isn't a plain field)
    RawValue Missing);     // for ≥ / > / ≤ / < on numbers and amounts: how far the actual value is (None otherwise)

public sealed class RuleConditions
{
    public RuleRef Rule { get; }
    public int LineIndex { get; }                          // −1 = situation level
    public ImmutableArray<ConditionCheck> Checks { get; }
    public bool AllPassed { get; }
    public string Format(int index, IMessageCatalog catalog, CultureInfo culture); // "Total ≥ R$ 1.000 (atual R$ 940 · faltam R$ 60)"
}

public sealed class Decision<TSituation>
{
    /// Conditions of one rule (code, dynamic) or the closest row of a table that selected nothing, recomputed from Situation.
    /// Takes a handle (⚑RX34): SaleRules.Rules.Card12x, SaleRules.Tables.InstallmentTable, or a RuleRef from a line.
    public RuleConditions? Conditions(RuleKey rule, int line = -1);
    public RuleConditions? Conditions(in RuleRef rule, int line = -1);
}
```

Example — `installments.card.12x` with `Applies => s.Payment == PaymentMethod.CreditCard && s.Total >= new Money(1000) && s.Tier == CustomerTier.Gold`
(the 17 §1.1 rule) on a card sale of R$ 940 by a Gold customer:

| # | Text (pt) | State | Actual | Missing |
|---|---|---|---|---|
| 0 | requer Pagamento = Cartão de crédito | Passed | Cartão de crédito | — |
| 1 | requer Total ≥ R$ 1.000,00 | **Failed** | R$ 940,00 | R$ 60,00 |
| 2 | requer Categoria do cliente = Gold | WouldPass | Gold | — |

Rules:

- **States:** `&&` order is the truth: operands before the failing one passed, the failing one failed, the rest were not
  evaluated. Evaluating later operands in general is unsafe — earlier operands often guard them (`s.Customer is not null &&
  s.Customer.Tier == Gold`). Only operands the splitter recognized as **field op literal** (`rules.cond.eq/neq/lt/lte/gt/gte/
  true/false`) are compared afterwards, by YFex.Rules itself with `RawValue.TryCompareTo` on the field value read through
  `TS.Read` / `TS.ReadLine`: no generated code runs, so nothing can throw (⚑RX8).
- **Actual value:** read generically from the schema by `ConditionInfo.Field`. `ConditionInfo` gains `bool IsLineField`
  (the splitter and the Dynamic compiler both know it; today a same-named line and situation field are ambiguous) (⚑RX10).
  A member that is not a situation field (a computed property) gives `Actual = None`.
- **Missing:** `Value − Actual` for `gte`/`gt` (and `Actual − Value` for `lte`/`lt`) when both are numbers or the same amount
  type; formatted with `rules.cond.missing` ("faltam {0}" / "{0} short"). For strict `>`/`<` the text says "mais de".
- **Applied rules:** all `Passed` ("por que se aplicou"): same API.
- **Decision tables (⚑RX11):** for a table that selected no row, the checklist is the closest row's `[When]` columns:
  columns before the failing one Passed, the failing one Failed, the rest NotChecked / WouldPass / WouldFail. The cell
  text needs one new generated member, a static **virtual** with a default so hand-written tables keep compiling:

  ```csharp
  public interface IDecisionTable<TSituation, TRow>
  {
      /// How [When] column whenIndex of row matches: Value(x) → "= x", Band(lo, hi) → "entre lo e hi", Any → none.
      static virtual bool TryDescribeWhen(in TRow row, int whenIndex, out CellCondition condition) { condition = default; return false; }
  }
  public readonly record struct CellCondition(string MessageKey, RawValue Value, RawValue High = default); // rules.cond.eq / rules.cond.between
  ```

  The explanation also shows which row came closest ("linha 3 da tabela Parcelamento v42").
- **Dynamic rules (⚑RX12):** `ConditionInfo` is already produced per top-level `and` operand. Two fixes:
  1. The explain delegate receives the running context, so `$base` is the real base:
     `RuleExplainFn<TS>(in TS s, int line, in RuleContext c)` (generated and Dynamic-only delegate; the evaluator has the
     context where it calls it). This also lets the code-rule splitter accept operands that read `RuleContext.Base`.
  2. For a comparison whose operand is an expression (`sum(Lines.Quantity) >= 10`), the compiler also emits a program for
     the non-literal side, so `Actual` shows "atual 7". Non-comparison operands stay `rules.cond.expr` with no actual value.
  On-demand recomputation outside the evaluation has no running base: such checks are `Unknown` unless they come from a Full
  trace (14 §5.4).

### 4.2 Per-field query (gap 4) — ⚑RX13, RX14

```csharp
public sealed class Decision<TSituation>
{
    /// Cheap (no allocation): does anything in this decision, or any rule that could act on it, concern this field?
    /// Drives the UI's ShowWhen = WhenAffected.
    public bool Affects(SituationFieldRef field);
    public bool Affects(RuleOutput output);
    public bool Affects(in FieldPath path);             // generated view-model code (path = VM property = situation field name)
}

public sealed class Explanation
{
    /// Only what concerns one field: its limit / options lines (with sources and "also limited by"), violations on its path,
    /// approvals whose reason path is the field, rules that did not apply but would act on it (with their checklist).
    public Explanation ForField(SituationFieldRef field);              // ForField(SaleSituation.Fields.Installments)
    public Explanation ForField(SituationFieldRef field, int line);    // line fields: ForField(SaleLineSituation.Fields.Quantity, 2)
    /// An [Output] method's value (⚑LZ28): the value, the stage it follows, and the limits on it (e.g. a row's LimitMin).
    public Explanation ForOutput(RuleOutput output);                   // ForOutput(SaleRules.Outputs.InstallmentValue)
    /// The rule set's amount (the receipt): Initial, the applied adjustments with their groups, Final.
    public Explanation ForObject();
    public Explanation ForPath(in FieldPath path);                    // generated view-model code
}
```

What "would act on it" means needs **static** knowledge, because a rule that did not apply never ran `Evaluate`:

- **Code rules (⚑RX13, revised 2026-11-21):** since ⚑LZ31 every `DirectiveWriter` call takes a typed handle
  (`d.Limit(SaleSituation.Fields.Installments, max: 12)`, `d.Limit(SaleRules.Outputs.InstallmentValue, min: …)`,
  `d.Deny(SaleSituation.Fields.Payment, SaleText.X)`, `d.Grant(...)`). The generator reads the handle's symbol (a
  `SituationField<,>` or `RuleOutput<,>` static member) from each call in `Applies`/`Evaluate` and emits `affects: [ids]` on
  the descriptor — no name matching. When a call passes a field it cannot resolve (a local variable, a helper method), it
  reports a diagnostic (YFR0026) and accepts `[Rule(Affects = [nameof(SaleSituation.Installments)])]` instead (attribute
  arguments must be constants, so `nameof` stays, as in ⚑LZ32).
- **Tables:** the output columns' fields (`[LimitMax(nameof(SaleSituation.Installments))]`, `[LimitMin("InstallmentValue")]`,
  `[Grant]`, `[Deny(path)]`; already in `TableSchema` since ⚑LZ30). `[Decrease]` / `[Increase]` columns affect the amount.
- **Dynamic rules:** `DirectiveSpec.Field` / `Path` (already in the spec).
- **Amounts (⚑RX14, rewritten 2026-11-21 as approved in ⚑LZ28; replaces `AmountFields` and ⚑LZ15):** adjustments
  change the rule set's amount, which is not a situation field, so it gets its own query, `ForObject()` (the receipt). An
  `[Output]` value explains with `ForOutput`; inputs with `ForField`. **No `[Amount]` attribute** (it was part of ⚑LZ15 and
  dropped when LZ15 was folded into LZ28): the generated why source answers a view-model property named like a situation
  field with `ForField` and one named like an output with `ForOutput`; the receipt is asked for by the view
  (`.Why(layout: WhyLayout.Receipt)` → `ForObject()`), so no view-model declaration is needed.

## 5. Design per gap: path, rule as applied, what if, trace cost

### 5.1 Hierarchy path (gap 5) — ⚑RX16

```csharp
public enum PathSegmentKind : byte { RuleSet, Stage, Group, Rule, Row, Line, Condition }

/// One level of a breadcrumb. Key is stable (codes, row id, index) so a UI can filter ("drill in") by it; Text is display.
/// WhyKey: core value object over the stable string form ("rule:sale.installments#7f3c…"), parsable at the wire boundary.
public readonly record struct PathSegment(PathSegmentKind Kind, WhyKey Key, string Text);

public readonly struct ExplanationPath    // ≤ 7 segments; ImmutableArray inside, cold path
{
    public ReadOnlySpan<PathSegment> Segments { get; }
}
```

"Venda › Pagamento › Parcelamento › Tabela Parcelamento › linha 3" — keys `sale`, `payment`, `Installments`,
`sale.installments`, `7f3c…`. Line rules add "Item 2" after the group. A checklist line adds the condition as the last level.
Texts come from 14 §3.2's keys.

### 5.2 Rule as applied (gap 6) — ⚑RX20, RX21, RX22

`GetRuleDefinition` exists in `YFex.Rules.Admin` but returns raw JSON, and it shares `RuleAdminOptions.ViewPermission` with
the history and data queries (an app that locks those to admins locks this too). A cashier asking "why" needs a display model, and an audit reviewer needs the same thing for an old sale. Proposal: a pure builder in YFex.Rules,
used by the Admin query handler, by a client with the version cached, and by Audit viewers:

```csharp
public sealed record AppliedRuleView(
    RuleRef Rule, string Title, string? Description, AppliedRuleKind Kind, // enum CodeRule / TableRow / DynamicRule; text via the catalog
    string? Group, string? Stage, string? TierLabel, string VersionLabel,  // "v3 · dados v42 · publicado em 29/09/2026 por ana"
    ImmutableArray<string> Conditions,                                     // readable conditions (code rules, dynamic specs)
    ImmutableArray<(string Name, string Value)> Values,                     // parameters, or the row's cells by column display name
    string? SpecText);                                                     // dynamic: ExprText of `when` + directives

public static class AppliedRules
{
    /// data = the stored record of RuleRef.DataVersion (null for code rules and code rows).
    public static AppliedRuleView Describe<TS>(RuleSetDefinition<TS> set, in RuleRef rule, RuleDataRecord? data,
        IMessageCatalog catalog, CultureInfo culture) where TS : ISituation<TS>;
}
```

- Code rule: catalog title + description + `Version`; the condition texts from `ConditionInfo`; parameter values of that data
  version. (The code itself is versioned by the app build; the `Version` bump discipline of 06 §6 stays.)
- Table row: the row's cells formatted by column (`TableColumn` names, `CellCondition` from 14 §4.1), plus its row meta.
- Dynamic rule: the stored `RuleSpec` of that version, rendered with `ExprText`, and its own versioned messages.
- A new query `RuleAdmin.Queries.DescribeAppliedRule` returns only the view, with its own permission option
  (`AppliedRulePermission`, null = any signed-in user), so apps can keep `GetRuleDefinition` (raw data) admin-only (⚑RX20).
- **Audit (⚑RX21):** `AuditDecision` carries only rule set, version, fingerprint, verdict and a count. Auditing a sale needs the
  applied `RuleRef`s (and limit sources) to call `Describe` later. Request to YFex.Audit: add the refs to `AuditDecision`.
- **Retention (⚑RX22):** describing an old decision needs its data version. The server store keeps versions; the device cache
  prunes old ones, so offline "rule as applied" works for the versions in force and says "disponível online" otherwise.

### 5.3 What if (gap 7) — ⚑RX18, RX19

`IRuleSetHost.Simulate` answers "what would this **draft table** do to **past sales**" — not "what would happen **to this sale**
if Total were R$ 1.000". The second is a counterfactual evaluation: same compiled set, a changed situation.

```csharp
public interface ISituation<TSelf>
{
    /// Generated: a copy with one field (or line field) set. Default false so hand-written situations keep compiling.
    static virtual bool TryWith(in TSelf s, ushort fieldId, in RawValue value, int line, out TSelf result) { result = s; return false; }
}

/// Built from a failed checklist: every Failed / WouldFail "field op literal" condition of the rule, set to the nearest value
/// that satisfies it (⚑RX19).
public readonly record struct WhatIfRequest(RuleRef Rule, int Line, ImmutableArray<(ushort Field, RawValue Value)> Changes);

public sealed record WhatIfResult(WhatIfRequest Request, Decision<TSituation> After, string Summary); // "Com Total ≥ R$ 1.000: até 12x"

public sealed class Decision<TSituation>
{
    public bool TryWhatIf(in WhatIfRequest request, out Decision<TSituation> after);   // pure, same compiled set
    public WhatIfResult? WhatIf(in WhatIfRequest request, SituationFieldRef field, IMessageCatalog catalog, CultureInfo culture);
}
```

- Target values (⚑RX19): `eq`/`true`/`false` → the literal; `gte`/`lte` → the literal; `gt`/`lt` → the literal ± one step
  of the value's precision (integers ± 1; amounts ± one unit of the rule set's rounding decimals); `neq` and expressions → no
  request (the UI hides "Simular").
- The summary compares the field before and after (limit, options, verdict, adjustments on amount fields) with catalog key
  `rules.whatif.summary` ("Com {condition}: {result}").
- A condition on a `[Derived]` situation field (e.g. `Total` computed from lines) gets **no what-if** (⚑RX36, revised
  2026-11-22): the engine reads the computed property, so a copy cannot hold another value; the checklist still shows the
  distance. (The 2026-11-19 text proposed changing it in the copy.)
- As built (⚑RX37): `WhatIfChange` / `WhatIfRequest` are typed (no `ushort` tuples); `WhatIfResult<TS>`; the report item's
  `WhyItem.WhatIf` key and `Decision.TryGetWhatIf(WhyKey)`; `IWhySource.TryWhatIf`; log.
- Cost: one evaluation (microseconds), only when the user asks.

### 5.4 Trace cost (gap 8) — ⚑RX15

| Need | Source | Cost with trace Off |
|---|---|---|
| limit/option/violation sources | `FieldLimit`, `SourceOf` (14 §3.1) | bigger structs, no new object (violation sources: ⚑RX3) |
| `Affects(field)` | limits, violations, approvals, static `affects` | none |
| checklist, what if, rule as applied | recomputed from `Situation` on demand | none until asked |
| "not applied" list, "also limited by", superseded/capped relations | trace `Full` | — |

Instead of evaluating with `TraceLevel.Full` on every keystroke (⚑WH10), `Decision.Explain` **re-evaluates once with Full** when
the decision's trace is lower, and keeps that trace on the decision (the engine is pure and deterministic, so the result is the
same decision with a trace; `Extras` gets a lazily-set slot) (⚑RX15). Screens keep `Off` (or `Applied`) and pay for "why" only
when a user opens it. Gates: the existing allocation tests stay green for `Off`, and a new benchmark measures Off / Applied /
Full / Full-on-demand.

## 6. Design per gap: reason model and typed rule handles

### 6.1 Producing the neutral reason model (gap 9) — ⚑RX17

Rules sits below Mvvm and UI, so it can only produce a type from **core** (or from a layer below Rules). With ⚑WH1 = core
`src/YFex/Reasons`:

```csharp
public sealed class Explanation
{
    public WhyReport ToWhy();                       // the whole decision
}

public sealed class Decision<TSituation>
{
    /// What the generated IWhySource calls (one line per [ConstraintsFrom] property, like TryGetConstraints).
    public bool TryGetWhy(in FieldPath path, IMessageCatalog catalog, CultureInfo culture, out WhyReport report);
}
```

Mapping: `ExplanationLine` → `WhyItem` (Title, Detail, Kind, Amount formatted, Path, Stage title, Reference =
"code · v3 · Loja 12", Conditions → `WhyCondition` with Actual and Missing text, Related → `WhyLink`, WhatIf → an action key,
Key = the line's stable key). Formatting (amounts, dates) uses the catalog's culture; the UI receives text only.

What Rules needs **from ⚑WH1** (changes to the UI plan's §3 sketch):

1. `WhyItem.Path` as segments with a **key and a text** (14 §5.1), not `IReadOnlyList<string>`: drill-in filters by key.
2. `WhyItem.Key` and `WhyLink.Target` as a **`WhyKey` value object** (a string inside: stable keys such as
   `rule:sale.installments#7f3c…`), not `object?` and not a bare `string` (all-projects: identities in public APIs are value
   objects): no boxing of `RuleRef`, and a report can cross the wire (server-produced reasons, Blazor; ⚑RX29 Cqrs).
3. `WhyCondition` gains `Missing` text and the states `WouldPass`, `WouldFail`, `Unknown`.
4. `WhyItem` gains `Field` (the field it acts on), `Description`, and an optional `WhatIf` action key.
5. `IWhySource.TryGetWhy(in FieldPath path, catalog, culture, out report)` (`FieldPath` is core; the view's binding path is
   parsed once at that boundary): the view supplies the catalog and culture (⚑LZ26: catalog + culture per call), so a generated view
   model needs no injected catalog (core has no ambient catalog, and a VM-held one would go stale on a culture change).

What Rules needs **from ⚑WH3** (YFex.Validation generator): for each `[ConstraintsFrom] Decision<TS>` property, emit
`IWhySource.TryGetWhy` calling `Decision.TryGetWhy(path, catalog, culture, out report)` (matched by name, no reference, like
`TryGetConstraints` today) and raise `WhyChanged("")` from `__ApplyDecision_X` (⚑RX23).

### 6.2 Typed rule handles in the RX APIs (gap 10, added 2026-11-21) — ⚑RX34

After LZ-P4 every identity a rule author touches has a generated handle — except a **code rule**, which is still named by its
code string. The RX APIs would bring the string back (`d.RefOf("installments.card.12x")`, `From("sale.installments", row: 3)`,
`ShouldNotApply("installments.card.12x")`), against the no-magic-strings rule (all-projects § String identities). Proposal:
the rule-set generator emits a `RuleKey` per rule next to the existing `RuleIds` constants, and tables' `TableRef` converts to
the same key.

```csharp
/// Identity of a rule or table inside its rule set: the owner id (RuleIds numbering) + the stored code. No version, tier or
/// row — that is RuleRef, the *applied* instance. Generated; never written by hand.
public readonly record struct RuleKey(RuleSetRef RuleSet, ushort Owner, string Code)
{
    public override string ToString() => Code;
}

public readonly record struct RuleSource(ushort Owner, int Row = -1, short Line = -1)
{
    public bool Is(RuleKey rule) => Owner == rule.Owner;    // l.MaxSource.Is(SaleRules.Rules.Card12x)
}

// generated in SaleRules (beside RuleIds, Tables and Outputs)
public static class Rules
{
    /// <summary>Rule <c>installments.card.12x</c> (<see cref="Card12x"/>), "12x para cliente Gold".</summary>
    public static RuleKey Card12x { get; } = new(Ref, RuleIds.Card12x, "installments.card.12x");
    // … one per [Rule]
}
// TableRef<TRow> gains .Key (owner = rule count + table index) and converts implicitly to RuleKey.

// every RX API that names a rule takes RuleKey (or a RuleRef taken from a line):
d.Conditions(SaleRules.Rules.Card12x);
d.LimitOf(SaleSituation.Fields.Installments).MaxSource.Is(SaleRules.Tables.InstallmentTable);
explanation.For(SaleRules.Rules.Card12x);          // the lines of one rule
d.ShouldNotApply(SaleRules.Rules.Card12x);         // test helpers (17 §3.4)
```

- `RuleRef` (applied instance) gets `Is(RuleKey)` too, so code that walks `d.Adjustments` compares without the code string.
- Groups get the same treatment: `RuleGroup.Ref` → `GroupRef(RuleSetRef RuleSet, string Name)` (like `StageRef` for stages),
  so `ExplanationLine.Group` and `RuleRelation.Group` are handles, not group-name strings.
- Strings stay where the value crosses a boundary as data: `RuleRef.Code` in stored adjustments, audit records and wire
  queries (`DescribeAppliedRule`), and Rules.Dynamic specs (rules authored at run time have no generated handle; they are
  found by `RuleRef` from the decision).
- Cost: one static property per rule, built once with the definition.
