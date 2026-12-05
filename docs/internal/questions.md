# YFex — Questions

## YF-Q1 · 2026-12-04 · DB-P4

Question: The ⚑EG decisions live in docs/agent/ecosystem-fit-review-2026-11-12.md (a file, bold ids), so ydoc cannot resolve ⚑EG4, which databases-and-backups DB-P4 needs (L-ND-1). Where should the ⚑EG rows live?
Options:
1. (recommended) Move the EG review's decision table into a design folder (e.g. docs/internal/ecosystem-fit-review) in the format and point the registry row there
2. Keep it in docs/agent and teach ydoc to resolve rows in a registered file
3. Drop ⚑EG4 from DB-P4's Needs and keep the dependency in prose only (loses the derived block)
Answer:
