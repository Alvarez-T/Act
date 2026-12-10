# 06 — Explanations: usage in rule sets, view models, commands, queries and handlers

## 1. Rule sets and the rich client

All blocks are `// (sketch)`: they use the names proposed above (pending ⚑) and the sale example of
[validation 12](../validation/12-workflow-example-sale.md) (`SaleSituation`, `SaleRules`, `Sale.Commands.CloseSale`, `SaleVm`). Existing APIs are used as
they are today: `IAggregateConfiguration<T>`, `.UseSituation<TS, TLoader>()`, `.Enforce(set, options)`,
`.OnDecisionMismatch(...)`, `IRuledCommandHandler<,,>`, `IDecisionAccessor<TS>`, `ICarriesSituation<TS>`,
`IdentitySituationLoader<,>`, `RuleAdmin.Queries.*`, `AddYFexRulesAdmin(...)`.

| # | Scenario | Who writes code | New API it touches |
|---|---|---|---|
| 9.1 | authoring rules and tables | rule author | `[Rule(Affects)]` (only when the generator can't see the field), optional `description` entries in the language file |
| 9.2 | rich client view model (Avalonia, offline POS) | screen author | nothing for the "?" (generated); `Affects`, `ForField`, `Conditions`, `WhatIf`, `DescribeAppliedRule` for custom actions |
| 9.3 | the view | screen author | `YWhy` (YFex.UI) |
| 9.4 | server command configuration | module author | `EnforceOptions.Reasons` (⚑RX30) |
| 9.5 | command handler | module author | `RefOf`, limit sources, `ToAuditDecision` (⚑RX21, RX33) |
| 9.6 | client receives a rejection | nobody (generated `ApplyServer`) | `ValidationProblem.Reasons` (⚑RX30) |
| 9.7 | thin clients (Blazor, mobile web): explain and what-if queries | module author | `ExplainFieldHandler`, `WhatIfHandler` (⚑RX32) |
| 9.8 | "rule as applied" | admin setup only | `RuleAdmin.Queries.DescribeAppliedRule` (⚑RX20) |
| 9.9 | explaining a stored sale (history, support, audit) | module author | `DecisionReplay` (⚑RX31) |
| 9.10 | approval with reasons | nobody | `ApprovalRequired.Reasons` (⚑RX30) |
| 9.11 | tests | rule author | `ShouldLimit(...).From(...)`, `ShouldFailOn(...)` |

### 1.1 Rule set authoring — almost nothing changes

Revised 2026-11-21 on the simplified API (⚑LZ28–LZ34). The "why" adds **nothing** to a rule set: no `AmountFields`
(⚑RX14 rewritten), no keys to write (⚑RX7 / ⚑LZ10), and `Affects` only when a rule's field comes from a helper.

```csharp
// (sketch) — the doc-12 sale as written today; nothing below is new for the "why"
[RuleSet<SaleSituation>("sale")]
public static partial class SaleRules
{
    public static readonly Stage Items    = Stage.First("items");
    public static readonly Stage Subtotal = Stage.After(Items, "subtotal");
    public static readonly Stage Payment  = Stage.After(Subtotal, "payment");
    public static readonly Stage Limits   = Stage.After(Payment, "limits");

    public static readonly RuleGroup Loyalty      = new(Subtotal, Resolve.Stack(cap: Percentual.FromPercentage(20)));
    public static readonly RuleGroup Installments = new(Limits,   Resolve.MostRestrictive);

    // ⚑LZ28: an output is a method; its handle SaleRules.Outputs.InstallmentValue is what ForOutput explains (⚑RX14)
    [Output(After = nameof(Payment)), Requested]
    public static Money InstallmentValue(in SaleSituation s, in RunningTotals<Money> t)
        => s.Installments > 0 ? t.Final / s.Installments : t.Final;
}

// The generator sees the typed handle SaleSituation.Fields.Installments → affects = [Installments] (⚑RX13), and emits
// SaleRules.Rules.Card12x (⚑RX34). Conditions split at && become the checklist (⚑RX8).
[Rule("installments.card.12x", Group = nameof(SaleRules.Installments))]
public readonly struct Card12x : IRule<SaleSituation>
{
    public static bool Applies(in SaleSituation s)
        => s.Payment == PaymentMethod.CreditCard && s.Total >= new Money(1000) && s.Tier == CustomerTier.Gold;
    public static void Evaluate(in SaleSituation s, ref DirectiveWriter d) => d.Limit(SaleSituation.Fields.Installments, max: 12);
}

// Typed message + typed field (⚑LZ31): the Deny is found by the scan too, so the "?" of Payment lists this rule.
[Rule("sale.boleto.max")]
public readonly struct BoletoMax : IRule<SaleSituation>
{
    public static readonly Money Max = new(5000);
    public static bool Applies(in SaleSituation s) => s.Payment == PaymentMethod.Boleto && s.Total > Max;
    // SaleText.BoletoAbove is a MessageKey<Money>: "Boleto só até {0}" — the argument type is checked at compile time
    public static void Evaluate(in SaleSituation s, ref DirectiveWriter d) => d.Deny(SaleSituation.Fields.Payment, SaleText.BoletoAbove, Max);
}

// The field comes from a helper the generator can't follow → YFR0026 until Affects is declared (constants: nameof stays).
[Rule("installments.campaign", Group = nameof(SaleRules.Installments), Affects = [nameof(SaleSituation.Installments)])]
public readonly struct CampaignInstallments : IRule<SaleSituation>
{
    public static bool Applies(in SaleSituation s) => s.Channel == Channel.Web;
    public static void Evaluate(in SaleSituation s, ref DirectiveWriter d) => Campaigns.LimitFor(in s, ref d);
}

// Tables: output columns already name their field (⚑LZ30) → affects; [When] columns become the closest-row checklist
// through the generated TryDescribeWhen (⚑RX11). Nothing to add.
[DecisionTable<SaleSituation>("sale.installments", HitPolicy.First, Group = nameof(SaleRules.Installments),
    EditableAt = new[] { nameof(SaleSituation.Tenant), nameof(SaleSituation.Store) })]
public partial class InstallmentTable
{
    public readonly partial record struct Row(
        [property: When] Match<PaymentMethod> Payment,
        [property: When] Band<Money> Total,
        [property: LimitMax(nameof(SaleSituation.Installments)), Range(1, 48)] int MaxInstallments,
        [property: LimitMin(nameof(SaleRules.InstallmentValue))] Money MinInstallment);
}
```

Display texts are entries of the module's language file (⚑LZ10), checked against the declarations by the Localization
generator (YFL0006 unknown entry, YFL0011 missing title). The only new entries the "why" reads are descriptions — optional:

```jsonc
// (sketch) — Sales.Rules/Messages/texts.pt-BR.json
{
  "situations": { "sale": { "Installments": "Parcelas", "Store": "Loja", "Total": "Total" } },   // "Loja" + value → tier label "Loja 12"
  "ruleSets": {
    "sale": {
      "title": "Venda",
      "stages": { "items": "Itens", "payment": "Pagamento", "limits": "Limites" },
      "groups": { "Loyalty": "Fidelidade", "Installments": "Parcelamento" }
    }
  },
  "rules": {
    "installments.card.12x": {
      "title": "12x sem juros no cartão",
      "description": "Compras a partir de R$ 1.000 no cartão podem ser parceladas em até 12x."   // shown under the title
    },
    "loyalty.gold": "Cliente Gold {0}"
  },
  "tables": { "sale.installments": "Tabela de parcelamento" }
}
```

The engine's own phrases ("faltam {0}", "linha {0}", "Padrão") are declared keys of YFex.Rules (`RuleText`, ⚑RX24) with
their own en and pt-BR files; an app overrides one by adding the same key to its `messages` section.

Dynamic rules need no change: their specs already carry fields and messages.

### 1.2 Rich client view model

The "?" on every rule-affected field needs **no code**: the Validation generator implements `IWhySource` for
`[ConstraintsFrom]` properties (⚑RX25). What the screen author changes is the trace level (⚑RX15) and, optionally, adds
custom actions.

```csharp
// (sketch) — before (12, step 2): Full trace on every change
void RecomputePolicy() => Policy = SaleRules.Evaluate(BuildSituation(), new() { Trace = TraceLevel.Full });

// after: Off; "why" re-evaluates with Full once, only when the user opens it
void RecomputePolicy() => Policy = SaleRules.Evaluate(BuildSituation());
```

What the generator adds to `SaleVm` (shown for reading, not written by hand):

```csharp
// (sketch) — generated by YFex.Validation.Generator for [Observable, ConstraintsFrom] Decision<SaleSituation> Policy
partial class SaleVm : global::YFex.Reasons.IWhySource
{
    public bool TryGetWhy(in FieldPath path, IMessageCatalog catalog, CultureInfo culture, out WhyReport report)
    {
        if (__serverReasons?.TryGet(path, out report) == true) return true;       // 9.6: last server rejection first
        report = default!;
        return Policy is { } d && d.TryGetWhy(path, catalog, culture, out report);
    }

    public event Action<string>? WhyChanged;

    private void __ApplyDecision_Policy(Decision<SaleSituation> value)
    {
        Validation.ReplaceAll(ViolationSource.Rule, 0, value is null ? default : value.Violations.AsSpan());
        __serverReasons = null;
        __vConstraintsChanged?.Invoke("");
        WhyChanged?.Invoke("");                // ⚑RX23: on every new decision reference
    }
}
```

Custom actions a screen may add (all pure and synchronous, except the server round trip for "rule as applied"):

```csharp
// (sketch) — inside SaleVm (catalog injected like the other services)
[Computed] public bool InstallmentsHasWhy => Policy?.Affects(SaleSituation.Fields.Installments) ?? false;   // no allocation

// "Simular" from the checklist: the UI raises SimulateRequested with the item's what-if request
[StateCommand]
void Simulate(WhatIfRequest request)
{
    if (Policy?.WhatIf(in request, SaleSituation.Fields.Installments, catalog, CultureInfo.CurrentUICulture) is { } r)
        toast.Info(r.Summary);                                           // "Com Total ≥ R$ 1.000,00: até 12x"
}

// "Ver regra como aplicada" (needs the server: old data versions live in the store)
[StateCommand]
async Task OpenAppliedRuleAsync(RuleRef rule, CancellationToken ct)
{
    var r = await dispatcher.QueryAsync<RuleAdmin.Queries.DescribeAppliedRule, AppliedRuleView>(
        RuleAdmin.Queries.DescribeAppliedRule.For(SaleRules.Ref, rule), ct);     // like PublishTable.For (⚑LZ16)
    if (r.TryGetValue(out var view)) await navigator.NavigateTo(new AppliedRuleRoute(view));
}

// A one-off text without the UI component (receipt footer, a support note)
string WhyInstallments() => Policy!.Explain(catalog, CultureInfo.CurrentUICulture).ForField(SaleSituation.Fields.Installments).ToString();

// The checklist of one rule (e.g. a "como conseguir 12x?" banner)
RuleConditions? TwelveX() => Policy!.Conditions(SaleRules.Rules.Card12x);                       // ⚑RX34, no code string
```

### 1.3 View

```csharp
// (sketch) — Avalonia fluent markup; YWhy comes from the UI plan (⚑WH4, WH5)
YIntegerInput().Bind(vm.Installments).Why()                            // "?" inside, flyout, List layout
YMoneyText().Bind(vm.Total).Why(layout: WhyLayout.Receipt)             // Receipt layout → ForObject(), the receipt (⚑RX14)
YPercentInput().Bind(vm.ManualDiscount).Why(trigger: WhyTrigger.Link)  // "até 5% · por quê?"
```

## 2. Server, handlers and thin clients

### 2.1 Server command configuration

Today a server rejection returns violations only (`RulesStage` → `Error.Validation(...)`). With ⚑RX30 the rules stage can attach
the reasons of the rejected fields, so thin clients — and rich clients whose offline decision the server overruled — explain
the same way.

```csharp
// (sketch) — SaleBaseline (12, step 0) with the new option
b.Command<Sale.Commands.CloseSale, Receipt>()
 .Validation(v => { /* unchanged */ })
 .RequirePermission(Perms.Sales.Close)
 .UseSituation<SaleSituation, SaleSituationLoader>()
 .Enforce(SaleRules.Set, new EnforceOptions
 {
     Trace   = TraceLevel.Off,                  // unchanged default; only a rejection re-evaluates with Full
     Reasons = RejectionReasons.Fields,         // ⚑RX30: None (default) | Fields (a report per rejected field) | Full
 })
 .OnDecisionMismatch(DecisionMismatchPolicy.AcceptAndFlag);

// Queries that expose decisions keep their shape; a rich client explains locally from the decision it receives.
b.Query<Sale.Queries.GetSaleOptions, SaleOptionsView>()
 .UseSituation<SaleSituation, IdentitySituationLoader<Sale.Queries.GetSaleOptions, SaleSituation>>()
 .Enforce(SaleRules.Set)
 .Cacheable();
```

Server text needs a catalog and a culture: the stage resolves `IMessageCatalog` from DI and uses `CultureInfo.CurrentUICulture`,
which the RPC call-context middleware sets from `CallContext.Culture` for the call (YFex.Messaging.Rpc already carries the
culture; Cqrs never references Messaging). Reason paths go through the same `EnforceOptions.Paths` map as violations.

### 2.2 Command handler

```csharp
// (sketch) — CloseSaleHandler (12, step 4) with sources and audit refs
public sealed class CloseSaleHandler(ISaleStore store) : IRuledCommandHandler<Sale.Commands.CloseSale, Receipt, SaleSituation>
{
    public async Task<Receipt> HandleAsync(Valid<Sale.Commands.CloseSale> cmd, Decision<SaleSituation> d, CancellationToken ct)
    {
        var sale = SaleAggregate.Create(cmd.Value, d.Totals);
        sale.RecordAdjustments(d.Adjustments);                      // unchanged (03 §2): code, version, tier, data version, row

        // optional (⚑RX33 ✅): which rule or row set each limit the customer saw — already in the stored refs, no RecordLimit
        var stored = d.ToStored();                                  // Rules: adjustments + LimitMin/LimitMax/Options winners + sources
        sale.RecordRuleRefs(stored.Rules);                          // the app's own column; replay (9.9) recovers them without it

        using var bytes = new ArrayPoolBufferWriter<byte>();
        Situation.WriteTo(d.Situation, bytes);
        sale.RecordDecision(d.Fingerprint, d.RulesetVersion, bytes.WrittenSpan);   // enough to replay and explain later (9.9)

        AuditScope.Current?.Decision(d.ToAuditDecision());       // ⚑RX21: applied refs + limit sources, not just a count
        await store.SaveAsync(sale, ct);
        return new Receipt(sale.Id, d.Totals.Final);
    }
}

// (sketch) — a classic handler reads the same decision through the existing accessor
public sealed class CloseSaleClassicHandler(ISaleStore store, IDecisionAccessor<SaleSituation> decisions)
    : ICommandHandler<Sale.Commands.CloseSale, Receipt>
{
    public async Task<Receipt> HandleAsync(Sale.Commands.CloseSale cmd, CancellationToken ct)
    {
        var d = decisions.Current!;
        foreach (ref readonly var a in d.Adjustments) { /* a.Rule is the RuleRef, as today */ }
        /* … */
    }
}
```

### 2.3 Client receives a rejection

```csharp
// (sketch) — nothing changes in SaleVm.CloseAsync; ApplyServer (State) already maps violations to fields.
var result = await dispatcher.CommandAsync<Sale.Commands.CloseSale, Receipt>(cmd, ct);
switch (ApplyServer(in result))     // generated: violations → bag; new: Reasons → __serverReasons (9.2)
{
    case ServerOutcome.Ok: /* … */ break;
}

// Error case in YFex.Cqrs gains an optional member (⚑RX30); the RPC formatter (D26) carries it.
public readonly record struct ValidationProblem(ViolationList Violations)
{
    public WhyReportSet? Reasons { get; init; }       // field path → WhyReport; null unless EnforceOptions.Reasons ≠ None
}
```

A rich client normally explains from its own decision. Server reasons matter when the server decided differently (data
changed while offline) or the client is thin; the generated `TryGetWhy` answers from them until the next local decision.

### 2.4 Thin clients: explain and what-if queries

A thin client has no rule engine. It asks the server, sending the situation, which the server sanitizes like `GetSaleOptions`.

```csharp
// (sketch) — Sales.Contracts
public partial class Sale
{
    public static partial class Queries
    {
        public sealed partial record ExplainSaleField(SaleSituation Situation, FieldPath Field)
            : IQuery<WhyReport>, ICarriesSituation<SaleSituation>, IExplainQuery, ICacheable;

        public sealed partial record WhatIfSale(SaleSituation Situation, FieldPath Field, WhyKey WhatIfKey)
            : IQuery<WhatIfView>, ICarriesSituation<SaleSituation>, IWhatIfQuery;
    }
}

// (sketch) — configuration: same loader and rule set as GetSaleOptions; Full trace because explaining is the purpose
b.Query<Sale.Queries.ExplainSaleField, WhyReport>()
 .RequireAuthenticated()
 .UseSituation<SaleSituation, IdentitySituationLoader<Sale.Queries.ExplainSaleField, SaleSituation>>()
 .Enforce(SaleRules.Set, new EnforceOptions { Trace = TraceLevel.Full })
 .Cacheable();                                         // key = situation + field + culture; invalidated by RulesetPublished

b.Query<Sale.Queries.WhatIfSale, WhatIfView>()
 .RequireAuthenticated()
 .UseSituation<SaleSituation, IdentitySituationLoader<Sale.Queries.WhatIfSale, SaleSituation>>()
 .Enforce(SaleRules.Set);

// (sketch) — ready-made generic handlers in YFex.Cqrs (⚑RX32)…
services.AddTransient<IQueryHandler<Sale.Queries.ExplainSaleField, WhyReport>,
    ExplainFieldHandler<Sale.Queries.ExplainSaleField, SaleSituation>>();
services.AddTransient<IQueryHandler<Sale.Queries.WhatIfSale, WhatIfView>,
    WhatIfHandler<Sale.Queries.WhatIfSale, SaleSituation>>();

// …which are a few lines each, so a hand-written one stays easy:
public sealed class ExplainFieldHandler<TQuery, TS>(IDecisionAccessor<TS> decisions, IMessageCatalog catalog)
    : IQueryHandler<TQuery, WhyReport>
    where TQuery : IQuery<WhyReport>, IExplainQuery
    where TS : ISituation<TS>
{
    public Task<WhyReport> HandleAsync(TQuery q, CancellationToken ct)
        => Task.FromResult(decisions.Current!.TryGetWhy(q.Field, catalog, CultureInfo.CurrentUICulture, out var r)
            ? r : WhyReport.Empty(q.Field));
}

public interface IExplainQuery { FieldPath Field { get; } }
public interface IWhatIfQuery : IExplainQuery { WhyKey WhatIfKey { get; } }
```

`WhatIfKey` is the `WhyKey` of a `WhatIfRequest` taken from the report (⚑RX17 keys). The handler accepts it only if it
matches a condition of that decision's rules, so a client cannot make the server evaluate arbitrary field changes.

## 3. Stored decisions, approvals, tests and the decisions these examples raised

### 3.1 Rule as applied

```csharp
// (sketch) — YFex.Rules.Admin (YFex.Messaging repo): a new query next to GetRuleDefinition (⚑RX20)
public static partial class Queries
{
    [MemoryPackable]
    public sealed partial record DescribeAppliedRule(string RuleSet, string Code, int Version, int Tier, long DataVersion, Guid RowId)
        : IQuery<AppliedRuleView>, ICacheable       // culture: CurrentUICulture of the call; the codes are data on the wire
    {
        /// <summary>Built from the rule-set handle and a line's RuleRef, so callers never type a code (⚑RX34).</summary>
        public static DescribeAppliedRule For(RuleSetRef set, in RuleRef rule)
            => new(set.Code, rule.Code, rule.Version, rule.Tier, rule.DataVersion, rule.RowId);
    }
}

// handler: the store lookup GetRuleDefinitionHandler does today + the pure builder in YFex.Rules
public sealed class DescribeAppliedRuleHandler(RulePublisher publisher, IMessageCatalog catalog)
    : IQueryHandler<Queries.DescribeAppliedRule, AppliedRuleView>
{
    public async Task<AppliedRuleView> HandleAsync(Queries.DescribeAppliedRule q, CancellationToken ct)
    {
        var host = publisher.Registry.Get(q.RuleSet);
        var data = q.DataVersion > 0 ? await publisher.Store.GetByVersionAsync(q.RuleSet, q.DataVersion, ct) : null;
        return host.DescribeApplied(new RuleRef(q.Code, q.Version, q.Tier, q.DataVersion, q.RowId), data, catalog,
            CultureInfo.CurrentUICulture);
    }
}

// setup
services.AddYFexRulesAdmin(o =>
{
    o.ViewPermission        = RuleAdminPermissions.View;   // existing: raw history and data admin-only
    o.AppliedRulePermission = null;                        // new: any signed-in user may see "rule as applied"
});
```

### 3.2 Explaining a stored sale (history, support, audit)

The handler in 9.5 stored the situation bytes, the `RulesetVersion` and the fingerprint. Months later a support screen asks
"why did sale 123 get 6x?" (⚑RX31):

```csharp
// (sketch)
public sealed partial record ExplainStoredSale(SaleId Sale, FieldPath? Field) : IQuery<WhyReport>;

public sealed class ExplainStoredSaleHandler(ISaleStore sales, IRuleStore store, RuleSetHost<SaleSituation> host,
    IMessageCatalog catalog) : IQueryHandler<ExplainStoredSale, WhyReport>
{
    public async Task<WhyReport> HandleAsync(ExplainStoredSale q, CancellationToken ct)
    {
        var stored = await sales.GetDecisionAsync(q.Sale, ct);          // bytes, RulesetVersion, fingerprint, adjustments
        var culture = CultureInfo.CurrentUICulture;

        // 1. Replay: gather the data as it was (I/O first), then evaluate (pure) with a Full trace.
        var data = await DecisionReplay.LoadDataAsync(store, host.Definition, stored.RulesetVersion, ct);
        var replay = DecisionReplay.Evaluate(host.Definition, data, stored.Situation.Span);
        if (replay.Fingerprint == stored.Fingerprint && replay.TryGetWhy(q.Field ?? "", catalog, culture, out var why))
            return why;

        // 2. Fallback (the code rules changed since: fingerprint differs): explain from what was persisted.
        return StoredDecisions.ToWhy(stored.Adjustments, stored.Limits, host.Definition, catalog, culture);
    }
}
```

`DecisionReplay.LoadDataAsync` reads the data versions ≤ `RulesetVersion.DataVersion` for the situation's tier path
(`IRuleStore.LoadAsync` + `RuleData.With`); `Evaluate` compiles with the public `CompiledRuleSet.Compile` at the stored
effective date. The fallback report says it comes from the record ("explicação a partir do registro; regras alteradas desde
então").

### 3.3 Approval with reasons

```csharp
// (sketch) — nothing new to configure: with EnforceOptions.Reasons ≠ None the ApprovalRequired error carries reasons too.
public readonly record struct ApprovalRequired(ApprovalRequestList Approvals, ulong DecisionFingerprint, ViolationList Violations = default /* … */)
{
    public WhyReportSet? Reasons { get; init; }      // ⚑RX30 — "Desconto manual: até 5% (tabela Desconto manual, linha Vendedor)"
}
// The manager's approval dialog (validation 08 §8) shows Reasons["ManualDiscount"] above "Aprovar 8%".
// On a rich client the same text comes from the local decision: Policy.TryGetWhy("ManualDiscount", …).
```

### 3.4 Tests

```csharp
// (sketch) — YFex.Validation.Testing helpers (03 §7) extended; every rule is named by its handle (⚑RX34)
var d = SaleRules.Evaluate(s);                                          // trace Off is enough now
d.ShouldLimit(SaleSituation.Fields.Installments).Max(6).From(SaleRules.Tables.InstallmentTable, row: 3);
d.ShouldNotApply(SaleRules.Rules.Card12x)                               // re-evaluates with Full on demand
 .ShouldFailOn(1, actual: new Money(940), missing: new Money(60))
 .AndWouldPass(2);
d.WhatIf(d.Conditions(SaleRules.Rules.Card12x)!.WhatIf!.Value, SaleSituation.Fields.Installments, catalog, pt)!.Summary
 .ShouldBe("Com Total ≥ R$ 1.000,00: até 12x");
```

### 3.5 Decisions raised by these examples

These examples raised ⚑RX30–RX33 and ⚑RX40–RX42; their rows are in [decisions.md](decisions.md).

New helpers named above and not yet in 04 §3–§6: `Decision.LimitOf(SituationFieldRef)` (04 §3.1), `DescribeAppliedRule.For(RuleSetRef, RuleRef)`,
`WhyReportSet`, `ToAuditDecision`, `StoredDecisions.ToWhy`, `ShouldLimit/ShouldFailOn/AndWouldPass` test helpers.

Phase mapping: RX30 and RX32 form a new **RX-P7 Server and thin clients** (after RX-P4; YFex.Cqrs, the State generator's
`ApplyServer`, YFex.Messaging.Rpc for the culture and the error formatter); RX31 joins RX-P6. RX-P7 tests: a rejection carries
reasons for the rejected fields only (Fields) and none with None; culture taken from the call; RPC round trip of
`ValidationProblem.Reasons` (golden); `ApplyServer` precedence over the local decision; generic handlers with a sanitizer; a
what-if key from another rule is refused. RX-P6 adds: replay of a stored sale equals the original fingerprint; fallback after a
`CodeVersion` change.
