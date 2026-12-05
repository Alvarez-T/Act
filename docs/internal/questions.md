# YFex — Questions

## YF-Q1 · 2026-12-04 · DB-P4

Question: The ⚑EG decisions live in docs/agent/ecosystem-fit-review-2026-11-12.md (a file, bold ids), so ydoc cannot resolve ⚑EG4, which databases-and-backups DB-P4 needs (L-ND-1). Where should the ⚑EG rows live?
Options:
1. (recommended) Move the EG review's decision table into a design folder (e.g. docs/internal/ecosystem-fit-review) in the format and point the registry row there
2. Keep it in docs/agent and teach ydoc to resolve rows in a registered file
3. Drop ⚑EG4 from DB-P4's Needs and keep the dependency in prose only (loses the derived block)
Answer:

## YF-Q2 · 2026-12-04

Question: Privacy cites the logging design's ⚑L1 and ⚑L20 (02 §1, 12 §11, 14 §3), but the registry gives prefix L to cryptography, so ydoc resolves those ids to cryptography's rows. How should logging's L decisions be renamed?
Options:
1. (recommended) Logging's migration renames its L rows to a new registered prefix and the citing designs follow (privacy 02, 12, 14)
2. Cryptography's L rows are renamed instead
Answer:

## YF-Q3 · 2026-12-04

Question: ⚑O25–O30 (site mesh) were defined in installations README while the prefix ⚑O belongs to offline; the offline migration now defines them in offline/decisions.md. Keep them there (installations cites them)?
Options:
1. (recommended) yes, offline/decisions.md defines ⚑O25–O30
2. no, move them to an installations prefix with (was ⚑O25…)
Answer:

## YF-Q4 · 2026-12-04

Question: Offline's Phase 4 decision list D1–D8 (a bare D, which belongs to validation) became ⚑O34–O41 with (was D1)… in the rows. Keep that numbering?
Options:
1. (recommended) yes, keep ⚑O34–O41
2. no, another prefix
Answer:

## YF-Q6 · 2026-12-05

Question: YFex.Fiscal docs/fiscal-tables.md uses a decision prefix FT (⚑FT1–FT9) that is not in prefixes.md; register FT for it?
Options:
1. (recommended) Register FT (decision) owned by YFex.Fiscal/docs/fiscal-tables.md
2. Rename them when YFex.Fiscal's docs are migrated
Answer:

## YF-Q7 · 2026-12-05

Question: pop-out-review-plan defines its own decisions ⚑UI134–UI170 and ⚑DG87–DG99 under prefixes owned by avalonia-components-plan (UI) and data-and-logic (DG); its migration kept the ids, so its decisions.md shows L-DC-4 gaps (UI1–UI133, DG1–DG86). Rename them to a new prefix of pop-out-review-plan (old ids kept as 'was ⚑UI134'), as the 2026-12-03 rule for reused prefixes says?
Options:
1. (recommended) Rename to a new prefix with 'was' notes, and update the designs and AGENTS.md that cite them
2. Keep ⚑UI and ⚑DG ids and accept the L-DC-4 gaps
Answer:
