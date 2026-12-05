# YFex.Documents, YFex.Reports and label printing — Log

## 2026-12-04 · docs · built

- Built: converted to the yfex-doc-format layout (README, decisions.md, log.md). The old README's sections 1–5 moved to 06;
  the decision tables of the README (⚑DO), 03 §12 (⚑RP), 04 §14 (⚑LP) and 04 §8 (⚑BC) moved to decisions.md, all `open` as
  written; the full text of ⚑DO33 is in 07. The phase summary became the Phases table; each phase's Needs lists the phase
  before it in 05 §1; open rows block phases only through the Requests table's Needed by (the old phase summary named no
  decision dependencies). ⚑DO32 and ⚑DO33 are recorded as incoming (asked by the YFex.UI chat
  and posts plans). 01's reference to a subsection 6.4 of 03 that does not exist now points to 03 §6 (chart items, ⚑RP21).

## 2026-11-29 · docs · built

- Built: design family written, no code: ⚑DO1–DO31, ⚑RP1–RP23, ⚑LP1–LP15, ⚑BC1–BC4, each row naming the recommended option
  first; prefixes ⚑DO, ⚑RP, ⚑LP, ⚑BC checked unused in `C:\Dev\YFex`. Origin, the user: controls to edit and preview Markdown,
  PDF and DOCX, and reports. Editing should reuse the planned code editor (with `YIndent`, our own expression dialects, JSON
  expressions, JSON, XAML…), the suggestion engine, `YCommandBar` and the other YFex.UI parts; preview can be live, on demand,
  manual, or preview only, editable or not. Check whether a library such as "YFex.Docs" is needed and where its boundary is;
  whether reports fit there; reports are designed almost like pages but choose their data, and page and report design may
  combine. Labels for Zebra and other thermal printers with their own languages, converting their files, maybe with
  YFex.Expressions. The user asked for the order PDF last, DOCX just before it. The UI controls were planned the same day in
  [documents-and-reports](../../../../YFex.UI/docs/plans/documents-and-reports/README.md) (⚑DE1–DE33). ⚑DO32 was added at
  the request of the YFex.UI chat plan (⚑CH11) and ⚑DO33 at the request of the YFex.UI posts plans (⚑BL2, ⚑BL6, ⚑BL7,
  ⚑BL17), both the same day.
