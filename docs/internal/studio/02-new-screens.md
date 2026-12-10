# 02 — New screens: end-user screen and logic composition (design proposal)

> Part of the [Studio design family](README.md). **Moved 2026-11-25** from `docs/internal/composer-design.md`
> (⚑C7); section numbers are unchanged, so older references such as "composer-design §8.5" point here. Decisions
> ⚑C1 onward are in [decisions.md](decisions.md). Shared pieces now have their own documents:
> catalog and flows [01](01-catalog-and-flows.md), changing existing pages [03](03-page-design-mode.md), event-triggered
> flows [04](04-reactions.md), copying a page and eject [05](05-copy-and-eject.md).
>
> Status: **proposal / evaluation — revision 2** (2026-09-30). Working name `YFex.Studio` (placeholder).
> Sibling docs: `../capabilities-design.md`, `../custom-logic-design.md`, `../authorization-design.md`,
> **`../validation/README.md`** (YFex.Validation + YFex.Rules, Phases 0–4 + 6B/C implemented).
> Rev 1 (2026-09-29) was written before YFex.Validation/YFex.Rules existed. Rev 2 re-bases Studio on them;
> see [07 §6.1](07-overview.md) for the delta.

---

The verdict, the revision 2 delta and the old decisions log of this document are [07 §6](07-overview.md).

---

## 1. Scope

### Goals
- End users build screens (forms, lists, master-detail, dashboards) and attach logic (behavior,
  input checks, action flows) **without code**, across Avalonia / Blazor / WPF / Uno.
- Use existing developer-authored commands/queries/jobs/events/rule sets as building blocks, with
  their contracts, constraints, permissions and descriptions.
- Add **new fields** (extension fields) to existing objects.
- Act as the **authoring UI for YFex.Rules** (decision tables, parameters, dynamic rules), which
  validation/13 lists as "Studio authoring UI: later".
- Reuse Authorization, Tenancy, Capabilities, CQRS, Messaging, Jobs, State, NavigatR, Validation,
  Rules, Localization.
- Zero domain knowledge. AI-ready from day one.

### Non-goals
- No general-purpose scripting for end users. Expressions are total (Rules.Dynamic semantics:
  ÷0/overflow → null, size limits).
- No pixel/absolute layout. Layout is semantic.
- No end-user-defined new commands/aggregates. No end-user schema migrations (extension store).
- **No business enforcement inside screens** (principle 4). It goes to YFex.Rules.

### Hard constraints (adopted from validation/README so the ecosystem stays uniform)
AOT + trimming clean; no reflection/`Expression.Compile`/`dynamic`; `[Union]` tagged structs; spans
and own types, **no LINQ in library code**; `unsafe` only where it measurably pays; no new
third-party dependencies beyond what YFex already brings (MemoryPack via YFex.Persistence is fine;
Roslyn only in the server-side Tier-2 project); generators `netstandard2.0` with the pinned Roslyn
version; runtime `net11.0`, `LangVersion preview`.

---

## 2. Core model: Catalog vs Composition

```
 DEV TIME (compile)                         RUNTIME (data)
 ──────────────────────────                 ───────────────────────────────────────────────────
 IValidatable<T> shapes + constraints ┐
 ISituation<T> schemas, rule sets      │
 [Composable] access/invokers          ├─► CATALOG ──(filtered by auth/tenant)──► DESIGNER / AI
 ICapabilityProfile (+ParametersSchema)│    (frozen, stable keys)                    │ ScreenEdit ops
 FunctionCatalog ([RuleFunctions])     │         ▲                                   ▼
 IRawValue<T> types, widgets, [Job]  ──┘         │                    SCREEN DEFINITION (IR, versioned)
                                                 │ resolve                           │ compile
                                                 └───────────────────────────────────┤
                                                                                     ▼
                                                                           SCREEN PLAN (frozen)
                                                                   Tier 1 interpreter │ Tier 2 DLL (opt.)
                                                                                     ▼
                                    RuntimeScreen : StateObject, IValidationSource ──► Renderer adapter
                                         │ dispatch (CQRS stages 1–4 on server)        (Avalonia/Blazor/…)
                                         └─ live Decisions (YFex.Rules) ─► constraints/approvals/explanations
```

- **Catalog**: the allowed vocabulary, generated and frozen. It now also lists **rule sets** (open
  groups, `CatalogJson`), **function catalogs** and **validatable contracts**.
- **Definition (IR)**: what the user authored. Plain data, scoped, versioned, immutable once
  enacted.
- **Plan**: the definition bound against the current catalog. Names are resolved to ids,
  expressions are bound and compiled (`YFex.Expressions`), slots are assigned, and the dependency
  graph is built.

---

## 3. Execution strategy — options and tradeoffs

| Option | Perf (steady) | Startup | Platforms | Complexity | Security |
|---|---|---|---|---|---|
| **A. Interpreter over compiled plan** (postfix programs over `RawValue`, slot store) | ★★★★ — measured in Rules.Dynamic: false condition ≈ 0.4 µs, complex rule ≈ 6–10 µs | ★★★★★ ≈ 60 µs/expression compile, cached per version | **All** incl. NativeAOT/iOS/WASM-AOT | Medium (engine exists) | ★★★★★ |
| B. Client-side Roslyn → DLL | ★★★★★ | ★ 1–4 s | JIT only | High | ★★ |
| **C. Server-side Roslyn → signed DLL** (real YFex generators via `CSharpGeneratorDriver`) | ★★★★★ | ★★★★ | JIT desktop / server / WASM-interp; not NativeAOT/iOS | High | ★★★ |
| D. Expression trees / DynamicMethod | ★★★★ | ★★★ | Violates hard constraints | — | — |
| **E. Developer "eject"** (emit C# into a dev repo) | ★★★★★ | n/a | All | Low once the emitter exists | ★★★★★ |

**Recommendation: A → E → (C only if benchmarks demand it).** Same reasoning as rev 1 (I/O-bound
screens, host-upgrade staleness, AOT, code-loading risk), now backed by measurements. A form with
100 formulas recomputing a few dependents per keystroke costs single-digit microseconds. If one hot
spot appears (large grids × computed columns), the first lever is a faster evaluator *inside the
shared expression core*, for example closure-compiled typed delegates from the bound tree. That
helps Rules too, before any DLL tier is needed.

---

## 4. Solution architecture

```
YFex.Expressions/                 (NEW, extracted — §8.2)
  YFex.Expressions                    Expr AST + JSON codec, DynType, binder over a schema object, FunctionCatalog,
                                      built-ins, postfix compiler/program over IFieldReader, ExprText, text parser (new)
  YFex.Expressions.Generator          [ExprFunctions]/[ExprFunction] (today's [RuleFunctions] generator, moved)

YFex.Studio/                        studio.slnx
├── src/
│   ├── YFex.Studio.Public          IR records ([Union] node sets), ScreenEdit, keys, DisplayHints, diagnostics codes.
│   │                                 → YFex core, YFex.Validation (Violation/RuleCode/FieldConstraints), YFex.Expressions (Expr)
│   │                                 (no Studio generator: record access = YFex.Validation [Readable]/[Buildable] (C3);
│   │                                  dispatch-by-key invokers = YFex.Cqrs.SourceGenerator)
│   ├── YFex.Studio.Catalog         Frozen catalog over Capabilities + JsonSchemas + IReadableRecord + rule sets +
│   │                                 FunctionCatalog + widgets + jobs. Palette queries (auth/tenant filtered).
│   ├── YFex.Studio.Runtime         Plan compiler, ScreenState (RawValue slots), dependency graph, behavior evaluation,
│   │                                 input checks → ViolationWriter, flows, data sources, live decisions,
│   │                                 RuntimeScreen : StateObject, IValidationSource; NavigatR ComposedScreenRoute.
│   ├── YFex.Studio.Designer        Headless designer VMs (State + History undo). Also hosts the Rules authoring panels
│   │                                 (decision tables, parameters, dynamic rules) over Rules.Admin commands.
│   ├── YFex.Studio.Store           The screen revision kind for YFex.Revisions (validate = plan compile, canonical IR
│   │                                 JSON, ScreenDiff, preview) + scoped resolution. Until P3: a file store with the
│   │                                 same contract shapes (09 §3).
│   ├── YFex.Studio.Extensions      Extension fields: ExtensionBag, IExtensionStore, CQRS behavior.
│   ├── YFex.Studio.Rendering       WidgetKind, IWidgetFactory, ISlotBinding contracts (UI-free).
│   ├── YFex.Studio.Avalonia        Renderer + designer views over YFex.Avalonia (+ its IValidationSource projection).
│   ├── YFex.Studio.Blazor / .Wpf / .Uno
│   ├── YFex.Studio.Ai              (P4) MCP tools / AIFunctions over catalog + schemas + check/preview.
│   └── YFex.Studio.Compiler        (P5) Plan → C# emitter; eject; server Roslyn build + signing.
```

Layering:

```
L0    YFex core (RawValue, RawType, IRawValue, FieldPath, OptionSet, Limits, StableHash64, Localization)
L0.5  YFex.Validation (+ IBuildableRecord, [Buildable])    YFex.Expressions (→ core, Validation for Violation diagnostics)
L1    YFex.Rules (no Expressions dependency)    YFex.State    YFex.Studio.Public    YFex.Revisions (→ core, Validation, Authorization.Public)
L1.5  YFex.Rules.Dynamic (→ Rules, Expressions, Persistence)    YFex.Revisions.Data (SQL over YFex.Data)
L2    YFex.Cqrs    YFex.Studio.Catalog (→ Capabilities, Cqrs, Rules, Authorization.Public, Tenancy)
L3    YFex.Revisions.Sync (device cache + incremental sync)    YFex.Studio.Runtime / Store / Extensions    YFex.Rules.Admin (→ Revisions)
L4    YFex.Studio.Designer (→ State.History, Rules.Admin contracts)
L5    Renderers, Studio.Ai, Studio.Compiler
```

---

## 5. The IR (screen definition)

The JSON Forms / Dynamics separation is unchanged: *data shape* ≠ *layout* ≠ *behavior*.

```csharp
public sealed record ScreenDefinition(
    ScreenKey Key, DefinitionVersion Version, IrSchemaVersion Schema,
    ScopeIdentity Scope,              // YFex.Tenancy (ambient audience), see 09 §2 on tiers
    ScreenTemplate Template,          // Form | List | MasterDetail | Dashboard | Wizard
    DataShape Data,                   // fields: Bound(catalog member) | Extension | Transient
    LayoutNode Layout,                // Section, Columns, Tabs, Stack, Widget(fieldId, kind), Grid(collection)
    BehaviorSet Behavior,             // per field: VisibleWhen, ReadOnlyWhen, Default, Computed  (Expr)
    InputCheckSet Checks,             // extra input checks: RequiredWhen, Min/Max/Options exprs, Check(expr, code)
    ActionSet Actions,                // flows over catalog items (§8.5)
    DataSourceSet Sources,            // queries + arg bindings + refresh triggers
    RuleBindingSet Rules,             // rule sets this screen evaluates live (§8.6) — references, never copies
    Audience Audience,                // required permission(s), scope visibility
    ImmutableDictionary<string, ImmutableDictionary<string, string>> Texts);  // key → culture → text (dynamic message layer)
```

- **Expressions are `YFex.Expressions.Expr`** and are stored in the same JSON format Rules.Dynamic
  specs use (`RuleSpecJson` expression part, canonical key order). One dialect for screens and
  rules, one AI schema.
- **Texts** follow the Rules.Dynamic precedent (`RuleSpec.Messages`): stored per culture with the
  definition and exposed as an `IMessageSource` in the **dynamic** layer of the message catalog.
  Labels, help, and input-check messages all resolve through `IMessageCatalog`. Violations carry
  codes, never text (D6).
- Stable keys everywhere. `NodeId : int` per node. Enacted revisions are immutable.

### 5.1 Edit operations

```csharp
[Union] public readonly struct ScreenEdit : IUnion
// AddField | RemoveField | SetDisplayHint | InsertNode | MoveNode | RemoveNode | SetBehavior | SetCheck
// | BindAction | SetFlowStep | BindDataSource | BindRuleSet | SetAudience | SetText
// (each case a distinct record type; TryGetValue overloads per case — validation/README hard constraint #2)
```

`ScreenEditor.Apply(definition, ReadOnlySpan<ScreenEdit>) → (definition', ViolationList)`. The
diagnostics are ordinary **`Violation`s with `FieldPath`s into the IR** (e.g.
`Behavior[3].VisibleWhen`). That's the same shape as Rules.Dynamic's enact-time checks
(`then[0].decrease.percent`), so the designer, the AI and the CLI show errors uniformly.

---

## 6. Type system — reuse core

### 6.1 Field type = `RawType` + `FieldConstraints` + `DisplayHints`

```csharp
public readonly record struct FieldType(
    RawType Type,                 // core: stable key + storage kind + id (Money.RawType, RawType.Int32, app types…)
    FieldConstraints Constraints, // YFex.Validation: required, lengths, min/max/step (RawValue), OptionSet, format code
    DisplayHints Display);        // Studio-only, UI: widget hint, mask, placeholder, decimals shown, multiline…
```

- **Semantic value types** (Money, Percentual, Quantity, Mass, Length, Cpf, Cnpj, Email, Sku…) are
  `IRawValue<TSelf>` types (D35). Studio knows them only by `RawType`. The library stays
  domain-free, and any app type a dev adds shows up in the designer automatically (formatter via
  `RawType`, storage via `RawType.Storage`).
- **Amounts** (`IAmount<TSelf>`, D36) get amount arithmetic in expressions for free (same type
  rules as Rules.Dynamic: amount ± same amount, amount × number, amount ÷ amount = ratio).
- **Enums** use `EnumCode`, with `EnumOption(Value, Code, Name)` for pickers (as in
  `SituationFieldInfo`).
- **Bound fields inherit constraints** from the contract (`IValidatable<T>.TryGetConstraints`). The
  user can *tighten* them (screen check) but never loosen them (principle 4; enforced at bind: a
  screen `Max` above the contract `Max` produces diagnostic `studio.check.looser`).

### 6.2 Values at runtime

`RawValue` is the single currency: slots, expression stack, constraints, violation args, extension
bag, AI tool I/O. Typed access is non-boxing through `TryGet<T>`/`As<T>()` (any `IRawValue` or
primitive). Rev 1's `Value` union is **dropped**.

### 6.3 Unions

All Studio unions (IR nodes, `ScreenEdit`, flow steps, outcomes) use the **`[Union]` tagged
struct** pattern with distinct case types. Native `union` is not used (ecosystem rule; it boxes, and
consistency beats the cold-path exception rev 1 allowed). Existing `ActionGate` (native, in
Capabilities) is consumed as-is.

---

## 7. The Catalog

### 7.1 Sources

| Catalog item | Comes from | Status |
|---|---|---|
| Objects/models + their fields | `IValidatable<T>.Shape` (`TypeShape`/`MemberShape`: RawType, enum members, nested, element) + **Studio field access** (§7.2) | shape ✅, access ➕ |
| Commands / queries | CQRS + capability profile `.Composable()`; parameters + **`ParametersSchema`** from Capabilities (built from the shape, no reflection) | schema ✅, opt-in flag ➕ |
| Field constraints | `IValidatable<T>.TryGetConstraints(path)`, `JsonSchemas.TryGetShape` | ✅ |
| **Rule sets** | `RuleSetDefinition<TS>`, `SituationSchema`, `DynamicRules.CatalogJson` (open groups, tiers, directive families, caps) | ✅ |
| **Functions** | `FunctionCatalog` (built-ins + app `[RuleFunctions]` + contracts) → shared with screen expressions after §8.2 | ✅ (moves) |
| Events / jobs / routes / dialogs | Messaging, YFex.Jobs, NavigatR, UI.Abstractions | ✅ |
| Value types | `RawType` registry (`RawType.Find(key)`) | ✅ |
| Widgets | Studio widget registry with capability descriptions | ➕ |

**Exposure is opt-in** (security boundary), as in rev 1.

### 7.2 Record access and invokers (C3)

The descriptive half exists (`TypeShape`, constraints, JSON Schema). What's missing is **reading a
member by id and constructing a record from values** without reflection. Studio needs it (slots →
command, query rows → grid cells), and so do the AI agent (JSON tool args → command; Capabilities
has `CanInvoke` but no `Invoke` today) and Rules live decisions (screen → situation). So it lives in
**YFex.Validation**, emitted by the same generator pass with the same `FieldIds`. A constraint for
member 2 can then never be applied to member 3.

Contract (YFex.Validation, next to `IValidatable<T>`):

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class RecordAccessAttribute : Attribute
{
    /// False = read-only access (query rows, results). Default true; the generator reports a diagnostic
    /// when the type has no accessible constructor / settable members for every member.
    public bool Construct { get; init; } = true;
}

public interface IBuildableRecord<TSelf> where TSelf : IBuildableRecord<TSelf>
{
    static abstract TypeShape Shape { get; }                             // same shape JsonSchemaWriter uses
    static abstract RawValue Read(in TSelf value, FieldId member);       // non-boxing (IRawValue → ToRaw())
    static abstract bool TryCreate<TSource>(ref TSource source, out TSelf value, ref ViolationWriter w)
        where TSource : struct, IMemberSource, allows ref struct;        // conversion failures → Violations, not exceptions
}

public interface IMemberSource
{
    bool TryGet(FieldId member, out RawValue value);
    bool TryEnterNested(FieldId member);  void ExitNested();                       // Address.City
    int  CountItems(FieldId member);      bool TryEnterItem(FieldId member, int i); // Lines[]
}
```

Usage:

```csharp
[Buildable]                            // read + construct
public partial record CreateOrder(CustomerId Customer, Money Total, string? Notes) : ICommand<OrderId>;

[Readable]      // read-only grid rows; no validation rules needed
public partial record OrderRow(OrderId Id, string Customer, Money Total, DateOnly Date);

// Studio: slots → command → contract validation → dispatch
var src = new SlotSource(state, plan.ArgMap);
if (CreateOrder.TryCreate(ref src, out var cmd, ref w) && CreateOrder.Validate(in cmd, ref w)) …

// AI agent: JSON args → command (Utf8JsonReader-based source, no STJ reflection)
var json = new JsonMemberSource(args);  CreateOrder.TryCreate(ref json, out var cmd, ref w);

// Grid cell
RawValue cell = OrderRow.Read(in rows[i], OrderRow.FieldIds.Total);
```

Generated body (sketch): `Read` is a `switch` on `FieldId` returning `ToRaw()`/`RawValue.From(...)`;
`TryCreate` reads each member with `TryFromRaw`, writes `Violation(FieldPath.Of("Total"), "convert")`
on failure, and calls the positional constructor or object initializer.

**Status (2026-11-26): built in YFex.Validation, uncommitted.** Deviations from the sketch above, current source wins:
- Read-only types implement **`IReadableRecord<T>`** (`Shape`, `Read`, `TryRead`); `IBuildableRecord<T> : IReadableRecord<T>` adds
  `TryCreate`. So `[Readable]` payloads have no `TryCreate` to call, and the Cqrs invoker table constrains
  on `IBuildableRecord<T>`, Reaction conditions on `IReadableRecord<T>`.
- Added **`TryRead(in T, ReadOnlySpan<char> path, out RawValue)`** for nested and indexed paths (`Customer.Code`, `Lines[2].Quantity`),
  which Reaction conditions need; `Read` by `FieldId` covers scalar members only (nested/collection → `None`).
- `IMemberSource` adds **`TryGetItem(member, i, out RawValue)`** for collections of scalars; `CountItems` returns -1 when absent;
  `ExitNested()` also closes an item scope.
- `[Readable]` / `[Buildable]` make the type validatable (empty rules), so `Validate`, `TryGetConstraints`, `FieldIds` and `Shape` are the
  same generated members; `Shape` is non-null on these types.
- Wrong-type values add `RuleCodes.Convert` (`"convert"`, arg = expected type key, built-in en/pt texts); a missing
  non-nullable reference adds `required`. Missing members keep constructor defaults and property initializers. Enums also
  accept their `[EnumCode]` text.
- A `ref struct` source passed with a writer from `ViolationWriter.Begin` must be declared `scoped var` (CS8350 otherwise).
- Diagnostics: YFV0040 (cannot be built), YFV0041 (member without raw form), YFV0042 (info, read-only member without raw form),
  YFV0043 (read-only nested type inside a buildable one).
- **Renamed 2026-11-26 (user):** `[RecordAccess]` → `[Buildable]`, `[RecordAccess(Construct = false)]` → `[Readable]`,
  `IRecordAccess<T>` → `IBuildableRecord<T>`, `IRecordReader<T>` → `IReadableRecord<T>`, helper `RecordAccess` → `Records`.
  No Construct flag: Buildable includes readable, and a type declared both ways is buildable.

**Pending decisions (2026-11-26, ecosystem-fit §1 check):**
- ⚑C42 Where `[Readable]` / `[Buildable]` are declared. (A) attribute only, as built; (B) also a Cqrs builder verb
  (`b.Command<T>().Buildable()`, `b.Event<T>().Readable()`) that the Validation generator reads like
  `.Validation(...)`; (C) implied by `.AvailableTo(UserBuilt | Ai)`; (D) attribute plus a Cqrs/Capabilities diagnostic when a
  message open to users or AI lacks it. `IBuildableRecord<T>` is a compile-time contract consumers constrain on, so B and C
  work only when the configuration and the partial type are in one project, like compiled fluent validation rules;
  query rows keep the attribute. `MessageFeatures` is runtime-only and cannot carry it. Chosen by the user 2026-11-26: B,
  generator side built (uncommitted): parameterless verbs named `Readable()` / `Buildable()` marked
  `[ReadableVerb(nameof(T))]` / `[BuildableVerb(nameof(T))]`; records nested in any readable or buildable type get the
  same access implicitly; YFV0044 when the type is not partial or not in the configuration's project. The YFex.Cqrs
  verbs are built too (uncommitted): `.Readable()` / `.Buildable()` on the command and query builders, `.Readable()` on
  `b.Event<T>()`.
- ⚑C43 YFex.Rules builds on it: the planned `ISituation.Build<TReader>(ref TReader)` (09 §8) uses `IMemberSource` /
  `IBuildableRecord<T>` instead of a second reader; optionally the generated `ISituation.Read` / `TryGetFieldId` delegate to
  `IReadableRecord<T>` (same meaning: read a field by id, non-boxing).
- ⚑C44 YFex.Expressions gets `RecordFieldReader<T> : IFieldReader` over `IReadableRecord<T>`, so Reaction conditions run as
  bound programs by field id instead of parsing paths per evaluation. Needs a reader-side item count and item read on
  `IReadableRecord<T>` (today only `TryRead(path)` reaches items).

**Dispatch by key** ("capability `sales.order.create` → `CommandAsync<CreateOrder, OrderId>`") is a
frozen invoker table emitted by **YFex.Cqrs.SourceGenerator**, which already knows every
command/result pair and emits the static call helpers:

```csharp
public interface IMessageInvoker   // generated per composable message, registered by key
{
    ValueTask<ActionOutcome> InvokeAsync<TSource>(IDispatcher d, ref TSource args, ExtensionBag ext, CancellationToken ct)
        where TSource : struct, IMemberSource;   // TryCreate → dispatch → server stages 1–4; Error carries Violations
}
```

Studio therefore has **no generator of its own** for access or dispatch.

**Status (2026-11-26): invoker table built in YFex.Cqrs, uncommitted.** Deviations from the sketch above, current source wins:
- Keyed by **message type** (`MessageInvokerTable.TryGet(Type)` / `TryGet<T>()`), as `CompiledMessagingRegistry` is: Cqrs sits below
  Capabilities and never names capability keys. The capability key → invoker mapping is a later step in YFex.Capabilities.Cqrs.
- `InvokeAsync<TSource>(IDispatcher, ref TSource, CancellationToken)` with `TSource : struct, IMemberSource, allows ref struct`; no
  `ExtensionBag` yet (it does not exist). The source is read from a `scoped` copy (CS8350 rule), so the caller's value is not advanced.
- Outcome is `MessageOutcome`, a `[Union]` of `Succeeded(RawValue Raw, object? Result, bool FromCache)`, `Queued` and Cqrs `Error`;
  `Kind` (`MessageOutcomeKind`) sorts it into the ⚑LB38 lanes `Ok`, `Invalid` (conversion violations or stage 1 / rules
  `ValidationProblem`), `Denied` (unauthenticated, forbidden, step-up, site presence), `NeedsApproval`, `Queued`, `Error`. `Raw` is set
  when the result type has a raw form (`RawValueConvert`; enums and nullable results read `None` for now).
- Opt-in is the Validation declaration itself: `[Buildable]` or the configuration verb `.Buildable()` (`[BuildableVerb]`, same
  project); buildable wins over `[Readable]` / `.Readable()`. Readable-only messages get none (info YFCQRS005), types the table cannot
  name warn (YFCQRS006: private, abstract, generic, file-local, both command and query). Commands and queries anywhere, not only in
  containers.
- The generator emits one `YFexMessageInvokers.All` per assembly in its `RootNamespace` (else the assembly name), overridable with the
  MSBuild property `YFexMessageInvokersClass`; YFCQRS007 when that namespace is also a type. The invokers are generic runtime classes
  (`MessageInvoker.Command<T, R>()`…), so the generated code is only the list. Register with `services.AddYFexMessageInvokers(...)`.
- Tests: `YFex.Cqrs.Tests` (build and dispatch through `CqrsDispatcher`, conversion and stage 1 `Invalid`, stage 2 `Denied`, scripted
  `Queued` / `NeedsApproval` / `Error`), generator tests in `YFex.Cqrs.SourceGenerator.Test`, AOT smoke `app/YFex.Cqrs.AotSmoke`.

### 7.3 Palette API

Same as rev 1 (`Search`, `TryGetShape`, `CanUse` → `ActionGate`, `FieldsOf`, `Scaffold`), plus:
- `ConstraintsOf(CatalogKey, FieldPath)` → `FieldConstraints` (static).
- `RuleSetsFor(CatalogKey command)` → rule sets enforced on that command (from the CQRS
  `.Enforce(...)` config), so the designer can show "this command is governed by *Sale discounts*".

**Scaffold-from-command** now produces a better form for free. Required markers, lengths, ranges and
option lists come straight from `FieldConstraints`, and pickers are pre-limited by the live decision.

---

## 8. Runtime

### 8.1 Slot store

```csharp
public sealed class ScreenState : IFieldReader            // IFieldReader = the expression engine's input (§8.2)
{
    private readonly RawValue[] _slots;                    // 32 B each; 200 fields ≈ 6.4 KB
    private readonly CollectionSlot[] _collections;        // grids/lines: row storage (RawValue rows or typed rows + IReadableRecord)
    private PropertyBitmap64[] _dirty;                     // reuse YFex.State bitmaps

    public RawValue Read(ushort id) => Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_slots), id); // ids validated at plan compile
    public void Write(ushort id, in RawValue v);           // equality check → no-op/no event when unchanged
}
```

Rev 1's typed SoA columns are dropped. `RawValue` is what the expression program, constraints and
violations consume, so storing it directly avoids conversions. Typed access is still non-boxing.

### 8.2 Expressions — extract `YFex.Expressions` from Rules.Dynamic

Rules.Dynamic already has everything a screen formula needs: arithmetic over amounts, comparisons,
`if`/`coalesce`, `in`/`between`/`isSet`, aggregates over lines (`sum/count/any/all/minOf/maxOf`),
function calls with generics and contracts, literal typing (`"Pix"` → enum, `500` → Money), totality
and size limits. Its main couplings to `ISituation<TS>` are these three (the full list of 10 is in
the Phase X plan below):

| Coupling | Today | Extracted |
|---|---|---|
| Schema for binding | `Binder<TS>` reads `TS.Schema` (a runtime `SituationSchema` object) | binder takes an **`ExprSchema` instance** (fields: id, name, `RawType`, enum options; named collections). `SituationSchema` adapts/derives from it. |
| Field reads | `DynProgram<TS>` calls `TS.Read/ReadLine/LineCount` | `Run<TReader>(ref TReader r) where TReader : struct, IFieldReader, allows ref struct`. The JIT specializes per reader, so there's no virtual call and **no perf loss for Rules** (`SituationReader<TS>` wraps `in TS`). |
| Specials | `$base`, `$effectiveDate`, `$lineIndex` | a pluggable `SpecialVar` table. Rules registers its three; Studio adds `$today`, `$user`, `$row`, `$isNew`. |

What stays in Rules.Dynamic: `RuleSpec`, `DirectiveSpec`, group policies, caps, tiers, the codec,
messages, Admin integration.

What's new in `YFex.Expressions` (benefits both):
- **Text syntax parser** (Excel-like: `If(Total > 1000, ReduceBy(Total, 5%), Total)`) ↔ `Expr`.
  `ExprText` already renders the reverse; validation/13 lists "end-user text syntax: later".
- **Named collections** (multiple grids per screen; `Sum(Items, Qty * Price)`). Today the engine has
  one lines field per situation.
- Function attributes renamed `[ExprFunctions]`/`[ExprFunction]`. The plan recommends a hard rename
  without an alias (⚑ XD2 in the Phase X plan; confirming it updates C1).

Rejected alternatives: (a) a second Studio-only language, since users and AI would face two
dialects; (b) Studio generating a fake `ISituation` per screen, which can't work because screens
are runtime schemas and `ISituation` is static-abstract.

**Detailed plan:** [`expressions/phase-x-extraction.md`](../expressions/phase-x-extraction.md), with the
exact coupling points found in the source (10, not 3: also enum typing, diagnostic codes, `Amounts`,
operator names, and the function generator), the public API, steps X.0–X.7, the performance guard,
and decisions XD1–XD7. Note: **YFex.Rules itself does not reference Expressions.** Only Rules.Dynamic
does, and the `SituationSchema` → `ExprSchema` adapter lives there.

### 8.3 The three kinds of logic

| Kind | Example | Lives in | Enforced where | Authoring |
|---|---|---|---|---|
| **Behavior** (UX) | visible/readonly when, defaults, computed display totals | Screen IR (`BehaviorSet`, `Expr`) | client only | screen designer |
| **Input checks** | contract constraints; *extra* screen checks ("Notes required when Total > 10k") | contract: `YFex.Validation` (static); screen extras: IR `InputCheckSet` → `Violation`s | contract: client **and** server (CQRS stage 1); screen extras: client, plus the server only if promoted (below) | designer |
| **Business rules** | discount caps, installment limits, approvals | **YFex.Rules** rule sets (code, tables, parameters, **dynamic rules** in open groups) | server (stages 3–4) + client preview via Decisions | designer's **Rules panel** → `RuleAdmin.EnactRule/EnactTable/EnactParameters` (C5) |

**Promote to rule.** When a screen check must also hold server-side, the designer offers to convert
it into a dynamic rule (`Deny`/`Warn` directive) in an open group of the command's rule set. That
group must opt in via `RuleGroup.Dynamic`. Same expression, now enforced, tiered, audited, and
simulatable.

### 8.4 Dependency graph, validation flow

- Behavior/checks declare reads → **CSR** DAG + topological order at plan compile (cycles =
  diagnostics). Recompute inside `BatchScope`.
- Per-field checks write into a `ViolationWriter`, and `RuntimeScreen` keeps them in the State
  **`ValidationBag`** (`Replace(path, source, owner, ref w)`). Display policy (touched/submitted),
  status, and debounce (`[Debounce]` semantics in State, D16) come for free.
- Submit: `IValidatable<TCmd>.Validate` on the constructed command (contract), screen checks, then
  dispatch. A server `Error` carrying violations goes through `ValidationBag.ApplyServer`, with paths
  mapped *command path → screen node* via a plan-generated `IPathMap` (same mechanism as
  `SituationPathMap` / `[MapsTo]`).

### 8.5 Action flows

The closed `[Union]` step set gains steps that Rules makes possible:

```
Validate → Confirm (auto when SideEffect = Irreversible) → Approval (auto when the live Decision has RequireApproval:
           collects an OverrideToken via the approval flow, validation/08; online HMAC or capped offline, D34)
         → Command(key, args ← slots) ─ Ok → Toast/Navigate │ Queued → "saved offline" │ Error → ApplyServer → show
```

Steps: `Validate | Confirm | Approval | Command | Query | SetField | Navigate | Dialog | Toast |
EnqueueJob | PublishEvent | Explain | Branch`. `Explain` opens the decision breakdown (`YRuleBreakdown`,
rules/03 and validation/08). Multi-command compensation is still delegated to Orchestration/Compensation.

### 8.6 Live decisions (new)

When the bound command is governed by a rule set (`.UseSituation<TS>().Enforce(set)`), the screen
evaluates the **same rule set client-side** as the user types:
- **Limits/options** → merged into the field's constraints (most restrictive, as
  `JsonSchemaWriter.Merge` does). The picker shows "max 6x" before the user hits submit
  (Principle B).
- **Adjustments** (increase/decrease, allocation) → read-only computed slots ("discount applied",
  "final total").
- **RequireApproval** → the flow inserts the `Approval` step. **Explanation/trace** → `Explain`.
- **Fingerprint** is sent with the command, so the server detects decision drift
  (`OnDecisionMismatch`).

Gap: building a `TS` situation from screen slots at runtime. VMs use the generated
`[SituationSource<TS>] BuildSituation()` (D31), but a runtime screen has no generated VM. Options:
(a) a new generated `static abstract TS Build<TReader>(ref TReader r)` on `ISituation<TS>` (clean,
recommended); (b) interim: write the canonical bytes with `SituationWriter` and call
`TS.Deserialize`. The format is stable and versioned, but it's a detour. A non-generic entry point is
also needed: `IRuleSetHost.Evaluate(ReadOnlySpan<byte> situation) → DecisionSummary` (the host
already simulates from situation bytes).

### 8.7 Data sources

Unchanged from rev 1. Rows are read through `IBuildableRecord<TRow>.Read`, and
`CacheableQueryResult` provenance becomes a badge.

---

## 9. (removed, see 09 §1)

Rendering — cross-framework: moved to [09 §1](09-new-screens-delivery.md).

## 10. (removed, see 09 §2)

Security — auth, tenancy, policies: moved to [09 §2](09-new-screens-delivery.md).

## 11. (removed, see 09 §3)

Persistence, revisions & distribution: moved to [09 §3](09-new-screens-delivery.md).

## 12. (removed, see 09 §4)

AI integration (P4): moved to [09 §4](09-new-screens-delivery.md).

## 13. (removed, see 09 §5)

Tier 2 — compiled screens (P5, benchmark-gated): moved to [09 §5](09-new-screens-delivery.md).

## 14. (removed, see 09 §6)

Library shortlist (updated): moved to [09 §6](09-new-screens-delivery.md).

## 15. (removed, see 09 §7)

Phased roadmap (re-sequenced): moved to [09 §7](09-new-screens-delivery.md).

## 16. (removed, see 09 §8)

Required changes in existing libraries (gap table, updated): moved to [09 §8](09-new-screens-delivery.md).

## 17. (removed, see 09 §9)

Risks & open questions: moved to [09 §9](09-new-screens-delivery.md).
