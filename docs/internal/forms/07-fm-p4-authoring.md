# 07 — Forms: authoring (FM-P4 design)

> Part of the [forms design](README.md). The three authoring styles and the user's three additions built in FM-P4;
> its decisions are ⚑FM54–FM59 in decisions.md, its build record is in the log.

## 1. What the source has today (read 2026-11-19)
| Piece | Today |
|---|---|
| `YForm.Rebuild` | with a `Source`, **clears the hand-placed children** and adds the shape's editors; without one, lays out what was placed |
| `YForm.Builder` | creates one editor per field (`IFieldShape.CreateEditor` → `AvaloniaEditorFactory`), a section per group / child model, `FieldEntry`/`SectionSlot` in form order (used by `FocusFirstInvalid`) |
| `YFormEditors` | one slot per value type (`Register<T>`, `RegisterValue<T>`), last call wins: a package and an app registering the same type overwrite each other by load order |
| `[Field(NewRow = true)]`, `YForm.NewRow` | start a new row **at** the field; the row before is closed and filled (`FormColumns.FillRow` grows its Medium+ fields) |
| `YTextInput.Field="{Binding Name}"` | `[AssignBinding]`: binds and reads the compiled path (`FieldPathOf`), so a typo is a build error — the pattern `YField` reuses |
| `FocusFirstInvalid()` | opens the sections **on the way to the first** invalid field only, and builds a `BuildWhenShown` section holding it |
| Inputs | push their value on every keystroke (`YParsedInput` sets `Value` when the draft parses) |
| YFex.State timing | `[ValidationOptions(Trigger = ValidateOn.Change/Commit/Submit, Show = ShowErrors.Immediately/AfterTouched/AfterSubmit)]` on the class, `[ValidateOn]` per property, `[Debounce(ms)]` on a property delays only its **async** rules. Default: rules run on every change, errors **show after the field lost focus once** (`AfterTouched`) — that is why the user sees validation only on blur |
| Fluent markup | `M.YForm().Bind(vm.Customer)`, `YFormPanel(…)`, `YFormSection(…).Fields(…)`, `.FieldSize()`, `.NewRow()`; no typed `Form(model, f => …)` builder |

## 2. Authoring pieces
### 2.1 `YField`, `YFormSection Field=…`, `YFormRest`

```xml
<y:YForm DataContext="{Binding Customer}" x:DataType="m:CustomerEditModel" MaxColumns="3">
    <y:YFormSection Header="{y:Text Customer.Contact}">
        <y:YField Field="{Binding Name}" Size="Large" />     <!-- the shape's editor, label, validation, conditions -->
        <y:YField Field="{Binding Document}" EndsRow="True" />
        <y:YField Field="{Binding Email}" />
    </y:YFormSection>
    <y:YFormSection Field="{Binding Address}" />            <!-- the child model's own section, automatic -->
    <y:YFormRest />                                          <!-- every field and section not placed above, in model order -->
</y:YForm>
```

- With a `Source` **and** authored children, the authored children are the layout: `YForm` keeps them and replaces each
  `YField` by the editor the shape makes (same factory, same `FieldEntry`, so `FocusFirstInvalid`, conditions and
  validation work as in a generated form). Plain controls in between stay as they are.
- `YField.Field` is an `[AssignBinding]` like `YTextInput.Field`: only its compiled path is read (never bound), so the
  form keeps linking through the generated accessors (no reflection). Paths are the model's own member names; a dotted
  path (`Address.City`) places one field of a child model.
- `YField` properties (`Size`, `NewRow`, `EndsRow`) override the shape's for this view (same level as `FieldOverride`).
- `YFormRest` expands to the generated items of everything not placed, in shape order, groups as sections. Without a
  `YFormRest`, unplaced fields are **not shown** and a debug message lists them (the design's eject warning, 12 §3).
- Placing a field twice, or a path the shape does not have (only possible with a reflection binding), throws when the
  form builds, naming the model and its fields.
- **Compiled-binding scope (checked in A1):** `{Binding Name}` must compile against the model type, not the page's
  view model. Measured in the gallery: with `x:DataType` on an element, its **own** bindings resolve against that type
  (`Source="{Binding Customer}"`, `Tag=…` fail with AVLN2000), **except `DataContext`**, which Avalonia resolves against
  the parent scope. So a mixed form is written `DataContext="{Binding Customer}" x:DataType="m:CustomerEditModel"`, and
  `YForm` uses its `DataContext` as the model when `Source` is not set and its children name fields (`YField`,
  `YFormRest`, `FieldOverride`, `FieldSlot`, `YFormSection Field`). `Source` stays for generated forms.

### 2.2 `FieldOverride` and `FieldSlot`

```xml
<y:YForm Source="{Binding Customer}">
    <y:FieldOverride For="Document" Size="Large" EndsRow="True" />
    <y:FieldSlot For="Address">
        <local:AddressWithMap />          <!-- replaces the field or section; still on the form grid (YForm.Size applies) -->
    </y:FieldSlot>
</y:YForm>
```

- Both are invisible markers: they hold settings, never take a place in the flow. They work in a fully generated form
  (no other children) and in a mixed one.
- `FieldOverride`: `Size`, `NewRow`, `EndsRow`, `IsVisible` (hide in this view), later `Preset` (⚑FM14).
- `FieldSlot`: its content takes the field's place (or the section's, for a group key or child model); the slot's
  content gets the field's `AutomationId` when it has none. A slot does not bind anything: its content binds itself.

### 2.3 C# markup

```csharp
M.Form(vm.Customer, f => f
        .Section("Customer.Contact", s => s
            .Field(c => c.Name).Large()
            .Field(c => c.Document).EndsRow()
            .Field(c => c.Email))
        .Section(c => c.Address)
        .Override(c => c.Phone, o => o.Size(FieldSize.Small))
        .Slot(c => c.Notes, new NotesEditor())
        .Rest())
    .MaxColumns(3);
```

`Form<TModel>` builds the same authored children as the XAML (`YField`, `YFormSection`, `YFormRest`, markers), so both
go through one code path. `Field(c => c.Name)` reads the member name from `[CallerArgumentExpression]` (as
`.Bind(vm.Name)` does), and the lambda's type makes a wrong name a build error.

### 2.4 Editors per app, and which override wins

```csharp
// package (module initializer of YFex.Entity.Avalonia): the type's own input — unchanged API
YFormEditors.Register<CpfCnpj>(() => new YCpfCnpjInput());
// app (startup): this app's choice for the type, wins over the package's whatever the load order
YFormEditors.Override<CpfCnpj>(() => new DocumentInput());
```

Narrowest first: **slot in this view → override in this view (`FieldOverride`, `YField` settings) → `[Field]` on the
model → the app's editor for the type (`Override`) → the package's editor for the type (`Register`) → the built-in
default.** Two slots per type in the generic static (app, package), so the order of registration no longer matters.

## 3. The user's three additions
### 3.1 Line break after a field (⚑FM57)

`NewRow` exists (break **before** a field). The request is the other side: the row ends **after** this field even when
the next one fits.

```csharp
[Field(Size = FieldSize.Medium, EndsRow = true)] [Observable] public partial string? Name { get; set; }
```
```xml
<YTextInput Description="Name" y:YForm.EndsRow="True" />      <!-- manual forms: new attached property -->
```

Question: what happens to the space left in that row? Today a row closed early is **filled** (its Medium and wider
fields grow to the right edge), which would make a Medium field that ends a row as wide as a Full one — the break would
look like a size change. Recommendation: **a row closed by an explicit break (`EndsRow` here, `NewRow` on the next field)
keeps its fields' sizes and leaves the rest empty**; only rows that end because the next field did not fit are filled.
Con: changes how `NewRow` looks today (rows before a `NewRow` stop growing), so existing screens using `NewRow` change.

### 3.2 Open collapsed sections that hold errors (⚑FM58)

Today only the sections on the way to the **first** invalid field open (`FocusFirstInvalid`). Proposal:

- `FocusFirstInvalid()` opens **every** collapsed section that holds an error (building `BuildWhenShown` ones), then
  focuses the first.
