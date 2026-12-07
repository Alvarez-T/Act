# 13 — Forms: the model side

> Part of the [forms design](README.md). The model side of the design: what a developer writes on a UI model.

## 1. Rules for annotations (⚑FM3, ⚑FM4)
1. **Annotations go on UI models (`CustomerEditModel`), never on the public contract (`Customer`).** The domain rule says contracts carry no extra behaviour attributes; UI models are one per screen shape and belong to the presentation project. This also keeps domain modules free of any UI reference.
2. **Most fields need no attribute.** Defaults come from three places, in this order:
   1. **the value type** (declared once on the type: `CpfCnpj` → medium width + document mask; `CustomerId` → tiny, read-only after create),
   2. **the declaration** (order, nullability, `get`-only, enum size, child model, list of child models),
   3. **one `[Field]` attribute** with named arguments, only where the default is wrong.
3. **Conditions are code, not strings.** `IsXVisible` / `CanEditX` properties (convention), `[Field(VisibleWhen = nameof(…))]`, or a static `ConfigureForm` block in the model; never `[VisibleWhen("Kind == 1")]`.

## 2. A realistic edit model
```csharp
// app/YFexFarma.Desktop.Presentation/Customers/CustomerEditModel.cs
[Form]                                                    // proposed: emits FormShape + registration
[ValidatesAs<Customer.Commands.CreateCommand>]            // exists: rules from the command, ToCreateCommand()
public partial class CustomerEditModel : StateObject      // exists: YFex.State
{
    [Observable] public partial CustomerId Id { get; set; }      // type hint: Tiny; hidden on Create, read-only after
    [Observable] public partial PersonKind Kind { get; set; }    // enum with ≤ 4 members → segmented choice
    [Observable] public partial PartyName Name { get; set; }     // type hint: Large
    [Observable] public partial CpfCnpj Document { get; set; }   // type hint: Medium + CPF/CNPJ mask
    [Observable] public partial EmailAddress? Email { get; set; }       // nullable → optional (unless Validation says Required)
    [Observable] public partial Telefone? Phone { get; set; }
    [Observable] public partial DateOnly? BirthDate { get; set; }

    [Observable] public partial AddressModel Address { get; set; }          // child model → its own section
    [Observable] public partial StateList<ContactModel> Contacts { get; set; } // list of child models → collection

    [Field(Size = FieldSize.Full, Preset = FieldPreset.Multiline)]
    [Observable] public partial string? Notes { get; set; }

    public bool IsBirthDateVisible => Kind == PersonKind.Person;  // convention: Is{Field}Visible (re-checked when Kind changes)
}

[Form]
public partial class AddressModel : StateObject
{
    [Field(Size = FieldSize.Small)] [Observable] public partial Cep Cep { get; set; }
    [Observable] public partial string Street { get; set; }
    [Field(Size = FieldSize.Tiny)] [Observable] public partial string Number { get; set; }
    [Observable] public partial string City { get; set; }
    [Field(Size = FieldSize.Tiny)] [Observable] public partial Uf Uf { get; set; }
}
```

Count: 9 fields, 1 `[Field]` on the customer, 3 on the address. Compare with today's Farma `CustomerModel`: all `string`, no validation, and the view repeats every field by hand twice (01 §1 of [02](02-crud-pattern.md)).

## 3. The one attribute (*proposed*)
```csharp
[AttributeUsage(AttributeTargets.Property)]
public sealed class FieldAttribute : Attribute
{
    public int Order { get; init; }                 // default: declaration order
    public FieldSize Size { get; init; }            // Auto = from the type
    public FieldPreset Preset { get; init; }        // Auto = from the type (13 §5)
    public string? Group { get; init; }             // section key; label from the catalog
    public FormModes EditableIn { get; init; }      // default Create | Edit; Id types: Create only or None
    public FormModes VisibleIn { get; init; }       // default all modes
    public string? VisibleWhen { get; init; }       // nameof(a bool member); 13 §6
    public string? ReadOnlyWhen { get; init; }      // nameof(a bool member); 13 §6
    public bool NewRow { get; init; }               // start a new row
    public bool Hidden { get; init; }               // keep in the model, never render
    public string? Profiles { get; init; }          // "quick", "full" (12 §4)
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class FieldGroupAttribute(string key) : Attribute     // optional: order and look of sections
{
    public int Columns { get; init; }                // overrides the form's MaxColumns inside this section
    public bool Collapsible { get; init; } = true;
    public bool StartsCollapsed { get; init; }
}
```

