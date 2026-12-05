# 06 — Overview: the answer, the family, what is reused, boundaries, placement

The first sections of the README before the format change (2026-12-04). The UI controls are planned in
[`YFex.UI/docs/plans/documents-and-reports`](../../../../YFex.UI/docs/plans/documents-and-reports/README.md) (⚑DE1–DE33).

## 1. The answer in one paragraph

Yes, a new library is needed, and it should be **two libraries with one function each** plus printer languages in the
existing device library. **`YFex.Documents`** owns *what a document is and how it looks*: one model for flow text
(Markdown, DOCX) and fixed pages (forms, labels), styles, fonts, a layout engine that paginates, a `PageScene` display
list, and readers/writers per format (Markdown, HTML, PDF, DOCX). It references only YFex core, so Notifications (e-mail
bodies from Markdown), Fiscal (DANFE), Devices bridges and the UI can use it. **`YFex.Reports`** owns *data → document*:
a report definition with one data part (parameters, queries, groups, totals) and several layouts (banded print layout,
fixed form, Markdown/DOCX template, label, interactive screen), bound with YFex.Expressions. **Printer languages** (ZPL,
EPL, DPL, TSPL, next to the ESC/POS that is already there) belong to **YFex.Devices**; a bridge
`YFex.Documents.Printing` turns a page into printer commands or OS print jobs. **Barcode encoders** become a small shared
library **`YFex.Barcodes`** (today the QR encoder is internal to YFex.UI and the enums are duplicated). The **controls**
(code editor, document view, workspace with live/manual preview, report and label designers) are YFex.UI, built on the
pieces that exist (`YIndent`, `YSuggestBox`, `YCommandBar`, `YPalette`, `YDesignSurface`, `YForm` inspector…). End users
composing reports is a **YFex.Studio** level, as page design is.

## 2. The family in one picture

```
 YFex core ─ types: Length, Money, ViewSpec/SortSpec/FilterSpec, MessageKey, FieldPath, Hash256; + BarcodeSymbology, QrErrorCorrection (⚑BC2)
    │
    ├── YFex.Barcodes ─ encoders: QR, DataMatrix, PDF417, Code128/GS1-128, EAN/UPC, ITF, Code39 → module matrices (⚑BC1)
    │
    ├── YFex.Documents ─ model (blocks, inlines, sections, frames) · styles · PageLength · layout → PageScene
    │      ├ .Fonts      OpenType read, measure, subset (managed; same bytes for layout, preview, PDF)
    │      ├ .Markdown   CommonMark + GFM reader/writer, source map
    │      ├ .Html       HTML (+ e-mail profile), WhatsApp/plain text writers
    │      ├ .Pdf        writer (PDF/A, fonts, links, outline, attachments), structure reader, page operations
    │      ├ .Pdf.Pdfium optional: view foreign PDFs (own LibraryImport over PDFium binaries)
    │      ├ .Docx       subset reader/writer, template slots
    │      ├ .Printing   bridge → YFex.Devices: page → printer language / OS print job
    │      └ .Editing    bridge → YFex.UI.Public: language services (Markdown, ZPL…), format commands, preview sources
    │
    ├── YFex.Devices ─ Peripherals.Printing: EscPos (exists) + Zpl, Epl, Dpl, Tspl builders/readers/status; printer profiles
    │
    └── YFex.Reports ─ ReportDefinition = DataPart + layouts {Print, Form, Template, Label, Screen}; runner; builder; generator
           ├ uses Expressions (bindings, template dialect), Cqrs + Capabilities (data), Documents (output), Barcodes
           ├ .Jobs / .Notifications / .Files bridges: schedules and delivery
           └ .Designer  headless design session (developer/admin); YFex.Studio wraps it for user reports

 YFex.UI ─ YCodeEditor · YDocumentView · YDocumentWorkspace · YReportDesigner (banded, form, label canvases) · YReportView
           (YFex.Avalonia.Code, YFex.Avalonia.Documents; plan YFex.UI/docs/plans/documents-and-reports)
```

## 3. What already exists and is reused

