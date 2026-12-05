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
