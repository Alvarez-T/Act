# YFex.Datasets — Log

## 2026-12-03 · docs · built

- Built: converted to the yfex-doc-format layout. The old README's sections 1–5 and 7 (in one paragraph, where it sits,
  examples, what runs where, boundaries, not designed yet) moved to 01 §1–§6; its "Pending decisions" table became
  decisions.md (old columns Topic, Proposal → Topic, Decision; no alternatives or Where were recorded, so Alternatives is
  `—` and Where names the section or the filters part file the proposal cited); its Status paragraph became this file.
  Ecosystem fit rows written from the libraries the old text names.
- Deviations: the references to filters part files 04 and 06 inside proposals moved from the Decision cell to the Where cell of ⚑DT4, ⚑DT9, ⚑DT11, ⚑DT13; the Where cells of the rows folded from filters' requests
  name that section by its title, because the filters design was being migrated at the same time.

## 2026-12-02 · docs · decided

- Built: stub written from the user's review discussion of 2026-12-01/02. No design detail, no code. Decisions ⚑DT1–DT18
  all pending; prefix `⚑DT` checked unused on 2026-12-02. Origin: the documents/reports/Studio review found that Reports'
  data part (⚑RP2) and Studio's `DataSourceSet` describe the same thing, that the client data pipeline (`DataViewSource`)
  is Avalonia-only, and that dashboards, reports, jobs, alerts and the AI each repeat the same "query, then filter, group
  and total" code. The filter value types design ([filters](../filters/README.md), written 2026-12-02, ⚑FL1–FL64 pending:
  `ValueRange<T>`, `ValueSet<T>`, `TextMatch`, `Period`, …) has a section "Requests to Datasets", folded into ⚑DT3–DT5,
  ⚑DT9–DT11, ⚑DT13 and ⚑DT15–DT18.
- Next: the user answers ⚑DT1–DT18; then the parts of 01 §6.
