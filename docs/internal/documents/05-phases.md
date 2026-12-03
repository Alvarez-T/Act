# 05 — Phases, gates, cons and risks

> Part of the [documents family](README.md). Each phase builds and ships on its own; the riskiest assumptions are spiked
> first. UI phases (DE-P0…DE-P9) are in the UI plan's [05](../../../../YFex.UI/docs/plans/documents-and-reports/05-structure-and-phases.md)
> and each follows the library phase it draws. **Order (user, 2026-11-29): PDF last, DOCX second to last.**

## 1. Order

```
 1 DO-P0 spikes ─► 2 BC-P1 barcodes ─► 3 DO-P1 model + layout + raster ─► 4 DO-P2 Markdown, HTML, chat text
      │
      ├─► 5 reports  RP-P0 core (preview, print, raster) ─► RP-P1 Markdown templates ─► RP-P2 delivery ─► RP-P3 designer session ─► RP-P4 Studio
      ├─► 6 labels   LP-P1 ZPL ─► LP-P2 EPL/DPL/TSPL + raw templates ─► LP-P3 Windows printing + sheets ─► LP-P4 on demand
      ├─► 7 DO-P3 layout extras (on demand)
      │
      ├─► 8 DOCX     DO-P4 reader/writer ─► RP-P5 DOCX templates                                    (second to last)
      └─► 9 PDF      DO-P5 writer ─► RP-P6 PDF outputs ─► LP-P5 printing through PDF ─► 10 DO-P6 reader, viewer, page operations   (last)
```

Until step 9, outputs are the screen preview, Markdown, HTML, chat text, label printer languages, raster images and
Windows printing (GDI draws the page scene directly), so nothing before needs PDF or DOCX.

## 2. Phases and done-when

| Step | Phase | Builds | Done when |
|---|---|---|---|
| 1 | **DO-P0** spikes | (1) managed OpenType measure + shape for Inter/Geist/IBM Plex; (2) the same glyph ids drawn by Avalonia 12 from a typeface made from the font bytes (confirm the API with the Avalonia MCP) and by our rasterizer; (3) CommonMark spec runner skeleton; (4) Windows GDI glyph printing from a memory font | a paragraph in pt-BR with accents, kerning and a tab stop breaks at the same places on screen, in the raster and on a GDI printout, and screen and raster match pixel for pixel at 2× scale; findings written to this file |
| 2 | **BC-P1** | repo `YFex.Barcodes`; QR moved from YFex.UI; Code 128/GS1-128, EAN/UPC, ITF, Code 39, DataMatrix, PDF417; core `BarcodeSymbology` + `QrErrorCorrection`; Devices and UI switched | ISO/GS1 sample vectors pass; `YQrCode` unchanged visually (screenshot diff); Devices and UI build on the core enums; AOT smoke |
| 3 | **DO-P1** | repo `YFex.Documents`; model, `DocumentEdit`, `PageLength`, styles and theme, `.Fonts`, layout (paragraphs, lists, tables, images, frames, fields), `PageScene`, incremental cache, streaming, rasterizer | layout snapshot tests; budgets of 01 §8 met in Release; zero allocations per unchanged block on re-layout (allocation test); AOT smoke |
| 4 | **DO-P2** | `.Markdown` reader/writer + source map + incremental parse; `.Html` (semantic, e-mail) + chat writers | CommonMark and GFM example suites pass (skipped examples listed, target 0); round trips; e-mail HTML renders in the common clients (manual check list) |
| 5 | **RP-P0** | repo `YFex.Reports`; definition, data part (Query, CurrentView, Record, Sample), bindings (needs Expressions `RecordFieldReader`), groups and totals (page and carried totals), print layout, form layout with continuation pages, streaming runner to the page scene (preview, raster, Windows print), C# builder | a sample sales report and a DANFE-like test form (fictional data, in tests, no fiscal code) paginate correctly (scene snapshots); 100 000 rows stream within budget |
| 5 | **RP-P1** | Markdown templates with the template dialect (needs Expressions `ExprTemplate`) | a quote letter filled to Markdown, HTML and the preview; holes with formats and sections bind |
| 5 | **RP-P2** | capabilities per report, permissions, run-as, snapshots, audit; bridges `.Jobs`, `.Notifications`, `.Files`; the outputs that exist so far (HTML e-mail body, Markdown, raster, printers) | a scheduled monthly summary is e-mailed as HTML under the author's run-as, audited, its snapshot erasable |
| 5 | **RP-P3** | `.report.json` + Reports generator (typed code, diagnostics); `YFex.Reports.Designer` headless session | a designed report compiles in a project; a bad field is a build diagnostic; the session applies and undoes edits |
| 5 | **RP-P4** | Studio user reports (levels 1, 2, new) through Revisions | an admin overlays a developer report's logo for one tenant; a user builds a report over a catalog query; other tenants unaffected |
| 6 | **LP-P1** | Devices `Zpl` builder/reader/status; label media + fixed items; Documents.Printing ZPL writer and ESC/POS raster; ZPL import with report; Zebra profiles | a designed price label prints identically on a real Zebra (203 and 300 dpi) and in the preview; a ZebraDesigner `.prn` imports with a clean report |
| 6 | **LP-P2** | `Epl`, `Dpl`, `Tspl` builders/readers; raw templates; profiles for Argox (PPLA/PPLB/PPLZ), TSC, generic TSPL; detection | the same label prints on Zebra, an Argox in each emulation and a TSC; a raw ZPL template escapes `^` in data |
| 6 | **LP-P3** | Windows office printing (GDI from the page scene), page-printer queues, label sheets on office printers | an A4 report prints on a Windows laser printer with driver options; a Pimaco sheet aligns within 0.5 mm |
| 6 | **LP-P4** (on demand) | CPCL (handhelds over Bluetooth), SBPL, EZPL, IPL/Fingerprint, Brother | per language, on a real printer |
| 7 | **DO-P3** (on demand) | footnotes at the page foot, floats and text wrap, columns, hyphenation, HarfBuzz shaper | per feature |
| 8 | **DO-P4 DOCX** | `.Docx` subset writer and reader, kept unknown parts, import report, template slots | Word and LibreOffice open written files without repair; a sample set (letter, contract, table-heavy, letterhead) imports with reports listing every approximation |
| 8 | **RP-P5** | DOCX document templates (holes as text, `MERGEFIELD`, content controls); DOCX outputs of template layouts | a quote letter filled into a Word letterhead keeps its shapes; runs split by Word still bind |
| 9 | **DO-P5 PDF writer** | first the PDF spikes (a PDF/A-2b file accepted by an external validator; preview and PDF match pixel for pixel), then the `.Pdf` writer: fonts (subset, Identity-H, ToUnicode), images, links, outline, XMP, PDF/A-2b and 3b, attachments, deterministic mode, streaming; tagged PDF/UA at the end | validator 0 errors on the golden set; text copies and searches correctly in two common viewers; same input → same bytes; a 1 000-page report written with bounded memory |
| 9 | **RP-P6** | PDF outputs for print and form layouts, PDF attachments in scheduled delivery, PDF/A-3 with an attached XML | the monthly report arrives as a PDF attachment; a DANFE-like test PDF carries its XML |
| 9 | **LP-P5** | printing through PDF: CUPS over IPP (Linux, macOS), Android `PrintManager`, iOS; label sheets as PDF | the same A4 report prints on Linux/CUPS and from an Android tablet |
| 10 | **DO-P6 PDF reader and viewer** | `.Pdf` reader (structure, text, attachments, forms), page operations and stamps as incremental updates; `.Pdf.Pdfium` rasterizer; request to Cryptography for PAdES | a supplier PDF views, searches and selects; merge/split/rotate/stamp keep earlier signatures valid; the NF-e XML is read back from a PDF/A-3 |

