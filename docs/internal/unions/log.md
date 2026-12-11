# Unions — Log

## 2026-12-10 · docs · decided

- Decisions: user decided ⚑UN21

## 2026-12-09 · ⚑UN20 · committed

- Built: `UnionModel.IsPublic` (public on every level, `Classifiers.IsVisibleEverywhere`); `UnionEmitter` writes the nested `JsonShapeClassifier` `public` for such a union, else `internal`, with `[EditorBrowsable(Never)]` either way; snapshot `ShapeClassifier` now public; test `Shape_classifier_is_public_only_when_the_union_is` (public, internal, public inside an internal class); 01 §6.1 and the yfex-csharp skill say so
- Commits: YFex 0f506bf
- Decisions: followed ⚑UN20; a public union nested in a non-public type keeps an `internal` classifier (no other assembly reaches it)
- Gotchas: in Debug, YFex.Tests fails four Filters `…allocates_nothing` tests, at HEAD before this change as well: Debug code is never optimized, so the boxing their comments mention stays; run the suite in Release
- Tests: YFex.Unions.Generator.Tests 84/84; YFex.Tests Release 1489/1489; YFex.Unions.AotSmoke publishes win-x64 0 warnings, `ok`; YFex.Filters.AotSmoke with filters' uncommitted FL-P2 step 8 (a source-generated context listing `DateFilter`, `InstantFilter`) publishes win-x64 0 warnings, `ok`; core `src/YFex` Release 0 warnings
- Not verified: Linux and macOS

## 2026-12-09 · docs · decided

- Decisions: user decided ⚑UN20

## 2026-12-08 · UN-P3 · built

- Built: core `Unions/UnionCaseJsonAttribute.cs` (`UnionCaseJsonAttribute`, `UnionJsonBare`, `UnionJsonNamesAttribute`, `UnionJsonNameAttribute`); generator `Shapes.cs` (reads the shapes, YFU0008 clashes), `Names.cs` (`[UnionJsonNames]` writer and checks), the nested `JsonShapeClassifier` in `UnionEmitter.cs`, the order in `UnionParser.Classify`; tests `JsonShapeTests.cs` with snapshots `ShapeClassifier`, `JsonNames`; used by filters FL-P2 step 1 (`FilterJsonNames`, filter unions)
- Commits: YFex c35fb12 (with filters FL-P2 step 1)
- Decisions: ⚑UN19; ⚑UN18 decided as recommended: `Rate` keeps `RateClassifier` (its keys are property names read ignoring case)
- Deviations: names are `JsonEncodedText` properties with a generated `Keys` class, as `[Messages]` does; a shape classifier only for unions that are not generic (YFU0009); an object no key decides goes to the first case that reads objects, so its converter reports the problem (`FilterJsonException`) instead of the classifier
- Gotchas: the generator does not see its own `Keys` constants, so in the declaring compilation it reads the attribute syntax and looks the names up; Roslyn 4.11 parses partial properties, so the names snapshot compiles in the harness
- Tests: YFex.Unions.Generator.Tests 81/81; YFex.Tests 892/892 (36 in Filters/FilterUnionTests); YFex.Unions.AotSmoke and YFex.Filters.AotSmoke publish win-x64 0 warnings, ok
- Not verified: a filter union under Native AOT (FL-P2 step 8); a type argument with its own converter (`ValueRange<Money>`) as a bare value

## 2026-12-08 · docs · decided

- Decisions: user decided ⚑UN18, ⚑UN19

## 2026-12-04 · UN-P2 · built

