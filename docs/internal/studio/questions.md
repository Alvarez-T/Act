# YFex.Studio — Questions

## C-Q1 · 2026-12-05 · ⚑C25

Question: ⚑C25 had two texts (README: extract YFex.Revisions in C-P0; plan 06, 2026-11-27: after CR1a with a copy-shaped store); the row keeps the newer one, is that right?
Options:
1. (recommended) C-P0 → C-P1 reactions → C-P2/C-P3 design mode → C-P4/C-P5 new screens → C-P6 copy → C-P7 eject; `YFex.Revisions`: extract after C-P1's first part (CR1a), which uses a store whose contracts copy the planned Revisions shapes (06 §5, 2026-11-27; the README first said extract in C-P0)
2. 02 order (reactions last)
3. extract `YFex.Revisions` now, before CR1a
Read: README#phases, 06 §5
Unblocks: needed by C-P1
Answer:

## C-Q2 · 2026-12-05 · ⚑C16

Question: You chose one configuration type named IViewConfiguration<T> (2026-11-26/27); may ⚑C16 be marked decided as written?
Options:
1. (recommended) one `IViewConfiguration<T>` (name decided 2026-11-27 with forms ⚑FM64; first written `IUiConfiguration<T>`) with one builder, `T` a model or a page view model: field rules wherever the model is shown, and on a page slots, page events and page-only changes by path; renames and extends Forms ⚑FM62
2. two types (`IFormConfiguration` + `IPageConfiguration`)
3. a separate customization profile
4. attributes
Read: 03 §2, 08 §2
Unblocks: needed by C-P2, C-P3; +2 downstream
Answer:
