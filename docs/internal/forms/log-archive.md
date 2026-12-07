# Forms — Log archive

Entries of phases that reached `pushed`, moved out of log.md (yfex-doc-format templates §5), newest first.

## 2026-11-27 · FM-P8b · merged

- Built: `Agent/forms-part2` (YFex.UI, core, Mvvm, State, NavigatR, Persistence, Localization) and `Agent/required-fields`
  (Validation, Domain, Rules) merged into main together, after the RecordAccess work in YFex.Validation was committed
- Commits: YFex.UI eb97e16
- Deviations: the merge was found in git while converting (YFex.UI merge commit eb97e16, 2026-11-27); the merge commits of
  the other repositories were not recorded

## 2026-11-27 · FM-P8a · merged

- Built: `Agent/forms-part2` (YFex.UI, core, Mvvm, State, NavigatR, Persistence, Localization) and `Agent/required-fields`
  (Validation, Domain, Rules) merged into main together, after the RecordAccess work in YFex.Validation was committed
- Commits: YFex.UI eb97e16
- Deviations: the merge was found in git while converting (YFex.UI merge commit eb97e16, 2026-11-27); the merge commits of
  the other repositories were not recorded

## 2026-11-27 · FM-P7 · merged

- Built: `Agent/forms-part2` (YFex.UI, core, Mvvm, State, NavigatR, Persistence, Localization) and `Agent/required-fields`
  (Validation, Domain, Rules) merged into main together, after the RecordAccess work in YFex.Validation was committed
- Commits: YFex.UI eb97e16
- Deviations: the merge was found in git while converting (YFex.UI merge commit eb97e16, 2026-11-27); the merge commits of
  the other repositories were not recorded

## 2026-11-27 · FM-P8b · built

- Built: the YFex.UI side of required from configuration (10 §6): configured requirements are checked by the model's
  validation; the form-only check is gone
- Commits: YFex.UI 302dc40, YFex.UI e807adf, YFex.Validation f08be60, YFex.Validation 02bf7a4, YFex.Validation 506d295
- Branch: Agent/forms-part2 (YFex.UI), Agent/required-fields (YFex.Validation)
- Decisions: followed ⚑FM76, ⚑FM72
- Next: merge into main together with the lower layers (done 2026-11-27, see the merged entries)

### 7.1 10 §6 YFex.UI part (2026-11-27)

The four `Agent/required-fields` branches ([11](11-required-fields-build-log.md)) were brought in: core merged into the forms
core branch (**fd9e30e**); Validation, Domain and Rules through the forms folder's junctions, now pointing at the
`required-fields` worktrees (no merge into main yet). Four Validation additions were needed for the UI side and committed on
`Agent/required-fields`:

| Commit | What |
|---|---|
| f08be60 | `RequiredFields.Default` (a client app's lookup when a view model's `ValidationServices` gives none); `ContractMaps` (view-model member → contract path, from the module initializer) |
| 02bf7a4 | `IValidationSource.RequiredFields` (set by the screen showing the model; raises `ConstraintsChanged`) and `IValidationSource.ValidateAll()` (default members; generated view models implement them) |
| 506d295 | a view model's own `[Requirable]` member with no other rule gets its constraints case, a field runner and its `Check` call; view models join `RequirableFields` and `ContractMaps` |

YFex.UI **302dc40**, **e807adf**: `ViewConfigurations.Requirements` = the code layers' `Field(…).Required()`, written when a
configuration is added, in the command's terms (`ContractMaps`) or by the model's own `[Requirable]` members, combined with the
tenant's `validation.{Command}.required` settings (`AddRequiredSettings`, `ReloadRequiredSettings`); a field no one may require
is ignored and reported (`IgnoredRequirement`, ⚑FM72). `YForm` hands the requirements to the model it shows, so the model's own
validation marks, checks and summarizes them; `YForm.ValidateModel()` runs submit validation; `YForm.DefaultConfigurations`
sets `RequiredFields.Default`. Removed: `ValidateRequired()`, the form's own required marks and summary lines,
`FieldChange.Required`. `YFormPage` saves and wizard steps use the model's validation. `YFex.UI.Forms` now references
`YFex.Validation`. Tests: the module-layer requirement, a tenant's setting, an ignored requirement; probe
`required-from-configuration.probe` (light, dark).

Findings:

- FM62-1-g: a form hands its requirements to the root model only; a child model shown as a section reads
  `RequiredFields.Default` (the app-wide configurations).
- FM62-1-h: `IFormDefaults` requirements per value type (`For<T>().Required()`) are not written as requirements (no field path).
- Still not built (from 11): the server's stage-1 lookup in YFex.Cqrs/YFex.Messaging and a per-tenant settings read.

### 7.2 Merge into main: waiting (2026-11-27)

Not merged. YFex.Validation's main checkout holds another session's uncommitted RecordAccess work in files `Agent/required-fields`
also changes, and YFex.UI and YFex.Mvvm need the new Validation API. The user chose to wait and merge everything together once
that work is committed: fast-forward `Agent/forms-part2` (YFex.UI, core, Mvvm, State, NavigatR, Persistence, Localization) and
`Agent/required-fields` (Validation, Domain, Rules) into main (every main was still at its branch base), commit the forms docs,
then rerun the YFex.UI suite and the FormsSpike AOT smoke.

## 2026-11-27 · ⚑FM74 · built

- Built: YFex.Rules `Require` directive (+ Dynamic `require`), `ConstraintsFor` sets `Required`
- Commits: YFex.Rules 447c37b
- Branch: Agent/required-fields
- Tests: Rules.Tests 153/153, Dynamic.Tests 32/32, Generator.Tests 35/35, Data.Tests 19/19 (with the ⚑FM76 entry)

### 4. YFex.Rules `Require` (⚑FM74)

```csharp
[Rule("sale.cpf-above-10k", Group = nameof(SaleRules.Checks))]
public readonly struct CpfAbove10k : IRule<SaleSituation>
{
    public static bool Applies(in SaleSituation s) => s.Total > new Money(10_000m);
    public static void Evaluate(in SaleSituation s, ref DirectiveWriter d) => d.Require(SaleSituation.Fields.CustomerDocument);
}
```

```json
{ "code": "tenant.cpf-above-10k", "group": "Checks", "when": { ">": [ { "var": "Total" }, 10000 ] },
  "then": [ { "require": { "field": "CustomerDocument" } } ] }
```

- `RequireDirective(SituationFieldRef Field)`, `DirectiveCase.Require`, `DirectiveWriter.Require<TS, T>(field)` / `Require(SituationFieldRef)`,
  `DynamicDirectives.Require` (part of `Constraints`), `DirectiveSpecKind.Require`.
- `FieldLimit.Required`, `FieldLimit.RequiredSource`; `Decision.ConstraintsFor(field)` and `TryGetConstraints(name, out c)` set
  `Required`, so `[ConstraintsFrom]` marks the field with no UI change.
- After all stages, a required field whose value is empty (none, or blank text) adds `required` (Error) at the field's path,
  with the rule as its source: the decision is Denied, the message is the normal `required` text.

## 2026-11-27 · ⚑FM76 · built

- Built: the lower layers of required from configuration (10 §6, steps 1–4): core `IValueObject` and `IRequiredFields`,
  Domain value objects, Validation `[Requirable]` and the lookup-guarded generated check, Rules `Require` (⚑FM74 entry);
  step 5 (YFex.Tenancy) not built
- Commits: YFex 38956bc, YFex.Domain 78bd08a, YFex.Validation c612612, YFex.Rules 447c37b
- Branch: Agent/required-fields
- Decisions: user decided ⚑FM76, ⚑FM72, ⚑FM73, ⚑FM74; taken ⚑FM78–FM91 (recommended option picked; table moved to
  decisions.md)
- Not verified: a `[ValidatesAs]` view model reading `IRequiredFields` at run time (see Gates)
- Next: the YFex.UI side (FM-P8b); the server stage-1 lookup (10 §6.6) and a per-tenant settings read (⚑FM83)

