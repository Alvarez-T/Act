# Unions — Log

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
