# Filter value types — Log

## 2026-12-04 · ⚑FL70 · built

- Built: the user chose generated unions for the whole ecosystem (⚑FL70: core markers `IUnionCases<…>`,
  `IUnionCasesWithDefault<D, …>`, `YFex.Unions.Generator` in the YFex repo) and decided ⚑FL11 on top of it. Rules for
  telling generated unions from C# unions written in the yfex-csharp skill (§ Generated unions) and all-projects.
- Decisions: ⚑FL11, ⚑FL70
- Tests: System.Text.Json 11 with a hand-written union of the generated shape, reflection and source-generated context,
  and Native AOT (`dotnet publish -r win-x64`, 0 trim/AOT warnings): every `IUnion` serializes with no code; a default
  case is written `{}` and does not read back unless it writes `null` and a classifier maps `null` to it; a case type with
  its own converter makes the built-in classifier ambiguous (SYSLIB1227); `WhenWritingDefault` omits unset properties.

## 2026-12-04 · ⚑FL12 · built

- Built: the user decided ⚑FL12 (`FilterTerm`, the SQL builder's verb `Filter`) and ⚑FL69 (name types, `NameMatch`).
- Decisions: ⚑FL12, ⚑FL69

## 2026-12-04 · ⚑FL15 · built

- Built: ⚑FL15 decided: core `Bounds<T>` renamed `Limits<T>` in code (`YFex/src/YFex/Values/Limits.cs`,
  `LimitsExtensions`, its test, YFex.Rules `RuleParameter<T>.Guard`) and in the filters, validation and studio designs.
  ⚑FL19 decided; ⚑FL68 (folded copies chosen by type, `ISearchableText`) and ⚑FL69 (name types, `NameMatch`) new (02 §3.2).
  ⚑FL11 re-recommended: the app declares `partial struct X : IFilterUnion<A, B>` and the generator writes the union
  (03 §6.1). ⚑FL12: the SQL builder's verb is `Filter` (05 §3.2). `CalendarContext` kept as the name at the user's
  request ("now" still passed apart).
- Decisions: ⚑FL15, ⚑FL19
- Tests: core `LimitsTests` passed (1); YFex.Rules solution built (0 errors) and its 267 tests passed. Spike with the .NET
  11.0.100 SDK: a `partial struct` whose second part adds `[Union]`, the constructors and `TryGetValue` is a working union
  with CS8509 on a missing `NoFilter` or case arm.
- Not verified: other repositories were searched for `Bounds<` (none outside core and Rules), not built.

## 2026-12-04 · ⚑FL1 · built

- Built: the user decided ⚑FL1 (types in core, repository `YFex.Filters` for the engine, generator and integrations;
  namespace `YFex.Filters` in both), ⚑FL4, ⚑FL16, ⚑FL17, ⚑FL20, ⚑FL21, ⚑FL23; ⚑FL41 changed (generator in
  `YFex.Filters.Generator`), ⚑FL65 decided with ⚑FL1. Repository `C:\Dev\YFex\YFex.Filters` created like YFex.Actors
  (`filters.slnx`, `YFex.Filters`, `YFex.Filters.Generator`, two test projects, empty), infrastructure map row added.
  ⚑FL11 re-recommended: core generic `FilterUnion<…>` with a `NoFilter` case, named by an alias (03 §6.1); the union
  case type renamed `NoFilter`. ⚑FL26: `CalendarContext` renamed `LocalCalendar` without "now", calendars proposed to
  YFex.Time as ⚑T18 (time 04).
- Decisions: ⚑FL1, ⚑FL4, ⚑FL16, ⚑FL17, ⚑FL20, ⚑FL21, ⚑FL23, ⚑FL41, ⚑FL65
- Tests: `dotnet build filters.slnx -c Release`: 0 warnings, 0 errors; `dotnet test`: no tests yet. Spike with the .NET
  11.0.100 SDK: a generic `[Union]` struct `FilterUnion<T1, T2>` with a `NoFilter` case, used through a `using` alias,
  converts from each case and gives CS8509 for a missing `NoFilter` or case arm.
- Not verified: repository not committed (git initialised only).

## 2026-12-04 · docs · built

- Built: ⚑FL11 re-recommended after reading the C# 15 union docs: apps write `partial union` declarations completed by the
  generator, "no filter" is the `null` arm enforced by a YFex analyzer (03 §6.1), against the generated
  `[FilterUnion<…>]` with an `Unrestricted` case; accepting it amends ⚑FL3's union clause. ⚑FL4/⚑FL23: `Filter.Empty` /
  `Filter.NotEmpty` without a generic argument, `Presence` renamed `EmptyMatch` (01 §9, 02 §4). The yfex-csharp skill's
  union section corrected and extended (null arm, `partial union`, generated members, case rules, `[JsonUnion]` classifier).
- Tests: spike with the .NET 11.0.100 SDK: a `partial union` with a second part holding methods and a conversion operator
  compiles; a union declaration generates only constructors and `Value`; a nullable case gives CS8655 without `null =>`;
  `Filter.NotEmpty` converts target-typed into `ValueRange<T>`; System.Text.Json exposes `JsonUnionAttribute.TypeClassifier`.

## 2026-12-03 · docs · built

- Built: the user decided ⚑FL3 (with per-parameter defaults, 01 §5.1), ⚑FL5–FL7, ⚑FL9, ⚑FL10, ⚑FL13, ⚑FL14 (with a
  compile-time guard), and changed ⚑FL8: no tuples anywhere, recorded as an ecosystem rule in all-projects § Types. New:
  ⚑FL65 the `YFex.Filtering` engine and ⚑FL66 its State integration (08), ⚑FL67 `TextPattern` for regular expressions
  (02 §3.1), phase FL-P10. The user asked for explanations of ⚑FL4, ⚑FL11, ⚑FL12 before deciding them.
- Decisions: ⚑FL3, ⚑FL5, ⚑FL6, ⚑FL7, ⚑FL8, ⚑FL9, ⚑FL10, ⚑FL13, ⚑FL14
- Tests: spike with the .NET 11.0.100 SDK: an `init` property initializer survives `new()` and JSON without the property;
  an `[Obsolete(error: true)]` `AtLeast(string)` overload beside the generic factory gives CS0619 with its message.

## 2026-12-03 · ⚑FL18 · built

- Built: ⚑FL18 decided by the user: one matcher for filters, search, suggestions and the grid; `TextFolding`, `TextMatcher`,
  `MatchRange` to core, duplicates removed (02 §3). Found while checking YFex.Search: the algorithm is Localization's
  `TextMatcher`, Search only wraps it; Localization's span type was also named `TextMatch`.

## 2026-12-03 · ⚑FL41 · built

- Built: ⚑FL41 re-recommended: row type inferred from row-list query results, marker only otherwise, generator in YFex.Validation
  (04 §6.1). ⚑FL3 gained the query-builder comparison and the warnings-as-errors rule (01 §5.1). The yfex-csharp skill's
  union trap corrected (empty default needs no `null` arm, a case type can be the default, cases are the one-parameter
  constructors).
- Tests: query-builder spike with the .NET 11.0.100 SDK over `IQueryable`, a case added after the builder was written; core
  builds with 0 warnings.

## 2026-12-03 · docs · built

- Built: the user answered ⚑FL2 (decided) and asked for an evaluation of ⚑FL1 and a cleaner "no filter" for ⚑FL3.
  ⚑FL1 keeps core, with the library-or-core evaluation in 00 §1.1 (Datasets has no generator; the generator is ⚑FL41).
  ⚑FL3 now recommends non-nullable parameters with `default` = `Unrestricted` and an `Unrestricted` case 0 in every filter
  union (01 §5.1); ⚑FL11 follows with generated `[FilterUnion<…>]` structs instead of C# `union` declarations (03 §6).
  ⚑FL60 gained the editor composition and styled properties of 06 §10.1, from the user's remark that filter editors
  should build on the value inputs.
- Deviations: the yfex-csharp skill says a custom union exposing `HasValue` needs a `null =>` arm or CS8655; on 11.0.100
  that holds only for a nullable union.
- Tests: union-switch spike with the .NET 11.0.100 SDK, `LangVersion` preview, in a throwaway project: a non-nullable
  union with an empty default needs no `null` arm and throws `SwitchExpressionException`; `T?` gives CS8655; an
  `Unrestricted` case 0 gives CS8509 when its arm is missing.

## 2026-12-03 · docs · built

- Built: converted to the yfex-doc-format layout. README holds the Status line, Now, Goal, Files, Phases, Ecosystem fit and
  Requests; decisions.md holds ⚑FL1–FL64 in one header, all `open`; this log holds the old README status notes. The old
  README's type catalog, "in one screen" and "Requests to Datasets" sections moved to the new part 00 (overview); its
  one-paragraph summary became the Goal. 06's handler-shape section, numbered 0, moved to 04 §10 so that 06 keeps its
  section numbers (06 §1–§11 are cited from the Datasets design). 07 got numbered sections; its phase table keeps needs and
  acceptance, the README Phases table holds the states and the order as "after" clauses.
- Deviations: the Ecosystem fit outcomes were rewritten in the fixed words ("not a fit" → `not used`, "used; lacks a feature"
  → `used, lacks <feature>` named from the Role cell, "used, no change" → `used` with "no change" in Role). The Requests
  table keeps one row per old row, with several ⚑ ids in the key cell; Owner ⚑ is ⚑T17 for YFex.Time (its migration issued
  it for ⚑FL26) and `—` elsewhere (the owners' plans recorded the requests without ids). The Localization row's Breaking
  cell reads `yes` for the namespace move the old cell described without a yes or no. The Goal's `Not:` line is assembled
  from ⚑FL39, ⚑FL42, ⚑FL63 and the old catalog's placement paragraph.

## 2026-12-03 · docs · pushed

- Commits: YFex f878792
- Next: FL-P0

## 2026-12-02 · docs · built

- Built: the design written as a proposal, design only, no code: README plus parts 01–07; decisions ⚑FL1–FL64 issued, all
  pending; phases FL-P0 … FL-P9 planned (nothing built). Prefix `⚑FL` checked unused in `C:\Dev\YFex` on 2026-12-02.
  Origin: the user's boundary review of 2026-12-01/02: queries expose typed filter parameters named after result fields,
  the parameter's type carries the operator, no attribute per parameter; the user chose `ValueRange<T>` and asked for the
  whole family, with strong usability. The parallel design [YFex.Datasets](../datasets/README.md) was written by another
  session and not edited here; what Datasets should take from this design is 00 §3. The requests to other libraries were
  recorded in each owner's plan on 2026-12-02 (pending there), except the last Requests row, which is listed here only.
- Tests: compiler facts in 01 marked (checked) were compiled with the .NET 11.0.100 SDK, `LangVersion` preview, in a
  throwaway project