- New `YForm.ExpandInvalidSections` (default **true**): when the model's errors become visible (a failed save raises
  `ViolationsChanged("")`, a server result lands), the form opens collapsed sections that hold a visible error, without
  the view calling anything. A section the user closes again stays closed until errors change again.
- Sections hidden by a condition (`Is{Group}Visible` false) stay hidden: their fields should not be validated (model
  side).
- The error dot with a count on a closed section header stays with ⚑FM50 (deferred).

### 3.3 A delayed change, and showing validation while typing (⚑FM59 ✅ both)

Checked first (the user asked whether it already existed): rules already run on every change, errors show after blur by
default (`AfterTouched`), `Show = Immediately` shows them on every keystroke, and `[Debounce]` on a property delayed only
its async rules. Nothing delayed when errors show. The user chose both of these (timing belongs to YFex.State,
validation 07 D16):

```csharp
// (a) a general delay of what a change sets off (not only validation)
[Observable, Debounce(800)] public partial string? Search { get; set; }       // its checks run after 800 ms quiet
[Debounce]                                 // on the class: 500 ms for every [Observable]; [Debounce(0)] opts out
public partial class CustomerEditModel : MvvmStateObject { … }

// (b) rules live, only the messages wait
[ValidationOptions(Show = ShowErrors.AfterPause)]          // PauseMs default 700
public partial class SupplierEditModel : MvvmStateObject { … }
```

- (a) The value and its own `PropertyChanged` change at once; the property's checks (sync and async rules, invariants,
  When-dependents) run after the pause. Leaving the field (Touch) and `ValidateAll()` run a pending check at once.
  `[Computed]` and `[ReactsTo]` would follow the same pause, but the State generator does not generate them yet (07 §9 P4-1).
- (b) A field's new errors show once it stays unchanged for the pause (`PauseMs`, or the property's `[Debounce(ms)]`),
  when it is left, or after a save; errors already showing stay while they still apply (matched by rule code) and go at
  once when fixed. `HasErrors` (Save gates) stays live.
- Forms need nothing: inputs already listen to `ViolationsChanged`.
- Rejected: a delay in the control (every platform would repeat it, and the model could not choose it); a new attribute.

## 4. (removed, see decisions.md: ⚑FM54–FM59)

## 5. Steps
Each step builds; tests, gallery and AOT smoke at the end (A8).

| Step | Work |
|---|---|
| A1 | Check the compiled-binding scope (07 §2.1); `YField`, `YFormRest`, `YFormSection.Field`; `YForm` keeps authored children with a `Source` |
| A2 | `FieldOverride`, `FieldSlot` (generated and mixed forms) |
| A3 | `YFormEditors.Override<T>` + precedence |
| A4 | Markup `M.Form(model, f => …)` building the same children |
| A5 | `EndsRow` (attribute, generator, shape, attached property, panel) and the explicit-break rule (⚑FM57) |
| A6 | Open sections with errors (⚑FM58) |
| A7 | YFex.State `AfterPause` + Validation generator (⚑FM59) |
| A8 | Tests: the three styles give the same placements; overrides and precedence; slots; rest; EndsRow; sections open on errors; AfterPause (State tests, fake time). Gallery Forms examples with code (*Mixed*, *Overrides and slots*, *Markup*, *While typing*); AOT spike model gains groups, a child model and a condition (P2-3, P3-5) |

## 6. Ecosystem fit (this phase)
| Library | Outcome | ⚑ |
|---|---|---|
| YFex.State | **lacks a feature**: show-after-pause timing (07 §3.3) | FM59 |
| YFex.Validation | **lacks a feature** (generator emits the edit call) | FM59 |
| YFex.Localization (core) | used: section headers in XAML via `{y:Text}` | — |
| YFex.Automation | used: slots get the field's automation id | — |
| Others (Mvvm, NavigatR, Composer) | unchanged; Composer's future layout descriptors would produce the same authored children (⚑FM29) | — |

## 7. (removed, see log.md: FM-P4)

## 8. (removed, see log.md: FM-P4)

## 9. (removed, see log.md: FM-P4)
