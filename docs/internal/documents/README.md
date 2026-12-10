# YFex.Documents, YFex.Reports and label printing — Design

> Status: proposed 2026-11-29 · prefix ⚑DO1–DO33, ⚑RP1–RP24, ⚑LP1–LP15, ⚑BC1–BC4 · open 76 · next DO-P0
> Kind: infrastructure library family · Repos: YFex.Documents, YFex.Reports, YFex.Barcodes (proposed), YFex.Devices · Origin: 2026-11-29, the user asked for controls to edit and preview Markdown, PDF and DOCX, reports, and thermal-printer labels

## Now

- next: DO-P0 — spikes: managed font measuring, Avalonia glyph drawing from the font bytes, CommonMark spec runner, GDI printing
- waiting on user: ⚑DO1–DO31, ⚑RP1–RP24, ⚑LP1–LP15, ⚑BC1–BC4
- blocked: BC-P1 by ⚑BC2
- blocked: RP-P0, RP-P1 by ⚑DO25
- blocked: RP-P2 by ⚑RP12
- blocked: RP-P4 by ⚑RP2
- blocked: LP-P1 by ⚑LP1
- blocked: LP-P2 by ⚑LP8
- blocked: DO-P6 by ⚑DO13
- incoming: ⚑DO32 ← ⚑CH11, ⚑DO33 ← ⚑BL2

## Goal

Two libraries with one function each, plus printer languages in the existing device library. YFex.Documents owns what a
document is and how it looks: one model for flow text and fixed pages, styles, fonts, a paginating layout engine, a
`PageScene` display list every renderer draws, and readers/writers per format (Markdown, HTML, chat text, DOCX, PDF); it
references only YFex core. YFex.Reports owns data → document: one data part and several layouts (banded print, fixed form,
Markdown/DOCX template, label, screen) bound with YFex.Expressions. Printer languages (ZPL, EPL, DPL, TSPL) go to YFex.Devices,
barcode encoders to a small YFex.Barcodes.
Not: the editing and preview controls (YFex.UI, plan [documents-and-reports](../../../../YFex.UI/docs/plans/documents-and-reports/README.md));
end users composing reports (a YFex.Studio level); spreadsheets (⚑DO22).

## Files

| File | Answers |
|---|---|
| [01-model-and-layout.md](01-model-and-layout.md) | the document model, `PageLength`, styles, fonts, images, the layout engine, `PageScene`, incremental layout, determinism |
| [02-formats.md](02-formats.md) | Markdown, HTML and chat text, DOCX (write, read, templates), PDF (write, read, view, "editing a PDF"), the converter matrix |
| [03-reports.md](03-reports.md) | YFex.Reports: data part, layouts, bindings, groups and totals, fixed forms, template dialect, developer and user reports, runs, delivery, security |
| [04-labels-and-printers.md](04-labels-and-printers.md) | label model and media, printer languages and where they live, import of printer files, raw templates, preview at printer dots, office printing, barcodes |
| [05-phases.md](05-phases.md) | phases in order (DOCX second to last, PDF last) with done-when, spikes first, gates, cons and risks |
| [06-overview.md](06-overview.md) | the answer in one paragraph, the family in one picture, what exists and is reused, boundaries, placement of each piece |
| [07-decision-details.md](07-decision-details.md) | full text of the ⚑DO rows too long for a row |
| [decisions.md](decisions.md) | every ⚑DO, ⚑RP, ⚑LP and ⚑BC decision |
| [log.md](log.md) | what was decided and built, when |

## Phases

