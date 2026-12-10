# 05 — Explanations: phases, tests, findings, before / after

The RX part of the design ([04](04-explanations-for-ui.md)): what each RX phase builds and proves, the tests per phase, what
the analysis found about the UI plan, rule code before and after, and the consistency pass against the ⚑LZ decisions.

## 1. Phases (RX-P0–RX-P7)

Order follows the dependencies: sources before lines, lines before per-field, everything before `ToWhy`. Each phase builds
on its own; tests close each phase (00-start-here §3).

### 1.1 RX-P0 — Sources + handles (joint start with the Rules simplification, 2026-11-21)

Builds: benchmark baseline first (Off/Applied/Full); generated `SaleRules.Rules.X` (`RuleKey`), `TableRef` → `RuleKey`; `RuleSource` with `Is(RuleKey)`; `FieldLimit` sources + exceed/permission; `Decision` keeps the compiled set, `LimitOf(field)`, `RefOf`, `SourceOf`; fingerprint unchanged (⚑RX1–RX3, RX23, RX34)

Done when: `d.LimitOf(SaleSituation.Fields.Installments).MaxSource.Is(SaleRules.Tables.InstallmentTable)` and `d.RefOf(…)` names the row; Off allocations unchanged in count; no string names a rule in the new tests

### 1.2 RX-P1 — Lines

Builds: `ExplanationLine` record; group, field, tier label, description, relations, path; Stack cap as `CappedByGroup`; guardrail notes with rule index; new messages (⚑RX4–RX7, RX16, RX24)

Done when: the sale sample explains every line with group, path and relations; no `RuleRef(groupName,…)` left

### 1.3 RX-P2 — Conditions

Builds: `IsLineField`; `Decision.Conditions`; actual / missing / would-pass; table `TryDescribeWhen`; Dynamic explain with context and operand programs; `[Sensitive]` masking (⚑RX8–RX12, RX26)

Done when: the 12x checklist shows Passed / Failed (atual R$ 940, faltam R$ 60) / WouldPass; a table and a dynamic rule give the same shape

### 1.4 RX-P3 — Per field

Builds: static `affects` from typed handles (generator + attribute + YFR0026), tables, dynamic; `Decision.Affects`; `Explanation.ForField` / `ForOutput` / `ForObject`; lazy Full re-evaluation (⚑RX13–RX15)

Done when: `ForField(SaleSituation.Fields.Installments)` returns the limit with its row, the not-applied 12x rule with its checklist, and nothing about unrelated fields; `ForOutput(SaleRules.Outputs.InstallmentValue)` shows the row's minimum

### 1.5 RX-P4 — Reason model

Builds: after ⚑WH1 lands in core: `ToWhy`, `Decision.TryGetWhy`; Validation generator `IWhySource` (⚑RX17, RX23, RX25, RX27)

Done when: a validated view model with `[ConstraintsFrom] Decision<SaleSituation>` returns a `WhyReport` for "Installments" with no hand-written code

### 1.6 RX-P5 — What if

Builds: generated `ISituation.TryWith`; `WhatIfRequest` from checklists; `Decision.TryWhatIf` / `WhatIf` (⚑RX18, RX19)

Done when: "Com Total ≥ R$ 1.000: até 12x" from the 12x checklist

### 1.7 RX-P6 — Rule as applied

Builds: `AppliedRules.Describe`; `DescribeAppliedRule` query + `AppliedRulePermission`; Audit request; stored-decision replay (⚑RX20–RX22, RX31)

Done when: the same view for a code rule, a table row of version 42 and a dynamic rule; a stored sale replays to its fingerprint and explains

### 1.8 RX-P7 — Server and thin clients

Builds: `EnforceOptions.Reasons`, `Reasons` on `ValidationProblem` / `ApprovalRequired`, culture from the call, `ApplyServer` keeps them; generic explain / what-if handlers (⚑RX30, RX32)

Done when: a thin client shows the same "why" as the rich client, from a rejection or an explain query (17)

UI mapping: the UI plan's W3 needs RX-P0–RX-P4; W5 needs RX-P5 and RX-P6; thin clients (Blazor, Uno web) need RX-P7. Code examples for each scenario: 17.

## 2. Tests per phase

