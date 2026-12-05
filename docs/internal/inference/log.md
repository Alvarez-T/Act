# YFex.Inference — Log

## 2026-12-02 · docs · built

- Built: converted to the yfex-doc-format layout (copy outside the repo, nothing committed). README keeps Status, Now, Goal,
  Files, Phases, Ecosystem fit, Requests; the old README decision table (its fifth section) became decisions.md (same ids, all `open`,
  one table, integration and placement ⚑IF1–IF22 before internals ⚑IF23–IF43 as before; ⚑IF34 moved between ⚑IF33 and ⚑IF35 to keep
  numeric order); the old §1 paragraph and code, §2 package map, §7 per-OS and §8 mirror rows moved to 02 §1–§4; the
  "Outside" paragraph under the old ecosystem table became four rows of that table; the old status paragraph became the
  Status line, the Facts line and the 2026-11-18 entry below. 01 lost its status blockquote line ("Proposal (2026-11-18)")
  and its ⚑ cells got the ⚑ sigil.
- Deviations: Where cells re-pointed: old "§1" → 02 §1, "§2" → 02 §2, "§3" → README#ecosystem-fit, "05 §…" and
  "search 05 §…" → links to [search-capabilities 05](../search-capabilities/05-decision-models.md). ⚑IF34 pointed at "§6"
  (Phases); its content is the old §7 Per-OS, so it now points at 02 §3. Ecosystem outcomes mapped to the fixed words
  (`used`, `fits`, `fits later`, `lacks <feature>`, `not used`); "consumer", "indirectly", "deliberately", "not now",
  "through Search", "by consumers" and the Rules question mark ("lacks a feature?") moved to the start of the Role cell.
  Requests: the old ⚑ cell split into this design's ⚑ and the owner's ⚑; "design only" became "no (owner is a design only)";
  "no (designed)" became "no (already designed in the owner)". YFex.Composer is named YFex.Studio (design, was
  YFex.Composer) after the 2026-11-26 rename; installer IN9 and studio C6 keep no ⚑ sigil, as their designs write them.
- Not verified: the README file was last modified 2026-11-27 with no dated note of what changed; no rows of the mirrored
  plans were re-checked against this design.

## 2026-11-18 · docs · built

- Built: design proposed: README (summary, packages, ecosystem fit, requests, ⚑IF1–IF34, phases, per-OS) and 01-use-cases;
  no code, no repo. Research and the Search fit are in [search-capabilities 05](../search-capabilities/05-decision-models.md)
  (⚑SK45–SK54). Prefix `IF` checked unused in `docs/`. Working name; the name itself is ⚑IF1.
  Same day: ⚑IF35–IF43 added, and mirror rows recorded in the other plans (02 §4), all pending, each pointing back here.
- Next: user answers ⚑IF1–IF22, then ⚑IF23–IF43; then IF-P0.
