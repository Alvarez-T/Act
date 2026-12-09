---
name: yfex-csharp
description: How YFex uses current C# and .NET features — unions vs closed hierarchies vs enums, custom non-boxing unions, extension members, generic-math value objects, collection-expression arguments, memory-safety rules, and the .NET library APIs worth using. Use when writing, reviewing or modernizing C# in any C:\Dev\YFex repository, or when choosing how to model a result, state family or value object.
---

# Current C# and .NET in YFex

You already know the syntax of these features. This file covers only YFex's choices and the traps found while compiling them. Project-kind rules are in `YFex/docs/agent/rules/`.

## Modelling a closed set

| Situation | Use |
|---|---|
| Related cases in one assembly (states, results, commands of one family) | `closed` record hierarchy. JSON: `[JsonPolymorphic(InferClosedTypePolymorphism = true)]` on the base. |
| Cases are unrelated existing types, cold path, always built with a case (results with record cases) | C# `union` declaration (`partial` when a generator adds members). JSON: built in since .NET 11 (below). |
| Value-type cases, a hot path, or a `default` that must be a real case | **generated union**: `readonly partial struct X : IUnionCases<A, B>` or `: IUnionCasesWithDefault<D, A, B>` (below) |
| Numeric codes or flags | `enum` (closed enums are not in the language yet) |

Switch exhaustively, with no discard arm, so a new case breaks the build. On a union whose `default` has no case, also write the `null =>` arm (below).

### Generated unions: how to tell them apart and how to write them

Decided 2026-12-04 ([unions design](../../../internal/unions/README.md), ⚑UN1): a generator in the YFex repo writes non-boxing unions
from a one-line declaration.
Built (UN-P1): reference the generator as an analyzer, `<ProjectReference Include="$(YFexRoot)YFex.Unions.Generator\YFex.Unions.Generator.csproj"
OutputItemType="Analyzer" ReferenceOutputAssembly="false" />`; core already does. Never hand-write a new `[Union]` struct.

| | C# union (the language feature) | Generated union (YFex) |
|---|---|---|
| You write | `public partial union Pet(Cat, Dog);` | `public readonly partial struct Pet : IUnionCases<Cat, Dog>;` |
| Keyword | `union` | `struct` + a marker interface from core |
| Storage | one `object` field: value-type cases box | one field per case and a tag: no boxing |
| `default` | no case (`Value` null) | `IUnionCases<…>`: no case; `IUnionCasesWithDefault<D, …>`: the case `D` |
| Missing "no case" arm | silent; throws at run time | `IUnionCases`: YFex analyzer error YFU0001; with a default: CS8509 names `D` |
| JSON | automatic (System.Text.Json) | automatic, plus the classifier the generator adds (below) |

Rules:
- Declare it `readonly partial struct`, with no instance fields of your own: the generator owns the storage, the
  constructors, `[Union]`, `Value`, `HasValue`, `TryGetValue`, equality and `ToString`. Static members, methods and XML docs
  are yours.
- Never put a marker on a `union` declaration, never add `[Union]` or `IUnion` yourself to a generated union, and never
  hand-write a new `[Union]` struct once the generator exists (existing ones move when they are touched).
- Pick the default on purpose: `IUnionCasesWithDefault<D, …>` when `default` means something (`NoFilter`, `Pristine`);
  `IUnionCases<…>` when `default` means "not set" and must be handled or refused (results, verdicts, fail-closed).
- Each case is its own type; name the union after what it holds (`SellerFilter`, `Verdict`), never `AOrB`.
- Libraries add their own marker on top: filters' `IFilterUnion<A, B>` is `IUnionCasesWithDefault<NoFilter, A, B>`,
  and `YFex.Filters.Generator` adds the filter members to the same declaration. A library marker that needs its own
  JSON classifier names it with core's `[UnionJsonClassifier(typeof(C))]` on the interface (`[JsonUnion]` cannot go on
  an interface); the union generator then adds `[JsonUnion]` and uses the classifier in `GeneratedUnions`. Library
  generators write no `[JsonUnion]` (unions ⚑UN14, ⚑UN16; misuse is YFU0007).
- Cases of the same JSON kind (two object cases, a date string and a word like `"today"`): give each case type
  `[UnionCaseJson(Keys = …, Words = …, SharedKeys = …, Bare = …)]` and the union generator writes the classifier from
  them, with no reflection; two cases that read the same key, word or bare kind are YFU0008 (unions ⚑UN19, 01 §6.1).
  The classifier is the union's nested `JsonShapeClassifier`, public but hidden from IntelliSense when the union is
  public, so an app's source-generated JSON context can list a library's union (⚑UN20).
  Declare the names once in a `[UnionJsonNames]` static partial class (`[UnionJsonName("this")] public static partial
  JsonEncodedText This { get; }`) and use its `JsonEncodedText` and generated `Keys` constants in the converter and the
  attribute, never literals (filters' `FilterJsonNames`).

Traps:
- `closed` is not transitive. Mark intermediate bases `closed` too. It implies `abstract` and can't be combined with `sealed`, `static` or `abstract`.
- A union declaration boxes value-type cases. Never read `Value` of a custom union on a hot path.
- `default` of a union has a null `Value`. The compiler asks for a `null =>` arm (CS8655) only when `Value` may be null: the union is nullable (`U?`) or a case type is (`union U(A?, B)`). With non-nullable cases a switch without `null =>` compiles silently and throws `SwitchExpressionException` on the default value (docs; checked, .NET 11.0.100). Nullable analysis does not help: a union is a struct, so an unset union property gets no CS8618 and `U u = default;` no warning, even with every analyzer on (checked). Write the `null =>` arm anyway; the docs prefer it to `_`/`var`, which would also swallow new cases.
- To make the default a real case instead, only a custom union can: a case type for it (one-parameter constructor, `TryGetValue`, tag 0), `HasValue => true`, and `Value` returning that case at default, because `HasValue`/`TryGetValue` must agree with `Value`. A switch missing that arm gets CS8509 (checked).
- A `union` declaration generates only the case constructors and `Value`: no `HasValue`/`TryGetValue`, so every match reads the boxed `Value` (checked by reflection).
- A `union` declaration may be `partial`, generic and have a body: methods, conversion operators, constructors chaining to `this(...)` (checked). Not allowed: instance fields (CS9373), auto-properties, field-like events, public one-parameter constructors. So a generator cannot give a `union` declaration non-boxing storage, and a parameterless constructor `: this(new NoCase())` makes `new U()` a case but `default` (unset properties, arrays, `default(U)`) stays empty (checked).
- Cases come only from public one-parameter constructors (or a provider's `Create` methods): a pattern on a type with only a `TryGetValue` gives CS8121. A user-defined implicit conversion is not a case, wins over the union conversion, and union conversions never chain with user-defined ones (`Money` → range → union does not compile).
- Union member providers (nested `IUnionMembers`) are documented; the April 2026 preview did not implement them. Compile one before relying on it.
- A provider-based custom union still needs `[Union]` on the type, otherwise CS8121.
- In a union switch, `var x` and `_` capture the union itself, not the case.
- Patterns on a `[Union]` type apply to its case `Value`: `if (result is { } e)` binds `object`. Use `HasValue` or `TryGetValue(out Case c)` instead of property patterns.
- `UnionAttribute` and `IUnion` ship in the BCL (`System.Runtime.CompilerServices`). Delete local polyfills of them.
- A `union` declaration is a struct, so `object o = u` boxes the union: `o is Case`, `o.GetType()` and FluentAssertions `BeOfType<Case>()` fail. Test `u` itself with `is`/`switch`, or test `u.Value`.
- On a nullable union, `n.Value` is the union, not the case. Use `n.GetValueOrDefault().Value`, or `n is Case c`.
- There is no `as` on a union (CS0039). Use `u is Case c` or `u.Value as Case`.
- `var r = cond ? caseA : caseB` has no type (CS0173). Give it the union as target type (`Result r = cond ? …`) or split into `if`s.

JSON of unions (System.Text.Json 11.0, checked 2026-12-04; nothing of it in .NET 10):
- Every `IUnion` type is a union contract (`JsonTypeInfoKind.Union`) with no attribute: `union` declarations and hand-written `[Union]` structs alike. `[JsonUnion]` is only needed to set `TypeClassifier`.
- Writing: the active case, untagged (`{"Name":"Tom","Lives":9}`, `5`, `"x"`); a union with no case writes `null`, and `null` reads back as no case.
- Reading: the built-in `JsonUnionTypeStructuralClassifier` picks the case by JSON value kind (number, string, object, array…). Two cases of the same kind (two record cases are both objects) fail with `JsonException` at run time and warning SYSLIB1227 in a source-generated context. Then give `[JsonUnion(TypeClassifier = typeof(MyFactory))]`: a `JsonTypeClassifierFactory` returning a `JsonTypeClassifier` delegate (`ref Utf8JsonReader` → case `Type`, reading a copy of the reader).
- Works in a `JsonSerializerContext`. The contract passes cases as `(Type, object)`, so value-type cases box during serialization. AOT not checked.
- Source generators never see each other's output (they run side by side over the code you wrote). So the JSON source
  generator sees a generated union as a plain object: in a `JsonSerializerContext` it writes `{}` with no warning
  (checked). Reflection JSON, the compiler (`switch`, CS8509) and analyzers do see it. Combine the generated
  `GeneratedUnions` resolver first, `JsonTypeInfoResolver.Combine(GeneratedUnions.Default, AppJson.Default)`, and list
  the case types in the context (unions ⚑UN9). A hand-written union needs neither.
- Reading and writing rules for generated unions (otherwise as above). The generator adds only `[JsonUnion(TypeClassifier = …)]`:
  - `IUnionCases<…>` whose cases differ in JSON kind (number, string, object…): nothing; the built-in classifier reads them.
  - cases of the same JSON kind (two records are both objects): a classifier is required; the generator warns at the
    declaration, as SYSLIB1227 does only in source-generated contexts.
  - `IUnionCasesWithDefault<D, …>`: the default case writes `null` (its own converter, as `NoFilter` has) and a core
    `DefaultCaseClassifier` reads `null` back as `D`. Without them `D` is written as `{}`, which does not read back.
  - YFU0005 also checks unions declared through a library marker that names no classifier.
  - A property never set reads back as `default`; `JsonIgnoreCondition.WhenWritingDefault` leaves it out when writing.
- How it is built: one generic `JsonUnionConverter<T>` does all the JSON work from a metadata object (`JsonUnionInfoValues<T>`: case list, a constructor `(Type, object) → T`, a deconstructor `T → (Type, object)`, the classifier). The JSON source generator emits only that metadata; without it `DefaultJsonTypeInfoResolver` builds the same by reflection, reading cases through `TryGetValue` when the union has it. To change how a union's JSON reads, plug a classifier; don't write a converter.

Minimal non-boxing union (the shape the generator writes; for reading existing hand-written ones):

```csharp
[Union]
public readonly struct ParseOutcome
{
    readonly int _value; readonly ParseError? _error; readonly byte _tag;
    public ParseOutcome(int value) { _value = value; _tag = 1; }
    public ParseOutcome(ParseError error) { _error = error; _tag = 2; }
    public object? Value => _tag switch { 1 => _value, 2 => _error, _ => null };   // never on hot paths
    public bool HasValue => _tag != 0;
    public bool TryGetValue(out int value) { value = _value; return _tag == 1; }
    public bool TryGetValue([NotNullWhen(true)] out ParseError? error) { error = _error; return _tag == 2; }
}
```

## Extension members

- Use them for properties, static members, operators and indexers on types you don't own, and to replace static helper classes.
- Behaviour of your own types belongs on the type.
- Constraints go on the block: `extension<T>(ReadOnlySpan<T> span) where T : IEquatable<T>`, not on its members (CS0080).
- An instance member always beats an extension. An extension indexer on `string` taking `int` is never called.

## Value objects and generic math

- Implement the operator interfaces (`IAdditionOperators<,,>`, `IComparisonOperators<,,>`, `IAdditiveIdentity<,>`…) and the span parse/format interfaces. Algorithms are then written once over `INumber<T>`-style constraints.
- User-defined compound assignment (`public void operator +=(T)`) and `++` avoid copies on mutable or large structs in hot loops.
- Numeric types to know: `Complex<T>`, `Decimal32` / `Decimal64` / `Decimal128`, `BFloat16`, `Half`, `INumberBase<T>.TryParsePartial`, `Random.NextInteger<T>`.

## Small features: when they pay off

- **`field`:** validation or normalization in an accessor without a declared backing field.
- **`a?.B = x`:** replaces `if (a is not null)` guards.
- **Partial constructors and events:** for source generators that emit the implementation.
- **`[with(capacity: n), ..items]` and `[with(comparer), ...]`:** preallocate, or pass a comparer, in collection expressions.
- **Labeled `break outer;` / `continue outer;`:** replaces flags or `goto` in nested loops.
- **Implicit span conversions:** APIs take `ReadOnlySpan<T>`, and arrays convert at the call site.
- **Non-virtual static interface members:** helpers on a contract.

## Compiler traps

- A `List<T>` overload beside a `T[]` or `ReadOnlySpan<T>` overload makes every `[a, b]` argument ambiguous (CS0121). Pair the array or span overload with `IReadOnlyList<T>`, detect `List<T>` inside it at run time, and give a list factory its own name (`FromList`).
- Target-typed `new(...)` as the argument of a `params T[]` parameter fails (CS8752). Write `new Claim(...)`, or pass `[new(...)]`.
- `async` methods cannot take `ReadOnlySpan<T>` or other ref-struct parameters (CS4012). Take `ReadOnlyMemory<T>`, or do the span work in a sync helper before the first `await`.
- Inside a `YFex.*` namespace, `System.X` resolves to `YFex.System.X` once any `YFex.System.*` namespace is referenced (CS0234). Put `using System.X;` at the top of the file and write `global::System.X` in bodies.

## Memory-safety rules

- Opt in per project: `<Features>$(Features);updated-memory-safety-rules</Features>`.
- What changes:
  - `&`, `fixed`, `stackalloc` to a pointer, and `sizeof` no longer need `unsafe`
  - dereference, `->`, pointer indexing and function-pointer calls still do
  - `unsafe` on a member means callers must be in an unsafe context
  - `unsafe(expr)` is a new expression form
- Infrastructure projects that use pointers should adopt it. Record the decision in the repository `AGENTS.md`.

## .NET library APIs worth reaching for

- **Text:** `Base64.EncodeToUtf8` / `DecodeFromUtf8` / `EncodeToChars`, `Utf8.IndexOfInvalidSubsequence`, `Utf16.IsValid`, `Rune` overloads on `string`, `StringBuilder.MoveChunks`.
- **Collections:** `EqualityComparer<T>.Create`, and `BitArray` span constructors plus `PopCount()`. `BitArray` is a heap class, so infrastructure hot paths use `ulong` masks or `BitOperations`.
- **I/O and compression:**
  - streams: `ReadOnlyMemoryStream`, `ReadOnlySequenceStream`
  - span-based encoders: `DeflateEncoder` / `ZLibEncoder` / `GZipEncoder` and their decoders
  - Zstandard: `ZstandardStream` / `ZstandardEncoder`
- **JSON:** `Utf8JsonWriter.Reset(...)` for writer reuse, `JsonSerializerOptions.GetTypeInfo<T>()`, and `SerializeAsyncEnumerable(..., topLevelValues: true)` for JSON Lines.
- **Process:** `Process.RunAsync`, `RunAndCaptureTextAsync`, `WaitForExitStatusAsync`, `ProcessStartInfo.KillOnParentExit` (Windows only).
- **Cryptography** (only inside YFex.Cryptography): `X25519DiffieHellman`, `Aes.EncryptKeyWrap` / `DecryptKeyWrap`.
- **Runtime async:** `<Features>runtime-async=on</Features>`. Benchmark before enabling it in a library.