| Phase | Tests |
|---|---|
| RX-P0 | generated `Rules.X` keys (generator snapshot; owner ids equal `RuleIds`); `TableRef` → `RuleKey`; limit from a code rule, a table row, a dynamic rule; most-restrictive winner across groups; LeastRestrictive group winner; options intersection count; `[Requested]` violation from a table row has the row (`SourceOf`); **allocation test**: Off evaluation allocates the same number of objects as before; fingerprint unchanged for the existing golden decisions; benchmark Off/Applied/Full before and after |
| RX-P1 | Exclusive: superseded line links to the winner and the winner lists `Supersedes`; Stack cap → `CappedByGroup` with the group; stacked lines list each other; parameter clamped by a guard → `ClampedByGuardrail` on that rule's line; tier label for depth 0 and depth 2 ("Loja 12"); description present / absent; path segments and keys for code rule, table row, line rule; pt and en texts |
| RX-P2 | the 12x example (Passed, Failed with actual and missing, WouldPass); guarded operand stays NotChecked (`s.Customer is not null && …`); same-named line and situation field resolved by `IsLineField`; strict `>` missing text; table closest row with Band and Value cells; hand-written table without `TryDescribeWhen` still explains the column; dynamic `$base` condition no longer reported failed; dynamic aggregate operand shows the actual sum; actual of a `[Sensitive]` type shown in `Explain`, masked in the log and AI forms; generator tests for `IsLineField` and `TryDescribeWhen` emission |
| RX-P3 | generator: `affects` from `d.Limit(Fields.X…)`, `d.Limit(Outputs.X…)`, `Grant`, `Deny(field, key)`; helper call → YFR0026; `[Rule(Affects)]` honoured; `Affects` false for an unrelated field and allocation-free; `ForField` on a line field; `ForObject` returns Receipt data; `ForOutput` with a table `LimitMin`; lazy Full gives the same decision (fingerprint) plus a trace, computed once |
| RX-P4 | `ToWhy` mapping of every line kind; keys stable across two evaluations; `TryGetWhy` false for a field nothing affects; Validation generator test: VM with two `[ConstraintsFrom]` properties; `WhyChanged` raised when the decision reference changes with the same fingerprint; AOT smoke publishes with zero IL warnings (JSON source-generated) |
| RX-P5 | `TryWith` generated for situation and line fields; hand-written situation returns false; eq / gte / gt (integer and amount precision) targets; neq → no request; derived-field caveat text; what-if leaves the original decision untouched |
| RX-P6 | `Describe` for code rule (title, description, conditions, parameter values), table row of a past version, dynamic spec with its own messages; Admin handler returns the view; permission test for the narrower permission; Audit golden test for the new `AuditDecision` encoding (in YFex.Audit) |

Gates (infrastructure): Release build of `rules.slnx`, all tests, AOT smoke with zero IL warnings, allocation tests, and the
generator tests; Validation and Messaging repos for RX-P4 / RX-P6. Every new public type and member, and every generated
member (`Rules.X`, `GroupRef`, `affects`, `TryDescribeWhen`), gets a `<summary>` and, where usage isn't obvious, an
`<example><code>` (⚑LZ34). No new literal identities (⚑LZ1; YFX0100 once LZ-P7 ships).

## 3. Findings that contradict or refine the UI plan

1. **§1 item 6 and ⚑WH7 ("designed, not built"):** `GetRuleDefinition` is built (YFex.Rules.Admin, in the YFex.Messaging
   repo) and tested. It returns raw JSON and shares `RuleAdminOptions.ViewPermission` (null by default = any signed-in user)
   with the history queries. What is missing is a display model and a permission of its own (⚑RX20).
2. **⚑WH8 ("the app runs `Simulation`"):** `Simulation` replays past situations against draft data. It cannot answer "with
   Total ≥ R$ 1.000". The what-if needs a counterfactual evaluation in Rules (⚑RX18).
3. **⚑WH10 ("screens evaluate with Full"):** not needed; `Explain` can re-evaluate once with Full on demand (⚑RX15).
4. **§1 row "AppliedAdjustment … `ResolutionNote` (capped by, stacked with, clamped by a guardrail, approved by)":** only
   `CappedBy` is ever produced, and a Stack-group cap uses a fake `RuleRef` named after the group (⚑RX5, RX6).
5. **§1 row "Rule catalog … tables: the failing column":** tables give the closest row and the failing column index only;
   there is no cell text yet (⚑RX11). Dynamic "why not" misreports `$base` conditions today (⚑RX12).