Eleven named arguments on one attribute, all optional, instead of ten attributes. Anything conditional goes to 13 §6.

## 4. Sizes (⚑FM6, built in FM-P1)
Six presets. A preset sets how much of the row the field takes (**span**, relative to the form's columns) and, in a one-column form only, a **maximum width** (a token), so an `Id` stays small on a wide screen. With two or three columns fields fill their span, so the columns line up (FM-P1 found that capped fields leave ragged right edges).

| `FieldSize` | Span (units; 6 per column) | Max width in one column | Default for |
|---|---|---|---|
| `Auto` | from the editor: Small for numbers, dates, toggles; Medium otherwise | — | — |
| `Tiny` | 2 (⅓ column) | `YFormFieldWidthTiny` (96) | `*Id`, `Uf`, house number |
| `Small` | 3 (½ column) | `YFormFieldWidthSmall` (176) | date, number, toggle, CEP, money |
| `Medium` | 6 (1 column) | `YFormFieldWidthMedium` (320) | text, CPF/CNPJ, e-mail, enum choice |
| `Large` | 12 (2 columns; shrinks to 6 to finish a row) | `YFormFieldWidthLarge` (560) | names, titles |
| `Full` | the whole row | none | notes, sections, collections |

The panel lays fields out row by row on a uniform grid (6 tracks per column, one gutter), wrapping like text. **Reworked 2026-11-19 ([06](06-fm-p3-validation-and-layout.md) 01 §2):** a field may start on any track, a row's empty tracks go to its Medium and wider fields (a row of small fields grows each up to a column), a Large field shrinks to one column to finish a row, and width caps apply only when one column is forced on a wide container. The old rule "a field never straddles two columns" left holes and was dropped. This is the old branch's `FormPanel` unit flow with named sizes. Tokens are control-scoped (`Controls/Forms/YForm.axaml`), with `YFormColumnMinWidth` (280) for the column count.

## 5. Visual presets (⚑FM14)
A closed set, each one a bundle of existing tokens and input properties, so nobody needs `FontSize`, `Monospace`, `Height`… attributes:

| `FieldPreset` | What it sets | Example |
|---|---|---|
| `Auto` | the type's default | — |
| `Standard` | the input as is | most fields |
| `Emphasis` | larger value text, `Large` control height | the order total, the patient name |
| `Code` | monospace value, no auto-correct | SKU, barcode, internal code |
| `Multiline` | multi-line, grows to 5 lines then scrolls; `Full` by default | notes |
| `Secret` | masked, reveal button | PIN, password |
| `Inline` | `Ghost` appearance, no border until hover | quick edits inside cards and grids |

Form-wide density stays a separate knob: `YForm.Density` → the inputs' existing `Size` (`SizeScale.Small/Medium/Large`, control heights 28/36/40).

## 6. Conditions: visible, enabled, read-only (⚑FM11)
All configuration lives **in the model itself** (user decision 2026-11-18: no separate configuration class). Four levels, cheapest first; use the first one that fits:

```csharp
public partial class CustomerEditModel : StateObject
{
    // 1. Modes (static): Create / Edit / View, from the type (Id types) or [Field(EditableIn = …, VisibleIn = …)].
    [Field(EditableIn = FormModes.Create)]
    [Observable] public partial CpfCnpj Document { get; set; }

    // 2. Conventions (dynamic, zero configuration). The generator finds Is{Field}Visible / Can{Field}Edit by name,
    //    reads the expression body to learn which properties it depends on (as Validation infers [Invariant] reads),
    //    and re-evaluates only when one of those changes.
    public bool IsBirthDateVisible => Kind == PersonKind.Person;
    public bool CanEditCreditLimit => !IsBlocked;

    // 3. Named condition, when the property name does not follow the convention or one condition serves several
    //    fields. nameof keeps it compile-checked: a renamed property is a build error, not a silent string.
    [Field(VisibleWhen = nameof(IsCompany), ReadOnlyWhen = nameof(IsBlocked))]
    [Observable] public partial string? StateRegistration { get; set; }
    public bool IsCompany => Kind == PersonKind.Company;

    // 4. Form block, for what attributes cannot say (groups, several fields at once, ordering across groups).
    //    A static method in the model, found by the generator by name and signature, run once when the shape is
    //    first used. Lambdas are typed, so a wrong member is a build error.
    static void ConfigureForm(FormBuilder<CustomerEditModel> form) => form
        .Field(m => m.CompanyName).VisibleWhen(m => m.Kind == PersonKind.Company)
        .Group("Address").StartsCollapsed().Columns(3)
        .Group("Fiscal").VisibleIn(FormModes.Edit);                 // not shown when creating
}
```

Rejected (⚑FM3): a separate `IFormConfiguration<T>` class per model (user, 2026-11-18): the configuration of a field would live far from the field. Also rejected: string expressions in attributes (`[VisibleWhen("Kind == 1")]`), which nothing checks at build time.

Business limits (max installments, allowed options, approval) are **not** conditions: they come from YFex.Rules decisions through `IValidationSource.ConstraintsChanged`, already designed in validation/08. Field-level permissions are a request to Authorization (⚑FM18).

## 7. What the generator emits (illustrative)
```csharp
partial class CustomerEditModel
{
    public static FormShape<CustomerEditModel> Form { get; } = new(
    [
        new FieldShape<CustomerEditModel, CustomerId>("Id", static m => m.Id, static (m, v) => m.Id = v)
            { Order = 0, Size = FieldSize.Tiny, Editor = EditorKind.Parsed, VisibleIn = FormModes.Edit, EditableIn = FormModes.None },
        new FieldShape<CustomerEditModel, PersonKind>("Kind", static m => m.Kind, static (m, v) => m.Kind = v)
            { Order = 1, Editor = EditorKind.Segmented, Options = PersonKindOptions.All },
        new FieldShape<CustomerEditModel, CpfCnpj>("Document", static m => m.Document, static (m, v) => m.Document = v)
            { Order = 3, Size = FieldSize.Medium, Editor = EditorKind.Parsed },
        new FieldShape<CustomerEditModel, DateOnly?>("BirthDate", static m => m.BirthDate, static (m, v) => m.BirthDate = v)
            { Order = 6, Editor = EditorKind.Date, IsVisible = static m => m.IsBirthDateVisible, DependsOn = ["Kind"] },
        new ChildShape<CustomerEditModel, AddressModel>("Address", static m => m.Address, AddressModel.Form) { Order = 7 },
        new ListShape<CustomerEditModel, ContactModel>("Contacts", static m => m.Contacts, ContactModel.Form) { Order = 8 },
        // …
    ]);

    [ModuleInitializer]
    internal static void __RegisterForm() => FormShapes.Register(Form);    // lets YForm find the shape from the bound object
}

// Each FieldShape<TModel, T> overrides one method; the generator picks the visitor method that matches T's interfaces,
// so the platform creates YParsedInput<CpfCnpj> with T known at compile time. No MakeGenericType, no Activator.
public override TControl CreateEditor<TControl>(IEditorFactory<TControl> editors) => editors.Parsed(this);
```

```csharp
public interface IEditorFactory<TControl>                                         // proposed, framework-neutral
{
    TControl Text(IFieldShape<string> field);
    TControl Toggle(IFieldShape<bool> field);
    TControl Date(IFieldShape<DateOnly> field);
    TControl Number<T>(IFieldShape<T> field) where T : struct, INumber<T>;
    TControl Parsed<T>(IFieldShape<T> field) where T : struct, ISpanParsable<T>, ISpanFormattable;
    TControl Choice<T>(IFieldShape<T> field) where T : struct, Enum;
    TControl Reference<T>(IFieldShape<T> field) where T : struct;                  // *Ref summaries of other records: text + "change" picker (⚑FM20)
    TControl Custom<T>(IFieldShape<T> field);                                      // app override or "no editor" placeholder
}
```

## 8. Type hints on value objects (⚑FM5)
> **Decided 2026-11-19 (user): no `[InputHints]`.** Every value type gets its own input (12 §14, ⚑FM47: `YCpfInput`, `YCnpjInput`, `YCpfCnpjInput`…), so the mask, keyboard and default width belong to that input, not to an attribute on the type. What replaces the hints:
>
> | Need | Comes from |
> |---|---|
> | which editor a `CpfCnpj` field gets | the package that owns the input registers it once, AOT-safe through a generic static: `FormEditors.Register<CpfCnpj>(field => new YCpfCnpjInput())` in a module initializer of `YFex.Entity.Avalonia`; core types are registered the same way by YFex.Avalonia (`Money` → `YMoneyInput`) |
> | default field width | the input: `YForm.SizeProperty.OverrideDefaultValue<YCpfCnpjInput>(FieldSize.Medium)`; `[Field(Size = …)]` on the model still wins |
> | input mask | the input; it may still derive it from the type's positional `[Sensitive]` mask (⚑FM48) |
> | a type with no input yet | `YParsedInput<T>` with the `[Sensitive]` mask if any, `Medium` width; creating the input is the fix (⚑FM47) |
>
> Cost: field width is no longer known to the generated shape at compile time (the form reads it from the editor at render time), and Uno/Blazor each need their own input per type (already true under ⚑FM47). The text below is the rejected proposal, kept for the record.

Domain value objects (`Cpf`, `CpfCnpj`, `Telefone`, `Cep`) live in domain projects; YFex.Avalonia can never reference them. So the type itself says how it is typed in, once, the same way `[Sensitive]` says how it is masked:

```csharp
// YFex.Domain/src/YFex.Entity.Public/CpfCnpj.cs  (attribute proposed in YFex core, no UI reference)
[InputHints(Size = FieldSize.Medium, Keyboard = InputKeyboard.Digits)]          // no Mask: taken from [Sensitive] below
[Sensitive(DataSensitivity.PersonalIdentifier, Mask = "***.###.###-**|##.###.###/####-##", MaskFormat = "F", Identifier = true)]
public readonly partial struct CpfCnpj : ISpanParsable<CpfCnpj>, ISpanFormattable, …
```

- **One mask string, two uses (⚑FM48).** A positional `[Sensitive]` mask already spells the layout of the value: `*` = a hidden character, `#` = a shown one, everything else a literal. Read with every `*` and `#` as a typed slot, `***.###.###-**` *is* the input mask `###.###.###-##` (the `#`-digit syntax `YInputMask` and `YPhoneInput` already use). So a type with a positional `[Sensitive]` mask needs no input mask at all; `[InputHints(Mask = …)]` is only for types that are not sensitive (`Cep`) or whose typed layout differs from the shown one. Placeholder masks (`{email}`, `{last:4}`, `{initials}`) are not positional and give no input mask.
- The two uses stay different: the input mask shapes typing; the privacy mask hides characters from someone who may not see them (details screen, read-only fields, logs).
- The app's Forms generator reads `[InputHints]` from the referenced type's metadata at build time and emits `InputHintsOf<CpfCnpj>.Value = new(…)` in a module initializer, so a hand-placed `YParsedInput<CpfCnpj>` reads the same hints with a generic static, no reflection.
- Core value objects get the same attribute (`Money` → `Small`, `EmailAddress` → `Medium`, `Quantity` → `Small`).