Order asked by the user (2026-11-29): PDF last, DOCX just before it (05 §1).

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| DO-P0 | planned | — | spikes: managed font measuring; Avalonia 12 glyph typeface from the font bytes drawn like our rasterizer; CommonMark spec runner; Windows GDI glyph printing | 05 §2 DO-P0 |
| BC-P1 | blocked 2026-12-05 by ⚑BC2 | DO-P0 | repo YFex.Barcodes, core enums moved, `YQrCode` on it | 05 §2 BC-P1 |
| DO-P1 | planned | BC-P1 | model, `PageLength`, styles, fonts, layout (paragraphs, lists, tables, images, frames), `PageScene`, rasterizer | 05 §2 DO-P1 |
| DO-P2 | planned | DO-P1 | Markdown reader/writer + source map; HTML (+ e-mail) and chat writers | 05 §2 DO-P2 |
| RP-P0 | blocked 2026-12-05 by ⚑DO25 | DO-P2 | repo YFex.Reports: definition, data part, bindings, groups and totals, print and form layouts, streaming runner to preview, raster and Windows print, C# builder | 05 §2 RP-P0 |
| RP-P1 | blocked 2026-12-05 by ⚑DO25 | RP-P0 | Markdown templates with the template dialect | 05 §2 RP-P1 |
| RP-P2 | blocked 2026-12-05 by ⚑RP12 | RP-P1 | capabilities per report, permissions, run-as, snapshots, audit; Jobs, Notifications and Files bridges | 05 §2 RP-P2 |
| RP-P3 | planned | RP-P2 | `.report.json` + Reports generator; `YFex.Reports.Designer` headless session | 05 §2 RP-P3 |
| RP-P4 | blocked 2026-12-05 by ⚑RP2 | RP-P3 | Studio user reports (levels 1, 2, new) through Revisions | 05 §2 RP-P4 |
| LP-P1 | blocked 2026-12-05 by ⚑LP1 | DO-P2 | Devices `Zpl` builder/reader/status; label media; ZPL writer and ESC/POS raster; ZPL import; Zebra profiles | 05 §2 LP-P1 |
| LP-P2 | blocked 2026-12-05 by ⚑LP8 | LP-P1 | `Epl`, `Dpl`, `Tspl` builders/readers; raw templates; Argox and TSC profiles; detection | 05 §2 LP-P2 |
| LP-P3 | planned | LP-P2 | Windows office printing from the page scene, page-printer queues, label sheets | 05 §2 LP-P3 |
| LP-P4 | planned | LP-P3 | on demand: CPCL over Bluetooth, SBPL, EZPL, IPL/Fingerprint, Brother | 05 §2 LP-P4 |
| DO-P3 | planned | DO-P2 | on demand: footnotes at the page foot, floats, columns, hyphenation, HarfBuzz shaper | 05 §2 DO-P3 |
| DO-P4 | planned | DO-P2 | DOCX subset writer and reader, kept unknown parts, import report, template slots | 05 §2 DO-P4 |
| RP-P5 | planned | DO-P4, RP-P1 | DOCX document templates and DOCX outputs of template layouts | 05 §2 RP-P5 |
| DO-P5 | planned | DO-P4 | PDF spikes, then the PDF writer: fonts, images, links, outline, XMP, PDF/A-2b and 3b, attachments, deterministic mode, tagged PDF/UA | 05 §2 DO-P5 |
| RP-P6 | planned | DO-P5, RP-P0 | PDF outputs for print and form layouts, PDF attachments in delivery, PDF/A-3 with an attached XML | 05 §2 RP-P6 |
| LP-P5 | planned | RP-P6, LP-P3 | printing through PDF: CUPS over IPP, Android `PrintManager`, iOS; label sheets as PDF | 05 §2 LP-P5 |
| DO-P6 | blocked 2026-12-05 by ⚑DO13 | LP-P5 | PDF reader (structure, text, attachments, forms), page operations and stamps, Pdfium rasterizer package | 05 §2 DO-P6 |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | lacks shared barcode enums | `Length` at API edges, `Money`/`Percentual` formatting in bindings, `ViewSpec`/`SortSpec`/`FilterSpec` and the planned `GroupSummary` (⚑DG20) for report data, `MessageKey` for texts, `FieldPath` for bindings, `Hash256` for snapshot hashes, `ICanonicalValue<T>` for definition hashes. Lacks shared barcode enums (duplicated today) | ⚑BC2, ⚑DO5 |
| core `Diagnostics` | used | probes: layout ms per page, pages, PDF bytes, font subset time, render queue, printer job time | — |
| YFex.Localization | used | culture of a run (numbers, dates, money), built-in texts ("Page {0} of {1}", "continued") as message keys in en and pt-BR, translator export of report texts, dynamic layer for user reports | ⚑RP16 |
| YFex.Validation | used | report definitions and parameters `[Validatable]`; `[Readable]` records (`IReadableRecord<T>`) as typed rows; generated JSON schemas drive the JSON language service | ⚑RP3, ⚑DE2 |
| YFex.Persistence | used | device cache of report snapshots for offline reprint; workspace layout and preview preferences per user | ⚑RP13 |
| YFex.Expressions | lacks a template dialect | bindings, computed fields, conditions, totals. Lacks a text template dialect (`{{ expr }}` holes, sections), format/concat/pad functions, a reader over `IReadableRecord<T>` (Studio ⚑C44), the completion API (⚑LB18) and language services (⚑CE7) | ⚑DO25, ⚑RP3 |
| YFex.State | used | design and workspace sessions keep drafts `[Undoable]`; models stay immutable | — |
| YFex.Rules | used | consumer: a decision table or a rule's "why" printed as a document; no engine change | — |
| YFex.Cqrs | used | report data through queries and the invoker table; report runs as cacheable queries; export and print as commands | ⚑RP2 |
| YFex.Messaging | fits | `ReportRendered` / `ReportFailed` events; thin clients ask the server to render through RPC | ⚑RP12 |
| YFex.NavigatR | used | drill-through from a report value to its record's page; preview popped out as a page | ⚑DE26 |
| YFex.Mvvm | lacks a workspace view-model base | a `DocumentWorkspaceViewModel` base (dirty, save, refresh, export) | ⚑DE7 |
| YFex.UI (+ Forms, DataGrid, design mode) | used | controls; parameters form from the report's parameter shape; `CurrentView` seam (UI plan ⚑DE rows) | — |
| YFex.Studio | better placement | users compose reports over catalog queries, per-scope revisions, enact, audit, overlays on developer reports (levels 1–3); data sources share `DataSourceSet` | ⚑RP2, ⚑RP10 |
| [YFex.Revisions](../revisions/README.md) (design) | used | report definitions as a revision kind (draft → check → enact → revert) | ⚑RP23 |
| YFex.Capabilities | used | each report is a capability (`reports.<key>.run`, parameter shape): search bar, command palette, AI; data sources listed from queries opened to `UserBuilt` | ⚑RP15 |
| YFex.Search | used | reports found through Capabilities; full-text search over documents' plain text later | ⚑RP15 |
| YFex.Authorization | used | per-report permission; export, print, reprint and design permissions; field access when it exists (⚑C19) | ⚑RP11 |
| YFex.Authentication | not used | identity comes through Authorization and Actors | — |
| YFex.Actors | used | "printed by" stamps, document author metadata, scheduled runs as `report:{key}` (⚑C11 pattern) | ⚑RP11 |
| YFex.Audit | used | runs, exports, prints, reprints (DANFE reprints are legally relevant) | ⚑RP14 |
| YFex.Privacy | used | masked values stay masked (server returns them masked); export strips personal metadata; snapshots follow retention and erasure; optional viewer watermark | ⚑RP13 |
| YFex.Logging | used | through core Diagnostics | — |
| YFex.Licensing | fits | designer, scheduled delivery and label printing as licensed modules through the Authorization hook | — |
| YFex.Tenancy | used | per-tenant logos, header texts and fonts; scope chain for report overlays | ⚑RP10 |
| YFex.CustomLogic | fits | a tenant-specific developer report in code replaces the base one | ⚑RP10 |
| YFex.Cryptography | lacks PDF signatures | PDF signatures (PAdES) as `YFex.Cryptography.Pdf`, like `.Xml` for XMLDSig; snapshot hashes | ⚑DO13 |
| YFex.Time | used | PDF/A creation dates, "printed at" on fiscal outputs from trusted time, schedule time zones | ⚑DO28 |
| YFex.Files (design) | used | output store, partner delivery of PDFs, template files; consumer of the design, no change | ⚑RP12 |
| YFex.Notifications | lacks attachments | e-mail with a report attached (attachments are missing today, notifications 01 inventory); bodies written from Markdown by Documents (HTML, WhatsApp, plain) | ⚑RP12, ⚑DO18, ⚑DO19 |
| YFex.Jobs | used | `reports.run` template: cron, parameters, history, retries | ⚑RP12 |
| YFex.Orchestration | not used | a render → approve → send chain is a Studio reaction or a flow, not a report feature | — |
| YFex.Resilience | used | printer and delivery retries, timeouts | ⚑LP14 |
| YFex.Devices | lacks label languages | label languages, page-printer queues, Bluetooth printer endpoints, label printer profiles | ⚑LP1, ⚑LP2, ⚑LP8, ⚑LP10 |
| YFex.Networking | fits | printer discovery on the LAN (TCP 9100 probe, SNMP Printer MIB for model and status; the SNMP client exists) | ⚑LP8 |
| YFex.Offline | fits | receipts, labels and NFC-e DANFE render on the device with no server; snapshots cached for offline reprint | ⚑RP13 |
| YFex.Installations | not used | which printer a terminal uses is a setting (Tenancy/Persistence), not installation identity | — |
| YFex.Hosting (design) | fits later | a site print-queue module | ⚑LP14 |
| YFex.Cluster (design) | not used | render work spreads through Jobs | — |
| YFex.Data | fits | developer-only SQL sources; server-side grouping through queries; snapshot store | ⚑RP2, ⚑RP4 |
| YFex.Backup | used | definitions and snapshots are tenant data in tenant backups | — |
| YFex.Xml | not used | see ⚑DO20; Fiscal uses it for the XML attached to PDF/A-3 | ⚑DO20 |
| YFex.Web | not used | no remote images during a render (boundary 6) | — |
| YFex.Inference (proposal) | fits | AI drafts a Markdown section, a report definition from a sentence, or summarizes a PDF, through Capabilities | — |
| YFex.Axamly | lacks a host-neutral completion engine | its `YFex.CompletionEngine` could back the AXAML language service if made host-neutral | ⚑DE2 |
| YFex.Automation | not used | legacy-system automation does not need documents | — |
| YFex.Security | not used | readers already refuse active content (boundary 6) | — |
| YFex.EventSourcing, Data.Placement, Provisioning, Installer, System, Profiling, AgentTelemetry, LoggY, Brain | not used | no document or report concern | — |
| Domain consumers (not changed) | used | consumer: **Fiscal**: DANFE (A4 fixed form with continuation pages), DANFE NFC-e on 80 mm ESC/POS and A4, DACTE/DAMDFE, NF-e XML attached to PDF/A-3; **Finance**: boletos with ITF barcode; **Farma** (reference only): shelf price labels | — |

## Requests

Each owner decides the shape.

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑BC2 | YFex core | — | `BarcodeSymbology` moved from YFex.Devices (`Peripherals/Scanners/BarcodeScan.cs:4`); one `QrErrorCorrection` replacing YFex.Devices `EscPosBuilder.cs:70` and YFex.UI core `QrErrorCorrection.cs:5` | yes (namespace moves in Devices and UI) | BC-P1 |
| ⚑BC1 | YFex.UI | — | `QrEncoder`/`QrMatrix` move to YFex.Barcodes; `YQrCode` draws a `BarcodeMatrix` | inside UI only (internal types) | BC-P1 |
| ⚑DO25, ⚑RP3 | YFex.Expressions | — | template dialect `ExprTemplate` (literal text + `{{ expr }}` holes with an optional `:format`, `{{#each}}`, `{{#if}}`); functions `format`, `concat` (or `&`), `padLeft`, `padRight`, `join`, `text`; `RecordFieldReader<T>` over `IReadableRecord<T>` (Studio ⚑C44); completion API (⚑LB18); language services (⚑CE7) | no (additive) | RP-P0, RP-P1 |
| ⚑LP1, ⚑LP2, ⚑LP8, ⚑LP10, ⚑LP13 | YFex.Devices | — | `Peripherals.Printing.Zpl` (builder, reader, status), then `.Epl`, `.Dpl`, `.Tspl`; label printer profiles in `Catalog/Profiles`; page printers in `IPrinterPortProvider`; Bluetooth printer endpoints | no (additive) | LP-P1 |
| ⚑RP12, ⚑DO18 | YFex.Notifications | — | attachments (file key, name, content type, size; per-channel limits); writers from Documents for HTML and chat bodies | no (additive) | RP-P2 |
| ⚑DO13 | YFex.Cryptography | — | `YFex.Cryptography.Pdf`: PAdES B-B / B-T signatures over the writer's byte ranges | no (new package) | DO-P6 |
| ⚑LP8 | YFex.Networking | — | printer discovery profile (9100 probe, SNMP Printer MIB) | no | LP-P2 |
| ⚑RP2, ⚑RP10 | YFex.Studio | — | user-built reports as a Studio level; one `DataSourceSet` with reports; recorded in the [Studio README](../studio/README.md) ecosystem fit | design change | RP-P4 |
| ⚑RP23 | [YFex.Revisions](../revisions/README.md) | — | report definitions as a revision kind | design change | RP-P4 |
| — | YFex.Axamly | — | a host-neutral package of `YFex.CompletionEngine` for an in-app AXAML language service (UI ⚑DE2) | maybe (package split) | — |
| — | YFex.UI | — | the controls and owner changes in the UI plan's §6 ([documents-and-reports](../../../../YFex.UI/docs/plans/documents-and-reports/README.md), ⚑DE rows) | see there | — |
