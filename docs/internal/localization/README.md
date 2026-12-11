# Localization and typed identities (no magic strings)

> Status: **APPROVED IN PART 2026-11-20.** ⚑LZ1–LZ7 approved (LZ2 and LZ10 as revised in §3.2–§3.3: every language lives in
> files), plus sectioned language files and cultures pt-BR + en. 2026-11-21: ⚑LZ12, LZ13, LZ14, LZ26 approved; LZ11 withdrawn;
> LZ15 folded into ⚑LZ28; Rules simplifications S1–S5 recorded as ⚑LZ28–LZ33; later the same day ⚑LZ9, LZ16, LZ28–LZ34 approved; the rest pending. **LZ-P4 built and closed 2026-11-21** (log §7). ⚑LZ8, LZ17–LZ25 approved 2026-11-21; ⚑LZ27 waits for a later review. LZ-P1, LZ-P2 and LZ-P3 **built 2026-11-20, uncommitted** (repo `YFex.Localization`; log: §7).
> **2026-11-28** (user, gallery review GR9): ⚑LZ27 not needed now; ⚑LZ35–LZ42 approved as recommended; ⚑LZ43 left for
> later; ⚑LZ44 answered by GR9 (gallery texts move to keys). Run-time language switch designed and built: ⚑LZ45–LZ50
> approved (LZ46 with the simpler `{g:GalleryText Name}` syntax the user asked for, LZ49 revised after the user asked to
> store the choice where views keep what they remember); ⚑LZ51–LZ52 pending (§3.8, log §7). GR9 phase 3 (controls and shell follow a switch): ⚑LZ53–LZ59 decided by recommendation.
> **2026-11-29:** key authoring tool `yfex-texts add` designed and LZ-T1 built (writes the C# declaration and every language-file entry;
> ⚑LZ60–LZ64, LZ66–LZ69 approved the same day as recommended; ⚑LZ65 pending): [03-key-authoring-tool.md](03-key-authoring-tool.md).
> ⚑LZ70 (compact numbers, asked by the YFex.UI posts plans) pending.
> ⚑LZ71 (a bug: `TextFolding.FoldChar` throws on half of a surrogate pair, so search on text with an emoji fails; asked by the
> YFex.UI chat build 2026-11-30) decided 2026-12-07 as recommended and built in core with the move of `TextFolding` (filters ⚑FL18).
> Prefix `LZ` was unused.
> Origin: review of the Rules "why" plan ([rules/04](../rules/04-explanations-for-ui.md)) against
> `_ignore/SaleScenario`. The user found the plan too dependent on strings (`[Situation("sale")]`, `"stock.out"`,
> `AmountFields => ["Total"]`, a hand-written `IMessageSource` switch) and asked for typed identities, a modern
> multi-language text system, and a rule against magic strings (added to
> [all-projects § String identities](../../agent/rules/all-projects.md)).
> Code examples before / after: [01-sale-scenario-before-after.md](01-sale-scenario-before-after.md).

## 1. Problem

Two different kinds of string are mixed today, and both are typed by hand at every use:

| Kind | Examples in the sale sample | What goes wrong |
|---|---|---|
| **Identity**: names a thing; stored, signed or sent | `"sale"`, `"promo.l3p2"`, `"sale.installments"`, `"stock.out"`, `"Lines[].Quantity"`, `"CustomerId"`, `"Payment"` in `[When]`, `"sales.close"`, `["Total"]` | a typo or rename compiles and fails at run time (no message, wrong field, rule not found) |
| **Text**: shown to a person, per culture | `"Leve 3 pague 2"`, `"{field}: só há {0} em estoque"`, `"Parcelas"`, `[Permission(Name = "Fechar venda")]`, `IMessageBox` `Ok = "OK"` | keys repeated between the rule and the catalog; argument count and types unchecked; no missing-translation check; three localization systems (atlas F12) |

What already exists and is the model to generalize:

- **Authorization `[PermissionCatalog]`** (`YFex.Authorization.Public/Attributes.cs:18`): the id is a literal **once**, in the
  declaring attribute; the generator emits the typed property (`SalePermissions.Close`), `Ids` constants for attribute
  arguments, and an analyzer checks references. The id is never derived from the property name, because it is stored.
- **Generated field handles:** `CloseSale.Fields.CustomerId` (`FieldPath`) and `SaleSituation.Fields.Installments`
  (`SituationField<,>`) are already emitted. The sample's `FieldPath.Of("CustomerId")` is avoidable today.
- **Module message catalogs:** `YFex.Validation.Generator/MessagesGenerator.cs` turns `messages.<culture>.json` into an
  `IMessageSource` with a static switch (no `ResourceManager`). It emits **no typed keys**, so callers still write the key.
- **Core contracts:** `YFex/src/YFex/Localization` — `IMessageSource`, `IMessageCatalog`, `MessageCatalog` (layered,
  culture-major fallback, `RawValue` args without boxing). `MessageCatalog` contains the rendering engine.

## 2. Evaluation: how to produce multi-language text

| Approach | Lookup cost | AOT / trim | Typed keys | Argument checks | Tenant / dynamic layers | Plurals | Translator tooling |
|---|---|---|---|---|---|---|---|
| `.resx` + `ResourceManager` (+ generated Designer class) | string hash per lookup, per-culture satellite assemblies | works, satellite deployment per culture | properties, but they return a raw format string | none: `string.Format(object[])`, boxes value types | not built in (custom `ResourceManager`) | none | good (VS editor, XLIFF tools) |
| `IStringLocalizer` (Microsoft.Extensions.Localization) | same as resx + DI indirection | as resx | none (`localizer["key"]`) | none, `params object[]` | not built in | none | as resx |
| gettext `.po` | dictionary | third-party runtime | none | none | no | yes | very good |
| ICU / Unicode MessageFormat | parse or cache per message | third-party in .NET | none | partly (named args) | no | **yes** (plural, select) | good |
| **Generated catalog (YFex today)** | static switch on the key | **clean** | **none yet** | none yet (`RawValue`, no boxing) | **built in** (layers) | none | none yet |
| **Generated catalog + typed keys (proposed)** | **array index** for module texts; layers only when present | clean | **yes** | **yes, compile time** | built in | ICU-style subset (⚑LZ8) | export / import (⚑LZ23) |

Conclusion: `.resx` is not the better choice for YFex. It gives typed *names* but untyped *arguments*, no layers
(dynamic → tenant → app → module → built-in, which Rules and Notifications need), boxing on every format, and satellite
assemblies per culture. The existing generated catalog already wins on AOT, layers and allocation; it lacks typed keys,
argument checks, missing-translation diagnostics, plurals and a translator workflow. This plan adds those (⚑LZ2, LZ4,
LZ7, LZ8, LZ23). `.resx` stays reachable only through an optional `IStringLocalizer` bridge for ASP.NET hosts (⚑LZ24).

## 3. Design

### 3.1 Identity value objects, and the compile-time guarantee (⚑LZ1)

A value object alone does not catch errors at compile time when it converts implicitly from `string`:
`RuleCode c = "stok.out";` still compiles. The guarantee comes from **generated symbols + an analyzer**:

- Every identity is declared once (attribute literal or catalog member). The generator emits the symbol.
- Every API that takes an identity takes the value object (`RuleCode`, `MessageKey`, `FieldPath`, `Permission`,
  `SituationField<,>`, new `TableRef` / `RuleSetRef`), never `string`.
- Analyzer **YFX0100**: a string literal, interpolation or concatenation converted to an identity type outside its
  declaration is an error (tests and the declaring attribute are exempt). Data that really arrives as text (database,
  wire, tenant edits) goes through `TryCreate` / `Parse` at the boundary — no implicit conversion involved.

Recommended: keep the implicit `string` conversions (no break across repos) and enforce through YFX0100. Alternative:
remove them (purest, breaking in Validation, Rules, Cqrs, Messaging, State, UI).

### 3.2 Typed message keys (⚑LZ2, LZ3, LZ4)

Core gets the key types (they are named by Validation, Rules, Cqrs, Notifications, UI):

```csharp
namespace YFex.Localization;

/// Key of a text without arguments. Carries its module and index so the module lookup is an array read.
public readonly struct MessageKey : IEquatable<MessageKey>, ISpanFormattable { public string Value { get; } … }
/// Key whose template takes typed arguments: SaleText.StockOut is MessageKey<decimal>.
public readonly struct MessageKey<T0> { public MessageKey Key { get; } … }
public readonly struct MessageKey<T0, T1> { … }
public readonly struct MessageKey<T0, T1, T2> { … }
```

Declared in C# with the key only; **every language, the main one included, lives in a language file** (approved
2026-11-20, revising the first proposal that put neutral-culture text on the declaration):

```csharp
[Messages]
public static partial class SaleText
{
    [Message("sale.boleto-needs-customer")] public static partial MessageKey BoletoNeedsCustomer { get; }
    [Message("stock.out")]                  public static partial MessageKey<decimal> StockOut { get; }
}
// generated: SaleText.Keys.StockOut = "stock.out" (const, for attribute arguments only)
```

```json
// texts.pt-BR.json / texts.en.json — sections, each checked against its declarations (§3.3)
{ "messages": { "sale.boleto-needs-customer": "Boleto exige cliente identificado", "stock.out": "{field}: só há {0} em estoque" } }
```

Checked cultures come from MSBuild `YFexCultures` (default `pt-BR;en`).

Generator diagnostics: placeholder count ≠ generic arity; a culture file with an unknown key, a missing key (per
culture listed in MSBuild `YFexCultures`), or different placeholders; unused key. The current JSON-only path keeps
working for modules that have no C# declarations.

Key literal: explicit once in the declaration (recommended, same as permission ids: violation codes are stored in audit
and sent on the wire, so a rename must not change them). Alternative: derived from prefix + member name, made safe by
the shipped-identities file (⚑LZ27).

Call sites take the typed key, so the argument is checked by the compiler:

```csharp
w.Add(CloseSale.Fields.CustomerId, SaleText.BoletoNeedsCustomer);
v.Add(CloseSale.Fields.Lines.At(i).Quantity, SaleText.StockOut, available);   // available must be decimal
catalog.Format(SaleText.StockOut, 3m, culture, fieldKey: …);
```

`MessageKey` converts implicitly to `RuleCode` (same string), so violations keep their stored code.

### 3.3 Texts declared where the thing is declared (⚑LZ9, LZ10, LZ20)

Display texts of rules, tables, rule sets, stages, groups, situation fields and permissions live in the sections of the
language files, addressed by the declaration's identity; the generator turns them into the catalog keys of ⚑RX7, so nobody
types a key, and reports entries whose declaration does not exist and declarations without a title:

```json
{
  "messages":    { "stock.out": "{field}: só há {0} em estoque" },
  "situations":  { "sale": { "Installments": "Parcelas", "Tenant": "Empresa" } },
  "ruleSets":    { "sale": { "title": "Venda", "stages": { "items": "Itens" }, "groups": { "Installments": "Parcelamento" } } },
  "rules":       { "promo.l3p2": { "title": "Leve 3 pague 2", "description": "Na compra de 3, a terceira sai grátis." } },
  "tables":      { "sale.installments": { "title": "Tabela de parcelamento" } },
  "permissions": { "sales.close": { "title": "Fechar venda" } },
  "fields":      { "SaleVm.ManualDiscount": "Desconto manual" }
}
```

| Section entry | Catalog key |
|---|---|
| `messages.{key}` | `{key}` |
| `situations.{situation}.{field}` | `{situation}.{field}` (what `Explanation` asks today) |
| `ruleSets.{set}.title` / `.description` | `{set}` / `{set}.description` |
| `ruleSets.{set}.stages.{code}` / `.groups.{name}` | `{set}.stage.{code}` / `{set}.group.{name}` |
| `rules.{code}` / `tables.{code}` `.title` / `.description` | `{code}` / `{code}.description` |
| `permissions.{id}` `.title` / `.description` | `perm.{id}` / `perm.{id}.description` |
| `fields.{Type}.{Path}` | `{Type}.{Path}` (view models, contracts) |

Attribute arguments that must name a message use the generated `Keys` constants.

Field names: one title on the situation or contract member. View models inherit it through the existing
`[SituationSource]` / `[ValidatesAs]` name mapping, so `"sale.Installments" or "Installments"` duplicates disappear.

### 3.4 Lookup performance (⚑LZ7)

- A generated `MessageKey` holds `(string Value, ModuleTexts Module, ushort Index)`. Module lookup =
  `Module.Templates[cultureIndex][Index]`; no hashing, no switch.
- Override layers (dynamic, tenant, app) are `FrozenDictionary<string,string>` per culture and are consulted only when
  the catalog has any (one length check on the hot path).
- Rendering stays the current span renderer (stackalloc first, pooled buffer after). Typed overloads convert
  `T0` to `RawValue` through `RawValue.From` overloads / `IRawValue<T>`, so no boxing.
- RX-P0-style benchmark: format a 1-argument key, built-in layer vs module vs tenant override.

### 3.5 Plurals and choices (⚑LZ8)

`"{0, plural, one {# parcela} other {# parcelas}}"` and `"{0, select, Pix {…} other {…}}"` — the ICU syntax subset, no
nested formats. .NET exposes no CLDR plural rules, so the library ships plural rules for the cultures YFex uses (pt, en,
es first) as generated tables. The generator validates the syntax at build time.

### 3.6 Rules-specific replacements (⚑LZ11–LZ16, LZ28–LZ33)

