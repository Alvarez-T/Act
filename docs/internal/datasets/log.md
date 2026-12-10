# YFex.Datasets — Log

## 2026-12-07 · docs · decided

- Decisions: user decided ⚑DT1, ⚑DT2, ⚑DT4, ⚑DT5, ⚑DT20, ⚑DT8–DT13, ⚑DT6, ⚑DT7, ⚑DT14–DT17, ⚑DT18, ⚑DT19, ⚑DT21–DT23, ⚑DT27, ⚑DT26, ⚑DT29, ⚑DT30, ⚑DT28, ⚑DT31–DT35; ⚑DT3 superseded by ⚑DT20 (contradicted by filters ⚑FL65 since 2026-12-04); changed ⚑DT24 (the key in the declared-key pattern of `MessageKey` and `Permission`), ⚑DT25 (a `File` source is open to whoever may read that file); the user approved the design (Status `approved`).
- Next: DT-P0 once filters FL-P1 is built; owners answer ⚑RP24, ⚑C57, ⚑DG136, the Cqrs request, ⚑GEO35 and ⚑HR18.

## 2026-12-07 · docs · built

- Built: the detailed design after all of ⚑DT1–DT23 were answered: 02 (definition model, sources, relations, steps, typed
  C# builder without strings, JSON form, checks), 03 (runner entry point, plan, `Totals`/`Stream`/`Buffer` modes,
  grouping and totals, result, live results, errors), 04 (catalog and capabilities, four security checks, each using
  library, tests); 01 §1–§3 rewritten in plain terms after the user's questions (DT-Q5); phases DT-P0–DT-P7 with Needs;
  ⚑DT24–DT35 open. Requests: owner rows ⚑RP24 (documents), ⚑C57 (studio), ⚑DG136 (UI data-and-logic), a row in
  cqrs-internals "Pending requests"; Revisions ⚑RN6 already held ⚑DT7.
- Gotchas: `ydoc request` refuses an owner design with several prefixes even with `--prefix` (the option is not passed to
  the owner's row), so the owner rows were written with `ydoc add --prefix` and the Requests rows by hand.
- Not verified: Interchange is an old-format stub with no decision rows, so its request has no owner row yet; the
  `GroupSummary` shape and the nested-dispatch caller rule are not checked against code (neither exists).
- Next: the user answers ⚑DT24–DT35; owners answer ⚑RP24, ⚑C57, ⚑DG136 and the Cqrs request.

## 2026-12-07 · docs · built

- Built: review of the stub against the doc format and the designs written since. ⚑DT20 added: filters ⚑FL65 (decided
  2026-12-04) puts the in-memory engine in YFex.Filters and rejects the pipeline inside Datasets, so ⚑DT3 is contradicted;
  ⚑DT20 proposes superseding it, 01 §2 now shows `RowView`. Incoming rows from other designs: ⚑DT21 ← ⚑GEO35,
  ⚑DT22 ← ⚑HR18, ⚑DT23 for the file source Interchange and Reports' `File` kind (⚑RP2) name. Ecosystem fit covers every
  library of the infrastructure map. Where cells that named the filters section by title now link [filters 00 §3](../filters/00-overview.md);
  ⚑DT14's Where filled. ⚑DT19 had been added on 2026-12-06 from the filters talk that decided ⚑FL58 (filters
  questions.md), without a log entry here.
- Not verified: alternatives of ⚑DT1–DT18 are still `—`; no Requests rows yet (⚑DT2, ⚑DT3/DT20 and ⚑DT8 imply requests
  to documents, studio, the data views plan and YFex.Data).
- Next: the user answers ⚑DT1–DT23; then the parts of 01 §6.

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
