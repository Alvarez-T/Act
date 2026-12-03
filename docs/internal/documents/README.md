# YFex.Documents, YFex.Reports and label printing (design family)

> Status: **proposal** (2026-11-29), no code. Decisions **⚑DO1–DO33** (documents library and family placement, §8;
> ⚑DO32 asked by the YFex.UI chat plan, ⚑DO33 by the YFex.UI posts plans),
> **⚑RP1–RP23** (reports, [03](03-reports.md)), **⚑LP1–LP15** (labels and printers, [04](04-labels-and-printers.md)),
> **⚑BC1–BC4** (barcodes, [04 §8](04-labels-and-printers.md#8-barcodes-bc)): all **pending**; each row names the
> recommended option first. Prefixes `⚑DO`, `⚑RP`, `⚑LP`, `⚑BC` checked unused in `C:\Dev\YFex` on 2026-11-29.
> The UI controls are planned in [`YFex.UI/docs/plans/documents-and-reports`](../../../../YFex.UI/docs/plans/documents-and-reports/README.md)
> (⚑DE1–DE33).
>
> Origin: the user, 2026-11-29: controls to edit and preview **Markdown, PDF and DOCX**, and **reports**. Editing should
> reuse the planned code editor (with `YIndent`, our own expression dialects, JSON expressions, JSON, XAML…), the
> suggestion engine, `YCommandBar` and the other YFex.UI parts; preview can be live, on demand, manual, or preview only,
> editable or not. Check whether a library such as "YFex.Docs" is needed and where its boundary is; whether reports fit
> there; reports are designed almost like pages but choose their data, and page and report design may combine. Labels for
> **Zebra and other thermal printers** with their own languages, converting their files, maybe with YFex.Expressions.

| File | Holds |
|---|---|
| README | the family in one picture, what exists and is reused, packages and placement, ecosystem fit, requests to other libraries, decisions ⚑DO, phase summary |
| [01-model-and-layout](01-model-and-layout.md) | the document model (blocks, inlines, sections, frames), `PageLength`, styles, fonts, images, the layout engine, `PageScene` (what every renderer draws), incremental layout, determinism |
| [02-formats](02-formats.md) | Markdown, HTML and chat text, DOCX (write, read, templates), PDF (write, read, view, what "editing a PDF" means), what each format keeps and loses, the converter matrix |
| [03-reports](03-reports.md) | YFex.Reports: one data part, several layouts (print, document template, label, screen); data sources, bindings, groups and totals, fixed forms, the template dialect, developer and user reports, runs, schedules, delivery, security (⚑RP) |
| [04-labels-and-printers](04-labels-and-printers.md) | label model and media, printer languages (ZPL, EPL/PPLB, DPL/PPLA, TSPL…), where they live (YFex.Devices), import and conversion of printer files, raw templates with expressions, preview at printer dots, office printing, barcodes (⚑LP, ⚑BC) |
| [05-phases](05-phases.md) | phases in order (DOCX second to last, PDF last) with done-when, spikes first, gates, cons and risks |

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

## 6. Ecosystem fit

Every library in the [infrastructure map](../../agent/infrastructure-map.md); outcomes per
[ecosystem-fit §1](../../agent/rules/ecosystem-fit.md).

| Library | Outcome | Role or reason | ⚑ |
|---|---|---|---|
| YFex core | used; **lacks features** | `Length` at API edges, `Money`/`Percentual` formatting in bindings, `ViewSpec`/`SortSpec`/`FilterSpec` and the planned `GroupSummary` (⚑DG20) for report data, `MessageKey` for texts, `FieldPath` for bindings, `Hash256` for snapshot hashes, `ICanonicalValue<T>` for definition hashes. Lacks shared barcode enums (duplicated today) | BC2, DO5 |
| core `Diagnostics` | used | probes: layout ms per page, pages, PDF bytes, font subset time, render queue, printer job time | — |
| YFex.Localization | used | culture of a run (numbers, dates, money), built-in texts ("Page {0} of {1}", "continued") as message keys in en and pt-BR, translator export of report texts, dynamic layer for user reports | RP16 |
| YFex.Validation | used | report definitions and parameters `[Validatable]`; `[Readable]` records (`IReadableRecord<T>`) as typed rows; generated JSON schemas drive the JSON language service | RP3, DE2 |
| YFex.Persistence | used | device cache of report snapshots for offline reprint; workspace layout and preview preferences per user | RP13 |
| YFex.Expressions | used; **lacks features** | bindings, computed fields, conditions, totals. Lacks a text template dialect (`{{ expr }}` holes, sections), format/concat/pad functions, a reader over `IReadableRecord<T>` (Studio ⚑C44), the completion API (⚑LB18) and language services (⚑CE7) | DO25, RP3 |
| YFex.State | used (UI side) | design and workspace sessions keep drafts `[Undoable]`; models stay immutable | — |
| YFex.Rules | consumer | a decision table or a rule's "why" printed as a document; no engine change | — |
| YFex.Cqrs | used | report data through queries and the invoker table; report runs as cacheable queries; export and print as commands | RP2 |
| YFex.Messaging | fits | `ReportRendered` / `ReportFailed` events; thin clients ask the server to render through RPC | RP12 |
| YFex.NavigatR | used (UI) | drill-through from a report value to its record's page; preview popped out as a page | DE26 |
| YFex.Mvvm | used (UI); lacks a feature | a `DocumentWorkspaceViewModel` base (dirty, save, refresh, export) | DE7 |
| YFex.UI (+ Forms, DataGrid, design mode) | used; requests in the UI plan | controls; parameters form from the report's parameter shape; `CurrentView` seam | DE* |
| YFex.Studio | **better placement** for user reports | users compose reports over catalog queries, per-scope revisions, enact, audit, overlays on developer reports (levels 1–3); data sources share `DataSourceSet` | RP2, RP10 |
| YFex.Revisions (design) | used | report definitions as a revision kind (draft → check → enact → revert) | RP23 |
| YFex.Capabilities | used | each report is a capability (`reports.<key>.run`, parameter shape): search bar, command palette, AI; data sources listed from queries opened to `UserBuilt` | RP15 |
| YFex.Search | used; fits later | reports found through Capabilities; full-text search over documents' plain text later | RP15 |
| YFex.Authorization | used | per-report permission; export, print, reprint and design permissions; field access when it exists (⚑C19) | RP11 |
| YFex.Authentication | not a fit | identity comes through Authorization and Actors | — |
| YFex.Actors | used | "printed by" stamps, document author metadata, scheduled runs as `report:{key}` (⚑C11 pattern) | RP11 |
| YFex.Audit | used | runs, exports, prints, reprints (DANFE reprints are legally relevant) | RP14 |
| YFex.Privacy | used | masked values stay masked (server returns them masked); export strips personal metadata; snapshots follow retention and erasure; optional viewer watermark | RP13 |
| YFex.Logging | through core Diagnostics | — | — |
| YFex.Licensing | fits | designer, scheduled delivery and label printing as licensed modules through the Authorization hook | — |
| YFex.Tenancy | used | per-tenant logos, header texts and fonts; scope chain for report overlays | RP10 |
| YFex.CustomLogic | fits | a tenant-specific developer report in code replaces the base one | RP10 |
| YFex.Cryptography | fits; **lacks a feature** | PDF signatures (PAdES) as `YFex.Cryptography.Pdf`, like `.Xml` for XMLDSig; snapshot hashes | DO13 |
| YFex.Time | used | PDF/A creation dates, "printed at" on fiscal outputs from trusted time, schedule time zones | DO28 |
| YFex.Files (design) | used | output store, partner delivery of PDFs, template files; consumer of the design, no change | RP12 |
| YFex.Notifications | used; **lacks a feature** | e-mail with a report attached (attachments are missing today, notifications 01 inventory); bodies written from Markdown by Documents (HTML, WhatsApp, plain) | RP12, DO18, DO19 |
| YFex.Jobs | used | `reports.run` template: cron, parameters, history, retries | RP12 |
| YFex.Orchestration | not a fit now | a render → approve → send chain is a Studio reaction or a flow, not a report feature | — |
| YFex.Resilience | used | printer and delivery retries, timeouts | LP14 |
| YFex.Devices | used; **lacks features** | label languages, page-printer queues, Bluetooth printer endpoints, label printer profiles | LP1, LP2, LP8, LP10 |
| YFex.Networking | fits | printer discovery on the LAN (TCP 9100 probe, SNMP Printer MIB for model and status; the SNMP client exists) | LP8 |
| YFex.Offline | fits | receipts, labels and NFC-e DANFE render on the device with no server; snapshots cached for offline reprint | RP13 |
| YFex.Installations | not a fit | which printer a terminal uses is a setting (Tenancy/Persistence), not installation identity | — |
| YFex.Hosting (design) | fits later | a site print-queue module | LP14 |
| YFex.Cluster (design) | not a fit | render work spreads through Jobs | — |
| YFex.Data | fits | developer-only SQL sources; server-side grouping through queries; snapshot store | RP2, RP4 |
| YFex.Backup | used indirectly | definitions and snapshots are tenant data in tenant backups | — |
| YFex.Xml | considered, not used for DOCX | see ⚑DO20; Fiscal uses it for the XML attached to PDF/A-3 | DO20 |
| YFex.Web | not a fit | no remote images during a render (boundary 6) | — |
| YFex.Inference (proposal) | fits | AI drafts a Markdown section, a report definition from a sentence, or summarizes a PDF, through Capabilities | — |
| YFex.Axamly | fits; lacks a feature | its `YFex.CompletionEngine` could back the AXAML language service if made host-neutral | DE2 |
| YFex.Automation | not a fit | legacy-system automation does not need documents | — |
| YFex.Security | not a fit | readers already refuse active content (boundary 6) | — |
| YFex.EventSourcing, Data.Placement, Provisioning, Installer, System, Profiling, AgentTelemetry, LoggY, Brain | not a fit | no document or report concern | — |
| Domain consumers (not changed) | consumer | **Fiscal**: DANFE (A4 fixed form with continuation pages), DANFE NFC-e on 80 mm ESC/POS and A4, DACTE/DAMDFE, NF-e XML attached to PDF/A-3; **Finance**: boletos with ITF barcode; **Farma** (reference only): shelf price labels | — |

## 7. Requests to other libraries

| Library | Change | Breaking | ⚑ | Needed by |
|---|---|---|---|---|
| YFex core | `BarcodeSymbology` moved from YFex.Devices (`Peripherals/Scanners/BarcodeScan.cs:4`); one `QrErrorCorrection` replacing YFex.Devices `EscPosBuilder.cs:70` and YFex.UI core `QrErrorCorrection.cs:5` | yes (namespace moves in Devices and UI) | BC2 | BC-P1 |
| YFex.UI | `QrEncoder`/`QrMatrix` move to YFex.Barcodes; `YQrCode` draws a `BarcodeMatrix` | inside UI only (internal types) | BC1 | BC-P1 |
| YFex.Expressions | template dialect `ExprTemplate` (literal text + `{{ expr }}` holes with an optional `:format`, `{{#each}}`, `{{#if}}`); functions `format`, `concat` (or `&`), `padLeft`, `padRight`, `join`, `text`; `RecordFieldReader<T>` over `IReadableRecord<T>` (Studio ⚑C44); completion API (⚑LB18); language services (⚑CE7) | no (additive) | DO25, RP3 | RP-P0, RP-P1 |
| YFex.Devices | `Peripherals.Printing.Zpl` (builder, reader, status), then `.Epl`, `.Dpl`, `.Tspl`; label printer profiles in `Catalog/Profiles`; page printers in `IPrinterPortProvider`; Bluetooth printer endpoints | no (additive) | LP1, LP2, LP8, LP10, LP13 | LP-P1… |
| YFex.Notifications | attachments (file key, name, content type, size; per-channel limits); writers from Documents for HTML and chat bodies | no (additive) | RP12, DO18 | RP-P2 |
| YFex.Cryptography | `YFex.Cryptography.Pdf`: PAdES B-B / B-T signatures over the writer's byte ranges | no (new package) | DO13 | DO-P6 |
| YFex.Networking | printer discovery profile (9100 probe, SNMP Printer MIB) | no | LP8 | LP-P2 |
| YFex.Studio | user-built reports as a Studio level; one `DataSourceSet` with reports; record in Studio README §6–§8 | design change | RP2, RP10 | RP-P4 |
| YFex.Revisions (design) | report definitions as a revision kind | design change | RP23 | RP-P4 |
| YFex.Axamly | a host-neutral package of `YFex.CompletionEngine` for an in-app AXAML language service | maybe (package split) | DE2 | later |
| YFex.UI | the controls and owner changes in the UI plan §6 | see there | DE* | DE-P0… |

## 8. Decisions ⚑DO (library and family)

Reports are ⚑RP in [03](03-reports.md), labels ⚑LP and barcodes ⚑BC in [04](04-labels-and-printers.md), controls ⚑DE in
the UI plan. All pending.

| ⚑ | Topic | Proposal (recommended) | Rejected alternatives | Where |
|---|---|---|---|---|
| DO1 | Library name | **`YFex.Documents`**: every repository has a `docs/` folder and "check the docs" means documentation, so "YFex.Docs" would be ambiguous in search and speech; full words match the other names (Notifications, Installations) | `YFex.Docs` (the user's working name); `YFex.Document` | §1 |
| DO2 | Where reports live | **own repository `YFex.Reports`**: a different function (data → documents) with heavier references (Expressions, Cqrs, Capabilities, bridges to Jobs/Notifications/Files) than Documents (core only); layout hooks it needs become public Documents API | package `YFex.Documents.Reports` in the Documents repo (one repo, but the boundary blurs); inside YFex.Studio (developers need reports without Studio) | §1, 03 |
| DO3 | Documents' references | YFex core and YFex.Barcodes only; no Localization (culture comes as `CultureInfo`), no UI | referencing Localization or Expressions (pulls framework layers into Notifications and Fiscal) | §4 |
| DO4 | Model | immutable tree with stable node ids and a closed `DocumentEdit` record family (the `ConditionModel`/`ConditionEditor` and `DesignEdit` pattern); edits return a new document | a mutable DOM with change events (undo and source maps harder) | 01 §2 |
| DO5 | Layout unit | **`PageLength`**: a `long` count of EMUs (1/914 400 inch), exact for mm, cm, pt, in, DOCX twips, 300/600 dpi and 8/12 dots per mm (203/300 dpi heads); generic math; implicit from core `Length` | core `Length` (decimal metres, 0.1 mm: too coarse for glyph positions, slow on the hot path); `double` points (drift across unit round trips) | 01 §3 |
| DO6 | Text engine | own managed OpenType reader, measurer and subsetter (`YFex.Documents.Fonts`): the same font bytes give the layout, the preview and the PDF, on servers and devices, AOT and no native code; simple shaping (kerning, optional ligatures) for Latin, Greek, Cyrillic; complex scripts through an optional HarfBuzz shaper later | Avalonia's text layout (no Avalonia on servers; preview ≠ PDF); SkiaSharp/HarfBuzzSharp everywhere (native libraries on servers and handhelds) | 01 §5 |
| DO7 | Bundled fonts | one asset package (`YFex.Fonts`) with the OFL faces now in `YFex.Avalonia/Assets/Fonts` plus a serif (IBM Plex Serif), referenced by YFex.Avalonia and YFex.Documents so documents render the same on every machine | each package ships its own copies; relying on system fonts (output differs per machine) | 01 §5 |
| DO8 | What renderers draw | **`PageScene`**: per page, a display list of glyph runs (font, glyph ids, positions, text, source range), paths, images, links, barcodes (symbology + data, so printers can use native commands), and structure tags; every renderer consumes it | each renderer walking the model (each would paginate differently) | 01 §6 |
| DO9 | Flow and pages | one engine: `Pages` (sections with page setup), `Flow` (one page of viewport width and unbounded height, for reading Markdown and e-mail-like text), `Roll` (fixed width, height grows: receipts, roll labels) | a separate flow renderer for Markdown | 01 §7 |
| DO10 | Incremental layout | block results cached by (node id, version, width, style hash); pagination restarts at the first page the change touches; layout runs off the UI thread and is cancellable | full re-layout per keystroke | 01 §8 |
| DO11 | Images | referenced by key through `IImageSource` (bytes + type); JPEG passed through to PDF; PNG decoded managed (`ZLibStream`); SVG subset later | file paths or URLs in the model; an image library dependency | 01 §4.4 |
| DO12 | Raster output | own managed scanline rasterizer: 8-bit anti-aliased for thumbnails, exact dots for labels, then `MonochromeBitmap.FromGray8` (Devices, exists) for 1-bit with dithering | SkiaSharp on servers (native); rasterizing through PDFium (only viewing needs it) | 01 §6.3 |
| DO13 | PDF writer | own `YFex.Documents.Pdf`: PDF 1.7, Type0/Identity-H fonts with ToUnicode (selectable, searchable text), subsets, JPEG/Flate images, links, outline from headings, XMP, **PDF/A-2b and 3b**, file attachments (NF-e XML in a DANFE), deterministic mode; tagged PDF/UA, encryption and signatures (through YFex.Cryptography) later | QuestPDF (community license gated by revenue, excludes public sector and listed companies); SkiaSharp `SKDocument` (no structure tags in its API; text measured by Skia); PdfSharp (its own layout model, no reuse of our scene) | 02 §4 |
| DO14 | Viewing foreign PDFs | contract `IPdfRasterizer`; optional `YFex.Documents.Pdf.Pdfium` with our own `LibraryImport` bindings over the published PDFium binaries (BSD-style license; Windows, Linux, macOS, Android, iOS); our own PDFs never need it (the preview draws the scene) | an own full PDF renderer (years of work); MuPDF (AGPL); platform renderers only (Windows.Data.Pdf, Android PdfRenderer, PDFKit: three code paths, no Linux) | 02 §4.4 |
| DO15 | What "editing a PDF" means | our documents are edited at their source and rendered again; foreign PDFs get page operations (merge, split, rotate, reorder, delete), stamps and watermarks, form filling, annotations and flattening, written as incremental updates; no editing of a foreign page's text | in-place text editing of foreign PDFs (fragile, breaks signatures and PDF/A) | 02 §4.5 |
| DO16 | Markdown engine | own CommonMark 0.31 + GFM reader and writer, tested against the spec's examples (the spec is the test suite), with a source map and incremental re-parse by block | Markdig (BSD-2, mature) behind an optional package: cheaper to adopt, but the model mapping, source map and incremental parse are ours anyway | 02 §1 |
| DO17 | Markdown dialect | GFM (tables, task lists, strikethrough, autolinks) + footnotes, heading ids, GitHub alerts (`> [!NOTE]`), front matter (a YAML subset: scalars, lists, one level of maps), template holes from ⚑DO25; raw HTML shown as text except an allowlist mapped to the model (`<br>`, `<sub>`, `<sup>`, `<kbd>`, `<u>`); math and diagrams later | full raw HTML (security, no native preview); no front matter | 02 §1.2 |
| DO18 | HTML writer | semantic HTML plus an **e-mail profile** (inline styles, table layout) that Notifications uses for `HtmlBody`; no general HTML reader, only a sanitizing clipboard reader later | Notifications writing its own HTML | 02 §2 |
| DO19 | Chat text writers | the same model written for WhatsApp (`*bold*`, `_italic_`, `~strike~`, monospace), plain text and SMS, so one Markdown template serves every channel | per-channel templates | 02 §2.2 |
| DO20 | DOCX engine | own subset reader/writer over `ZipArchive` + `XmlReader`/`XmlWriter` (AOT); parts it does not understand are kept on round trip and listed in the import report | DocumentFormat.OpenXml (MIT, very large, trimming risk); YFex.Xml models generated from the ECMA-376 schemas (thousands of types for a small subset) | 02 §3 |
| DO21 | Foreign DOCX fidelity | import + our layout (close, not Word-identical), stated in the UI; an optional server converter (LibreOffice headless) only when a real case needs exact output | promising Word-identical layout | 02 §3.4 |
| DO22 | Spreadsheets | out of scope now; report data exports through a tabular seam later (CSV first; XLSX as its own package or library) | building XLSX now | 02 §6 |
| DO23 | Converter matrix | every conversion is reader → model → writer; the UI offers only pairs whose loss is acceptable and shows what is lost (02 §5) | direct converters per pair | 02 §5 |
| DO24 | Styles | own `StyleSheet` in print units (pt, mm) with named paragraph, character and table styles; a `DocumentTheme` derived from the app's brand (font family of the theme, accent color), not from UI tokens (screens and paper differ) | documents styled by UI tokens | 01 §4.3 |
| DO25 | Template dialect | owned by **YFex.Expressions** (one owner for every expression language, as ⚑XS1): `ExprTemplate` = text with `{{ expr }}` holes and an optional C#-style `:format` (`{{ Total:C2 }}`), sections `{{#each Lines}}…{{/each}}` and `{{#if expr}}…{{else}}…{{/if}}`; used by Markdown templates, DOCX fields, label variables and report text items; Localization placeholders stay for UI and notification texts | Mustache/Handlebars/Liquid (a second language with other semantics); Localization placeholders (no expressions, no loops) | 03 §5 |
| DO26 | Fields resolved at layout | page number, page count, section page, date, title, "continued" markers as inline fields the layout resolves (two passes only when the page count's width changes) | page numbers typed as text | 01 §4.2 |
| DO27 | Accessibility of output | headings, lists, tables, alternative texts and reading order are in the model from the start; tagged PDF (PDF/UA-1) in DO-P5 without model changes | tags added later by guessing | 01 §6, 02 §4 |
| DO28 | Determinism | same input and fonts → same bytes (fixed object ids, no clock unless asked; creation date from YFex.Time when PDF/A needs one) for golden tests, hashes and signatures | timestamps and random ids by default | 01 §9 |
| DO29 | Large outputs | streaming: report rows → pages → PDF written page by page with bounded memory; the preview shows pages as they finish | building the whole document in memory | 01 §8, 03 §8 |
| DO30 | Package names | `YFex.Documents`, `.Fonts`, `.Markdown`, `.Html`, `.Pdf`, `.Pdf.Pdfium`, `.Docx`, `.Printing` (+ OS packages), `.Editing`; generators `.Generator` (atlas F16) | one package with every format | §5 |
| DO31 | Editor bridges | language services (Markdown, front matter, ZPL/EPL/TSPL/DPL), format commands and preview sources in `YFex.Documents.Editing`, implementing the code editor's `ILanguageService` (⚑CE4, `YFex.UI.Public`) | each format package referencing UI.Public; services written inside YFex.UI | §5 |
| DO32 | Chat text (asked by the YFex.UI chat plan, [chat README](../../../../YFex.UI/docs/plans/chat/README.md) ⚑CH11, 2026-11-29) | `YFex.Documents.Markdown` reads chat Markdown (paragraphs, lists, tables, code fences, links, emphasis; no raw HTML) into the document model, and a bridge implements the chat's `IChatTextRenderer` seam (`YFex.UI.Public`) by drawing that flow with `YDocumentView Flow`; streaming answers render once complete | a Markdown parser inside YFex.UI; chat answers as plain text forever | 02 |
| DO33 | Articles (asked by the YFex.UI posts plans, [posts README](../../../../YFex.UI/docs/plans/posts/README.md) ⚑BL2, BL6, BL7, BL17, 2026-11-29) | interactive blocks (gallery, video, embedded post, poll, a view the app names) are model blocks with an alternative text that the layout lays out as **reserved boxes** of a known or measured size, for the viewer to fill with real controls (UI ⚑DE34); heading anchors (stable slugs) in the outline; word count and reading time; the HTML writer emits the blocks as `figure`/`picture`/`video` and the anchors as ids | articles rendered by a second, control-based renderer in YFex.UI; no interactive blocks in documents | 01, 02 |

## 9. Phases (summary; done-when in [05](05-phases.md))

Order asked by the user (2026-11-29): **PDF last, DOCX just before it.** Everything before them works with the screen
preview, Markdown, HTML, chat text, label printers and Windows printing, which need neither format.

| Step | Phase | Builds |
|---|---|---|
| 1 | DO-P0 | spikes: managed font measuring; Avalonia 12 glyph typeface from the font bytes, drawn identically to our rasterizer; CommonMark spec runner; Windows GDI glyph printing |
| 2 | BC-P1 | YFex.Barcodes, core enums moved, `YQrCode` on it |
| 3 | DO-P1 | model, `PageLength`, styles, fonts, layout (paragraphs, lists, tables, images, frames), `PageScene`, rasterizer |
| 4 | DO-P2 | Markdown reader/writer + source map; HTML (+ e-mail) and chat writers |
| 5 | RP-P0…RP-P4 | reports: definition + builder + runner (banded, fixed forms) to preview, print and raster → Markdown templates → delivery (HTML e-mail, files, printers) → designer session + generator → Studio user reports |
| 6 | LP-P1…LP-P4 | labels: ZPL (Devices) + label model + raster + import → EPL/DPL/TSPL + raw templates + profiles → Windows office printing + label sheets → more languages, handhelds |
| 7 | DO-P3 | layout extras on demand: footnotes at the page foot, floats, columns, hyphenation, HarfBuzz shaper |
| 8 | **DO-P4 DOCX** | DOCX subset writer and reader, template slots; with it RP-P5 (DOCX templates) and the UI's DOCX phase (DE-P8) |
| 9 | **DO-P5 PDF writer** | PDF spikes first (external PDF/A validator, preview = PDF pixel for pixel), then fonts, images, links, outline, metadata, PDF/A-2b/3b, attachments, deterministic, tagged PDF; with it RP-P6 (PDF outputs) and LP-P5 (printing through PDF on Linux, macOS, Android, iOS) |
| 10 | **DO-P6 PDF reader and viewer** | structure reader, page operations, Pdfium viewer package, signatures request; with it the UI's PDF phase (DE-P9) |
| UI | DE-P0…DE-P9 | in the UI plan, each after the library phase it draws; DE-P8 DOCX and DE-P9 PDF last |
