# Filter value types — Log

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