6. **§1 item 1:** the engine already tracks the winning candidates of each limit and drops them in `Build`; the fix is cheaper
   than the plan suggests and works with the trace off (⚑RX1).
7. **§3 model (⚑WH1):** `Path` as strings cannot drive drill-in; `Key`/`Target` as `object?` box and cannot cross the wire;
   `WhyCondition` lacks Missing and would-pass states; `WhyItem` lacks Field; `IWhySource` needs the catalog and culture
   (04 §6.1 list).
8. **§1 "`TraceEntry` … group":** it is the group's name (a key), not a display name; titles need the catalog keys of ⚑RX7.

## 4. Before / after: rule code with the Rules simplification and the RX plan (2026-11-21)

Every block shows up to three stages: **before** = the API on 2026-11-19 (when this plan was written); **now** = built by the
Rules simplification (⚑LZ28–LZ34, committed); **RX** = proposed here (⚑ pending, `// (sketch)`). Same doc-12 sale.

### 4.1 Outputs (✅ ⚑LZ28, LZ29)

```csharp
// before: a field object, name as a string, type checked at run time
[Requested]
public static readonly DerivedField<SaleSituation, Money> InstallmentValue = DerivedField.After(Payment, "InstallmentValue",
    static (in SaleSituation s, in RunningTotals<Money> t) => s.Installments > 0 ? t.Final / s.Installments : t.Final);

// now: a method; name = method name, type = return type (YFR0024 / YFR0025 at build time)
[Output(After = nameof(Payment)), Requested]
public static Money InstallmentValue(in SaleSituation s, in RunningTotals<Money> t)
    => s.Installments > 0 ? t.Final / s.Installments : t.Final;

Money each = d.Value(SaleRules.Outputs.InstallmentValue);              // typed read
d.Limit(SaleRules.Outputs.InstallmentValue, min: new Money(5));        // a rule can limit an output

// RX (sketch, ⚑RX14): the output explains itself — value, the stage it follows, the row that set its minimum
var why = d.Explain(catalog, pt).ForOutput(SaleRules.Outputs.InstallmentValue);
// "Valor da parcela: R$ 83,33 (após Pagamento) · mínimo R$ 80,00 — Tabela de parcelamento, linha 1"
```

### 4.2 Decision tables (✅ ⚑LZ12, LZ30)

```csharp
// before: field names typed twice, one generic attribute for every output kind
[property: When("Payment")] Match<PaymentMethod> Payment,
[property: When("Lines[].Category")] Match<string> Category,
[property: Then(DirectiveKind.LimitMax, "Installments"), Range(1, 48)] int MaxInstallments,
[property: Then(DirectiveKind.DecreasePercent)] Percentual Discount

// now: [When] binds the member's name (situation field, else line field; YFR0101 if none);
// outputs are named like the DirectiveWriter methods
[property: When] Match<PaymentMethod> Payment,
[property: When] Match<string> Category,                                // → Lines[].Category
[property: LimitMax(nameof(SaleSituation.Installments)), Range(1, 48)] int MaxInstallments,
[property: Decrease] Percentual Discount                                // percent from the cell type

// RX (sketch): nothing to write. The generator adds TryDescribeWhen (⚑RX11), so a table that matched no row explains its
// closest row as a checklist, and the output columns give the static "affects" (⚑RX13):
//   ✓ Pagamento = Cartão de crédito   ✗ Total entre R$ 300,00 e R$ 1.000,00 (atual R$ 1.250,00)   — linha 3
```

### 4.3 Rules: messages, fields, parameters (✅ ⚑LZ31, LZ32)

```csharp
// before: message code + raw values; tier fields as nameof strings
d.Deny(FieldPath.Of("Payment"), "sale.boleto.above", RawValue.From(Max));      // RuleCode + RawValue
public static readonly RuleParameter<Percentual> Rate =
    new("rate", Percentual.FromPercentage(5), [nameof(SaleSituation.Tenant)], guard: new(Percentual.Zero, Percentual.FromPercentage(15)));

// now: typed field, typed key, argument type checked against MessageKey<Money>
d.Deny(SaleSituation.Fields.Payment, SaleText.BoletoAbove, Max);
public static readonly RuleParameter<Percentual> Rate =
    new("rate", Percentual.FromPercentage(5), [SaleSituation.Fields.Tenant], guard: new(Percentual.Zero, Percentual.FromPercentage(15)));

// RX (sketch): the same calls feed the "why"
//  - the Deny's typed field → affects = [Payment] (⚑RX13): the "?" on Payment lists this rule even when it didn't apply;
//  - the guard → when a tenant publishes 25%, the line says "limitado pela trava de 15%" (ClampedByGuardrail, ⚑RX6);
//  - the parameter's tier → "Cliente Gold 5% · Loja 12" (tier label from the Store field title + value, ⚑RX7).
```

