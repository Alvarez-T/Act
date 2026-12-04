# Unions — Decisions

While a row is open, Decision holds the recommended option and Alternatives the options considered and rejected.

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑UN1 | decided 2026-12-04 | Generated unions | a one-line `readonly partial struct X : IUnionCases<A, B>` (default has no case) or `: IUnionCasesWithDefault<D, A, B>` (default is `D`); the generator writes the non-boxing union | C# `union` declarations everywhere (boxing, empty default, checked); hand-written `[Union]` structs (80–150 lines each); a filters-only generator | ← ⚑FL70 (filters), 01 §2, §4 |
| ⚑UN2 | decided 2026-12-04 | Home | markers and `DefaultCaseClassifier<D>` in core, namespace `YFex`; analyzer-only `YFex.Unions.Generator` in the YFex repo, referenced by core at build time and shipped as a package | a new repository; inside `YFex.Filters.Generator` (only filters would get it) | README#ecosystem-fit |
| ⚑UN3 | open | Storage | reference-type cases share one `object` field, each value-type case its own field, a `byte` tag | one field per case always (larger structs); overlapping storage with `StructLayout` (not allowed with references, fragile) | 01 §3 |
| ⚑UN4 | decided 2026-12-04 | Missing "no case" arm | YFU0001 error on a switch over an `IUnionCases` union without `null =>`; a warning on hand-written `[Union]` structs; YFU0002–YFU0005 for wrong declarations | rely on the compiler (silent, throws at run time); a discard arm (`_`), which hides new cases | 01 §4 |
| ⚑UN5 | decided 2026-12-04 | JSON | System.Text.Json's own union support; the generator adds only `[JsonUnion(TypeClassifier = typeof(DefaultCaseClassifier<D>))]` for a default case, and YFU0005 when two cases share a JSON kind | a converter per union; a JSON engine of our own (boxes on every call, checked) | 01 §5 |
| ⚑UN6 | decided 2026-12-04 | Library members | a library's marker inherits a core marker (`IFilterUnion<A, B> : IUnionCasesWithDefault<NoFilter, A, B>`); its own generator adds members to the same declaration | one generator that knows every library; attributes per library | 01 §6 |
| ⚑UN7 | open | Existing unions | C# `union` declarations with record cases stay; hand-written `[Union]` structs move when their file is next touched | one sweep over all 20 files in UN-P2 (faster, one large change across ten repositories) | 01 §7 |
| ⚑UN8 | open | Marker names and arity | `IUnionCases<…>` up to 8 cases and `IUnionCasesWithDefault<D, …>` up to 7 plus `D` | `IUnionOf<…>` (reads like the BCL's `IUnion`); `[GenerateUnion]` attribute (an attribute where a type can say it) | 01 §2 |