> Status: **built 2026-11-27**, steps 1–4 of [10 §6](10-part3-follow-ups.md#6-required-from-configuration-fm62-1-reopened-and-decided-2026-11-27-with-fm72fm74)
> (⚑FM62-1, FM72, FM73, FM74, all decided by the user 2026-11-27). Branch `Agent/required-fields` in worktrees under
> `C:\Dev\YFex\.claude\worktrees\required\` (not merged, not pushed). Step 5 (YFex.Tenancy) not built: Tenancy has no settings
> store (11 §5). The YFex.UI side (`FieldRuleBuilder.Required()` writes the requirement, Forms' `ValidateRequired()` goes away)
> is for the next session, on the API in 11 §2.

### 0. Setup and commits

| Repository | Branch `Agent/required-fields` from `main` | Commit | What |
|---|---|---|---|
| YFex (core) | 1422ea1 | **38956bc** | `IValueObject`, `IRequiredFields`; `EmailAddress`, `PhoneNumber` implement `IValueObject` |
| YFex.Domain | 98ff5b7 | **78bd08a** | `Cpf`, `Cnpj`, `CpfCnpj`, `Rg`, `FullName`, `PartyName`, `CompanyName` implement `IValueObject`; `default(Cpf).ToString()` = `""` (CPF-1); `IsDefault` → `[Obsolete]` alias |
| YFex.Validation | ed6491d | **c612612** | `[Requirable]`, YFV0031, generated lookup-guarded check and constraints, VM wiring, `IsEmpty` presence, `RequiredFieldSet` / `RequiredFieldSettings` / `RequirableFields`, RQ-1 |
| YFex.Rules | 4207ab6 | **447c37b** | `Require` directive (+ Dynamic `require`), `FieldLimit.Required`, `ConstraintsFor` sets `Required`, empty → `required` error |

Every other `YFex*` sibling is a junction in the same folder (so `..\YFex` of a junctioned repo resolves to the core worktree).
Build output: `--artifacts-path C:/Temp/yfex-required`.

### 1. Gates

| Repo | Build (Release) | Tests | AOT |
|---|---|---|---|
| core | ✅ | YFex.Tests 351/351 (2 new) | — |
| YFex.Domain | ✅ `domain.slnx`, 0 warnings | Entity.Public.Tests 28/28 (6 new) | — |
| YFex.Validation | ✅ `validation.slnx` | Validation.Tests 89/89 (22 new: behaviour + in-process generator run); **also run, not changed:** YFex.State's `YFex.Validation.Generator.Tests` 79/79 and `YFex.State.Tests` 433/433 against this branch (the VM emitter path compiles) | Smoke publishes with **0 IL warnings**; the 4 new lines pass (requirable off/on, settings, constraints, value object). The smoke then stops on finding AOT-1 (11 §6), which main has too |
| YFex.Rules | ✅ `rules.slnx` | Rules.Tests 153/153 (6 new), Dynamic.Tests 32/32 (3 new), Generator.Tests 35/35, Data.Tests 19/19; the decision digest golden tests are unchanged | no smoke app in the repo |

Not tested here: a `[ValidatesAs]` view model reading `IRequiredFields` from `ValidationServices` at run time (the generated
code compiles in every State test; a behaviour test needs YFex.State or YFex.UI, which this session must not touch). The UI
session should add it (11 §2.4).

### 2. API for the YFex.UI side

#### 2.1 Core (`namespace YFex`)

```csharp
public interface IValueObject { bool IsEmpty { get; } }                        // Values/IValueObject.cs
public interface IRequiredFields { bool IsRequired(Type message, in FieldPath path); }   // Paths/IRequiredFields.cs
```

- `path` is the member's generated path **relative to `message`** (`CreateCustomerCommand.Fields.BillingCode`, a template
  without indices). A nested record is asked with its own type and path.
- ⚑FM73 name: **`IValueObject`** (the user's example). Why: it names what implements it (every YFex value object), so a form
  input or display can test `value is IValueObject { IsEmpty: true }` without knowing the type, and later value-object contracts
  can join it. Rejected: `IEmptiable`/`IHasEmpty` (a capability name for the one thing every value object must say anyway).

#### 2.2 YFex.Validation

| Symbol | Use |
|---|---|
| `RequirableAttribute` | on a command member: `[property: Requirable] Cpf? Document` |
| `ViolationWriter.RequiredFields { get; set; }` and `ViolationWriter.Begin(out w, IRequiredFields? requiredFields)` | the lookup the generated checks read; `Validator.ValidateAt` passes it to nested types |
| `Validator.Check/Validate/IsValid<T>(in T value, IRequiredFields? required)` | the same with one call |
| `IValidatable<T>.TryGetConstraints(ReadOnlySpan<char> path, IRequiredFields? required, out FieldConstraints c)` (static virtual, generated) and `Validator.TryGetConstraints<T>(path, required, out c)` | constraints with the run-time requirements; the 2-argument overload = `required: null` |
| `FieldConstraints.Requirable`, `ConstraintFlags.Requirable` (256), `FieldConstraints.AsRequired()`, `FieldConstraints.Create(…, requirable: bool)` | the field may be required / is required now |
| Generated per requirable member: `Rules.X.Requirable` (const), `Rules.X.IsRequiredBy(IRequiredFields?)`, `Rules.X.ConstraintsFor(IRequiredFields?)` | what the view-model code and Forms can call |
| `RequiredFieldSet : IRequiredFields` — `Require(Type, in FieldPath)`, `Require<TMessage>(in FieldPath)`, `Remove(Type, in FieldPath)`, `event Action? Changed` | **what `FieldRuleBuilder.Required()` should write into** (module/app/client layers); thread-safe, only adds per layer |
| `RequiredFieldSettings(Func<string, string?> read, Action<Type, string>? ignored = null) : IRequiredFields` — `TryGetKey(Type, out string key)`, `Reload()`, `event Action? Changed` | settings text: key `validation.{Message}.required` = `["BillingCode", "Document"]`; a non-`[Requirable]` path is ignored and passed to `ignored` (⚑FM72) |
| `RequiredFieldsExtensions.Or(this IRequiredFields? first, IRequiredFields? second)` | combine layers (required when any says so) |
| `RequirableFields.IsRequirable(Type, ReadOnlySpan<char>)`, `Of(Type)`, `TryGetName(Type, out string)`, `TryFind(string, out Type)` | the generated registry (module initializer): which fields a configuration may require, and the settings name |
| `BuiltIn.Checks.IsEmpty<T>(T)`, `IsEmptyOrNull<T>(T?)`, `IsEmptyObject<T>(T?)` | presence on an `IValueObject` (generated code uses them) |

`{Message}` = the type name with its containing types, no namespace (`Customer.Commands.CreateCommand`); see ⚑FM62-1-b.

#### 2.3 What the generator emits (view models included)

- Contract (`CreateCustomerCommand`): `Rules.BillingCode.Check(...)` (both overloads) and the owner-aware member method start
  with `if (IsRequiredBy(w.RequiredFields) && <empty>) { w.Add(path, "required"); return false; }`; the presence test is
  `string.IsNullOrWhiteSpace` for text, `Checks.IsEmptyOrNull` for `T?` value objects, `Checks.IsEmpty` for non-nullable ones,
  empty for collections. `[Required]` on an `IValueObject` member also reads `IsEmpty` now (⚑FM73).
- View model with `[ValidatesAs<CreateCustomerCommand>]`: every field run (and invariant run) opens its writer with
  `__vRequiredFields`, read **once per view model** from `ValidationServices.GetService(typeof(IRequiredFields))`; its
  `IValidationSource.TryGetConstraints` returns `AsRequired()` for a borrowed (or own) requirable member the lookup turns on.
  So the message under the field, the summary line and the "*" come from the normal validation path.

#### 2.4 What the UI session has to do

1. Register one `IRequiredFields` in the services a form's view model exposes as `ValidationServices` (app and Forms setup):
   `codeLayers.Or(tenantSettings)`, with `codeLayers` a `RequiredFieldSet` that `FieldRuleBuilder.Required()` fills (the model's
   field maps to the command through `[ValidatesAs]`/`PathMap`; the requirement is written with the **command** type and path).
2. When `RequiredFieldSet.Changed` / `RequiredFieldSettings.Changed` fires, re-validate the touched fields and raise constraints
   changed (the generated VM does not listen: ⚑FM62-1-d).
3. Move tenant JSON `required` from `forms.{Model}` to `validation.{Command}.required` (`RequiredFieldSettings.TryGetKey`).
4. Remove Forms' `ValidateRequired()`; add the VM behaviour test of 11 §1.

### 5. YFex.Tenancy (step 5): not built

Tenancy owns scope identity and resolution (`IScopeContext`, `TenantContext`, `ITenantStore`) but **no settings store**: no
`ITenantSettings`, no key-value read per tenant. Forms part 2 also takes settings as a `Func<string, string?>`
(`JsonFormChangeSource`). So the lookup over settings lives in YFex.Validation (`RequiredFieldSettings`, store-agnostic), and the
host passes its store. Missing piece for the server: a per-tenant settings read (`ITenantSettings.Get(key)` or similar) — in
YFex.Tenancy, or wherever tenant settings are decided to live (the tenancy design docs/internal/tenancy has ⚑TN1–18 pending;
none covers settings). Recorded as ⚑FM62-1-f.

### Findings

- **AOT-1 (pre-existing, main too):** the Validation AOT smoke throws `InvalidCastException: a Decimal value is not a money` in
  `Order.Rules.Total..cctor` (`[Range(0, 100000)] Money` → `RawValue.As<Money>()`); JIT passes. Not caused by this branch
  (checked by publishing main's smoke). Owner: YFex.Validation range bounds over `IRawValue` types / core `RawValue`.
- **Privacy masks an empty CPF as `******`** (its fixed placeholder when the value does not fit the mask). Safe for logs; a
  screen that masks would show stars for "no CPF". Request to YFex.Privacy: `Classified.Mask` of an `IValueObject` that
  `IsEmpty` → `""`.
- Side fix: the VM parser now reads a contract member's attributes from its record's positional parameter too (`[MapsTo]`
  borrow and YFV0023 "looser than contract" used to miss `[Length]` written on a positional parameter without `property:`).
- RQ-1 fixed: `TryGetConstraints` of a generated member merges `RuntimeRules<T>` constraints (most restrictive).

### 7. Additions from the UI session (2026-11-27)

Committed on `Agent/required-fields` in YFex.Validation by the session that built the YFex.UI side (10 §7.1): **f08be60**
`RequiredFields.Default`, `ContractMaps`; **02bf7a4** `IValidationSource.RequiredFields` and `ValidateAll()`; **506d295** own
`[Requirable]` members of view models registered, constrained and checked. Validation 89/89, State's Validation generator tests
79/79, State 435/435 after each.

## 2026-11-27 · FM-P8a · built

- Built: 10 §1–§4: `YTabView` page retention (⚑FM68), sensitive display opt-in (⚑FM63, ⚑FM69), page commands (⚑FM70),
  generated registration of view configurations (⚑FM71), and the ⚑FM64 rename to `IViewConfiguration<T>`
- Commits: YFex.UI b7bf93b, YFex.UI 2ba651e, YFex 67afbc9, YFex.UI cf441ff, YFex.UI 0f44b96, YFex.Mvvm 416ddbf,
  YFex.State 553a0e3, YFex.Mvvm 625f0cf, YFex.UI 561309d, YFex.UI e5cb2f0
- Branch: Agent/forms-part2
- Decisions: followed ⚑FM43, ⚑FM63, ⚑FM64, ⚑FM68, ⚑FM69, ⚑FM70, ⚑FM71
- Tests: tab, form, detail, wizard, grid, page-command and configuration filters pass (126 + 113 + 15 + 10); YFex.Tests
  Privacy 29/29; YFex.State 435/435; generator test for FM71 passes

> Status: **plan** (2026-11-26; ⚑FM70 and ⚑FM71 accepted 2026-11-27). Builds on `Agent/forms-part2` ([09](09-part2-build-log.md)), or on main once that branch is
> merged. Comes from the user's answers to the part 2 "decisions to confirm" (09 §8): ⚑FM43 confirmed with an option to add,
> ⚑FM63 changed to opt-in. Two questions the user asked became ⚑FM70 (`[FormCommand]`) and ⚑FM71 (generated
> registration of form configurations). Decisions ⚑FM68–⚑FM71 are new.

| § | Step | Repos | ⚑ |
|---|---|---|---|
| 1 | `YTabView` hidden pages: an option to keep them in the visual tree | YFex.UI | FM43 ✅, FM68 |
| 2 | Sensitive display is opt-in | YFex core, YFex.UI | FM63 ✅ (changed), FM69 |
| 3 | Page commands (what `[FormCommand]` was for) | YFex.Mvvm, YFex.State or Mvvm generator, YFex.UI | FM70 ✅ |
| 4 | Generated registration of form configurations | YFex.UI (Forms generator) | FM71 ✅ |
| 6 | Required from configuration, enforced on the server | core, YFex.Validation, YFex.Domain, YFex.Rules, YFex.Tenancy, YFex.UI | FM62-1 ✅, FM72–FM74 ✅ |

All four steps can be built (⚑FM68–FM71 accepted 2026-11-27).

### Build log (10, section 7)

Built on `Agent/forms-part2` (worktrees `C:\Dev\YFex\.claude\worktrees\forms\`), one commit per step. YFex.UI main (data
views, YKanban, YScheduler) was merged into the branch first (**b7bf93b**; conflicts only in `IconKey.cs` and `Icons.axaml`,
both sides appending icons). The 10 §6 lower layers were built in parallel by another session on `Agent/required-fields`
([11](11-required-fields-build-log.md)).

| Step | Repo | Commit | What |
|---|---|---|---|
| 10 §1 ⚑FM68 | YFex.UI | 2ba651e | `TabPageRetention` (`Detached` default, `Kept`); `YTabView.PageRetention` (inherited; `YForm` and `YDetailPresenter` add it as owners), `YTabPage.Retention` per page. `YTabView` hosts page contents itself (one presenter for the selected detached page, one per kept page) instead of TabControl's single presenter; content stays a logical child of its page and is listed once |
| 10 §2 ⚑FM63/FM69 | YFex core | 67afbc9 | `SensitiveDisplays.Default`: clear on Record, List, Export; logs masked and secrets hidden stay forced. `SensitiveDisplays.Masking` = the set an app opts into. `Masks.TryWriteSpec` applies a `[Sensitive(Mask)]` spec at run time |
| 10 §2 | YFex.UI | cf441ff | `FormDefaultsBuilder.MaskSensitive()`; FM63-1a: the Forms generator records a property's own `[Sensitive]` (`IFieldShape.Sensitivity`, `SensitiveMask`), so a raw `string` is masked with its spec; FM63-1b: `YDataGrid` generated columns apply `DisplayContext.List` from the row model's rules |
| ⚑FM64 | YFex.UI | 0f44b96 | `IFormConfiguration` → `IViewConfiguration<T>` (+ Module/Client/Server), `FormConfigurations` → `ViewConfigurations`, `FormBuilder` → `ViewBuilder`, `FormRuleSet` → `ViewRuleSet`, `FormLayer` → `ViewLayer` (`Composer` → `Studio`). `FormRules`, `IFormDefaults`, `FormOptionsBuilder` keep their names |
| ⚑FM64 | YFex.Mvvm | 416ddbf | doc names |
| 10 §3 ⚑FM70 | YFex.State | 553a0e3 | the State generator reads YFex.Mvvm's `[PageCommand]` by metadata name (the FM49-1 pattern): a key per command in the page's nested `Commands` class and an override of `PageViewModel.PageCommands` (base page's first), each command bridged with `MvvmCommandAdapter` |
| 10 §3 | YFex.Mvvm | 625f0cf | `[PageCommand(label, Icon, Placement, Primary)]`; `PageViewModel.PageCommands` (virtual, empty) |
| 10 §3 | YFex.UI | 561309d | `YFex.UI.Public`: `PageCommand`, `PageCommandKey`, `CommandPlacement`, `IHasPageCommands` (`IFormPage`, `ICrudPage` extend it). Forms: `ViewBuilder.Command(key)` → `CommandRuleBuilder` (Hidden, Disabled, VisibleWith, EnabledWith, Label, Icon, Order, Placement, Primary, ConfirmFirst), kept as rules under `command:{Name}` so the layers and tenant JSON apply; `FormRules.Commands`; `ViewConfigurations.For(Type)` for page view models; `PageCommandSuggestions` (command palette). `YFormPage` and `YCrudPage` show bar commands and a "more" menu, ask first when configured, rebuild when the configurations change |
| 10 §4 ⚑FM71 | YFex.UI | e5cb2f0 | `ViewConfigurationGenerator`: `AddGeneratedViewConfigurations()` per assembly (namespace = assembly name), classes found by interface, ordered by full name; YFFORM009 (no parameterless constructor: left for hand registration), YFFORM010 (one model and layer, two labels for one field or command); private nested classes skipped |

Names that differ from 10 §1–10 §4 of this plan: `PageRetention` is also the name on `YForm` (an inherited property cannot be
renamed per owner), not `TabRetention`; the list of a page's commands is `PageViewModel.PageCommands` (the nested key class is
`Commands`, so the list cannot share the name); app-wide masking is `defaults.MaskSensitive()` and a type's clear display
`defaults.For<Cpf>().Sensitive(DisplayContext.Record, SensitiveDisplay.Clear)`; the generated method is
`AddGeneratedViewConfigurations()` (after the FM64 rename).

Checks: tab, form, detail, wizard, grid, page-command and configuration filters pass (126 + 113 + 15 + 10); YFex.Tests Privacy
29/29; YFex.State 435/435; generator test for FM71 passes. Probes (light, dark, 1280×720): `tab-retention.probe`,
`sensitive-opt-in.probe`, `page-commands.probe` (header button, "more" menu ordered by the configuration, the confirmation
asked and the command run after "Sim").

Findings:

- FM68-1: Avalonia's `ScrollViewer` keeps its offset when it leaves the visual tree, so a scroll position is not what `Kept`
  adds (10 §1.1 said it was). What differs: a detached page is attached again on every switch back (templates, `OnAttached`,
  animations, native hosts); a kept one joins once. The gallery shows an attach counter.
- FM63-3: a masked list column still sorts by the raw value (the order reveals a little about the hidden values).
- FM70-1: `[PageCommand]` takes its label as a plain string (like `[FormPage(Title)]`), not a catalog key: localizing page
  command labels needs a key form (a later decision).
- FM70-2: the State generator names YFex.Mvvm and YFex.UI.Public types by metadata name (same pattern as FM49-1).
- FM70-3: `PageCommandSuggestions` is ready but no gallery shell wires a command palette to the active page yet.
- Pre-existing, not from this work: the Tabs gallery page's older `YTabStrip` examples report `corner` lints; the Forms page
  reports a `covered-text` lint on an example header; `ViewMapGeneratorTests` (YFex.UI.SourceGenerator.Tests) fail when built
  with `--artifacts-path` (they load the generator from a fixed `C:\Temp\YFex.UI.SourceGenerator` path).

## 2026-11-25 · FM-P7 · built

- Built: part 2 (was "Part 2"), steps 1–7 on `Agent/forms-part2`, one commit per step (entries ⚑FM61 … ⚑FM17 below),
  then the merge of YFex.UI main and the §26 parts
- Commits: YFex.UI 05b22ec, YFex.UI 008a62d, YFex.UI 45de7e7, YFex.UI 01aaaa8, YFex.UI 35e7e55, YFex.UI 728f3dc,
  YFex.UI e4960bb, YFex.UI 10f1f5e, YFex.UI b456f66, YFex.UI 6a5023f, YFex.UI 853cb39, YFex.UI 4932e6a, YFex.UI e0928fb,
  YFex dbbdefa, YFex 88254ef, YFex.Localization fbb9b18, YFex.State e21ef9e, YFex.Persistence c531ba8, YFex.Mvvm 53043a5,
  YFex.Mvvm ca54009, YFex.Mvvm 209a1d3, YFex.Mvvm 7a912c5, YFex.NavigatR 0203a0b
- Branch: Agent/forms-part2
- Decisions: followed ⚑FM61, ⚑FM60, ⚑FM43, ⚑FM62, ⚑FM18, ⚑FM14, ⚑FM46, ⚑FM22, ⚑FM63, ⚑FM40, ⚑FM42, ⚑FM49, ⚑FM17;
  taken ⚑FM76 (as first built: required checked by the form), ⚑FM77
- Tests: full suite 1084/1085 after the merge (the one failure a hover timing test, passes alone); FormsSpike JIT and
  Native AOT ALL PASS

> Status: **built 2026-11-25** (steps 1–7), on branch `Agent/forms-part2` in worktrees under `C:\Dev\YFex\.claude\worktrees\forms\`
> (not merged, not pushed). Builds the decisions the user settled on 2026-11-25 (README §4, 02 §5): ⚑FM61, FM60, FM43,
> FM62 (+ FM18, FM14, FM46, FM22, FM63), FM40, FM42, FM49, FM17, in that order, one commit per step.

### 0. Setup

| Repository | Worktree branch `Agent/forms-part2` from | Why |
|---|---|---|
| YFex.UI | `Agent/dg-p3b` (c1beed0) | the data grid branch already changed `YForm`, `YFormSection`, the Forms generator and attributes |
| YFex (core), YFex.State, YFex.NavigatR, YFex.Persistence, YFex.Localization | `main` | — (YFex.Privacy needed no change: its worktree was removed again, a junction instead) |
| YFex.Mvvm | **3333984**, not main | Mvvm main (91c8dfa, 0363ef7) uses `ICodePrompt`/`IFilePicker`, which exist only in YFex.UI main (09 §26), not on `Agent/dg-p3b`; the other worktrees (shell, ui-quality) use the same commit |

Every other `YFex*` sibling is a junction. Build output: `--artifacts-path C:/Temp/yfex-forms`.

**Base gap, resolved by a merge (09 §9):** `Agent/dg-p3b` branched from main before the 09 §26 components. The starting session
then allowed merging YFex.UI main into this branch (only that direction): see 09 §9.

### 8. Final checks and hand-over

| Check | Result |
|---|---|
| `YFex.Avalonia.Tests` full suite | **967/968** (last run; the data grid branch was 939/939, +29 new tests). The one failure differs per run and passes alone: run 1 `DataGridViewTests.Matches_fold_case_and_accents_and_merge_overlaps` (a pure text function: another test changes the culture) and `GallerySmallWindowTests` (**real, fixed** in 10f1f5e: `YTabView` scrolled the page); run 2 `StressKitTests(NavBar)` (timing; 3/3 alone). Treat the first and last as order/timing flakes to look at separately |
| FormsSpike | JIT **ALL PASS**; Native AOT (`dotnet publish -c Release -r win-x64`) **ALL PASS**. AOT warnings: known ChartSeriesBinder IL2075, DataGrid IL2104/IL3053, plus `YDockHost` IL2072 and `YWindow` IL2026/IL3050 that come from the base branch. The ViewMap IL2075 this step introduced is fixed (b456f66; trim analyzer clean on YFex.UI.Public) |
| YFex.State | 435/435 · YFex.Localization 49/49 · YFex.NavigatR 203 + the 3 known `StringRouteTests` failures (`GeneratedRoutesTests` 38/38 in the default bin layout) · YFex.Mvvm, YFex.Persistence(.Encryption), core: build only (no test projects touched) |
| Probe | every new example in light, dark and 1280×720 (sections above); `detail-tabs.probe` passes |

**Branches (all `Agent/forms-part2`, not merged, not pushed; worktrees in `C:\Dev\YFex\.claude\worktrees\forms\`):**

| Repo | Base | Commits |
|---|---|---|
| YFex.UI | `Agent/dg-p3b` c1beed0 | 05b22ec FM61 · 008a62d FM60 · 45de7e7 FM43 · 01aaaa8 FM62 · 35e7e55 FM42 · 728f3dc FM49 · e4960bb FM17 · 10f1f5e tab-row fix · b456f66 ViewMap trim fix |
| YFex (core) | main 1422ea1 | dbbdefa FM61 · 88254ef FM63 |
| YFex.Localization | main 05821df | fbb9b18 FM61 |
| YFex.State | main 0782aa3 | e21ef9e FM61 |
| YFex.Persistence | main 5338393 | c531ba8 FM17 marker |
| YFex.Mvvm | **3333984** (not main) | 53043a5 store · ca54009 FM40 · 209a1d3 FM49 |
| YFex.NavigatR | main 50e0fca | 0203a0b FM49 routes + `IRoute.Icon` |

**Merge notes:**
- YFex.UI depends on `Agent/dg-p3b` (merge that first). Overlap with `Agent/ui-quality-fixes`: only `Themes/Index.axaml`
  (different hunks); new controls here (`YTabPage`) still use a `PART_FocusRing` border that ⚑UI120 replaces.
- YFex.Mvvm: merge main's `ViewModel.CodePrompt`/`FilePicker` commits with this branch (no shared lines expected).
- The 09 §26 parts wait for YFex.UI main on this branch: read-only looks of `YColorInput`/`YFileDrop` (⚑FM60) and the Wizard
  layout of `YFormPage` (⚑FM49). The question was sent to the starting session; no answer reached this session.

**Answers 2026-11-26 (user), plan in [10](10-part3-follow-ups.md):** FM43 confirmed, plus an option to keep pages in the
visual tree (09 §1); FM63 changed to opt-in (09 §2); `[FormCommand]` and FM62-2 became ⚑FM70, ⚑FM71 (both accepted 2026-11-27: page commands on the page view model; generated registration). FM49-1 confirmed 2026-11-27 (user):
keep NavigatR's generator registering `[FormPage]` routes (one `RegisterGeneratedRoutes()`). FM62-1 reopened and decided 2026-11-27: `[Requirable]` on the command, checked by the generated validator on client and server (10 §6, ⚑FM72–FM74).

**Decisions to confirm (proposals, built as written):** FM62-1 layered Required checked by the form (a Validation hook would
let the model own it); FM49-1 NavigatR's generator names `YFex.UI.Forms.FormPageAttribute` and YFex.Mvvm types; FM43 only the
selected tab is in the visual tree (content stays a logical child); FM63 masking only for `IClassifiedData` values and only
read-only records in `Record` context; `YForm.DefaultConfigurations` in the gallery uses an in-memory store marked sealed.

### 9. Merge of main and the 09 §26 parts (after the approval)

| Repo | Merge commit | What came in |
|---|---|---|
| YFex.UI | **6a5023f** `Merge main … into Agent/forms-part2` | main 846b5bb: 09 §26 components (YCodePrompt, YColorPicker/YColorInput, YFileDrop, YStepper/YWizard) and the already-merged `Agent/dg-p3b`, `Agent/ui-quality-fixes`, `Agent/shell-docking`. Conflicts only in `IconKey.cs` and `Icons.axaml` (both sides appended icons; main's first, then `Eye`) |
| YFex.Mvvm | **7a912c5** `Merge main (ViewModel.CodePrompt, FilePicker)…` | needed by the merged gallery (`ViewModel.CodePrompt`/`FilePicker`); Mvvm main 0363ef7 |

- After the merge: build clean, **full suite 1083/1083**.
- 853cb39 **FM60 §26:** `YFileDrop.IsReadOnly` (no drop, no Browse, rows without Retry/Remove; Plain and Sunken hide the drop area
  and show the list, rows drawn plain or sunken; `ReadOnlyState.Set` covers it); `YColorInput` is a text input, so
  `YTextInput`'s read-only looks already draw it (it hides its picker button). Both in the gallery's read-only grid; test
  `The_section_26_inputs_read_only_file_drop_and_color_input`.
- 4932e6a **FM49 Wizard layout:** `YFormPage` with `FormPageLayout.Wizard` builds a `YWizard` with a step per group (the form's
  groups as tab pages with the strip hidden, `YTabView.no-strip`; the one form moves into the current step). Next checks the step
  (fields a configuration requires, visible errors on the page) and focuses the first problem; Finish runs Save; Cancel runs
  Discard; the header has no Save/Discard in this layout. Gallery: "Open a store (wizard)" (`GalleryOnboardingModel`, trade name
  required by `GalleryOnboardingForm`); probe in light, dark and 1280×720; test `The_wizard_layout_steps_through_the_groups_and_finish_saves`.
- `YTabPage` no longer draws its own `PART_FocusRing`: the shared `YFocusRing` (⚑UI120) shows around the tab (FM43-3 closed).
- Final gates after the merge and additions: **full suite 1084/1085**; the one failure
  (`NavBarRevealTests.Hover_opens_the_pane…`, a hover timing test) ran while the AOT publish loaded the machine and passes alone
  (7/7). FormsSpike JIT and **Native AOT ALL PASS**; AOT warnings are only the pre-existing ones (ChartSeriesBinder IL2075, DataGrid
  IL2104/IL3053, `YDockHost` IL2072, `YWindow` IL2026/IL3050).
- Branch tips now: YFex.UI `Agent/forms-part2` = e0928fb; YFex.Mvvm = 7a912c5.
  The rest as in 09 §8. Still not merged into main, not pushed.

## 2026-11-25 · ⚑FM17 · built

- Built: part 2 step 7: ⚑FM17 drafts, sealed ✅ (YFex.UI e4960bb; YFex.Persistence c531ba8 and YFex.Mvvm 53043a5 from step 4)
- Branch: Agent/forms-part2

### 7. ⚑FM17 drafts, sealed ✅ (YFex.UI e4960bb; YFex.Persistence c531ba8 and YFex.Mvvm 53043a5 from step 4)

| Piece | What |
|---|---|
| Field text (YFex.UI.Forms) | `IFieldShape.ToText(model)` / `FromText(model, text)`: invariant text per field kind (text, bool, `INumber`, `IParsable` value types, enums, `DateOnly` "O"); child models by path |
| `FormDrafts` | `Capture(shape, model, rules)` → JSON `{"Name":"Ana","Address.City":"Campinas"}`; `Restore(...)` → fields set. Read-only fields and `Draft(DraftPolicy.Exclude)` fields left out; sensitive values kept (the store seals them); damaged JSON ignored |
| `YForm.DraftKey` | writes the draft 600 ms after the last change, restores it when the form shows a model (`DraftRestored` event), `SaveDraftAsync`, `DiscardDraftAsync`. **Only a sealed store** (`IFormStore.IsSealed`, i.e. `KeyValueFormStore` over `ISealedKeyValueStore` = Persistence's `EncryptedKeyValueStore`) gets drafts; any other store gets none |
| `YFormPage` | a draft per page model (`forms/{Model}/draft`); "Suas alterações não salvas foram restauradas" in the header after a restore; Save (IsModified → false) and Discard drop it |

- Gallery: a demo in-memory store marked sealed (`YForm.DefaultConfigurations`), with a comment that apps pass
  `KeyValueFormStore` over `EncryptedKeyValueStore`.
- Tests: `FormDraftTests` (2): every field kind and a child round-trip, the excluded CVV stays out, the e-mail stays in; a form
  writes nothing to an unsealed store, writes and restores with a sealed one, discard removes it.
- Probe: typing on the form page enables Discard and keeps the value; leaving and reopening was not driven by the probe (the
  back gesture did not fire from inside a text box), so restore across navigation is covered by the test only.

## 2026-11-25 · ⚑FM49 · built

- Built: part 2 step 6: ⚑FM49 a model as a whole page ✅ (YFex.NavigatR 0203a0b, YFex.Mvvm 209a1d3, YFex.UI 728f3dc)
- Branch: Agent/forms-part2

### 6. ⚑FM49 a model as a whole page ✅ (YFex.NavigatR 0203a0b, YFex.Mvvm 209a1d3, YFex.UI 728f3dc)

| Piece | What |
|---|---|
| `[FormPage(Title, Icon, Layout, ViewModel)]` (YFex.UI.Forms) | marks a `[Form]` model as a page; `FormPageLayout` Sections, Tabs, Wizard (YFex.UI) |
| NavigatR generator | a second pipeline on `YFex.UI.Forms.FormPageAttribute` (by metadata name): emits `{Model}PageRoute : FormPageRoute<Model>` (display name, icon, layout) and adds `Register<{Model}PageRoute, FormPageViewModel<Model>>()` (or the attribute's `ViewModel`) to `RegisterGeneratedRoutes()`; NAV010 when the project does not reference YFex.Mvvm |
| `IRoute.Icon` (NavigatR.Public) | an icon name (YFex.UI `IconKey` name) beside `DisplayName`, default null, for navigation lists and the command palette (⚑UI215) |
| Mvvm | `FormPageRoute<TModel>` (abstract record), `IFormPageHandler<TModel>` (Load, Validate, Save; from DI, optional), `FormPageViewModel` (an `IFormPage`: Title, Icon, Layout, Model, IsModified, IsBusy, commands) and `FormPageViewModel<TModel>` (route → title/icon/layout, load or `new TModel()`, change tracking, Save with toast, Discard = reload, leave warning with unsaved changes; hooks `OnLoadedModelAsync`, `OnSavedAsync`, `OnModelChanged`) |
| `IFormPage` (UI.Public) | the contract `YFormPage` shows; `ViewMap` now also looks up a view model's interfaces, so `YFexAvaloniaServices.Register` maps `IFormPage` → `YFormPage` once |
| `YFormPage` | `YPageHeader` (title, Discard, Save), the model's `YForm` in a scroll (Sections) or with `GroupsAs.Tabs`; Ctrl+S; Save first runs `ValidateRequired()` and focuses the first problem |

- Gallery: Forms › "A model as a whole page" opens `GallerySettingsModel` (tabs Company, Invoices) through
  `GallerySettingsModelPageRoute`. Probe: page built by NavigatR, typing enables Discard, Ctrl+S saves (toast) and clears it;
  light, dark, 1280×720 without findings.
- Tests: `FormPageTests` (3: generated route data, view by contract, YFormPage save by click and Ctrl+S). NavigatR suite: 203
  passed + the 3 known `StringRouteTests` failures; `GeneratedRoutesTests` need the default `bin` layout (run without
  `--artifacts-path`: 38/38).
- **Not built:** the Wizard layout (`YWizard` is on main, not on this branch; it shows as sections), `[FormCommand]` methods on
  the command bar (design text of ⚑FM49, not in this brief), the section index (jump list) of the Sections layout.
- ⚑ placement to confirm (FM49-1): NavigatR's generator knows two names from upper layers (`YFex.UI.Forms.FormPageAttribute`,
  `YFex.Mvvm.FormPageRoute`/`FormPageViewModel`) to keep one `RegisterGeneratedRoutes()`. The alternative is a Forms-generator
  `RegisterFormPages()` the app calls next to it.

## 2026-11-25 · ⚑FM40 · built

- Built: part 2 step 5: ⚑FM40 CRUD bases + ⚑FM42 `YCrudPage` ✅ (YFex.Mvvm ca54009, YFex.UI 35e7e55)
- Branch: Agent/forms-part2

### 5. ⚑FM40 CRUD bases + ⚑FM42 `YCrudPage` ✅ (YFex.Mvvm ca54009, YFex.UI 35e7e55)

| Piece | What |
|---|---|
| `ListViewModel<TRow>` (Mvvm) | `Rows`, `Selected`, `IsBusy`, `RefreshCommand`, `LoadRowsAsync`; loads on navigation, keeps the selection on refresh |
| `EditorViewModel<TModel>` (Mvvm) | `Model`, `IsNew`, `IsSaving`, `NewAsync`, `SaveAsync` over `CreateAsync`/`SaveModelAsync` |
| `CrudViewModel<TRow, TModel>` (Mvvm) | an `ICrudPage` and the detail's `IDetailSource`: `LoadModelAsync` (mapping by hand, ⚑FM45), `CreateAsync`, `SaveModelAsync(model, isNew)`, `DeleteRowAsync` + `CanDelete`, `CanEdit`, `FindRow` (selects a created record), `Describe`; delete asks first (message box) and toasts; save toasts and refreshes. A new record is edited under a private placeholder item ("Novo" in the detail title) |
| Stubs | `EditorViewModel<TModel>` and `ListViewModel` stubs removed (unused); `SelectorViewModel` and `MasterDetailViewModel` kept |
| `ICrudPage` (UI.Public) | Title, Rows, SelectedRow, IsBusy, CanAdd, NewItem(), RefreshCommand, DeleteCommand + `IDetailSource` + `INotifyPropertyChanged` |
| `YCrudPage` (YFex.Avalonia) | `YPageHeader` (title, refresh), the grid (`AutoColumns` from the row's `[Form]` shape) with toolbar (search → `SearchText`, Add), detail through the grid's `YDetailPresenter` (`DetailPresentation`, `DetailSource` for another view model's tile, ⚑DG4–DG5), empty state with an Add action. Slots: `PageCommands` (+ `ReplacePageCommands`), `GridToolbar` (+ `ReplaceGridToolbar`), `Grid`, `DetailTemplate`, `Empty`. Rows and selection synced in code (no reflection bindings) |

- Owner fix: `FieldShape<TModel,TValue>.GetValue(object)` returns null for an object of another type (it threw when the grid read
  a column of the new-record placeholder; custom rows could hit it too).
- Texts `ui.crud.*`, `ui.form.save/discard/draft-restored` (en, pt).
- Gallery: Forms › "CRUD page" (`GalleryCustomersCrud`, a `[Form]` row model). Probe: add → type a name → Save adds the row and
  selects it, light and dark, no findings. Note: an embedded `PageViewModel` must be made with its page (it takes the page's
  navigator); a lazily created one throws "No Navigator".
- Tests: `CrudPageTests` (2, real input: default parts, select, add and save; slots add and replace) against an `ICrudPage`
  fake; the test found a rebuild bug (slot controls kept their old parent), fixed.
- Not built: "Restaurar layout padrão" in the CRUD page menu (the page has no menu yet; `YForm.ResetLayoutAsync` exists),
  remembering detail placement and grid columns (⚑FM46 flags exist; the grid's saved views are the data grid plan's), a StressKit case.

## 2026-11-25 · ⚑FM62 · built

- Built: part 2 step 4: ⚑FM62 configuration layers (+ ⚑FM18, FM14, FM46, FM22, FM63) ✅
- Branch: Agent/forms-part2

### 4. ⚑FM62 configuration layers (+ ⚑FM18, FM14, FM46, FM22, FM63) ✅

| Repo | Commit | Change |
|---|---|---|
| YFex core | 88254ef | `YFex.Privacy.DisplayContext` (Record, List, Export, Log) and `SensitiveDisplay` (Default, Masked, Clear, Hidden) + `SensitiveDisplays` (defaults: lists/exports masked, one record masked with reveal, logs always masked, secrets always hidden; `Stricter`). Small and additive, so FM63 was built rather than stopped |
| YFex.Persistence | c531ba8 | `ISealedKeyValueStore : IKeyValueStore` marker; `EncryptedKeyValueStore` implements it (callers ask for sealed storage without referencing Cryptography) |
| YFex.Mvvm | 53043a5 | `KeyValueFormStore : IFormStore` over `IKeyValueStore` (UTF-8 text, per-user scope; `IsSealed` from the marker) |
| YFex.UI | 01aaaa8 | below |

YFex.UI:
- `YFex.UI.Forms` (framework-neutral): `IFormConfiguration<TModel>` (+ `IModuleFormConfiguration`, `IClientFormConfiguration`,
  `IServerFormConfiguration`), `IFormDefaults` (per value type), `FormBuilder<TModel>.Field(m => m.X)` (the key comes from
  `[CallerArgumentExpression]`: the compiler's text of the lambda, parsed to `X` / `Address.City`; never run, no expression
  trees, AOT-safe), `FieldRuleBuilder` (Hidden, ReadOnly, Required, Label, Order, Preset, VisibleWith, EditableWith,
  Sensitive(context, display), RevealWith, Draft), `Form().Remember(FormMemory…)`, `FieldPreset` (semantic names: Standard,
  Emphasis, Code, Muted), `FieldChange` + `IFormChangeSource` (data layers), `FieldChanges` JSON (source-generated) +
  `JsonFormChangeSource` (tenant settings `forms.{Model}`), `FormConfigurations` (registry, merge, `HasPermission`, `Store`,
  `Changed`), `FormRules` (resolved: IsVisible, IsEditable, IsRequired, Display, CanReveal, KeepsInDraft). `IFieldShape.ValueType`
  added. References `YFex.Authorization.Public` (a leaf over core) for `Permission`; no Authorization change (⚑FM18).
- Merge rule: layers in order AppDefaults → Model → Module → Client → Server → Tenant → User → Composer; hidden, read-only,
  required, permissions and masking only add up (`FieldRule.Merge`, `SensitiveDisplays.Stricter`); labels, order, preset take
  the later value; a data layer can only say `true`. No permission checker = fails closed.
- `YForm` (`YForm.Rules.cs`, partial): `Configurations` (inherited) / `DefaultConfigurations`; fields hidden or without
  `VisibleWith` left out; locked or without `EditableWith` read-only (conditions never unlock them); labels, order, preset class
  `preset-{Name}` (styles in `FieldPresets.axaml`); required-by-layer marked "*" and checked by `ValidateRequired()` /
  `FocusFirstInvalid()` with a summary line; `DisplayContext`; sensitive values (`IClassifiedData`) masked on read-only
  records (and hidden/masked in other contexts) with an eye button when `CanReveal`, raising `SensitiveRevealed` (audit hook);
  `Rules`; remembered open sections through `FormConfigurations.Store` and `ResetLayoutAsync()` ("Restaurar layout padrão").
- `IFormStore` + `MemoryFormStore` in `YFex.UI.Public`; `IconKey.Eye`; texts `ui.show-value`, `ui.form.reset-layout`.
- Gallery: Forms › "Configuration layers" (permission switches, tenant settings, check required, reset layout, details with a
  masked e-mail and the audit line). Probe: tenant relabels "CPF/CNPJ", hides Branch, requires Billing code; reveal reported;
  light, dark, no new findings.
- Tests: `FormConfigurationTests` (11): lambda keys, layer merge never loosens, tenant JSON, sensitive defaults, permissions /
  presets / order / required in a real form, masked value revealed with a real click and reported, remembered sections and reset.

Findings and decisions to confirm:
- FM62-1 **Required from a later layer is checked by the form, not by the model's validation** (no message under the field; a
  summary line and focus). YFex.State/Validation have no per-instance rule hook a UI layer may add to. ⚑ proposal: a small
  `IValidationSource` extension (extra required paths) in YFex.Validation + State, then the form adds instead of checking.
- FM62-2 Configuration classes are registered by hand (`Add(new …)`); a generator emitting the registration (as CQRS does) is a
  later convenience.
- FM62-3 A child model's own configuration is not read when it is shown inside a parent form: configure by path from the
  parent (`m => m.Address.City`).
- FM62-4 `preset-Code` sets the monospace font on the whole input (label too); a value-only part would need a template hook.
- FM63-1 Only `IClassifiedData` value types are detected as sensitive; a raw `[Sensitive]` string property is not (the Forms
  generator does not record it). Lists (the data grid) do not apply `DisplayContext.List` yet: `FormRules.Display` is ready.
- FM63-2 An editable field in an edit form shows its value in clear (⚑FM19 masks details and read-only fields only).

## 2026-11-25 · ⚑FM43 · built

- Built: part 2 step 3: ⚑FM43 `YTabView : TabControl` ✅ (YFex.UI 45de7e7)
- Branch: Agent/forms-part2

### 3. ⚑FM43 `YTabView : TabControl` ✅ (YFex.UI 45de7e7)

The data grid branch had a `YTabView : TemplatedControl` (a `YTabStrip` over pages that all stayed in the visual tree). It
is now Avalonia's `TabControl`:

| Piece | What |
|---|---|
| `YTabView : TabControl` | selection, arrow keys, automation from Avalonia; `Appearance` and `Size` are `YTabStrip`'s properties (inherited by the tabs); the tabs sit on the strip's sliding `YSelectionIndicator` (Underline default, Filled, Flat, Outlined, Pill, Chip, Mark); the row scrolls when the tabs do not fit and keeps the selected tab in view; `Pages`, `SelectedPage`, `Reveal(control)` kept |
| `YTabPage : TabItem` | drawn as a `YTabStripItem` (same look and tokens; hover forwarded); `Icon`, `Badge`, `IsShown` (a hidden page is never the one shown); content: `Content`, else `PageTemplate` built on first selection and kept, else `Route` → a `YPageHost` on that route (NavigatR creates the view model then, the host suspends it while hidden); `IsBuilt` |
| Form tab groups (`GroupsAs.Tabs`) | same pages, now TabItems; only the selected page is in the visual tree, every section stays a logical child of its page (editors, values, validation kept); focus-first-error reveals the page and focuses after layout as before |
| Detail tabs (`Detail.Tabs`, History) | built on first selection (`PageTemplate` over the loaded model) instead of up front; `DetailTab.Route` new (a route as a detail tab; was "designed later") |

- Findings: FM43-1 a `TabControl` lists the selected page's content twice in `GetLogicalDescendants` (under the page and
  under its content presenter): `YPageHost.NestedHosts` now takes `Distinct()`; tests that count logical descendants do too.
  FM43-2 the joined looks (Tab, Browser, Overline, Card), close, pin, drag reorder and overflow menu stay `YTabStrip`-only.
  FM43-3 `YTabPage` has its own `PART_FocusRing`; after `Agent/ui-quality-fixes` merges it should use `FocusRing.Target`
  (⚑UI120) like the other controls.
- Gallery: Tabs › "Tab view: pages built on first open" (Underline with a PageTemplate page, Pill). Probe `detail-tabs.probe`
  passes again (the History tab scrolls into view in the narrow detail); light, dark, 1280×720 without new findings.
- Tests: `TabViewTests` (3: lazy template and route pages, keys and hidden pages, detail tab built on first selection),
  `FormTabsTests` updated; tab/detail/forms/stress filters 114/114 and 240/240.

## 2026-11-25 · ⚑FM60 · built

- Built: part 2 step 2: ⚑FM60 read-only looks on every input + `YDetails` ✅ (YFex.UI 008a62d)
- Branch: Agent/forms-part2

### 2. ⚑FM60 read-only looks on every input + `YDetails` ✅ (YFex.UI 008a62d)

| Piece | What |
|---|---|
| `IsReadOnly` | new on `YToggleButton` (so `YSwitch`, `YCheckBox`, `YRadioButton`), `YChoiceGroup` (passes it to every choice: `YRadioGroup`, `YCheckBoxGroup`), `YComboBox`, `YSlider`, `YRangeSlider`, `YTagInput`, `YSuggestBox`, `YCode`; `YRating` had one. Read-only refuses clicks, keys, wheel, typing and automation changes; focus and copy still work; never the disabled look |
| `ReadOnlyState` (internal) | one place for the pseudo-classes (`:readonly`, `:readonly-plain`, `:readonly-sunken`, `:readonly-compact`, from the inherited `YInput.ReadOnlyLook`), tunnel input blocking for controls that are not toggles, and `Set(control, bool)` that forms use for any editor (text boxes and every Y input; other controls are disabled as before) |
| `ReadOnlyLooks.axaml` | **one Styles file** with every read-only look, included after the control themes in `Themes/Index.axaml` (Styles win over ControlTheme styles). Plain: no outline or fill, a neutral outline on indicators; Sunken: the read-only fill; checked marks, filled tracks and stars turn neutral (`TextSecondary`); chevron hidden; tags lose their remove buttons and the typing box; code cells draw the look; Compact puts combo and tag labels on the left |
| Forms | generated toggles, combos and registered inputs, `YForm.IsReadOnly`, `ReadOnlyWhen`/`Can{X}Edit` and `EditableIn` now make editors read-only instead of disabled |
| `YDetails : YForm` | `IsReadOnly = true`, `ShowSummaries = false`, `ReadOnlyLook = Sunken` at style priority (an attribute or style wins); edit forms keep `InputLook = Outlined` |

- Gallery: Inputs › "Read only · every input" (Plain, Sunken, Inputs columns); Forms › "Details: the read-only screen"
  (`GalleryCustomerDetails`, look picker). Probe: light, dark, 1280×720; clicks on a read-only switch, combo and radio leave
  their values; no lint findings from the new examples.
- Tests: `ReadOnlyLooksTests` (7, real input); Forms/input/stress filters 436/436.
- **Not done here:** `YColorInput` and `YFileDrop` (09 §26, not on this branch's base; see 09 §0).
- **Merge with `Agent/ui-quality-fixes`:** only `Themes/Index.axaml` is touched by both (different hunks). The read-only
  styles are in a new file, so the 13 input theme files of the focus-ring change are untouched here.
- Finding FM60-1: in Compact, a date field's value trims at the Small width (label left takes the room); the form's Compact
  layout (⚑DG66) may need wider sizes for read-only compact fields.

## 2026-11-25 · ⚑FM61 · built

- Built: part 2 step 1: ⚑FM61 field names in messages ✅
- Branch: Agent/forms-part2

### 1. ⚑FM61 field names in messages ✅

| Repo | Commit | Change |
|---|---|---|
| YFex core | dbbdefa | `YFex.Localization.IFieldMessage` (`FieldPath`, `FieldKey`, `WithField(label)`); `FieldKeys.Literal(label)`: a field key that is its own name |
| YFex.Localization | fbb9b18 | `MessageCatalog.FieldName` returns a literal key's label, so `{field}` renders it |
| YFex.State | e21ef9e | `ErrorItem : IFieldMessage` (`WithField` formats with the bag's catalog and the current UI culture) |
| YFex.UI | 05b22ec | `YValidation.Label` (attached); `ValidationTracker.Label` + `Text(error, label)`; generated editors and slot controls get the form's label; `YTextInput` reads it; summary lines use the same sentence; `ValidationSummaryItem.Text` = the message alone (no "Label: " prefix) |

Notes:
- "core `ValidationMessages`" of the brief is in YFex.State (`ValidationMessages` beside `ErrorItem`); core got the contract
  the UI reads without referencing State. The message engine needed one line in YFex.Localization (an extra worktree).
- Messages shown outside a form (a plain `YTextInput` with no `YValidation.Label`) keep the app catalog's field name.
- Gallery: the Forms "Validation" example has its own labels (`Nome do cliente`, `Tipo de pessoa`…); the probe shows
  "Nome do cliente é obrigatório" under the field and the same line in the summary, nothing prefixed.
- Tests: `FormsSummaryTests.A_forms_own_labels_name_the_field_in_its_messages_and_summary` (new) and the summary test
  updated; Localization 49/49, State 435/435, Forms tests 91/91.

## 2026-11-24 · FM-P3 · committed

- Built: part 2 of FM-P3 (validation on every editor, summaries, error counts) reached main
- Commits: YFex.UI bbb21aa
- Deviations: found in git while converting: bbb21aa is the first commit on YFex.UI main that holds `YValidation`; the
  part 2 build log said "uncommitted" and named no commit

## 2026-11-19 · FM-P4 · committed

- Built: FM-P4 authoring: `YField`, `YFormRest`, overrides, slots, markup, app editors, `EndsRow`, sections open on
  errors, `ShowErrors.AfterPause` (07)
- Commits: YFex.UI 7659d14
- Decisions: user decided ⚑FM55, ⚑FM57, ⚑FM58, ⚑FM59; taken ⚑FM54, ⚑FM56 (built as proposed)
- Deviations: the phase log said "uncommitted"; the commit was found in git while converting

> Status: **built 2026-11-19 (uncommitted)**; plan asked by the user the same day; ⚑FM55, FM57, FM58, FM59 answered by
> the user, ⚑FM54 and FM56 built as proposed. What was built: 07 §7; checks: 07 §8; findings: 07 §9. Builds on FM-P3 part 1 ([06](06-fm-p3-validation-and-layout.md)).
> The user added three requests to this phase: a line break after a field, opening collapsed sections that hold errors,
> and choosing when validation shows from the model (on change, with a delay). Decisions ⚑FM54–⚑FM59 below.

Today a form is either fully generated (`<YForm Source=…/>`) or fully hand-placed (`YForm` without a source, any
controls with `YForm.Size`). FM-P4 lets one screen mix the two and keep the generated editors, labels, validation and
conditions. **Done when** the three ways of writing a form (generated, XAML with `YField`/`YFormRest`, C# markup) give
the same layout (same rows, same tracks), checked by a test.

### 7. What was built

| Area | Where | What |
|---|---|---|
| Pieces | `YFex.Avalonia/Controls/Forms/FormPieces.cs` | `YField` (`Field` = `[AssignBinding]`, path only; `Size`, `NewRow`, `EndsRow`), `YFormRest`, `FieldOverride` (`Field`, `Size`, `NewRow`, `EndsRow`, `Hidden`), `FieldSlot` (a `Decorator`, `Field`); invisible placeholders, no template |
| Form | `YForm.cs` | the view's children are kept as the layout while a model is shown; model = `Source`, or the `DataContext` when the children name fields; placeholders replaced by the shape's editors (same factory, entries, conditions, validation); the view's own sections keep their items and get them back on rebuild; dotted paths (`Address.City`) through the new `IChildFieldShape`; rebuild when a child object on a placed path is replaced; a name the shape lacks, or a field placed twice, throws and lists the model's fields; unplaced fields without `YFormRest` → debug message; the view's children leave the form before the build (a slot can land in a generated section) |
| Precedence | `YForm.Builder.Editor` | slot → `YField` settings → `FieldOverride` → `[Field]` → app editor → package editor → built-in |
| Section | `YFormSection.Field` / `FieldPath` | the child model's generated section in that place; locally set `Header`, `IsCollapsible`, `IsExpanded`, `MaxColumns`, `YForm.Size` win |
| App editors | `YFormEditors.Override<T>` / `OverrideValue<T>` | an app slot above the package slot (`Register<T>`), per type in the generic static; `null` removes it |
| Line break | `[Field(EndsRow)]`, `IFieldShape.EndsRow`, generator, `YForm.EndsRow`, markup `.EndsRow()` | `YFormPanel`: a row closed by an explicit break (`EndsRow`, `NewRow`) is not filled (⚑FM57); full rows and the last row still are |
| Sections with errors | `YForm.ExpandInvalidSections` (default true) | on `ViolationsChanged` (coalesced, background priority) collapsed sections holding a **visible** error open (built when needed); a section the user closes stays closed until its errors clear and come back; `FocusFirstInvalid` opens every section with an error, then focuses the first |
| Markup | `Markup/FormLayout.cs`, `Helpers.Form(model, f => …)` | `Field(c => c.X)`, `Tiny()`…`Full()`, `NewRow()`, `EndsRow()`, `Section(header, …)`, `Section(c => c.Child)`, `Override`, `Slot`, `Rest`, `Add`; paths from `[CallerArgumentExpression]`; the same children as the XAML |
| YFex.State | `Attributes.cs`, `ValidationBag` | `[Debounce]` (default 500 ms, also on a class), `ShowErrors.AfterPause`, `[ValidationOptions(PauseMs)]` (700), `ValidationBag.PauseMs`, `Edited(path, pauseMs)`, per entry `Paused` / `PauseVersion` / `Settled`; `ResetInteraction` clears them |
| YFex.Validation generator | `Parser.Vm`, `Emitter.Vm` | class and parameterless `[Debounce]`; `PauseMs`; debounced setter hooks (`__vDebounced_X` with a version counter, `__vRunDebounced_X`); Touch and `ValidateAll` run pending checks; `bag.Edited` under AfterPause; the async runner's own delay removed (the whole chain waits) |
| Gallery | Forms page | *Mixed* (XAML: a section with `YField`s and a dotted path, `EndsRow`, `FieldOverride`, `FieldSlot`, `YFormRest`), *Mixed, in C# markup*, *Validation while typing*; code samples `Forms.Mixed`, `Forms.MixedMarkup`, `Forms.Typing` |
| Spike | `YFex.Avalonia.FormsSpike` section 5 | groups, child model, condition, `EndsRow`, markup with a dotted path / override / slot / rest, `YField` with a compiled binding and the model from the `DataContext` (closes P2-3, P3-5) |

### 8. Checks

- `FormsAuthoringTests` (11): the three styles give the same bounds for every field (generated; `YField`s from compiled
  bindings with the model as `DataContext`; markup with `Rest`); `EndsRow` on the model; explicit breaks not filled, the
  last row filled; overrides (size, hidden, `YField` over `FieldOverride`); slot place, size and id; a slot inside a group
  section; no rest + dotted path; an unknown name throws; the app editor beats a later package registration; sections
  open when errors become visible; `ExpandInvalidSections=false` + `FocusFirstInvalid` opens every one.
- Avalonia suite 423/424 (the known `GeometryEditorTests.Renderer_FallsBackWhenThemeBrushesAreTransparent`).
- YFex.State 371/371 (new `ValidationTimingTests`, 8: debounced validation, Touch and `ValidateAll` run pending checks,
  class default and opt-out, AfterPause live rules / pause / errors already showing / submit / per-property pause; the old
  async debounce test now waits for the pause before the check starts). YFex.Validation 62/62.
- FormsSpike: ALL PASS on JIT and Native AOT (section 5 included); AOT warnings only the known `ChartSeriesBinder`
  (IL2075) and DataGrid (IL2104, IL3053).
- Shots `YFex.UI/artifacts/shots/fm-p4` (light and dark, 1440 px): the mixed XAML and markup forms render the same.

### 9. Findings and what is left

| # | Finding | Next |
|---|---|---|
| P4-1 | `[Computed]` and `[ReactsTo]` are not generated (the State generator's `ComputedProperties` is always empty); neither are method `[Debounce]`, `[Throttle]`, `[Cooldown]`, `[Poll]`, `[Busy]`, `[Queue]`, `[Gate]`, `[RequiresAll]`, `[ErrorBucket]`: declared attributes only | a YFex.State decision: build or remove them; property `[Debounce]` then covers `[Computed]` / `[ReactsTo]` too |
| P4-2 | `DebounceState.NextToken` resets its source with `TryReset()` when it was not cancelled, which returns a fresh token **without cancelling** the delay already waiting, so it may not debounce (`StateComponent` in Blazor uses it). Not verified by a test; the new code uses a version counter | verify in YFex.State, fix in the owner |
| P4-3 | `YFormSection` placing a **group** by key (not a child model) is not supported; groups come only through `YFormRest` or a generated form | `YFormSection Group="Contact"` if a screen needs it |
| P4-4 | `FieldOverride.Preset` waits for ⚑FM14 | — |
| P4-5 | A mixed form in XAML must use `DataContext` + `x:DataType` (Avalonia resolves only `DataContext` against the parent scope) | documented on `YForm` and in the gallery sample |
| P4-6 | FM-P3 findings P3-2 (catalog labels in messages), P3-3 (`YComboBox`/`YSwitch` without validation display) and P3-4 (server violations at form level) are still open | P3-3, P3-4 done in FM-P3 part 2 ([08](08-fm-p3-part2-summaries.md)); P3-2 is ⚑FM61 |

## 2026-11-19 · FM-P3 · built

- Built: FM-P3 part 2: `YValidation` on any control, combo and switch messages, section and form summaries, error
  counts on closed sections, server results at form level
- Decisions: user decided ⚑FM50, ⚑FM33; ⚑FM60 (`YDetails`) moved to part 2
- Next: committed with YFex.UI bbb21aa (2026-11-24 entry)

> Status: **built 2026-11-19, uncommitted.** Asked by the user 2026-11-19 ("Yes, start it"). That answer approved the
> scope: ⚑FM50 (summaries) and ⚑FM33 (validation/08's control half lives in YFex.UI). `YDetails` moved to part 2
> (⚑FM60). Builds on part 1 ([06](06-fm-p3-validation-and-layout.md)) and FM-P4 ([07](07-fm-p4-authoring.md)).

### 1. What was built

| Piece | Where (YFex.UI, `src/Avalonia/YFex.Avalonia`) | What |
|---|---|---|
| `ValidationTracker` (internal) | `Attached/ValidationTracker.cs` | follows one field of a source for one control. It reads status, the first visible message (from `INotifyDataErrorInfo`, formatted by the source), the worst visible severity and constraints. It refreshes on `ViolationsChanged` / `ErrorsChanged` / `ConstraintsChanged` on the UI thread, and does Touch. `YTextInput` and `YValidation` share it (one way to read validation) |
| `YValidation` attached behavior (⚑FM33, validation/08 §2) | `Attached/YValidation.cs` | `Field` (path), `Source` (inherited: a form or panel sets it once; unset uses `DataContext`) and `IsEnabled`.<br>Outputs: `Status`, `Message`, `HasError`, `HasWarning`, `IsRequired`; pseudo-classes `:invalid`, `:warning`, `:validating`, `:required`.<br>Accessibility: the message is the help text and the peer reports required.<br>Touch when keyboard focus leaves the control, an item is picked (`SelectionChanged`) or a toggle flips. Works on **any** control |
| `YTextInput` on the tracker | `Controls/Inputs/YTextInput.cs` | its own subscription code is replaced by the tracker. It also reads `YValidation.Field` / `Source` and publishes the same outputs and pseudo-classes, so a form can ask any editor the same way |
| `YComboBox` (P3-3) | `Controls/Inputs/YComboBox.*` | `HelperText`, `DisplayHelperText` (visible message, else helper text) and `DisplayDescription` ("Kind *" when required). The helper line is docked under the field; the danger or warning border comes from `:invalid` / `:warning` |
| `YSwitch` (P3-3) | `Controls/Buttons/YSwitch.*` | message line under the switch and a danger or warning track border |
| Generated editors | `Controls/Forms/AvaloniaEditorFactory.cs` | toggle, choice and registered non-text inputs now validate through `YValidation` (text inputs as before) |
| `FieldSlot` content | `YForm` builder | the view's own control gets `YValidation.Field` and `Source` unless it names its field itself. It is a field entry, so `FocusFirstInvalid` and the summaries reach it (focus goes to the first focusable control inside) |
| `YValidationSummary` (⚑FM50) | `Controls/Forms/YValidationSummary.cs`, theme in `YForm.axaml` | header plus one line per problem: `ValidationSummaryItem(Field, Message, Severity, Activate)` reads "Field: message", and clicking a line runs `Activate` and raises `ItemInvoked`. Hidden while empty. `:error` / `:warning` tint, live region (assertive) so screen readers announce it |
| Summaries in `YForm` | `Controls/Forms/YForm.cs` | `ShowSummaries` (default true; only models with validation) and `FormSummary`.<br>Each section ends with a summary of its own fields plus one line per inner section.<br>The form ends with one for: form-level problems (empty path; server results without a field) first, then its own fields, then "N problems in Section" per section (click opens it and focuses its first error).<br>Refreshed after violation changes and when a section is built (once per burst, background priority). Sections not built yet are counted from the model |
| Error count on sections | `YFormSection.ErrorCount`, `:haserrors`, `PART_ErrorCount` | a danger badge with the count beside the header while the section is closed |
| Summary texts | resources `YFormSummaryOne/Many/InOne/InMany` (`{0}` count, `{1}` section) | English defaults in `YForm.axaml`; apps translate by defining the same keys |

Not built (left on purpose):
- the "why?" link with `YRuleBreakdown` (validation/08 §6): it is useful only once a screen uses Rules decisions, so it moves to part 2 or later;
- constraint projection beyond required and max length (`IConstraintTarget`, min/max/step on value inputs, `IOptionsTarget`);
- automatic `YValidation.Field` from fluent `.Bind()`;
- error dots on tabs (no form tabs yet; ⚑FM49).

### 2. Checks

- `FormsSummaryTests` (7):
  - combo and switch show their field's error;
  - any control through `YValidation`, including Touch on leaving and opting out;
  - a slot's own control is validated and focused;
  - section and form summaries, the error count on a closed section, clicking lines;
  - server results at form level, with a form-level problem first (**P3-4 done**);
  - headers from app resources;
  - `ShowSummaries=False`.
- Stress (`FormsAndPickersStressTests`), with `YValidationSummary` and a validated `YForm` added: no errors.
  - Fixed: a stacked helper line let a huge font measure the combo to infinity (now docked), and a long summary header did not wrap.
  - Accepted warnings: a 1,000-character header grows taller than its box; the first key presses are slow while the code warms up; `FontWeight = -1` throws in Avalonia; the intermittent "not collected" on `YComboBox` was already known (04).
- Suite: Avalonia 432/433 (the known `GeometryEditorTests.Renderer_FallsBackWhenThemeBrushesAreTransparent`).
- AOT spike: new section 6 (`SpikeValidated`: a combo with a rule, summaries, error count, clicking a line), **ALL PASS on Native AOT**. It shows only the known warnings: ChartSeriesBinder IL2075 and DataGrid IL2104/IL3053. This also adds validation coverage the spike lacked (**P3-5 done**).
- Gallery: the Forms "Validation" example has a required kind combo and a **Server answer** button (a form-level problem plus one on E-mail, through an app message layer `GalleryMessages`). Shots in `YFex.UI/artifacts/shots/fm-p3b` (after Save and after the server answer, light and dark).

### 3. Findings

| # | Finding | Next |
|---|---|---|
| P3b-1 | **P3-2 still open: messages name the field by its key, not the form's label.** `ErrorItem.Message` (YFex.State) takes the field name from `ValidationMessages.Catalog` by `{Type}.{Path}`, while the form takes labels from `YForm.Labels` / `DefaultLabels` by the same key. One app catalog for both fixes it for app-wide labels; a per-form `Labels` cannot reach the messages without a change across core, State and UI | ⚑FM61 (asked of the user) |
| P3b-2 | A summary line repeats the field ("Name: Name é obrigatório") because the built-in messages start with the field name | decide with ⚑FM61 (e.g. a short form of the message for summaries) |
| P3b-3 | In the gallery, messages follow the machine's UI culture (pt-BR) while the summary headers use the English defaults; an app sets both | app setup, documented on `YForm` |
| P3b-4 | `FormLevel` pairs violations with `GetErrors(null)` messages by position (YFex.State lists form-level items first) | fine for YFex.State models; a dedicated "visible items of a path" on `IValidationSource` would remove the assumption |
| P3b-5 | A summary line names a field by its label only; two fields with the same label in different sections read alike | the line could carry the section; wait for a real screen |

## 2026-11-19 · FM-P3 · committed

- Built: FM-P3 part 1: validation wiring, required mark, focus first invalid; the form layout reworked (06)
- Commits: YFex.UI 4feeef7

> Status: **built and committed 2026-11-19** (YFex.UI `4feeef7`). Asked by the user 2026-11-19: start FM-P3 with the decisions left for later
> (⚑FM50 summaries, ⚑FM19 `YDetails` masks, ⚑FM33 placement stay pending), and improve the visual distribution of fields
> (holes between fields, structure, responsiveness), following web form conventions.

### 3. FM-P3 part 1: validation wiring

| Piece | Where | What |
|---|---|---|
| Wiring | `AvaloniaEditorFactory.Validated` | every text-based generated editor (text, numbers, parsed and registered value inputs, dates) gets `ValidationSource` = the model when it is an `IValidationSource` (a validated YFex.State view model) and `ValidationPath` = the field; a child model validates its own fields. The input already reads constraints (max length, required), visible messages (`INotifyDataErrorInfo`), status and calls `Touch` on blur |
| Required mark | `YTextInput.DisplayDescription`, `:required` | required fields read "Name *" (the template binds `DisplayDescription`); the accessible name stays the label, the peer reports IsRequiredForForm. Applies to every `YTextInput`, generated or not |
| Focus first invalid | `YForm.FocusFirstInvalid()` | after `ValidateAll()` (or server results), focuses the first field in form order with an invalid draft or an Invalid status; opens collapsed sections and builds a section waiting to be shown when it holds the error |
| Server violations | existing `ApplyServer<TContract>(…)` on validated view models | lands on the same fields through `ViolationsChanged`; **not covered by a Forms test yet** |
| Gallery | Forms page "Validation" | validated model + Save (`ValidateAll` then `FocusFirstInvalid`), code sample `Forms.Validation` |

Not built (waiting on decisions): summaries per section/form and error dots on collapsed sections (⚑FM50), `YDetails` with
`[Sensitive]` masks (⚑FM19). Not wired: `YComboBox` and `YSwitch` (no helper line or error state of their own yet).

### 4. Checks

- `FormsAndPickersTests`: layout tests rewritten for the new rules (row fill, small rows, Large shrinking, even gaps, any-track start, narrow screens fill the width).
- `FormsValidationTests` (5): constraints and required mark, messages after `ValidateAll`, focus first invalid, opening and building the section with the error, all valid → false.
- Suite: Avalonia 412/413 (the known `GeometryEditorTests.Renderer_FallsBackWhenThemeBrushesAreTransparent`), generator 18/18.

### 5. Findings and what is left

| # | Finding | Next |
|---|---|---|
| P3-1 | Grown fields no longer line up across rows (Code ends at track 2, Kind at 6): the price of rows without holes | acceptable; designers keep alignment by choosing sizes that add up |
| P3-2 | Validation messages use the field key ("Name é obrigatório"), not the catalog label | ⚑FM61 ([08](08-fm-p3-part2-summaries.md) P3b-1) |
| P3-3 | `YComboBox`/`YSwitch` have no validation display | **done in part 2** ([08](08-fm-p3-part2-summaries.md)) |
| P3-4 | Server violations through `ApplyServer` not tested at form level; collection paths (`Contacts[2].Phone`) wait for FM-P6 | **form level done in part 2** (bag `ApplyServer`; the `[ValidatesAs]` path mapping is Validation's own test); collections FM-P6 |
| P3-5 | AOT spike still covers FM-P0 features only (P2-3) | **done**: sections 5 (FM-P4) and 6 (validation, part 2) |

## 2026-11-19 · FM-P2 · committed

- Built: full generator: conventions, `[Field]`, `[FieldGroup]`, child models (optional build-when-shown), modes,
  editor-per-type registry, labels by key, condition analyzers; gallery Forms examples with their source
- Commits: YFex.UI 5b9c0ec
- Decisions: followed ⚑FM3, ⚑FM8, ⚑FM21, ⚑FM11, ⚑FM12, ⚑FM5, ⚑FM47; user deferred ⚑FM53, ⚑FM7

> Status: **built and committed 2026-11-19** (YFex.UI `5b9c0ec`). Decisions used: ⚑FM3, FM8, FM21 (agreed), FM11, FM12 (decided 2026-11-19), FM5 and
> FM47 (no `[InputHints]`; each value type's own input, registered per type). Deferred by the user: ⚑FM53, ⚑FM7 / `YForm.Label`.

### 1. What was built

| Area | Where | What |
|---|---|---|
| Attributes | `YFex.UI.Forms/FormAttributes.cs` | `[Field]` gains `Group`, `VisibleIn`, `EditableIn` (`FormModes`), `VisibleWhen`, `ReadOnlyWhen`; new `[FieldGroup(key)]` (`Columns`, `Collapsible`, `StartsCollapsed`, `BuildWhenShown`); the conventions are documented on `[Form]` |
| Shapes | `FieldShape.cs`, `FormShape.cs`, `FormEnums.cs` | `FormModes`; fields carry `Group`, modes, `VisibleWhen`/`EditableWhen` delegates and `DependsOn`; `ChildField<TModel, TChild>` (a section with the child's shape); `FieldGroupShape` with `Is{Group}Visible`; `IEditorFactory.Child` |
| Generator | `YFex.UI.Forms.Generator` | child models (a property whose type has `[Form]`), groups, modes, conditions from `Is{Field}Visible` / `Can{Field}Edit` / `VisibleWhen` / `ReadOnlyWhen` (joined with `&&`), **what each condition reads** (identifiers of model properties in its body; unknown → re-checked on any change); condition members are not fields (a settable bool named by a condition stays a field) |
| Analyzers (⚑FM11) | same | YFFORM004 `Is{X}Visible`/`Can{X}Edit` with no field or section X; YFFORM005 `VisibleWhen`/`ReadOnlyWhen` naming a missing or non-bool member; YFFORM006 `[Field]`/`[FieldGroup]` outside a `[Form]` model; YFFORM007 `[FieldGroup]` key matching no section; YFFORM008 a child of the model's own type |
| Avalonia | `Controls/Forms` | `YForm.Mode`, `YForm.Labels` (inherited) + static `DefaultLabels` (catalog keys `{Model}.{Field}`, `{Model}.{Group}`; debug message per missing key); groups → one `YFormSection` placed at the first field; child models → sections that follow a replaced child; `ConditionWatch` re-applies only the dependent fields; `YFormSection.IsBuilt` + build when first shown (⚑FM12 option); `YFormEditors` registry (`Register<T>`, `RegisterValue<T>`; core types built in: e-mail, phone, money, mass, length, quantity, temperature) |
| Gallery | Forms page | examples in `GalleryCodeExample` with their code (`CodeSamples/Forms.*.md`): generated, modes and conditions, sections, catalog labels, placed by hand (sizes, sections), fluent markup; plus widths and stress |

### 2. Checks

- Generator tests `YFex.UI.SourceGenerator.Tests/FormGeneratorTests` (8): emitted code (groups, modes, child, conditions and what they read; condition members are not fields) and YFFORM004–008.
- Behaviour tests `YFex.Avalonia.Tests/FormsShapesTests` (9): modes, conventions follow their reads, `ReadOnlyWhen`, group placement and columns, child section and a replaced child, build when shown, registered inputs, catalog labels with fallback, detach stops listening.
- Suite: Avalonia 403/404 (the known `GeometryEditorTests.Renderer_FallsBackWhenThemeBrushesAreTransparent`), generator tests 18/18.
- FormsSpike: Native AOT publish, ALL PASS; only the existing `ChartSeriesBinder` and DataGrid trim warnings. The spike model does not use groups or conditions yet (see P2-3).
- Look: GalleryShots *Forms*, `artifacts/shots/fm-p2` (light, dark, tall).

### 3. Findings and what is left

| # | Finding | Next |
|---|---|---|
| P2-1 | Dependency reading is syntactic (identifiers that name model properties); a condition calling a helper method that reads other properties is re-checked only on those it names directly | acceptable; `[Field(DependsOn)]` only if a real case needs it |
| P2-2 | Two child models that contain each other (A → B → A) are not diagnosed (only a child of the model's own type, YFFORM008) | diagnose cycles if one appears |
| P2-3 | The AOT spike checks the FM-P0 features only | add groups, a child model and a condition to the spike model |
| P2-4 | `Labels` missing-key detection compares with `MessageCatalog.Humanize` (a key whose real label equals the humanized name is reported once as missing) | a `TryFieldName` on `IMessageCatalog` would make it exact (core change, ⚑ when needed) |
| P2-5 | `FieldPreset` (⚑FM14), `ConfigureForm` block, profiles (⚑FM34) not built | later phases |

## 2026-11-19 · FM-P1 · committed

- Built: FM-P0 spike and FM-P1 layout, pickers (YDatePicker, YCalendar, YComboBox), forms markup
- Commits: YFex.UI e124b7d
- Deviations: the phase logs said "uncommitted"; the commit was found in git while converting

## 2026-11-19 · FM-P0 · committed

- Built: FM-P0 spike and FM-P1 layout, pickers (YDatePicker, YCalendar, YComboBox), forms markup
- Commits: YFex.UI e124b7d
- Deviations: the phase logs said "uncommitted"; the commit was found in git while converting

## 2026-11-18 · FM-P1 · built

- Built: `YFormPanel` (unit flow + hysteresis), `YFormSection`, attached `YForm.Size/NewRow`, sizes and columns,
  gallery page "Forms"; plus `YDatePicker`, `YCalendar`, `YComboBox` from the UI plan (user, 2026-11-18)
- Tests: 22 tests + 5 stress runs; spike 30/30 on JIT and AOT; Forms page checked at 280 / 320 / 760 / page width,
  light and dark

> Part of the [forms design](README.md). Built in YFex.UI, **uncommitted**. The user asked to include the date picker
> and the other controls the forms need, taken from the Avalonia components plan (C7, C11, C13).

### 1. What was built

| Path (YFex.UI `src/Avalonia/YFex.Avalonia`) | Holds |
|---|---|
| `Controls/Forms/FormColumns.cs` | the arithmetic, framework-free: columns for a width with 40 px hysteresis (port of the old `FormSizeResolver`), units per size |
| `Controls/Forms/YFormPanel.cs` | the flow panel: 6 units per column, row by row, a field never straddles a column, `MaxColumns` (1–3, **inherited**), `ColumnSpacing` (`SpacingMedium`), `RowSpacing` (`SpacingSmall`), `ColumnMinWidth` (`YFormColumnMinWidth`), read-only `ActiveColumns`; width tokens only in one column |
| `Controls/Forms/YForm.cs` | `YForm : YFormPanel`: attached `YForm.Size` and `YForm.NewRow` (any control); `Source` builds the generated editors (FM-P0) and now gives each one its size (`[Field(Size)]`, else Small for numbers/dates/toggles, Medium otherwise) |
| `Controls/Forms/YFormSection.cs` + `YForm.axaml` | `YFormSection : HeaderedItemsControl`: header (plain text, or a ghost `YButton` with a turning chevron when `IsCollapsible`), hairline start border, its fields in a `YFormPanel`; Full by default; `IsExpanded`, `MaxColumns`; closed = fields not measured (no templates); ExpandCollapse automation peer. Width tokens `YFormFieldWidth{Tiny,Small,Medium,Large}`, `YFormColumnMinWidth` |
| `Controls/Dates/YCalendar.cs`, `YCalendarDay.cs`, `YCalendar.axaml` | plan C11, single selection (see the plan's status line) |
| `Controls/Dates/YDatePicker.cs` | plan C13, single date: typed (culture or digits) or picked from a `YFlyout` + `YCalendar` |
| `Controls/Inputs/YComboBox.cs(.axaml)` | plan C7, single selection, field look of the inputs, token items with a check |
| icons `Calendar`, `Checkmark` | added to `Icons.fluent.txt` + `IconKey`, regenerated |
| `Controls/Forms/AvaloniaEditorFactory.cs` | generated forms use `YDatePicker` for `DateOnly` and `YComboBox` for enums |
| gallery pages *Forms* and *Pickers* | generated form with a column switch, every size, sections, 320 / 760 px forms, 280 px stress; date picker states (value, range, invalid draft, read-only, disabled), two calendars, combo boxes (1,000 items, disabled), stress |

**Owner fix:** `YParsedInput.OnApplyTemplate` replaced a draft set before the template (a `Text` in XAML) with the empty value. It now keeps the draft when there is no value. This applies to every parsed input. Regression test: `Text_set_before_the_template_stays_as_a_draft`.

### 2. Checks

- **Tests** (`FormsAndPickersTests`, 17):
  - columns and hysteresis, units;
  - row-by-row placement and column alignment, no straddling, new row, one-column caps;
  - section full row, collapse through automation, closed section not built;
  - generated form uses the date picker and combo box (sizes, automation id, two-way enum);
  - calendar: culture week start, marks, keyboard across months, range;
  - date picker: culture text, digits, invalid draft, out of range, F4 → pick → text;
  - combo box keyboard and label;
  - the owner fix.
- **Stress** (`FormsAndPickersStressTests`, 5 runs, all themes, 0 errors). Accepted warnings:
  - **calendar:** keeps its natural size (≈ 260 × 285) in containers smaller than that;
  - **date picker:** the first F4 takes ~150 ms because it builds the flyout and calendar on demand, which keeps a form of 60 date fields cheap;
  - **inherited native-font warnings:** undefined `FontWeight`/`FontStretch`/`TextWrapping` values;
  - **leak checks:** an intermittent "not collected" on `YComboBox` and `YFormSection`. It was not reproducible in 10 isolated runs, so it is GC timing, as for `YDialog`/`YDockTabs`.
  - Two properties are skipped, with the reasons in the test: `FontSize = double.MaxValue` on the calendar (the same Avalonia measure overflow as `YDialog`), and `ItemsSource` on a section whose `Items` are filled (Avalonia forbids both).
- **Suite:** 388/389. The failure is the known `GeometryEditorTests.Renderer_FallsBackWhenThemeBrushesAreTransparent`.
- **Spike** (FM-P0 app): 30/30 on JIT and Native AOT. There are no new AOT warnings; only the existing `ChartSeriesBinder` and third-party DataGrid warnings remain. With the heavier date and combo editors, a 60-field form is still in the same range as the same inputs built by hand. The timings were noisy on this run (AOT warm layout 93–160 ms for both).
- **Look:** GalleryShots *Forms* and *Pickers*, light and dark, `artifacts/shots/fm-p1`. Popups cannot open headless, so the calendar flyout and the combo drop-down are covered by tests, not images. Hover states were not checked.

### 3. Findings and what is left

| # | Finding | Next |
|---|---|---|
| P1 | Capping Medium/Large at their width token in a multi-column form left ragged right edges; caps now apply only in one column | design 04 §4.4 updated (⚑FM6) |
| P2 | `YForm.Label` (a label for a control without one) is not built: a panel cannot add a label without wrapping the child, which ⚑FM7 rejects | use `YHeaderControl` or the control's `Description`; decide with ⚑FM7 |
| P3 | `YComboBox` keeps the platform popup (gap against plan B8) | decisions.md "Known gaps" |
| P4 | Inputs still use YTextInput's legacy literals (radius 8, border 1.5, padding 10,7); `YComboBox` uses tokens of the same values, so they match | plan C6 |
| P5 | Sections in generated forms (`[FieldGroup]`, child models) | FM-P2 |
| P6 | Fluent markup factories for `YForm`, `YFormSection`, `YDatePicker`, `YCalendar`, `YComboBox` | **done 2026-11-19**: `Helpers` factories (`YForm()`, `YFormPanel(…)`, `YFormSection(header)`, `YDatePicker()`, `YCalendar()`, `YComboBox()`), `Bind` overloads, `YFormExtensions` (`MaxColumns`, `FieldSize`, `NewRow`, `Collapsible`, `Fields`, `Range`, `Items`…); test `Markup_BuildsAFormWithPickersAndSections` |
| P7 | YFex.UI `AGENTS.md` layout table did not list `YFex.UI.Forms`, the generator and the spike | **done 2026-11-19** |

## 2026-11-18 · FM-P0 · built

- Built: generator for one model with five editor kinds (`Text`, `Parsed`, `Number`, `Choice`, `Date`) + bare `YForm`;
  AOT publish; build time of a 60-field form
- Decisions: followed ⚑FM1, ⚑FM2, ⚑FM8, ⚑FM9 (work as proposed)
- Tests: 30/30 checks on JIT and AOT, no Forms IL warning, the forms layer adds no measurable time

> Part of the [forms design](README.md). Phase FM-P0: generator for one model with the five editor kinds, a bare `YForm`,
> Native AOT publish, build time of a 60-field form. Built in YFex.UI, **uncommitted**.

### 1. What was built

| Path (YFex.UI) | Holds |
|---|---|
| `src/Core/YFex.UI.Forms` | framework-neutral: `[Form]`, `[Field(Order, Size, Hidden, NewRow)]`, `FieldSize`, `EditorKind`, `FormShape<TModel>`, field classes per editor family (`TextField`, `ToggleField`, `NumberField<,T>`, `ParsedField<,T>`, `ChoiceField<,T>`, `DateField`), `IEditorFactory<TControl>` visitor, `FormShapes` registry. `IsAotCompatible`, BCL only |
| `src/Core/YFex.UI.Forms.Generator` | netstandard2.0 incremental generator (`ForAttributeWithMetadataName`): `[Form]` class → static `Form` shape with typed `static m => m.X` accessors, module-initializer registration; YFFORM001 (bad model), YFFORM002 (type without editor, warning), YFFORM003 (`Form` name taken) |
| `src/Avalonia/YFex.Avalonia/Controls/Forms` | `YForm` (Panel: `Source`, `MaxColumns` 1–3, spacing tokens; spike column flow), `AvaloniaEditorFactory`, `FieldLink` (two-way link through the accessors, detached when the form leaves the tree) |
| `src/Avalonia/YFex.Avalonia.FormsSpike` | headless console: 30 checks, timings, `CompiledBinding.Create` probe; `PublishAot` |

Editors used: `YTextInput`, `YSwitch`, `YNumericInput<T>` and `YParsedInput<T>` (through internal sealed generic subclasses, both bases are abstract), `ComboBox` under a `YHeaderControl` for enums, `YParsedInput<DateOnly>` for dates.

### 2. Results

**Correctness: 30/30 checks pass on JIT and on Native AOT.** Covered:
- declaration order plus `[Field(Order)]`;
- hidden fields, and types without an editor left out with a warning;
- init-only → read-only;
- `Full` size;
- labels;
- path `Model.Property`;
- registration;
- links in both directions for each editor family;
- invalid drafts kept in the input;
- non-nullable numbers keep their value on empty input;
- three columns at 1280 px;
- handlers dropped on detach.

The State generator and the Forms generator work side by side on `[Observable] partial` properties (pitfall 4: confirmed).

**AOT publish: no IL warning from Forms, YForm or `CompiledBinding.Create`.** The three warnings left are not Forms:
- `ChartSeriesBinder.ResolveValuePath` (IL2075, reflection on a value path);
- `Avalonia.Controls.DataGrid` (third party, IL2104/IL3053).

**Timings: 60 fields (20 text, 20 numbers, 10 e-mail/phone, 5 enums, 5 dates), 1280 px, 3 columns, Skia headless, ms. Each case runs in its own process; warm = median of 40 runs, with a GC before each.**

| Runtime | Case | Build | Layout cold | Layout warm | Render cold | Render warm |
|---|---|---|---|---|---|---|
| JIT | `YForm` from the shape | ~1 | 145–205 | 64–101 | 27–29 | 16–28 |
| JIT | the same 60 inputs by hand (Grid, no bindings) | 6 | 154–160 | 93–97 | 32–34 | 21–24 |
| AOT | `YForm` from the shape | 0.4 | 53–64 | 61–82 | 22–26 | 15–16 |
| AOT | by hand | 0.3 | 55–61 | 61–70 | 21–26 | 14–16 |

Reading:
- **The forms layer costs nothing measurable.** Building the editors from the shape takes under 1 ms. The rest is the same with or without forms, within run-to-run noise: it is the inputs' own template and layout work, roughly 1 ms per input on AOT and 2.5–3.5 ms on a cold JIT.
- **Pitfall 8 is real for JIT apps.** A cold 60-input screen takes about 175–230 ms to its first frame, close to the R9 budget. Collapsed sections and tabs built on first open (FM-P1/FM-P2) stay necessary. A faster input template would help every screen, not only forms; that belongs to the input controls (StressKit timings).

### 3. Decisions the spike settles or informs

| ⚑ | Spike result |
|---|---|
| FM1 placement | works as proposed: core `YFex.UI.Forms` + generator in YFex.UI, controls in YFex.Avalonia; YFex.Avalonia stays free of State/Mvvm |
| FM2 mechanism | generator → static shape: works, no reflection, AOT-clean |
| FM8 editor choice | visitor dispatch works: `YParsedInput<EmailAddress>` and `YNumericInput<decimal>` are created with T known at compile time; no `MakeGenericType` |
| FM9 binding | generated accessors + `FieldLink` work on JIT and AOT. **`CompiledBinding.Create<TIn,TOut>(expr)` also works on AOT with no warning** (both directions). Recommendation stays with generated accessors (no expression trees, no `DataContext` needed, one link type per field family); `CompiledBinding.Create` is a valid tool for hand-written code-behind |

### 4. Findings for later phases

| # | Finding | Where it goes |
|---|---|---|
| S1 | **Native AOT apps using `YFexTheme` crashed at startup** ("No precompiled XAML found"): the theme loads `_index.axaml` and density dictionaries by URI, and trimming removed Avalonia's compiled loader. **Fixed in the owner**: `YFexTheme.Include` keeps `CompiledAvaloniaXaml.!XamlLoader` with `[DynamicDependency]` | YFex.UI, done (uncommitted) |
| S2 | Generator diagnostics ignore `#pragma warning disable`; only `NoWarn`/`.editorconfig` silence YFFORM002 | FM-P2: move the per-property checks to a `DiagnosticAnalyzer` so pragmas work |
| S3 | No Y date input and no Y choice (combo) control; the spike used a parsed `DateOnly` text input and a plain `ComboBox` | **done in FM-P1**: `YDatePicker`, `YCalendar`, `YComboBox` ([04](04-fm-p1-layout.md)) |
| S4 | `YParsedInput<T>` and `YNumericInput<T>` are abstract, so Forms adds internal sealed generic subclasses | decide in FM-P1: make the bases concrete in their owner, or keep the internal subclasses |
| S5 | Model authoring traps with YFex.State: a property named `IsActive` hides `StateObject.IsActive`; partial properties cannot have initializers; a non-nullable `string` set in the constructor gives CS8618 on the generated backing field | document in the Forms authoring guide; CS8618 is a State generator issue to raise there |
| S6 | Every `[Form]` shape is created at module load (delegates for all fields) | FM-P2: register a factory and build the shape on first use if startup time shows it |
| S7 | Pre-existing AOT warning in YFex.Avalonia: `ChartSeriesBinder.ResolveValuePath` uses `GetProperty(string)` | YFex.UI charts, outside Forms |

### 5. How to run

```bash
dotnet run -c Release --project src/Avalonia/YFex.Avalonia.FormsSpike
dotnet run -c Release --project src/Avalonia/YFex.Avalonia.FormsSpike -- --case form
dotnet publish -c Release -r win-x64 src/Avalonia/YFex.Avalonia.FormsSpike
```