### 4.4 Naming rules and tables (✅ ⚑LZ16; RX ⚑RX34)

```csharp
// before
set.TryGetTable("sale.installments", out var binding);
decision.Trace.For("sale.installments");

// now
set.TryGetTable(SaleRules.Tables.InstallmentTable, out var binding);
decision.Trace.For(SaleRules.Tables.InstallmentTable);
var publish = RuleAdmin.Commands.PublishTable.For(SaleRules.Tables.InstallmentTable, tierPath, baseVersion, from, rows, note);

// RX (sketch): code rules get the same kind of handle; no RX API takes a code string
d.Conditions(SaleRules.Rules.Card12x);
explanation.For(SaleRules.Rules.Card12x);
foreach (ref readonly var a in d.Adjustments)
    if (a.Rule.Is(SaleRules.Rules.GoldLoyalty)) { /* … */ }
```

### 4.5 Reading a limit and where it came from (RX-P0, ⚑RX1–RX3)

```csharp
// now: the value is typed, its origin is lost
int? max = d.Max(SaleSituation.Fields.Installments);                    // 6
var lines = d.Explain(catalog, pt).Limits;                              // Rule = default(RuleRef)

// RX (sketch)
var l = d.LimitOf(SaleSituation.Fields.Installments);
l.MaxSource.Is(SaleRules.Tables.InstallmentTable);                      // true
d.RefOf(l.MaxSource);                                                   // RuleRef("sale.installments", 1, Tier: 2, DataVersion: 42, RowId: 7f3c…)

var m = d.LimitOf(SaleSituation.Fields.ManualDiscount);
(m.MaxExceed, m.ApprovalPermission);                                    // (RequireApproval, SalePermissions.DiscountOverride)

// a Warn/Deny issued by a table row keeps the row (⚑RX3)
for (int i = 0; i < d.Violations.Count; i++)
    if (d.SourceOf(i) is { IsNone: false } src) log.Row(d.RefOf(src).RowId);
```

### 4.6 Why a rule did not apply (RX-P2, ⚑RX8–RX12)

```csharp
// now: only the first failing condition's text, and only with the Full trace
var t = SaleRules.Evaluate(s, new() { Trace = TraceLevel.Full }).Explain(catalog, pt).NotApplied;

// RX (sketch): on demand, no trace needed
var c = d.Conditions(SaleRules.Rules.Card12x)!;
foreach (var check in c.Checks) Console.WriteLine($"{check.State}: {c.Format(check.Info.Index, catalog, pt)}");
// Passed: requer Pagamento = Cartão de crédito
// Failed: requer Total ≥ R$ 1.000,00 (atual R$ 940,00 · faltam R$ 60,00)
// WouldPass: requer Categoria do cliente = Gold
```

### 4.7 One field, one output, the receipt (RX-P3, ⚑RX13–RX15)

```csharp
// before (this plan, 2026-11-19): strings, and a list of amount names on the rule set
public static string[] AmountFields => ["Total", "Discount"];
explanation.ForField("Installments");
explanation.ForField("Total");

// RX (sketch), on the simplified API
var e = d.Explain(catalog, pt);                                       // re-evaluates once with Full if the trace was Off (⚑RX15)
e.ForField(SaleSituation.Fields.Installments);                        // limit + row, the 12x rule with its checklist
e.ForField(SaleLineSituation.Fields.Quantity, line: 2);               // a line field
e.ForOutput(SaleRules.Outputs.InstallmentValue);                      // an output
e.ForObject();                                                        // the receipt: Initial → adjustments by group → Final
bool show = d.Affects(SaleSituation.Fields.Installments);             // the "?" appears only where it means something
```

### 4.8 What if (RX-P5, ⚑RX18–RX19)

```csharp
// now: Simulation replays past sales against a draft table — a different question

// RX (sketch): the same sale with one condition satisfied
var req = d.Conditions(SaleRules.Rules.Card12x)!.WhatIf!.Value;      // Total := R$ 1.000,00
d.WhatIf(in req, SaleSituation.Fields.Installments, catalog, pt)!.Summary;   // "Com Total ≥ R$ 1.000,00: até 12x"
```

### 4.9 View model (RX-P4, ⚑RX17, RX23, RX25)

```csharp
// RX (sketch): the screen writes nothing new; the generator answers each property by name with ForField / ForOutput
public partial class SaleVm : ValidatedViewModel
{
    [Observable, ConstraintsFrom] public partial Decision<SaleSituation>? Policy { get; set; }
    [Observable] public partial int Installments { get; set; }        // → ForField(SaleSituation.Fields.Installments)
    [Observable] public partial Money InstallmentValue { get; set; }  // → ForOutput(SaleRules.Outputs.InstallmentValue)
    [Observable] public partial Money Total { get; set; }             // the view asks for the receipt: .Why(layout: Receipt) → ForObject()

    void RecomputePolicy() => Policy = SaleRules.Evaluate(BuildSituation());   // trace Off; "why" pays only when opened
}
```

### 4.10 Tests

```csharp
// now: values only
d.Max(SaleSituation.Fields.Installments).ShouldBe(6);

// RX (sketch): origin, checklist and what-if, every rule by handle
d.ShouldLimit(SaleSituation.Fields.Installments).Max(6).From(SaleRules.Tables.InstallmentTable, row: 3);
d.ShouldNotApply(SaleRules.Rules.Card12x).ShouldFailOn(1, actual: new Money(940), missing: new Money(60));
```

## 5. Consistency pass (2026-11-21)

Checked against the approved ⚑LZ decisions (the localization README decision table) and `docs/agent/rules/all-projects.md`. Fixed in this
document:

| # | Was | Conflicts with | Now |
|---|---|---|---|
| C1 | `[Amount]` VM attribute + `ForAmount()` (added in the 2026-11-21 revision) | ⚑LZ28 as approved (LZ15 folded in without the attribute) | `ForField` / `ForOutput` / `ForObject()`; no VM attribute (04 §4.2, ⚑RX14 settled) |
| C2 | situation fields "marked `[Sensitive]`" | all-projects § Types: classification goes on the type, never per member | fields whose **type** is `[Sensitive]` (⚑RX26) |
| C3 | sensitive actual values masked in the UI by default | ⚑LZ25: sensitive arguments are shown in the UI, masked for logs and AI | shown in the UI; masked in logs, AI JSON, exports, server-attached reasons (⚑RX26 realigned) |
| C4 | `string` identities in public APIs: `ExplanationLine.Group`, `RuleRelation.Group`, `PathSegment.Key`, `WhyItem.Key` / `WhyLink.Target`, `TryGetWhy(ReadOnlySpan<char>)`, `Affects(ReadOnlySpan<char>)`, `ForPath`, `ExplainSaleField.Field`, `WhatIfSale.WhatIfKey`, `ExplainStoredSale.Field`, `RecordLimit(l.Field.Name, …)` | all-projects § String identities: identities in public APIs are value objects; ⚑LZ1 | `GroupRef` (⚑RX34), `WhyKey` (core, with ⚑WH1), `FieldPath` (core) |
| C5 | `AppliedRuleView.Kind` as display text (`"regra"`) | all-projects § Types: closed sets are enums; texts come from the catalog (⚑LZ2) | `AppliedRuleKind` enum, text through the catalog |
| C6 | three different `Card12x` rules (04 §4.1 used `s.Customer.Score`, not a field of the sale; `Money.Of` does not exist) | the doc-12 / test sale situation | one rule everywhere: `Payment == CreditCard && Total >= new Money(1000) && Tier == Gold` |
| C7 | gates without documentation or literal checks | ⚑LZ34 (Rules XML docs, generated members too), ⚑LZ1 / LZ17 | added to 05 §2 gates |
| C8 | ⚑RX24 adds a `RuleText` class on its own | ⚑LZ40 (approved 2026-11-21) proposes the same `[Messages]` class for the engine's existing codes | ⚑RX24 is decided together with ⚑LZ40 |

Checked and consistent: catalog + culture passed per call (⚑LZ26); `Stage.First("items")` kept (⚑LZ11 withdrawn); rule and table
codes stay explicit literals in their declarations (⚑LZ3); `DescribeAppliedRule` keeps string codes inside the wire record
with a `For(handle, …)` factory, the same pattern as `PublishTable.For` (⚑LZ16); dynamic-rule texts stay with the rule version
(⚑LZ22); `Perms.Sales.Close` is doc 12's name.

Outside this document, fixed the same day: the localization README (§3.6, README#ecosystem-fit, 05 §1 rows) and its [validation 01 §3](../validation/01-current-state-and-migration.md) no longer name
`[Amount]` / `ForAmount`, and all-projects § String identities gives the real ⚑LZ status.

## 6. Decision texts beyond their rows

The full text of ⚑RX rows too long for [decisions.md](decisions.md).

- ⚑RX24: Messages (**revised 2026-11-21**; decide with ⚑LZ40, which proposes the same `[Messages]` class for the engine's existing codes `rules.table.*` and the `rules.cond.*` templates): new **declared keys** in a `[Messages] RuleText` class of YFex.Rules with en + pt-BR language files (no new cases in the `RuleMessages` switch): `RuleText.Missing` (`rules.cond.missing`), `Actual`, `Between`, `WouldPass`, `Row`, `AlsoLimited`, `Stacked`, `Guardrail`, `TierCode`, `WhatIfSummary`, relation texts, with typed arguments (`MessageKey<Money>` …). Rejected: add cases to the hand-written `RuleMessages` switch (moving it to declared keys is an LZ item); texts built in code
- ⚑RX30: Reasons on server rejections (approved 2026-11-23; with RX40–RX42): `EnforceOptions.Reasons` (None default / Fields / Full); `ValidationProblem` and `ApprovalRequired` gain an optional `Reasons` (`WhyReportSet`: field → report); catalog from DI, culture from `CurrentUICulture` set by the RPC middleware from `CallContext.Culture`; generated `ApplyServer` keeps them for `IWhySource` until the next local decision. Rejected: the client re-evaluates to explain (impossible for thin clients, wrong when the server's data differs); always attach (cost on every rejection)
- ⚑RX34: Typed rule handles (new 2026-11-21): generated `SaleRules.Rules.X` (`RuleKey`: rule set, owner id, code) beside `RuleIds`; `TableRef` converts to `RuleKey`; `RuleGroup.Ref` → `GroupRef` (rule set + name) for explanation lines and relations, as `StageRef` is for stages; `RuleSource.Is` / `RuleRef.Is`; every RX API and test helper that names a rule takes `RuleKey`; strings only where the code is data (stored adjustments, wire queries, dynamic rules). Rejected: the rule struct as handle (`RefOf<Card12x>()`: needs a lookup from type to owner id at run time); `RefOf(string code)` (magic string)
- ⚑RX35: Equal-but-new decisions (found 2026-11-22; approved): State emits `partial void __OnSameValue_X(in T value, ref T field)` called when a reference-type `[Observable]` gets an `Equals` but not `ReferenceEquals` value (no `PropertyChanged`; removed by the compiler when not implemented); the Validation generator implements it for `[ConstraintsFrom]`: stores the new decision and raises `WhyChanged` only. Rejected: accept stale sources ("why" can name a rule that no longer sets the limit); `[EqualityComparer(typeof(ReferenceEqualityComparer))]` per property (boilerplate, `PropertyChanged` on every evaluation, and the State emitter calls `.Default`, which `ReferenceEqualityComparer` lacks)
- ⚑RX37: Shape and reach of a what-if (2026-11-22; approved): typed `WhatIfChange(SituationFieldRef Field, bool IsLineField, int Line, RawValue Value)` and `WhatIfRequest(RuleRef Rule, int Line, ImmutableArray<WhatIfChange>)` (no `ushort` tuples, 05 §5 C4); `RuleConditions.WhatIf`; core `WhyItem.WhatIf` key (`whatif:{code}[#row][@line]`); `Decision.TryGetWhatIf(WhyKey)` rebuilds the request (thin clients send only the key, ⚑RX32); core `IWhySource.TryWhatIf(key, path, catalog, culture, out report)`, generated for `[ConstraintsFrom]`. Rejected: Rules API only, each screen handling a `SimulateRequested` event itself (06 §1.2 sketch)