| Need | Existing piece | Change | Where |
|---|---|---|---|
| code/Markdown/JSON/XAML source editing | `YCodeEditor` **planned** (outline, ⚑CE1–CE20, data-and-logic 06) | detailed in the UI plan 01; languages added | UI plan 01 |
| indent guides "like a code editor" | `YIndent` (`IndentGuides`, `GuidePlacement`, highlight of the current scope) | the guide drawing extracted for the code editor | UI ⚑DE3 |
| completion, slash menu, field insertion | `YSuggestBox` + `SuggestionEngine` (ghost text, detail pane, ranking), `YCommandPalette` | list anchored at the caret | UI ⚑DE4 |
| expressions in text, conditions | YFex.Expressions (`Expr`, `ExprJson` JsonLogic-like form, `ExprText`, `If`, `Coalesce`, `Sum`/`Count` over lines, typed `ExprType`), `YConditionBuilder` | template dialect, format functions, record reader | ⚑DO25, RP3 |
| report data from screens | `YDataGrid.CurrentView` (`ViewSpec`) + `ExportCommand` seam (⚑DG28 ✅) | a report source reads it | ⚑RP2 |
| report data from the server | Cqrs invoker table, Capabilities `CapabilityUse.UserBuilt`, `[Readable]` records (Studio C3, built) | none | ⚑RP2 |
| screen-like report layouts | Studio `ScreenDefinition` (`DataSourceSet`, `ScreenTemplate.Dashboard`), `YDataView` (groups, cards, board, calendar) | one data-source shape shared with reports | ⚑RP2, RP8 |
| designer surface, palette, inspector | `YDesignSurface`/`IDesignHost`, `YPalette` looks, inspector on `YForm` (planned ⚑DZ1–DZ44) | geometric edits; canvas hosts | UI ⚑DE20–DE22 |
| charts in reports | core `IChartRenderer<TContext>`, `ChartFrame`, `BarLayoutEngine` (framework-neutral) | a renderer over `PageScene` | ⚑RP21 |
| QR codes | `YQrCode` + internal `QrEncoder`/`QrMatrix` (YFex.UI core `Drawing/QrEncoder.cs:42`) | moved to YFex.Barcodes | ⚑BC1 |
| receipt printing | YFex.Devices `EscPosBuilder`, `EscPosPrinter`, `MonochromeBitmap` (`FromGray8` with dithering), `PrinterEndpoint` (COM, TCP 9100, USB printer class, spooler RAW) | label languages beside it | ⚑LP1 |
| printer and device models | Devices `Catalog/Profiles/*.devprofile.json` (compiled, checked at build) | label printer profiles | ⚑LP8 |
| fonts | OFL faces Inter, Geist (+ Mono), IBM Plex Sans in `YFex.Avalonia/Assets/Fonts` | shared asset package | ⚑DO7 |
| physical lengths | core `Length` (decimal metres, 0.1 mm scale) | accepted at API edges; layout uses `PageLength` | ⚑DO5 |
| XML from typed models | `YFex.Xml` (XSD → generated POCOs, AOT serializer) | not used for DOCX (subset is small); used by Fiscal for XML attached to PDF/A-3 | ⚑DO20 |
| e-mail bodies | Notifications `HtmlBody`, texts from `IMessageCatalog` (⚑N15) | Markdown → HTML / WhatsApp text writers | ⚑DO18, DO19 |

Nothing for PDF, DOCX, Markdown parsing, page layout, label languages or reports exists in any YFex repository
(searched 2026-11-29: no `QuestPDF`, `PdfSharp`, `Markdig`, `OpenXml`, `SKDocument` reference; no ZPL code). The gallery's
code samples are Markdown files shown as plain text (`YFex.Avalonia.Gallery/Controls/GalleryCodeSamples.cs`): a first
in-house consumer.

## 4. Boundaries

1. **Documents knows no data.** A `Document` is the result: text, styles, pages. Binding to records, repeating rows and
   totals are Reports. Documents references only YFex core (and YFex.Barcodes).
2. **One model, many formats.** Readers turn a format into the model; writers turn the model into a format. Formats never
   convert to each other directly (Markdown → model → PDF), so N formats need N readers and N writers, not N².
3. **One layout, every output.** Preview, PDF, print and label raster all draw the same `PageScene` from the same font
   bytes. What the user sees in the preview is what the PDF and the printer get (01 §6).
4. **Printer languages are device protocols.** Encoding ZPL is YFex.Devices' job, as ESC/POS already is. Documents
   decides *what* to print; Devices decides *how the printer is told*.
5. **Foreign files are input, not our model's master.** A DOCX from Word or a PDF from a supplier is imported or viewed;
   our documents are edited at their source (Markdown, DOCX we wrote, report definition) and rendered again.
6. **Active content never runs.** PDF JavaScript, DOCX macros, embedded objects and remote images are ignored on read and
   never written. Images come from the image store by key, never fetched during a render.

## 5. Placement of each piece

| Piece | Package | Why there |
|---|---|---|
| `BarcodeSymbology`, `QrErrorCorrection` | YFex core | Devices (scanners, printers), UI, Barcodes, Documents and Fiscal name them; two `QrErrorCorrection` enums exist today (⚑BC2) |
| barcode encoders | `YFex.Barcodes` (new repo) | UI, Documents, Devices (image fallback) and Fiscal need them without referencing each other (⚑BC1) |
| model, styles, `PageLength`, layout, `PageScene`, contracts (`IFontSource`, `IImageSource`, `IDocumentReader`, `IDocumentWriter`) | `YFex.Documents` | one function: documents |
| OpenType reading, measuring, subsetting, font discovery per OS | `YFex.Documents.Fonts` | the layout and the PDF writer need it; heavy enough to be its own package |
| format readers and writers | `YFex.Documents.Markdown`, `.Html`, `.Pdf`, `.Docx` | each app references only the formats it uses |
| PDF viewing of foreign files | `YFex.Documents.Pdf.Pdfium` (optional, native) | the only third-party piece, behind an optional package (infrastructure rule) |
| page → printer commands, OS print jobs | `YFex.Documents.Printing` (+ `.Windows`, `.Linux`, `.MacOS`, `.Android`) | bridge Documents ↔ Devices; OS code in OS packages |
| language services, format commands, preview sources for editors | `YFex.Documents.Editing` | bridge to `YFex.UI.Public` (⚑CE4); the pattern of `YFex.Expressions.Logic` (⚑LB48) |
| ZPL/EPL/DPL/TSPL builders, readers, status, label printer profiles | YFex.Devices `Peripherals.Printing.*` namespaces, `Catalog/Profiles` | owner of printer protocols; Devices adds namespaces, not projects (its AGENTS.md) |
| report definitions, runner, builder, generator, design session | `YFex.Reports`, `.Generator`, `.Designer` (new repo) | one function: data → documents |
| scheduled runs, delivery | `YFex.Reports.Jobs`, `.Notifications`, `.Files` bridges | optional engines stay optional |
| user-built reports, revisions, enact | YFex.Studio (`YFex.Studio.Reports` or inside `.Designer`) | "screens and logic composed by end users" is Studio's meaning |
| controls | `YFex.Avalonia.Code`, `YFex.Avalonia.Documents` | UI plan ⚑DE16 |