- Built: core `Unions/UnionJsonClassifierAttribute.cs`; generator `Classifiers.cs`, `UnionJsonClassifierAnalyzer.cs`
  (YFU0007) and the classifier rules in `UnionParser.cs`; core `Rate.cs` as a generated union with `RateClassifier`; tests
  in `YFex.Unions.Generator.Tests` (library-marker snapshot, YFU0007, the harness can reference a compiled library),
  `YFex.Tests/Unions` (two object cases told apart by the marker's classifier) and `YFex.Tests/Values/RateJsonTests.cs`;
  the AOT smoke covers a library marker. Done in two sessions sharing this checkout, then checked together.
- Decisions: followed ⚑UN14; taken ⚑UN15 (YFU0007), ⚑UN16 (classifier order), ⚑UN17 (Rate keeps its equality, own
  classifier); ⚑UN18 open
- Deviations: `[JsonUnion(TypeClassifier = typeof(object))]` on a declaration made `GeneratedUnions` emit
  `new global::System.Object()`, which did not compile; YFU0007 now reports it. `Rate`'s generated equality would compare
  `DecimalPlaces` and its `ToString` would print the record, so `Rate` keeps its own.
- Gotchas: a generic union whose default case is a type parameter would get `typeof(DefaultCaseClassifier<T>)` in an
  attribute (CS0416), not tested; a `[JsonUnion]` without `TypeClassifier` still skips YFU0005.
- Tests: combined, clean artifacts: Release builds of `src/YFex`, `src/YFex.Tests`, `src/YFex.Unions.Generator.Tests` 0
  warnings; YFex.Unions.Generator.Tests 61/61; YFex.Tests 402/402; AOT smoke win-x64 0 warnings, `ok`; no hand-written
  `[Union]` left in `src/YFex`.
- Not verified: Linux and macOS; `dotnet pack`; YFU0006 and YFU0007 in the IDE.
- Next: commit; then unions move when their files are touched (⚑UN7), filters' in FL-P1

## 2026-12-04 · ⚑UN14 · decided

- Built: the filters design (its `03-time-filters.md`, section 6.1) updated to match: `IFilterUnion` names
  `FilterKeyClassifier`, the filters generator writes no `[JsonUnion]`
- Decisions: user decided ⚑UN14 (core `[UnionJsonClassifier]` on library markers); ⚑UN11 superseded by it
- Next: UN-P2 (attribute and generator change)

## 2026-12-04 · UN-P1 · built

- Built: YFex core `Unions/IUnionCases.cs` (markers, arity 2–8), `Unions/DefaultCaseClassifier.cs`; new
  `src/YFex.Unions.Generator` (union, `GeneratedUnions` resolver, YFU0001–YFU0006, packable analyzer-only),
  `src/YFex.Unions.Generator.Tests`, `src/YFex.Unions.AotSmoke`; core and `YFex.Tests` reference the generator as an
  analyzer; all in `yfex.slnx`.
- Decisions: user decided ⚑UN3, ⚑UN7, ⚑UN8, ⚑UN9; taken ⚑UN10 (default case is a value type), ⚑UN11 (library markers
  own their `[JsonUnion]`), ⚑UN12 (classifier rules of its own), ⚑UN13 (resolver namespace = assembly name); ⚑UN14 open
- Deviations: 01 §5 had `DefaultCaseClassifier<D>` reuse the built-in rules; the built-in classifier refuses a `D` with a
  converter and its context cannot be built without `D`, so it classifies by JSON kind itself (⚑UN12). YFU0006 is
  "the resolver is never used in this compilation", since how options are combined cannot be seen statically. YFU0001
  covers switch expressions only (01 §4).
- Gotchas: a generator diagnostic built with `Location.Create(path, …)` ignores `#pragma`: report on the compilation's
  tree; Roslyn 4.11 cannot parse `union` or match custom unions, so those checks build a fixture with the SDK compiler
  (5.12); a reference default case is null at `default`; nullable warnings came from generic case fields and from the
  resolver's `out` locals.
- Tests: YFex.Unions.Generator.Tests 38/38 (4 snapshots, YFU0002–YFU0006, one fixture built with the SDK compiler:
  conversions, patterns, CS8509, YFU0001 error and warning, YFU0003 on a `union` declaration); YFex.Tests 390/390 (21
  union tests: hand-written twin, 0 B for construction and matching, JSON by reflection and through `GeneratedUnions` in a
  source-generated context); AOT smoke win-x64 published with 0 warnings, ran `ok`.
- Not verified: Linux and macOS; the generator package layout (`dotnet pack`); IDE behaviour of YFU0006; benchmarks of the
  `castclass` on shared reference cases.
- Next: UN-P2

## 2026-12-04 · ⚑UN9 · built

- Built: 01 §8 (generators do not see each other's output) and ⚑UN9, after a spike with a real incremental generator.
- Deviations: 01 §5 claimed source-generated and AOT JSON worked for generated unions; that was checked with a
  hand-written union only. With a generated union the JSON source generator sees a plain object and writes `{}`; corrected.
- Tests: spike with a minimal union generator (netstandard2.0, Roslyn 4.11): `switch` and CS8509 on the generated union
  work; reflection JSON writes the case; a `JsonSerializerContext` gives kind `Object`, no cases, `{}`; making the
  marker extend `IUnion` does not help; a hand-written `IJsonTypeInfoResolver` over `CreateUnionInfo`, combined first,
  writes and reads the union and a record holding it (the case types listed in the context).
- Not verified: the `GeneratedUnions` path under Native AOT publish.

## 2026-12-04 · docs · decided

- Built: design written from the filters work (filters ⚑FL11, ⚑FL70): the user chose generated unions declared by a core
  marker interface, with a real default case where wanted, for the whole ecosystem, and asked for rules that keep them
  apart from C# unions. Rules in the yfex-csharp skill § Generated unions and all-projects § Types. Prefix `⚑UN` checked
  unused in `prefixes.md` on 2026-12-04.
- Decisions: user decided ⚑UN1, ⚑UN2, ⚑UN4, ⚑UN5, ⚑UN6 (through filters ⚑FL70); ⚑UN3, ⚑UN7, ⚑UN8 open
- Tests: spikes with the .NET 11.0.100 SDK, recorded in the yfex-csharp skill: `ildasm` of a `union` declaration (one
  `object` field, boxing constructors); empty `default` throws in a switch with no warning, also with nullable analysis
  on; CS9373 for fields in a union body; a struct of the generated shape with a default case passes CS8509 checks;
  allocation 0 B against 24 B for a C# union built per call; System.Text.Json 11 reflection, source-generated and
  Native AOT round trips.
- Next: UN-P1