## 3. Gates (every phase)

Release build; tests; AOT smoke publish with zero IL warnings (each new repo gets its smoke app); allocation tests on
the layout, Markdown parser and writers; golden files for every byte format (PDF, DOCX, ZPL…) with a version tag
(infrastructure rule "stored and wire formats"); Linux run for the server path (`linuxKit`), Android run for the device
path (`androidKit`) once DO-P1 lands.

## 4. Cons and risks

| Risk | Why it matters | Mitigation |
|---|---|---|
| Own font engine and shaping | fonts are hard; complex scripts are harder | Latin/Greek/Cyrillic first (pt-BR, en, es are the markets); HarfBuzz behind an optional package when a script needs it; spike first |
| Own PDF writer and PDF/A | conformance bugs make files unreadable or rejected by archives | external validator in CI, golden set, deterministic output |
| PDF comes last | fiscal and e-mailed documents usually go out as PDF, so those uses wait for step 9 | until then they go out as HTML bodies, label prints and Windows prints; DANFE PDFs land with RP-P6 |
| CommonMark edge cases | the spec has ~650 examples, many tricky | the spec is the test suite from day one |
| DOCX expectations | users expect Word-identical output | say it in the UI (02 §3.4); template filling writes back Word's own parts |
| Printer zoo | each model has quirks (code pages, status bits, buffer sizes) | profiles per model, hardware runs per profile, the ESC/POS experience in Devices 09 |
| Scope | this is several libraries | phases ship alone; Markdown with its preview (DO-P1, DO-P2) is useful before reports, labels, DOCX and PDF exist |
| Third-party piece | PDFium native binaries | optional package, only for foreign PDFs; our own PDFs never need it |
| Two authoring paths for reports | C# and JSON | one definition type, one runner; the generator turns JSON into the same code |