| Today | Proposed | ⚑ |
|---|---|---|
| `Stage.First("items")` | `[Stage] public static partial Stage Items { get; }`, `[Stage(After = nameof(Items), Title = "Subtotal")]` | LZ11 |
| `[When("Payment")]`, `[Then(LimitMax, "Installments")]` | `[When]` infers the field from the row parameter name; `[Then(LimitMax, nameof(SaleSituation.Installments))]` when names differ | LZ12 |
| `FieldPath.Of("Lines[].Quantity", i)` | `CloseSale.Fields.Lines.At(i).Quantity` (generated nested path structs) | LZ13 |
| `v.Invariant(static (in CloseSale c, ref ViolationWriter w) => { if … w.Add(…) })` | `v.Field(c => c.CustomerId).Required().When(c => c.Payment == PaymentMethod.Boleto).Message(SaleText.BoletoNeedsCustomer)`; general case `v.Rule(c => …, on: c => c.CustomerId, SaleText.X)`; `Invariant` stays for several violations, written `(in c, ref w) =>` (C# 14 modifiers without types) | LZ14 |
| `public static string[] AmountFields => ["Total"]` (⚑RX14) | ~~`[Amount]` on the view-model property + `Explanation.ForAmount()`~~ (dropped 2026-11-21 when ⚑LZ15 folded into ⚑LZ28: the receipt is `Explanation.ForObject()`, outputs `ForOutput`, no VM attribute); `ForField(SaleSituation.Fields.Installments)` instead of `ForField("Installments")` | LZ15 → LZ28 |
| `Set.TryGetTable("sale.installments", …)`, `Trace.For("sale.installments")`, `PublishTable("sale", "sale.installments", …)` | `SaleRules.Tables.Installments` (`TableRef<InstallmentTable.Row>`), `InstallmentTable.Code`, `PublishTable.For(SaleRules.Tables.Installments, …)` | LZ16 |

### 3.7 Placement (⚑LZ5, LZ6)

Recommended: new repository **`YFex.Localization`**.

| Piece | Where |
|---|---|
| `MessageKey`, `MessageKey<…>`, `IMessageSource`, `IMessageCatalog`, `[Messages]`, `[Message]` | YFex core `Localization` (named by many libraries) |
| `MessageCatalog` renderer, override layers, plural rules, culture fallback | `YFex.Localization` (engine; core holds types only) |
| generator + analyzers (catalog, YFX0100 literal identities, missing translations) | `YFex.Localization.Generator` (moves `MessagesGenerator` out of `YFex.Validation.Generator`) |
| translator export / import, pseudo-locale | `YFex.Localization.Tools` (CLI) |
| `IStringLocalizer` bridge | `YFex.Localization.Extensions` (optional) |
| tenant / dynamic stores | adapters at their owners (⚑LZ22) |

Layer order becomes core → Localization → Validation → … Libraries that only read texts keep referencing core
contracts; composition roots reference the engine. Alternative: keep the ~250-line renderer in core and add only the
generator package (smaller move, but behaviour stays in core against the core rule).

### 3.8 Run-time language switch (⚑LZ45–LZ59)

The UI read its texts when a template was applied (`{x:Static loc:UiStrings.X}`) or a control was built, so a language
change needed a restart. Built 2026-11-28 (GR9 phase 1):

| Piece | Where | What |
|---|---|---|
| `CultureSwitch` (public) | YFex.Localization | one per app (DI singleton): `Cultures`, `Culture`, `FormatCulture`, `Set(culture, formats?)` sets the process defaults and the thread's cultures and raises `Changed`; `Match("pt-PT")` → the offered `pt-BR` |
| `Ids` enum + `KeyOf(Ids)` | YFex.Localization generator | every `[Messages]` class's plain keys by name, for XAML and settings (keys with arguments are left out); YFL0010 also covers members named `Ids` / `KeyOf` |
| `CultureLocator`, `ICultureListener` (internal) | YFex.UI.Public | the platform hands it the app's switch; listeners are held weakly and told after each switch |
| `CulturePreference` (internal) | YFex.UI.Public | the choice in the app's per-user `IFormStore` under `ui/culture`; restored before the first window, saved after each switch |
| `MessageTextExtension`, `BindText`, `{loc:UiText X}` | YFex.Avalonia | a live binding per text; control templates moved from `x:Static` (79 uses) |
| `<Class>Extension` per `[Messages]` class | YFex.UI generator | `{g:GalleryText HomeTitle}`: IDE completion from `Ids`, build error on a wrong name |
| `ViewModel.OnCultureChanged()` | YFex.Mvvm | weak listener; announces every property (empty name), so `Title => Text(Key)` and formatted values are read again |

```xml
<!-- before: read once -->
<YButton ToolTip.Tip="{x:Static loc:UiStrings.Close}" />
<TextBlock Text="Buttons" />
<!-- after: follows the language -->
<YButton ToolTip.Tip="{loc:UiText Close}" />
<TextBlock Text="{vm:ActionsText Buttons}" />
```

```csharp
services.AddSingleton(new CultureSwitch([CultureInfo.GetCultureInfo("pt-BR"), CultureInfo.GetCultureInfo("en")]))
        .AddSingleton<IFormStore>(new KeyValueFormStore(new FileSystemKeyValueStore(folder)));   // remembers the choice
YFexAvaloniaServices.Register(provider);   // restores it, then follows every switch

[Computed] public string SavedText => catalog.Format(ActionsText.SavedTimes, SavedCount, CultureInfo.CurrentUICulture);
```

Cons: every live text is a binding with a small subscription object (weakly listed, purged on growth); a base view model
announces all its properties after a switch (rare, but every binding re-reads); controls that set texts in C# once
(about 60 files) still show the old language until they move to `BindText` (⚑LZ50, phase 3).

## 4. Decisions (⚑, all pending)

| ⚑ | Topic | Proposal (recommended first) | Rejected alternatives | § |
|---|---|---|---|---|
| LZ1 ✅ | Compile-time safety of identities | value objects in every API + generated symbols + analyzer YFX0100 (literal → identity is an error outside declarations and tests); keep implicit `string` conversions | remove implicit conversions (breaking in ~8 repos); value objects only (still run-time failures) | 3.1 |
| LZ2 ✅ | Where texts are declared | C# declares keys only; every language in sectioned files `texts.<culture>.json` (approved 2026-11-20) | JSON-first with generated keys (no argument types); `.resx` (§2) | 3.2 |
| LZ3 ✅ | Key of persisted identities | explicit literal once in the declaration (like permission ids) | derived from member name (rename changes stored codes, unless ⚑LZ27) | 3.2 |
| LZ4 ✅ | Typed arguments | `MessageKey<T0…T2>` from the declaration; generator checks placeholders vs arity in every culture | untyped `MessageKey` + run-time check | 3.2 |
| LZ5 ✅ | New repository | `YFex.Localization` (engine, generator, analyzers, tools, optional bridge) | everything in core; generator stays in `YFex.Validation.Generator` (non-Validation libraries can't use it) | 3.7 |
| LZ6 ✅ | `MessageCatalog` renderer | moves from core to `YFex.Localization` | stays in core (core rule) | 3.7 |
| LZ7 ✅ | Lookup | index into generated per-culture arrays; override layers only when present | static string switch (today); dictionary per lookup | 3.4 |
| LZ8 ✅ | Plurals / select | ICU subset, generated CLDR plural tables for used cultures | none (texts like "1 parcelas"); full ICU (third-party) | 3.5 |
| LZ9 ✅ | Field display names | one title on the situation / contract member; VMs inherit via `[SituationSource]` / `[ValidatesAs]` mapping | a title per VM, per contract and per situation (today's duplicates) | 3.3 |
| LZ10 ✅ | Rule, table, rule set, stage, group texts | sections of the language files, addressed by identity → catalog keys of ⚑RX7 (approved with P3 scope 2026-11-20) | hand-written keys in a catalog (today; RX7 as written) | 3.3 |
| LZ11 ⊘ | Stage declaration (**withdrawn 2026-11-21**: stage codes are stored, so `Stage.First("items")` is already the single declaration; any change belongs to the Rules simplification, ⚑LZ28–LZ33) | `[Stage]` partial properties, code from member name (not stored separately from the rule set version) — check in LZ-P0 whether stage codes are persisted; if they are, explicit code once | `Stage.First(nameof(Items))`; literals (today) | 3.6 |
| LZ12 ✅ | Table columns (approved 2026-11-21; attribute names follow ⚑LZ29) | `[When]` / `[Then]` infer the field from the parameter name; `nameof` otherwise; diagnostic when no field matches | literals (today) | 3.6 |
| LZ13 ✅ | Nested field paths | generated `Fields.Lines.At(i).Quantity` for collection members of record element types | `FieldPath.Of("Lines[].Quantity", i)` (today) | 3.6 |
| LZ14 ✅ | Cross-field checks | `.Message(key)` on field chains; `v.Rule(predicate, on:, key)`; `Invariant` for multi-violation cases | only `Invariant` (today's verbosity) | 3.6 |
| LZ15 → LZ28 | Amount fields (supersedes ⚑RX14; **folded into ⚑LZ28 2026-11-21**: outputs get `ForOutput`, inputs `ForField`, the receipt `ForObject()`; the `[Amount]` attribute and `ForAmount()` were dropped) | `[Amount]` on the VM property + `ForAmount()`; `ForField(SituationField)` typed | `AmountFields => ["Total"]` string list | 3.6 |
| LZ16 ✅ | Rule set and table handles | generated `TableRef` / `RuleSetRef`; Rules.Admin `PublishTable.For(handle, …)` | string codes in admin calls | 3.6 |
| LZ17 ✅ | Analyzer severity | error in infrastructure and domain, warning in samples, off in tests | warning everywhere (ignored in practice) | 3.1 |
| LZ18 ✅ | Capabilities localizer (atlas F12) | `ICapabilityLocalizer` becomes an adapter over `IMessageCatalog`; `ResourceKey` → `MessageKey` | keep its own `IStringLocalizer` path | 5 |
| LZ19 ✅ | Authentication.Delivery templates (F12) | `ChallengeTemplates` become catalog entries (moves with Notifications) | keep its pt-BR/en/es table | 5 |
| LZ20 ✅ | Permission names | `[Permission(Name, Description)]` texts go into the catalog under `perm.{id}`; rename `Name` → `Title` for one vocabulary | literal display names (not translatable, today) | 3.3 |
| LZ21 ✅ | UI built-in texts | `IMessageBox` `Ok`/`Cancel`, YForm labels, NavBar texts become YFex.UI catalog keys (en, pt) | English literals (today) | 5 |
| LZ22 ✅ | Tenant / dynamic text stores | tenant overrides through YFex.Tenancy scoped overrides; server store in YFex.Data; device cache in YFex.Persistence; dynamic rule texts stay with the rule version (Rules.Dynamic, signed by Offline) | a store inside YFex.Localization | 5 |
| LZ23 ✅ | Translator exchange | CLI export / import of XLIFF 2 and flat JSON; pseudo-locale (`qps-ploc`) for UI overflow tests | hand-edited JSON only | 3.7 |
| LZ24 ✅ | `IStringLocalizer` bridge | optional `YFex.Localization.Extensions` (ASP.NET hosts, third-party components) | none; or make it the main API | 3.7 |
| LZ25 ✅ | Personal data in arguments | arguments of `[Sensitive]` types are masked when a text is formatted for logs or AI; shown in the UI | always shown | 5 |
| LZ26 ✅ | Ambient catalog | DI-provided `IMessageCatalog` + culture per call; remove `ErrorItem`'s static catalog setter | static global catalog (today, `YFex.State/Validation/ErrorItem.cs:55`) | 5 |
| LZ27 ⊘ | Shipped identities file (**not needed now**, user 2026-11-28: explicit literals ⚑LZ3 protect stored ids; reopen if derived ids come back) | generator writes `Identities.Shipped.txt`; removing or renaming a shipped id is an error unless declared as moved (like PublicApiAnalyzers) — enables derived ids later | none (rely on explicit literals, ⚑LZ3) | 3.2 |
| LZ28 ✅ | Rule-set outputs (S1; replaces `DerivedField` and ⚑LZ15) | `[Output]` static methods in the rule set, like `LineBase`: `[Output(After = nameof(Payment))] public static Money InstallmentValue(in SaleSituation s, in RunningTotals<Money> t) => …`; types from the signature (mismatch = compile error), generated ids and handles `SaleRules.Outputs.X`, `decision.Value(…)`, `Explanation.ForOutput(…)`, `ForObject()` | keep `DerivedField.After(stage, "Name", lambda)` (run-time type check, shared mutable object, "belongs to another rule set"); `RuleOutput<T>` fields | 3.6 |
| LZ29 ✅ | Output name (S1a) | derived from the method name — checked 2026-11-21: output names are not stored (Rules.Dynamic specs bind only situation fields, `RuleStoreSchema` keeps cells in the payload; names match only at build time, `[ConstraintsFrom]` / table columns) | always explicit; derived + shipped-identities file (⚑LZ27) | 3.6 |
| LZ30 ✅ | One directive vocabulary (S2; with ⚑LZ12) | table columns use attributes named like the `DirectiveWriter` methods: `[LimitMax(…)]`, `[LimitMin(…)]`, `[Grant(…)]`, `[Decrease(AdjustTarget.Line)]`, `[Deny(Keys.X)]`; `DirectiveKind` stays internal for the engine and Rules.Dynamic | `[Then(DirectiveKind.LimitMax, "Installments")]` (today) | 3.6 |
| LZ31 ✅ | Typed messages in rules (S3; Rules side of ⚑LZ14) | `d.Deny(path, SaleText.X)`, `d.Warn(path, SaleText.StockLow, left)`, `d.RequireApproval(permission, path, SaleText.NeedsManager, max)` with `MessageKey<T>` argument types; `RawValue` overloads leave the authoring surface, stay for Rules.Dynamic | `RuleCode` + `RawValue` only (today) | 3.6 |
| LZ32 ✅ | Typed field handles in Rules (S4) | `RuleParameter(…, editableAt: [SaleSituation.Fields.Tenant])`; attribute arguments keep `nameof` (constants required) | `nameof` string arrays (today) | 3.6 |
| LZ33 ✅ | Rule method shapes (S5) | leave as is: marker `IRule<TS>` + generator check YFR0010 | `static abstract` / `static virtual` members (two interfaces for the with/without `RuleContext` shapes) | 3.6 |
| LZ34 ✅ | Rules API documentation (user requirement 2026-11-21) | every public attribute, property, method and type of YFex.Rules gets a short `<summary>` and, where usage isn't obvious, an `<example><code>` (all-projects.md); the Rules generator writes `///` docs on every member it emits — `Fields.X`, `Outputs.X`, `Tables.X`, stage and group handles — saying what it is, where it comes from (`[Output]` method, `Stage.First("items")`, table code) and its title from the pt-BR file when there is one; partial members keep the doc on the user's declaring part | docs only on hand-written types | 3.6 |
| LZ35 ✅ | How devices get the text feed (approved 2026-11-28) | YFex.Offline's site feed carries `MessageTextChange` (signed like rule data, one feed per site) | each app calls the server's `GetChangesAsync` over its own transport (today) | 7 |
| LZ36 ✅ | Who records text edits (approved 2026-11-28) | `SqlMessageTextStore` edits also go to YFex.Audit (who changed a tenant's wording, before/after) | the edit log's `edited_by`/`edited_at` columns are enough (today) | 7 |
| LZ37 ✅ | Duplicate in-memory text stores (kept as is, 2026-11-28) | YFex.Tenancy's `InMemoryMessageTextStore` stays for tests only; the two adapters keep their own dictionary (about 20 lines each) | one shared in-memory store type, but core holds no behaviour and Data/Persistence must not reference Tenancy | 7 |
| LZ38 ✅ | Edit log growth (no compaction, 2026-11-28) | no compaction: edits are rare | `CompactAsync` keeping the latest row per text (devices below the cut then reload in full) | 7 |
| LZ39 ✅ | Built-in validation codes (LZ-P0; approved 2026-11-28) | one `BuiltInCodes` class in YFex.Validation; `Fluent.cs` uses it | keep literals, exempt `Fluent.cs` | [02](02-lz-p0-inventory.md) §6 |
| LZ40 ✅ | Engine rule codes (approved 2026-11-21 with ⚑RX24: one `[Messages] RuleText` class in YFex.Rules replaces the `RuleMessages` switch; `rules.decision.mismatch` in YFex.Cqrs) (`rules.table.*`, `rules.decision.mismatch`) | `[Messages]` keys in YFex.Rules / YFex.Cqrs | literals with an exemption | [02](02-lz-p0-inventory.md) §6 |
| LZ41 ✅ | `FieldPath` literals naming DTO members (31 in src; approved 2026-11-28) | `nameof` / generated `Fields` | keep literals | [02](02-lz-p0-inventory.md) §6 |
| LZ42 ✅ | Which literal texts are UI texts (approved 2026-11-28) | ProblemDetails titles, chart defaults, libsecret label become keys; operator/developer texts exempt via an attribute (`[DeveloperText]`) | localize all; exempt by namespace | [02](02-lz-p0-inventory.md) §6 |
| LZ43 ⏸ | Apps (YFex.LoggY views, YFex.Devices.Manager menus; **left for later**, user 2026-11-28: not part of LZ-P7) | warning as samples; LoggY to keys when next worked on | out of LZ-P7 scope | [02](02-lz-p0-inventory.md) §6 |
| LZ44 ✅ | Gallery texts (970 XAML + 110 C#; **answered by GR9** 2026-11-28: the gallery is multi-language, pt-BR + en, with a language switch) | move to keys: shell, catalog and the Actions page in phase 1, every page in phase 3 | warning only | [02](02-lz-p0-inventory.md) §6 |
| LZ45 ✅ | Where the run-time language switch lives (approved 2026-11-28) | public `CultureSwitch` in YFex.Localization (DI singleton; sets the thread defaults; `Changed`); YFex.UI's internal `CultureLocator` listens, app code injects it | a YFex.UI.Public `IUiLanguage` per platform; app code only | 3.8 |
| LZ46 ✅ | How XAML texts update (approved 2026-11-28 with the user's simplification) | a live markup extension per `[Messages]` class, `{g:GalleryText HomeTitle}`: the Localization generator emits `Ids` + `KeyOf`, the YFex.UI generator the extension; templates `{loc:UiText X}`; C# `BindText(property, key)` | `{Text {x:Static g:GalleryText.HomeTitle}}` (nested, verbose); rebuild views on a switch (state lost); string-key indexer binding (magic strings, reflection) | 3.8 |
| LZ47 ✅ | View-model texts after a switch (approved 2026-11-28) | `YFex.Mvvm.ViewModel` listens weakly, calls `OnCultureChanged()` and announces every property; request to YFex.State for a protected `RaiseAllPropertiesChanged` (stop-gap: `OnChanged` with an id no class knows) | opt-in per view model | 3.8 |
| LZ48 ✅ | Number and date formats (approved 2026-11-28) | `Set(culture)` changes texts and formats; `Set(culture, formats:)` for English texts with Brazilian formats | texts only | 3.8 |
| LZ49 ✅ | Where the user's language is stored (2026-11-28, revised at the user's request: "check persistence, where views keep what the user saves") | the app's per-user `IFormStore` (the store forms and views already use: `KeyValueFormStore` over a YFex.Persistence `IKeyValueStore`), key `ui/culture`, restored by the platform before the first window; the gallery keeps it under its settings folder with `FileSystemKeyValueStore` | the app's own settings file (the gallery's appearance.json) | 3.8 |
| LZ50 ✅ | Controls that set texts in C# once (about 60 files, other sessions editing them) (approved 2026-11-28) | mechanism now (`BindText`, templates swept); the C# sweep runs in GR9 phase 3 with the gallery pages | sweep now (merge conflicts) | 3.8 |
| LZ51 ⚑ | Who owns a language preference beyond one device | YFex.Tenancy scoped setting as the default language of a tenant or store, the per-user `IFormStore` choice above it (today); YFex.Profiling only if it gains user preferences | a language field in YFex.Profiling's profile; YFex.Authentication account settings | 3.8 |
| LZ52 ⚑ | `IFormStore` now holds a non-form preference (the language) | keep the name, its doc says "what forms and views remember per user" | rename to `IViewStore` / `IUiPreferenceStore` (breaking in Mvvm, UI.Forms, apps) | 3.8 |
| LZ53 ✅ | How a control redoes texts it builds in C# (decided by recommendation 2026-11-28, GR9 phase 3) | internal `RedoOnCultureChange(static c => …)`: the control's own update method again, on the UI thread, listener kept with the control in a `ConditionalWeakTable` and held weakly by the locator | each control implements `ICultureListener` (60+ class declarations touched, thread checks repeated) | 3.8 |
| LZ54 ✅ | Inputs after a switch (decided by recommendation 2026-11-28, GR9 phase 3) | a value is shown again in the new format, also in a focused field when its text came from the value (focus returns to the field after the menu closes); text the user typed is left alone; the control's own pattern hint changes, an app's placeholder stays | skip focused fields (stays stale in the common case); re-parse typed text in the new culture (changes what the user typed) | 3.8 |
| LZ55 ✅ | Data grid cells (decided by recommendation 2026-11-28, GR9 phase 3) | realized rows rebuild their cells after a switch (a bound cell formats only when bound); drawn rows drop their layout cache | re-read only reader cells (bound `StringFormat` cells stay stale) | 3.8 |
| LZ56 ✅ | Formatted texts kept on screen from code (decided by recommendation 2026-11-28, GR9 phase 3) | public `BindText(target, property, Func<string>)` next to the key overload | app-local helpers per page | 3.8 |
| LZ57 ✅ | Choice labels in the gallery (decided by recommendation 2026-11-28, GR9 phase 3) | keys per enum value named `<EnumType><Value>`, resolved through the generated `Ids` (no hand map), `ValueLabel.Of` attached property; font names are product names | rebuild the choice lists on a switch (resets the bound selections) | 3.8 |
| LZ58 ✅ | Open tab titles (decided by recommendation 2026-11-28, GR9 phase 3) | `YPageDockItem` re-reads the visible route's `IRoute.DisplayName` (routes compute it on read) | NavigatR re-announcing its state after a switch (a NavigatR change for a UI concern) | 3.8 |
| LZ59 ✅ | YFex.State API (decided by recommendation 2026-11-28, GR9 phase 3) | `protected RaiseAllPropertiesChanged()` + public `ValidationBag.RaiseMessagesChanged()` (the bag raises for its own paths) | a public enumeration of the bag's paths for the Mvvm layer | 3.8 |
| LZ70 ⚑ | Compact numbers (asked by the YFex.UI posts plans, [posts README](../../../../YFex.UI/docs/plans/posts/README.md) ⚑PS8, 2026-11-29; pending) | `CompactNumber.Format(long value, CultureInfo culture)` in YFex.Localization from CLDR short decimal patterns ("1.2K", "3.4M" in en; "1,2 mil", "3,4 mi" in pt-BR), the data generated for the cultures the catalog ships; rounding down so "999.9K" never shows as "1000K"; the exact value stays the caller's for tooltips and automation names | a formatter in YFex.UI core with copied CLDR data; full numbers only | 3.8 |
| LZ71 ⚑ | Fold text with emoji (bug, asked by the YFex.UI chat build, [chat-tools-assistant log](../../../../YFex.UI/docs/plans/chat/build/chat-tools-assistant.md) §5, 2026-11-30; decided 2026-12-07, built in core with filters ⚑FL18) | `TextFolding.FoldChar` returns a surrogate unchanged (`if (char.IsSurrogate(c)) return c;`) before `Normalize(FormD)`, which throws `ArgumentException` on half of a pair; keeps the length and never folds an emoji. Every `YSearchHighlight` user (grid search, list filters, chat find) then works on text with an emoji; the chat test `Find_reaches_text_with_emoji` runs again | folding by `Rune` (changes the position mapping); catching the exception in each UI caller (a stop-gap) | — |

## 5. Ecosystem fit

| Library | Outcome | Role / reason | ⚑ |
|---|---|---|---|
| YFex core | **used, better placement** | holds key types and contracts; renderer moves out | LZ1, LZ5, LZ6 |
| YFex.Validation | **used, lacks feature** | typed `Add` overloads, `.Message(key)`, `Rule(...)`, nested paths; its `MessagesGenerator` moves out | LZ4, LZ13, LZ14 |
| YFex.Rules | **used, lacks feature** | texts on declarations, `[Stage]`, `[When]` inference, `TableRef`, `ForField(SituationField)`, `ForOutput` / `ForObject()` (⚑LZ28); `RuleMessages` becomes declared keys | LZ10–LZ16, LZ28 |
| YFex.Expressions | not a fit | expression text is formula source, not display text | — |
| YFex.State | **fits, lacks feature** | `[SituationSource]` field-title inheritance, `ErrorItem` catalog via DI (the `[Amount]` VM attribute went with ⚑LZ15) | LZ9, LZ26 |
| YFex.Persistence | fits | device cache of tenant texts | LZ22 |
| YFex.Data | fits | server store of tenant texts | LZ22 |
| YFex.Cqrs | used | formats ProblemDetails at the edge with the typed catalog; error codes become `MessageKey`s | LZ1 |
| YFex.Messaging (Rules.Admin) | **fits, lacks feature** | `PublishTable.For(handle, …)`, `GetRuleDefinition` by `TableRef` | LZ16 |
| YFex.NavigatR, YFex.Mvvm | fits (check in LZ-P0) | page titles and route names are display / identity strings | LZ1, LZ21 |
| YFex.Mvvm (run-time switch) | **used** | base view models re-announce their properties after a language switch | LZ47 |
| YFex.UI (run-time switch) | **used** | culture locator, live text extensions, `BindText`, the choice in `IFormStore` | LZ45, LZ46, LZ49, LZ52 |
| YFex.State (run-time switch) | **fits, lacks feature** | `MvvmStateObject` has no protected "every property changed" and no way to re-raise `ErrorsChanged` so validation texts re-render | LZ47 |
| YFex.Persistence (run-time switch) | **used** | `KeyValueFormStore` / `FileSystemKeyValueStore` keep the user's language | LZ49 |
| YFex.Profiling, YFex.Tenancy (run-time switch) | fits | a user's language across devices; a tenant's or store's default language | LZ51 |
| YFex.UI | **fits, lacks feature** | built-in texts as catalog keys; `YForm.Labels` already uses `IMessageCatalog` | LZ21 |
| YFex.Authorization | **used, lacks feature** | the catalog pattern to copy; permission names into the catalog | LZ20 |
| YFex.Authentication | **better placement** | Delivery challenge templates → catalog entries (F12) | LZ19 |
| YFex.Capabilities | **better placement** | own localizer over `IStringLocalizer` → adapter over `IMessageCatalog` (F12) | LZ18 |
| YFex.Notifications | used | already renders `{key}.subject/body` through `MessageCatalog`; gets typed template keys | LZ4 |
| YFex.Tenancy | fits | tenant text overrides as scoped overrides | LZ22 |
| YFex.Offline | used | dynamic rule texts travel with signed rule data | LZ22 |
| YFex.Privacy | fits | mask `[Sensitive]` arguments outside the UI | LZ25 |
| YFex.Audit | used (unchanged) | stores codes + args, never text | — |
| YFex.Logging | not a fit | logs keep code + args, no localization | — |
| YFex.Composer (design) | fits | user-authored texts are a dynamic layer | LZ22 |
| YFex.Search | fits | per-culture keywords come from the catalog (with Capabilities) | LZ18 |
| YFex.Automation | fits | AI agents read texts in the invariant culture + keys | LZ25 |
| YFex.Licensing | fits | feature names / unavailable reasons as declared keys | LZ10 |
| YFex.Jobs | fits (check) | job display names in admin screens | LZ10 |
| YFex.Time, Cryptography, Networking, Installations, Resilience, Orchestration, EventSourcing, Actors, Files, Web, System, Profiling, Security, Devices, Backup, Hosting, Cluster, Provisioning, Installer, CustomLogic, Xml | not a fit | no user-facing texts beyond error codes that already go through Cqrs / Validation; identities there follow the rule but need no library change | — |

### Requests to other libraries

| Library | Change | Breaking | ⚑ | Phase |
|---|---|---|---|---|
| YFex core | `MessageKey` types, `[Messages]`/`[Message]`; renderer moves out | yes (namespace of `MessageCatalog` construction) | LZ1, LZ6 | LZ-P1 |
| YFex.Validation | typed `Add`, `.Message`, `Rule`, nested paths; generator move | additive + generator move | LZ4, LZ13, LZ14 | LZ-P4 |
| YFex.Rules | declaration texts, `[Stage]`, `[When]` inference, refs, typed `ForField`, `ForOutput` / `ForObject()` | yes (stages, `ForField`) | LZ10–LZ16 | LZ-P3, LZ-P4 |
| YFex.State | title inheritance, DI catalog | additive / removal of static setter | LZ9, LZ26 | LZ-P4 |
| YFex.Messaging | `PublishTable.For` | additive | LZ16 | LZ-P4 |
| YFex.Authorization | permission texts to catalog, `Name` → `Title` | yes (rename) | LZ20 | LZ-P3 |
| YFex.Capabilities, YFex.Authentication | adapters / templates (F12) | internal | LZ18, LZ19 | LZ-P6 |
| YFex.UI | built-in texts | additive | LZ21 | LZ-P6 |
| YFex.State | protected `RaiseAllPropertiesChanged()` on `MvvmStateObject`, and re-raising `ErrorsChanged` for properties with errors after a language switch (validation texts) | additive | LZ47 | GR9 phase 3 (stop-gap in YFex.Mvvm until then) |
| rules/04 (RX plan) | RX7 revised by LZ10, RX14 superseded by LZ15 | plan change | LZ10, LZ15 | before RX-P1 |

### Requests from other designs (pending)

| From | Request | Breaking | Blocks |
|---|---|---|---|
| Filter value types ([filters 05 §5.2](../filters/05-algebra-and-projections.md), ⚑FL49, 2026-12-02) | **`FilterText`**: chips and sentences for filter values ("Total ≥ R$ 100,00", "in the last 30 days", "sold by me"), a short and a long form, keys declared once, texts in this library's built-in language files, field labels from the row's display names | no (additive) | filters FL-P5a |
| Filter value types ([filters 02 §3](../filters/02-value-filters.md), ⚑FL18) | Move **`TextFolding`** to core (built 2026-12-07 with `TextMatcher`; Localization's span `TextMatch` became core `MatchRange`) (namespace `YFex.Text`) so core's `TextMatch` matches folded text with the same fold as Search and the UI; callers change a `using`; YFex.Search's `TextNormalization` reviewed for the same job | yes (namespace) | filters FL-P1 |

## 6. Phases

| Phase | Content | Done when |
|---|---|---|
| **LZ-P0** Inventory ✅ 2026-11-21 | YFX0100 in report-only mode over every repo: literal identities and literal UI texts per repo; check whether stage codes and field names are persisted | a count per repo and per identity kind in this folder; LZ11 settled |
| **LZ-P1** Core types ✅ 2026-11-20 | `MessageKey`, `MessageKey<…>`, attributes, typed `IMessageCatalog` overloads, `MessageKey → RuleCode` | builds; existing string APIs untouched |
| **LZ-P2** Repo + generator ✅ 2026-11-20 | `YFex.Localization` (renderer moved), generator: C# declarations + culture JSON, index lookup, diagnostics; JSON-only path kept | the sale sample's `SaleMessages` switch is gone; benchmark not slower than today |
| **LZ-P3** Declaration texts ✅ (Rules 2026-11-20, Authorization 2026-11-21) | Rules / Authorization `Title`, `Description`; field titles + inheritance | `Explain` shows the same pt-BR texts with no hand-written key |
| **LZ-P4** Typed call sites ✅ 2026-11-21 | Validation, Rules, State, Messaging APIs of §3.6 | the sample compiles with zero identity literals outside declarations |
| **LZ-P5** Plurals + translators ✅ 2026-11-21 | ICU subset, plural tables, export/import CLI, pseudo-locale | "1 parcela / 3 parcelas"; round-trip XLIFF |
| **LZ-P6** Consolidation ✅ 2026-11-21 | Capabilities, Delivery, UI texts, `IStringLocalizer` bridge (F12) | one catalog system in the ecosystem; F12 closed |
| **LZ-P7** Enforcement | YFX0100 at ⚑LZ17 severities; ⚑LZ39 `BuiltInCodes`, ⚑LZ41 `FieldPath` symbols, ⚑LZ42 `[DeveloperText]`; LoggY / Devices.Manager left out (⚑LZ43); no shipped-identities file (⚑LZ27) | Release build of every repo clean |
| **LZ-T1…T4** Key authoring tool (LZ-T1, LZ-T2, LZ-T4 ✅ 2026-11-29; LZ-T3 waits for ⚑LZ65) | `yfex-texts add` / `missing` / `remove`, IDE code fixes, agent docs: [03](03-key-authoring-tool.md) §6 | 03 §6 |

Tests close each phase (00-start-here §3); AOT smoke for the new repo.

## 7. Log

- **2026-11-20** — approved: ⚑LZ1–LZ7, LZ2/LZ10 revised (keys in C#, every language in sectioned files), `Keys` constants,
  cultures `pt-BR;en`, engine moves out of core with every consumer updated. Scope of the session: LZ-P1 + LZ-P2 + LZ-P3.
- **2026-11-20, built (uncommitted)**, LZ-P1 + LZ-P2 + LZ-P3:
  - **Core** (`YFex/src/YFex/Localization`): `MessageKey` (value object; generated keys carry module + index; equality by
    text), `MessageKey<T0>`, `<T0,T1>`, `<T0,T1,T2>`, `IMessageModule`, `[Messages]`, `[Message]`, key overloads on
    `IMessageCatalog` (default implementations use the key text), typed `Format` extensions (`MessageCatalogFormatting`).
    `MessageCatalog` removed from core; its tests moved. Validation: `RuleCode` converts from `MessageKey`.
  - **Repo `YFex.Localization`** (`localization.slnx`, git initialised, no commit): engine `MessageCatalog` (index lookup for
    a key's own module, layers above still override by key); generator (sections, legacy flat files, `[Messages]` emission
    with `Keys`, YFL0001–YFL0013, docs/language-files.md); 47 tests; AOT smoke (exit 0, zero IL warnings); benchmark.
  - **Benchmark** (61-key module, 1 argument, TryFormat into a span, ShortRun): key text 18.6 ns, generated key by index
    17.4 ns (0.93), with two override layers above 18.5 ns; 0 bytes allocated in all three.
  - **Moved from YFex.Validation.Generator:** `MessagesGenerator` and `MissingMessageCheck` (YFV0040 → YFL0002, YFV0041 →
    YFL0001); their tests moved from YFex.State's `YFex.Validation.Generator.Tests`.
  - **Consumers updated** (reference `YFex.Localization`): Validation.Testing, Validation smoke, Validation tests (+ generator
    analyzer), State, Notifications, YFex.Avalonia, Rules tests, Rules.Dynamic tests, `_ignore/SaleScenario`.
  - **P3:** sections `situations`, `ruleSets` (title, description, stages, groups), `rules`, `tables`, `permissions`, `fields`
    map to the ⚑RX7 keys and are checked against the project's declarations (YFL0006 unknown entry, YFL0011 missing title).
    Rules tests translate the doc-12 sale (`Messages/texts.pt-BR.json`): `Explain` shows the file's titles.
  - **Verified:** Release builds of Localization (0 warnings), Validation (0), State, Rules, Notifications (projects one by
    one; the solution restore fails on an existing NU1510 in Authentication.Delivery), YFex.Avalonia + tests + gallery;
    tests: Localization 47, core 316, Validation 62, State 381 + Validation.Generator 50, Rules 127 (all repos), Notifications
    11, Avalonia Forms 61. Warnings seen in State, Rules, Notifications and UI builds already existed.
  - **Found, not caused by this work:** the YFex.Validation AOT smoke crashes at start (`InvalidCastException: a Decimal value
    is not a money` in the generated `Order.Rules.Total` initializer, `[Range(0, 100000)] Money`); reproduced on the committed
    HEAD of core + Validation in a scratch worktree. JIT run passes.
  - **Not done, waiting on decisions:** Authorization reading permission titles from the catalog and `Name` → `Title`
    (⚑LZ20); typed call sites in Validation/Rules (LZ-P4, ⚑LZ13–LZ16); plurals (⚑LZ8); stage declaration order (⚑LZ11, still
    `Stage.First("…")`); YFX0100 literal analyzer (LZ-P7).
- **2026-11-21** — decisions for LZ-P4: ⚑LZ12, LZ13, LZ14, LZ26 approved. ⚑LZ11 withdrawn (stage codes are stored;
  the Rules simplification decides any change). ⚑LZ15 folded into ⚑LZ28. The Rules simplifications from the Rules review
  (S1–S5) recorded as ⚑LZ28–LZ33, pending. Still pending for P4: ⚑LZ9 (examples given: one title on the situation member,
  view models inherit through `[SituationSource]` / `[ValidatesAs]`, a `fields` entry overrides per type, YFL0011 when a
  sourceless VM field has none), ⚑LZ16, ⚑LZ28–LZ33. LZ-P4 is one phase covering both plans, built in this order:
  (1) LZ13 + LZ14 + LZ31 + LZ26, additive; (2) LZ32 + LZ16, handles; (3) LZ12 + LZ30, table attributes, breaking;
  (4) LZ28 + LZ29, outputs, breaking, largest; (5) LZ9.
- **2026-11-21 (later)** — approved ⚑LZ9, LZ16, LZ28, LZ29 (derived names; output names checked not stored), LZ30–LZ33.
  New ⚑LZ34 approved: Rules XML docs, hand-written and generated, with examples. Every LZ-P4 decision is now taken.
- **2026-11-21, LZ-P4 step 1 built** (⚑LZ13, LZ14, LZ31, LZ26):
  - **Validation:** typed `ViolationWriter.Add<T0>` / `Add<T0,T1>` and the same on `ViolationCollector` (argument types checked
    against the `MessageKey<…>` declaration; a key with arguments cannot be passed without them, because only the plain
    `MessageKey` converts to `RuleCode`). Fluent `.Message(key)` (stays compiled: the generator reads the key literal from
    the `[Message]` property) and `v.Rule(holds, on:, key)` (runtime, one violation). Generator ⚑LZ13: a collection of
    records gets `Fields.Lines` as a `LinesPaths` struct (`.Path` = `ref readonly FieldPath`, implicit `FieldPath`
    conversion) and `Fields.Lines.At(i).Quantity` = `Lines[i].Quantity`; element members named `Path` / `Index` are
    skipped. **Breaking:** user code that passed `in Fields.Lines` for such a member writes `Fields.Lines.Path` or drops
    `in` (no case found in the ecosystem builds).
  - **Rules:** typed `Deny<T0>`, `Deny<T0,T1>`, `Warn<T0>`, `Warn<T0,T1>`, `RequireApproval<T0>`; the `RawValue` overloads
    are `[EditorBrowsable(Never)]` (kept for Rules.Dynamic). `SituationField<,>` converts to `FieldPath`, so
    `d.Deny(SaleSituation.Fields.Payment, SaleText.X)` builds. XML docs + examples on every touched member (⚑LZ34).
  - **State (⚑LZ26):** `ValidationBag.Catalog`, set by `StateObject` from `ValidationServices.GetService(IMessageCatalog)`
    when the bag is created; `ErrorItem.Message` caches per culture and catalog; new `ErrorItem.Format(catalog, culture)`.
    `ValidationMessages.Catalog` is `[Obsolete]` (fallback only); `ValidationMessages.BuiltIn` added.
  - **Tests:** Validation 66 (+4), State 383 (+2) + Validation.Generator 50 (snapshot updated for `Fields.Lines.Path`),
    Rules 129 (Listing denial now typed). Release builds: Validation, State, Cqrs, Rules, YFex.Avalonia gallery.
  - **Left:** the gallery still sets `ValidationMessages.Catalog` (CS0618 warning; `FormsExampleModels.cs` has another
    session's uncommitted work, so not touched); `_ignore/SaleScenario` still has its `SaleMessages` switch and string call
    sites — it moves to declared keys when LZ-P4 closes (its acceptance test); Rules situations (`SaleSituation`) have no
    `Lines.At(i)` paths yet (line fields are separate situations).
- **2026-11-21, follow-up recorded (user, later):** the app-wide catalog for view models comes through a static locator in
  the MVVM layer, the existing pattern of `YFex.UI.Public/ServiceLocators.cs` (one internal locator per service, set once by
  the platform at startup, read by the base view model): a `MessageCatalogLocator` the base view models use to set
  `Validation.Catalog`, so no view model overrides `ValidationServices` for texts. When it exists, `ValidationMessages.Catalog`
  can be removed. Deferred by the user; not part of LZ-P4.
- **2026-11-21, LZ-P4 step 2 built** (⚑LZ32, LZ16):
  - **Rules ⚑LZ32:** `RuleParameter<T>(name, default, ReadOnlySpan<SituationFieldRef> editableAt, …)`:
    `editableAt: [SaleSituation.Fields.Tenant, SaleSituation.Fields.Store]`; the `string[]` form stays (`nameof` lists still
    build). Tests moved to the typed form.
  - **Rules ⚑LZ16:** new `RuleSetRef`, `TableRef` and `TableRef<TRow>` (`Definition/RuleRefs.cs`); the rule-set generator
    emits `SaleRules.Ref` and `SaleRules.Tables.<TableClass>` (named after the table class, e.g.
    `SaleRules.Tables.InstallmentTable`; the plan's `Tables.Installments` would need pluralizing, so the class name is
    used). `TableRef<TRow>.RowsJson(rows, meta)` writes the table's row document. Overloads: `Set.TryGetTable(TableRef, …)`,
    `Trace.For(TableRef)`.
  - **Rules.Admin (YFex.Messaging):** `RuleAdmin.Commands.PublishTable.For(table, tierPath, baseVersion, effectiveFrom, rows,
    note)` with typed rows and `RuleTierPath`; the admin publish tests use it.
  - **Tests:** Rules 132 (+3 `RuleHandleTests`), Rules.Admin 29, Messaging 192 + Rpc 87 + Approvals 12; SaleScenario builds.
    The Messaging solution restore fails on an existing NU1902 (MessagePack 3.1.7 in the AOT sample), so the test projects
    were run one by one.
  - **Not done:** other admin commands (`PublishParameters`, `SetRuleOverride`, `GetRuleData`) still take code strings; a
    `For(RuleSetRef …)` on them is small if wanted.
- **2026-11-21, LZ-P4 step 3 built** (⚑LZ12, LZ30) — **breaking for table declarations:**
  - `[Then(DirectiveKind.X, "Field")]` is **removed**. Output columns use `[LimitMax(field)]`, `[LimitMin(field)]`,
    `[Grant(field)]` (no argument = the member's name), `[Decrease]` / `[Increase]` (percent or amount from the cell type:
    `Percentual` = percent), `[Deny(path)]`, `[Warn(path)]`, `[RequireApproval(path)]`. All derive from
    `TableOutputAttribute`; `OnExceed` / `ApprovalPermission` stay on the limits. `DirectiveKind` stays public (table
    schema, Rules.Dynamic).
  - `[When]` without a name binds the member's name: a situation field, else a line field (→ `Lines[].X`, line table);
    YFR0101 when nothing matches (new generator test). Every test table and the sale sample moved to `[When]` where the
    member already had the field's name; line inference verified (`Category` → `Lines[].Category`, `Fragile` →
    `Parcels[].Fragile`).
  - Not built from the ⚑LZ30 sketch: `[Deny(Keys.X)] bool` (a fixed key on a yes/no column). Deny/Warn columns keep the
    per-row message key (string); a fixed-key form is additive if wanted.
  - Migrated: Rules tests + generator tests, Rules.Admin test fixture, `_ignore/SaleScenario` (builds and runs), docs
    [rules 02 §1.2](../rules/02-decision-tables-and-dynamic-rules.md) and validation/12, `DerivedField` doc. Tests: Rules 133 (+1), Rules.Admin 29.
- **2026-11-21, LZ-P4 step 4 built** (⚑LZ28, LZ29) — **breaking: `DerivedField` removed:**
  - **Declaration:** `[Output]` static methods in the rule set, `static T X(in TS s, in RunningTotals<TAmount> t)` or
    `static T X(in RunningTotals<TAmount> t)`; `[Output(After = nameof(Stage))]` or no `After` = after the last stage;
    `[Requested]` now allowed on methods. Name = method name (⚑LZ29; output names are not stored).
  - **Generator:** `SaleRules.Outputs.X` (`RuleOutput<TS, T>`) with XML docs (stage, method, requested); builder
    `.Output(Outputs.X)`; tables bound by name resolve to `Outputs.X.Ref`. New diagnostics: **YFR0024** (the totals'
    amount type ≠ the rule set's amount — was a run-time exception) and **YFR0025** (method shape, unsupported return type,
    `After` not a Stage field). Generator tests for both (+3).
  - **Runtime:** `RuleOutput` / `RuleOutput<TS>` / `RuleOutput<TS, T>` are immutable (index and id fixed at creation; the
    "belongs to another rule set" mutation is gone; the builder checks the order); `RuleOutput.Create(...)` for hand-written
    sets. `RuleSetDefinition.Outputs` / `TryGetOutput`; `Decision.Value(output)` (raw) and `Value<T>(RuleOutput<TS, T>)`
    (typed), `Decision.ConstraintsFor(output)`; `d.Limit(SaleRules.Outputs.X, …)`. The atlas finding "two derived
    concepts" (F3 of the Rules review) is gone with the name.
  - **Not built: `Explanation.ForOutput`.** `Explanation` has no per-field query yet (`ForField` is RX-P3 in rules/04,
    pending ⚑RX decisions); `ForOutput` is built there, on top of these handles.
  - Migrated: Rules tests (sale, leave — now also an output without `After` and one without the situation parameter —,
    freight generator test, hand-written sale), docs rules/01 and validation/12. Tests: Rules 136 (70 + 27 generator + 20 + 19),
    Rules.Admin 29; SaleScenario builds.
- **2026-11-21, LZ-P4 step 5 built** (⚑LZ9) — field titles written once, on the source:
  - **Validation:** `FieldTitles` registry (`Inherit(fieldKey, sourceKey, priority)`, `KeyChain(fieldKey)` →
    `"SaleVm.Installments|CloseSale.Installments|sale.Installments"`, cached). The Validation generator's module
    initializer registers every `[ValidatesAs]` path-map entry (`CustomerFormVm.CpfCnpj` → `CreateCustomer.Document`,
    priority contract); the Rules `[SituationSource]` generator emits a module initializer on the view model for every
    same-named member (`SaleVm.Installments` → `sale.Installments`, priority situation). Generic view models are skipped.
  - **Localization:** `MessageCatalog.FieldName` takes a `'|'` chain: the first key with a title wins (each key with its
    culture fallback); none → the first key humanized. Contract documented on `IMessageCatalog.FieldName` (core).
  - **State:** `ErrorItem` formats with `FieldTitles.KeyChain(type.path)`; a `fields.SaleVm.X` entry still overrides.
  - **Not built:** a diagnostic for a view-model field with no source and no title (the example given for ⚑LZ9 named
    YFL0011): the Localization generator does not see view models or their mappings; it needs either the Validation
    generator to report it or an extra file of view-model fields — left for LZ-P7 (enforcement). Element paths
    (`Lines[2].Quantity`) do not inherit yet (only top-level members are linked).
  - **Tests:** Localization 48 (+1 chain), Validation 67 (+1 registry), State 384 (+1 `[ValidatesAs]` link) +
    Validation.Generator 50, Rules 137 (+1 `[SituationSource]` title "Parcelas" from `situations.sale`). Builds: gallery,
    SaleScenario.
  - **LZ-P4 status:** all five steps built. Left to close the phase: the sale sample moves to declared keys
    (`SaleMessages` switch → `[Messages]` + `texts.pt-BR.json`, typed call sites) — its "done when".
- **2026-11-21, LZ-P4 closed** — `_ignore/SaleScenario` migrated (its "done when"):
  - `SaleMessages` (hand-written `IMessageSource` switch) removed; `SaleText` `[Messages]` declares `BoletoNeedsCustomer` and
    `StockOut` (`MessageKey<decimal>`); every pt-BR text is in `Messages/texts.pt-BR.json` (messages, situations
    `sale` / `sale.line`, rule set title/stages/groups, rules, tables, permissions, `fields.CloseSale.Lines[].Quantity`),
    compiled into `SaleScenario.SaleScenarioMessages`; `YFexCultures=pt-BR`; no YFL warnings.
  - Call sites: `v.Rule(…, on: c => c.CustomerId, SaleText.BoletoNeedsCustomer)` replaces the invariant;
    `v.Add(CloseSale.Fields.Lines.At(i).Quantity, SaleText.StockOut, available)`; `editableAt: [SaleSituation.Fields.Tenant]`;
    `[LimitMax(nameof(SaleSituation.Installments))]`; `PublishTable.For(SaleRules.Tables.InstallmentTable, …)`;
    `Trace.For(SaleRules.Tables.InstallmentTable)`; `SaleRules.Ref.Code`; permission ids from `SalePermissions`;
    `nameof(SaleVm.Installments)` for the bag and constraints. The demo's message printer asks for the field title with
    the chain `sale.{path}|CloseSale.{path}`.
  - **Verified:** builds; the run's 102 lines are identical to the run before the migration except the published row's
    id (the old code serialized it with a fixed code-row id; `RowsJson` leaves ids to the publish, as documented).
    Remaining literals are demo data (customer ids, products, tier values) and the declarations themselves.
  - Open after LZ-P4: ⚑LZ8 (plurals, LZ-P5), ⚑LZ17/LZ27 (LZ-P7), ⚑LZ18–LZ25 (LZ-P6; ⚑LZ20 also blocks the Authorization
    part of LZ-P3), the Mvvm catalog locator follow-up, `Explanation.ForOutput` with RX-P3, the sourceless-field title
    diagnostic (LZ-P7).
- **2026-11-21, decisions:** ⚑LZ8 (ICU subset plurals/select), LZ17 (YFX0100 error in infrastructure/domain, warning in
  samples, off in tests), LZ18 (Capabilities localizer over `IMessageCatalog`), LZ19 (Delivery templates as catalog
  entries), LZ20 (permission texts from `perm.{id}`, `Name` → `Title`), LZ21 (UI built-in texts as YFex.UI keys), LZ22
  (stores at their owners), LZ23 (XLIFF 2 / JSON CLI + pseudo-locale), LZ24 (optional `IStringLocalizer` bridge), LZ25
  (`[Sensitive]` arguments masked for logs/AI) **approved as recommended**. ⚑LZ27 (shipped identities file) **needs a
  review later** — LZ-P7 runs without it. Order: LZ20 (finishes LZ-P3), then LZ-P5, LZ-P6, LZ-P0 + LZ-P7.
- **2026-11-21, ⚑LZ20 built — LZ-P3 complete:**
  - `[Permission(id, Name = …)]` → `Title = …` (fallback for apps without language files); `PermissionEntry.Name` →
    `Title`, plus `TitleKey` (`perm.{id}`) and `DescriptionKey`. New `PermissionCatalogs.DisplayText(key, catalog, culture)`:
    catalog `perm.{id}` (the `permissions` section) → declared title → id; `TitleKeyOf(key)`. The Authorization generator
    reads `Title`. ASP.NET `AuthorizationEndpointFilter.Problem(verdict, catalog)` translates `missingName` with the
    request's `IMessageCatalog` and the current UI culture.
  - Migrated 17 declaring files (`Name =` → `Title =`) in Authentication, Authorization tests, Capabilities, Installations,
    Jobs, Messaging (Rules.Admin + tests), Offline, Rules tests; the sale sample drops its literal titles (they are in
    `texts.pt-BR.json`). Docs: YFex.Authorization README §1, authorization-consolidation/03.
  - **Breaking:** `PermissionAttribute.Name` and `PermissionEntry.Name` renamed (`Title`).
  - Tests: Authorization 106 (+1 catalog → declared → id) + generator 12, Capabilities 33 + 10, Messaging 192 + Rpc 87 +
    Approvals 12 + Rules.Admin 29, Rules 71. Authentication, Installations.Central and Offline.Central compile only with
    `-p:WarningsNotAsErrors=NU1510` (an existing restore error in their csproj files, not touched here). Sale sample
    output unchanged (row id aside).
- **2026-11-21, LZ-P5 built** (⚑LZ8, LZ23) — done when "1 parcela / 3 parcelas" and a round-trip XLIFF: both met.
  - **Templates (engine):** `{N, plural, =0 {…} one {# x} other {# xs}}` and `{N, select, a {…} other {…}}` in the span
    renderer (nested branches, `#` = the number for the culture; exact `=N` first, then the category, then `other`;
    malformed choices are written as is). `PluralRules.Select(culture, number)` / `PluralCategory`: CLDR cardinal rules with
    the `i` / `v` operands for pt (Brazil: 0 and 1 are `one`), pt-PT, en/de/it/nl/sv/da/nb (default), es, tr, fr, ru, uk,
    pl, cs, sk and other-only ja/zh/ko/vi/th/id. **Deviation:** the plan said "generated CLDR plural tables for used
    cultures"; the rules are a hand-written table of those languages (no CLDR data in the build), unknown languages use the
    English rule. Generating them from CLDR data stays possible behind the same API.
  - **Generator:** `TextFiles.Analyze` reads choices: their argument and nested placeholders count for YFL0008 / YFL0009;
    new **YFL0014** (error) for a choice without `other`, an unknown plural keyword, a kind other than plural/select,
    unbalanced braces.
  - **Translators (⚑LZ23):** new `YFex.Localization.Tools` (`TextFile` flatten/rebuild of sectioned files with comments,
    `Exchange` XLIFF 2.0 — unit `name` = path, `id` = `uN` — and flat JSON, `PseudoLocale` `qps-ploc`) and
    `tools/YFex.Localization.Cli` (`yfex-texts export | import | pseudo`, .NET tool). Run against the sale sample: 26 texts
    exported, two translated in the XLIFF and imported into `texts.en.json`, pseudo file written.
  - **Sample / smoke:** the sale sample's `stock.out` is plural ("Quantidade: só há 1 unidade em estoque"); the AOT smoke
    checks "1 parcela", "3 parcelas", "1 installment" (publish win-x64, zero IL warnings, exit 0).
  - **Tests:** Localization 33 (+11: plural theory 5, CLDR rules, select/nesting/fallback, tools 4) + generator 27 (+1).
    Release build of `localization.slnx` with zero warnings. The lookup benchmark was not re-run: lookup is unchanged
    (only rendering of `{…}` bodies changed: matching brace instead of the first `}`).
- **2026-11-21, LZ-P6 in progress — 4 of 6 built** (each committed in its repo):
  - **⚑LZ25** (core `fc70e72`, Localization `63c8d3c`): `RawType.IsSensitive` — set when the declaring type implements
    `IClassifiedData` (the YFex.Privacy generator's `[Sensitive]` types) — and `RawValue.TryFormatMasked` (writes the type's
    mask; hidden form when it cannot be read). `MessageCatalog.Masked`: the same catalog for logs and AI, masking sensitive
    arguments (`#` included); the mode survives `WithLayer`. Not yet wired into YFex.Logging / AI callers (they format
    texts themselves today): they switch to `catalog.Masked` when they format catalog texts.
  - **⚑LZ24** (`63c8d3c`): new package `YFex.Localization.Extensions` — `CatalogStringLocalizer` / `<T>`,
    `CatalogStringLocalizerFactory`, `services.AddYFexStringLocalizer()` (replaces the resx defaults); a key the catalog does
    not know returns `ResourceNotFound`; `GetAllStrings` is empty (a catalog cannot list keys).
  - **⚑LZ18** (Localization `84e3571`, Capabilities `bf642ae`): language files get a `capabilities` section
    (`"Sales.SaleVm#Close": { "display", "ai", "keywords", "parameters": { … } }` → keys `cap:…:display|ai|keywords`,
    `cap:…:{p}:desc`, not checked); `CatalogCapabilityLocalizer` (catalog → neutral seed → key; keywords unioned across
    `KeywordCultures`), `AddCatalogCapabilityLocalizer()`; `ResourceKey.ToMessageKey()` + implicit conversion. **Deviation:**
    `ResourceKey` is kept (53 uses) and converts to `MessageKey`, instead of being replaced.
  - **⚑LZ19** (Authentication `7df1617`): the 42 built-in challenge/notice texts (en invariant, pt, es) move to
    `Authentication.Delivery/Messages/texts*.json`, keys declared in `DeliveryText`; `ChallengeTemplates` = added texts →
    app `IMessageCatalog` (from DI) → built-ins, purpose → `default`; templates keep `{code}` etc., so the code is never a
    catalog argument (revealed only by `MessageTemplate`). The project's NU1510 reference is removed. "Moves with
    Notifications" is not done: Notifications has no template store to move into yet.
  - Tests: Localization 35 + generator 28, core 316, Capabilities 34 + 10, Authentication 247 (+2; built with
    `-p:WarningsNotAsErrors=NU1510` because of the other Authentication projects).
  - **Left:** ⚑LZ21 (UI built-in texts: about 20 files in YFex.UI, a few with other sessions' uncommitted changes; controls
    need the catalog without DI — the static-locator pattern the user deferred) and ⚑LZ22 (tenant overrides in
    YFex.Tenancy, server store in YFex.Data, device cache in YFex.Persistence).
- **2026-11-21, ⚑LZ22 — contract + Tenancy layer built** (user's scope: "contracts + one adapter"):
  - Core `IMessageTextStore` (`TryGetTemplate` / `TryGetFieldName` for exactly one `TenancyPath` scope and culture).
  - YFex.Tenancy `ScopedMessageSource : IMessageSource` — reads the scope in effect (`ScopeOverride`, then
    `IScopeContext`) at lookup time and walks scope → parents → unscoped (`TenancyPath.None`); chain cached per identity;
    put above the code modules, so one catalog serves every tenant. `InMemoryMessageTextStore` (tests, small apps, device
    copy). Test: a store's texts, its tenant's, the global ones, another tenant never sees them (Tenancy 35).
  - **Left:** the YFex.Data server store (table + admin edits) and the YFex.Persistence device cache implementing
    `IMessageTextStore`; dynamic rule texts stay with the rule version (Rules.Dynamic), unchanged.
  - ⚑LZ21 is built in a separate session ("LZ21: UI built-in texts via internal catalog locator").
- **2026-11-21, LZ-P6 — ⚑LZ21 built** (YFex.UI `8dee1c4`, YFex.Mvvm `9e4a254`):
  - **Keys + texts:** `YFex.UI.Public/UiText.cs` (`[Messages]`, internal, 34 `ui.*` keys: OK/Cancel/Yes/No/Details, Close,
    Dismiss, Back/Forward and "Back to {0}", leave-page question, calendar, date picker, text input steppers, breadcrumb
    overflow, NavBar toggle and "New" badge, tab strip, dock auto hide); `Messages/texts.json` (English, invariant) and
    `texts.pt.json` (pt-BR and pt-PT). Generated module `YFex.UI.Public.UiMessages` (`YFexMessagesClass`). YFex.UI.Public now
    references YFex core + YFex.Localization (+ generator).
  - **Locator (user's rule):** internal `MessageCatalogLocator` beside `ServiceLocators.cs`, visible to YFex.Avalonia, Uno,
    Blazor, Mvvm and the tests through the existing InternalsVisibleTo; never on a public API. `Set(catalog)` once at startup
    (`YFexAvaloniaServices.Register` reads the container's `IMessageCatalog`): a layered `MessageCatalog` gets `UiMessages`
    as its last layer, so app language files override `ui.*` keys one by one; any other catalog is used as given. Default
    when nothing is set: `BuiltIn` (the UI texts alone). `Text(key[, args])` formats in `CurrentUICulture` at the time of use.
  - **Call sites:** `MessageBoxTexts` and `NavigationConfirmationTexts` keep their `init` properties; an unset one reads the
    catalog each time (`get => field ?? …`), so a registered instance still wins. Avalonia templates use
    `{x:Static loc:UiStrings.X}` (internal `YFex.Avalonia.Localization.UiStrings`, read when the template is applied);
    C# uses `MessageCatalogLocator.Text(UiText.X)`. Changed: Dialogs, YCalendar, YDock, YTextInput, NavBar, NavBarItem,
    YTabStrip, YTabStripItem templates; YBreadcrumb, YDatePicker, YHistoryButtons, YPageDockItem menu, AvaloniaNotification
    buttons, MessageBoxNavigationConfirmation. Rule added to YFex.UI `docs/agent/component-contract.md` §6.
  - **View models (follow-up recorded above, done):** `YFex.Mvvm.ViewModel.ConfigureValidation` sets
    `ValidationBag.Catalog ??= MessageCatalogLocator.CurrentOrNull` (only an app catalog; the UI-only built-in is never
    handed to validation). `ValidationMessages.Catalog` can now be removed once the gallery stops setting it.
  - **Tests:** YFex.Avalonia.Tests `UiTextsTests` 4 (culture switch en/pt-BR/pt-PT/de, app override key by key, pt-BR
    date picker and dialog close button from the template, view-model catalog). Full run 436/437: the one failure
    (`GeometryEditorTests.Renderer_FallsBackWhenThemeBrushesAreTransparent`) is unrelated (brush colour). Release builds:
    YFex.UI.Public, YFex.Avalonia, gallery, tests, YFex.Mvvm, YFex.Profiling.Ui.
  - **Left (other sessions' uncommitted work in these files):** `YDockPane` tab menu (Close, Close others, Pin/Unpin tab,
    Hide tabs, Move to new split…, Dock back, Float), `YDockHost` "Show {tab}", `YTabStrip.axaml.cs` "More tabs ({0})" and
    "Close {0}", `YIconPicker.axaml` (untracked) "Search icons" / "No icon matches.". Not in the list but found: none in
    YForm (labels already come from the catalog). Texts already shown do not change when the culture changes at run time.
- **2026-11-21, ⚑LZ21 finished** (YFex.UI, uncommitted): the texts left above are now keys. 29 new `UiText` keys (`ui.tabs.*`,
  `ui.dock.*`, `ui.page.*`, `ui.icons.*`; en + pt) replace the literals in the `YDockPane` tab and page menus, the
  `YDockSplit` divider menu (merge, show / hide single tabs, "(documents)" / "(tools)" via `ui.dock.of-kind`, reset size),
  `YDockHost` "Show {0}", the `YPageDock` nav-item menu (found during this pass, not listed before), `YTabStrip` "More tabs ({0})"
  and "Close {0}", and `YIconPicker` (`UiStrings.SearchIcons`, `NoIconMatches`). No literal UI texts are left in
  YFex.Avalonia outside design previews. Test: `UiTextsTests.Dock_menus_and_tab_names_are_portuguese_in_pt_BR`. Avalonia tests
  436/437, with the same unrelated `GeometryEditorTests` failure as before. Not committed: the docking, tab strip and icon picker files still
  hold the 2026-11-18 DA/NB5 work (uncommitted, other sessions), so these edits go in with that work.
  - **LZ-P6 left:** only ⚑LZ22's stores: the YFex.Data server store (table + admin edits) and the YFex.Persistence device
    cache behind `IMessageTextStore`; the user scoped LZ22 to "contracts + one adapter", so they wait for the user.
- **2026-11-21, ⚑LZ22 stores built — LZ-P6 complete** (uncommitted):
  - **Core:** `MessageTextChange` (revision, kind, scope, key, culture, text or null = removed, edited by/at) and
    `MessageTextKind` in `src/YFex/Localization/MessageTextChange.cs`: the server writes it and devices replay it, from two
    repos that share only core.
  - **Placement:** the adapters sit in the repos that own the storage, as the ⚑LZ22 row says, and reference only core plus
    their own library: new projects `YFex.Data.Localization` and `YFex.Persistence.Localization`. Putting them in YFex.Localization
    would make a cycle between repos (Localization sits below Persistence in the layer order).
  - **Server (`YFex.Data.Localization`):** `MessageTextSchema.Module` (`yfex.localization`, table `yfex_message_texts`) is an
    append-only edit log with primary key `revision`. A text's identity (scope up to 512 bytes + key + culture) is too wide for a
    portable key, and readers need "every change after N". The unscoped scope and the invariant culture are stored as NULL
    (Oracle reads `''` as NULL). `SqlMessageTextStore`: lookups from memory, `RefreshAsync` (rows after `Revision`),
    `SetTemplateAsync`/`SetFieldNameAsync` (null removes; MAX+1 with retry, as `SqlRuleStore` does), `GetChangesAsync(after)`
    as the device feed. Valid on SQLite, PostgreSQL, SQL Server and Oracle (`SchemaAssert.Valid`), v1 checksum pinned. Tests 7
    (SQLite: edits, a second server after refresh, concurrent edits, `ScopedMessageSource` end to end, length limits).
  - **Device (`YFex.Persistence.Localization`):** `KeyValueMessageTextCache` over `IKeyValueStore`: `LoadAsync` at startup,
    `ApplyAsync(changes)` (skips replays, refuses gaps, saves a binary copy of the current texts), `ClearAsync`. Tests 5.
  - Both solutions build in Release; the new projects add no warnings. Not committed: `data.slnx` and the other YFex.Data /
    YFex.Persistence files carry other sessions' uncommitted work.
  - New pending decisions from the ecosystem check: ⚑LZ35 (Offline site feed carries the text feed), ⚑LZ36 (text edits to
    YFex.Audit), ⚑LZ37 (in-memory store duplication), ⚑LZ38 (edit log compaction).
  - **Next:** LZ-P0 (inventory) and LZ-P7 (enforcement); ⚑LZ27 still to review.
- **2026-11-21, RX plan revised on the simplified API** ([rules/04](../rules/04-explanations-for-ui.md)): ⚑RX7
  narrowed to the tier and row labels (the rest is ⚑LZ10); ⚑RX13 reads typed handles; ⚑RX14 rewritten as
  `ForField(SituationFieldRef)` / `ForOutput` / `ForObject()` exactly as approved in ⚑LZ28 (no `[Amount]`: it went with
  ⚑LZ15; the §3.6, §5 and §6 rows and 01 §3 that named `[Amount]` / `ForAmount` were corrected the same day); ⚑RX24 = declared `RuleText` keys; new ⚑RX34 generated
  `SaleRules.Rules.X` (`RuleKey`) so no RX API takes a rule code string. Before / after snippets: [rules 05 §4](../rules/05-explanations-phases-and-examples.md).
- **2026-11-21, LZ-P0 done** (inventory: [02-lz-p0-inventory.md](02-lz-p0-inventory.md); uncommitted):
  - **Analyzer** `LiteralAnalyzer` in `YFex.Localization.Generator`: YFX0100 (literal identity: conversion, constructor or
    static factory of 17 identity types found by metadata name, opt-in `YFexIdentityAttribute`) and YFX0101 (literal UI
    text: UI properties, named parameters, `SetName`/`SetTip`). Both Info (report-only) until LZ-P7. Every project that
    already uses the generator now shows them as Info messages. Tests: generator 31 (+3).
  - **Runner** `tools/LiteralInventory` (analyzer-only assembly linking the same source, injected through
    `CustomAfterMicrosoftCommonTargets`, SARIF per project, XAML scan). 50 repos, 376 project builds.
  - **Counts:** YFX0100 40 src / 12 sample / 48 test (src: FieldPath 31, RuleCode 9; no literal MessageKey, Permission,
    Stage or refs left); YFX0101 25 src / 151 sample / 3 test; XAML 100 src (YFex.LoggY app) / 974 sample (gallery 970);
    YFex.UI src XAML 0.
  - **Persisted:** stage/group codes and situation field names are stored in dynamic rule specs (`RuleSpec.Group`,
    `DirectiveSpec.Field`); rule codes in audit. LZ11 stays withdrawn.
  - Gates: localization.slnx Release 0 warnings, tests 35 + 31, AOT smoke 0 IL warnings, exit 0.
  - New pending decisions ⚑LZ39–LZ44 (built-in codes, engine codes, FieldPath literals, which texts are UI texts, apps,
    gallery). **Next:** LZ-P7 after those answers (and ⚑LZ27 review).
- **2026-11-28, GR9 phase 1 (localization-ui session, branch `Agent/localization-ui`)** — decisions asked: ⚑LZ27 not needed
  now; ⚑LZ35–LZ42 approved; ⚑LZ43 left for later; ⚑LZ44 answered by GR9; new ⚑LZ45–LZ50 approved, ⚑LZ51–LZ52 pending.
  Built (§3.8):
  - **YFex.Localization:** `CultureSwitch`; generator `Ids` enum + `KeyOf(Ids)` per `[Messages]` class (YFL0010 extended).
    Tests 53 + 33 (+3 switch, +1 `Ids`, +2 generator); Release build 0 warnings; AOT smoke 0 IL warnings, exit 0.
  - **YFex.UI:** `CultureLocator` / `ICultureListener` / `CulturePreference` (internal, UI.Public); `MessageTextExtension`,
    `BindText`, internal `UiTextExtension`; the YFex.UI generator's `MessageTextExtensionGenerator`; every control template's
    `{x:Static loc:UiStrings.X}` → `{loc:UiText X}` (C# `UiStrings` uses remain in `YCheckBoxGroup` and `NavBar.Bottom`);
    `YFexAvaloniaServices.Register` wires the switch and the store; new `IconKey.LocalLanguage`.
  - **YFex.Mvvm:** `ViewModel.OnCultureChanged()` + weak listening.
  - **Gallery:** Language menu next to Appearance (PT/EN), saved per user (`Services/GalleryLanguage.cs`); shell, nav search
    (accent-insensitive, both languages, `TextMatcher`), catalog (59 pages, sections, families: `Navigation/GalleryText.cs`,
    `Messages/Shell/`) and the home page (Actions: `ViewModels/ActionsText.cs`, `Messages/Pages/Actions/`, plural
    "Salvo 1 vez / 2 vezes", amounts in reais in the language's format) in pt-BR and en. `GalleryPage.Name` is the English
    title for probe scripts, benchmark arguments and tests.
  - **Verified:** probe in both languages (switch from the title bar, open page, header, nav, view-model plural and money
    format change in place; short window and dark lint), `LanguageSwitchTests` (5) and `GalleryLanguageTests` (1).
  - **Left for phase 3:** see the GR9 plan (`YFex.UI/docs/plans/gallery-review-2026-11-28.md`, "GR9 phase 3 list").
- **2026-11-28, GR9 phase 3 (sessions loc-controls, loc-pages-a, loc-pages-b; merged into main)** — every gallery page,
  the shell and the controls follow a run-time switch: controls redo C#-built texts through `RedoOnCultureChange` (⚑LZ53),
  inputs, grid cells and formatted texts re-format (⚑LZ54–LZ56), choice labels keyed per enum value (⚑LZ57), open tab
  titles re-read the route (⚑LZ58); `UiStrings` removed. ⚑LZ47 finished: YFex.State `MvvmStateObject.RaiseAllPropertiesChanged()`
  and `ValidationBag.RaiseMessagesChanged()` (⚑LZ59), the Mvvm stop-gap removed. Record: YFex.UI
  `docs/plans/gallery-review-2026-11-28.md` § "GR9 phase 3". Next: phase 4 = LZ-P7 enforcement.
