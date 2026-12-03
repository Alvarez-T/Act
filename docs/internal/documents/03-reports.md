# 03 — YFex.Reports: data → documents, labels and screens

> Part of the [documents family](README.md). Decisions **⚑RP1–RP23** (§12), all pending. Placement: its own repository
> (⚑DO2). The designer controls are in the UI plan ([04-designers](../../../../YFex.UI/docs/plans/documents-and-reports/04-designers.md)).

## 1. What a report is

The user, 2026-11-29: reports are designed "almost like pages, but they choose what data they get", and page and report
design may combine. So a report is **one data part and several layouts** over it:

```
                    ReportDefinition
   ┌──────────────── DataPart ────────────────┐      layouts (any number, each optional)
   │ Parameters  (a form: dates, store, …)    │ ──► Print     banded pages (header, groups, detail, totals, footer)
   │ Sources     (queries, grid view, record) │ ──► Form      fixed form with continuation pages (DANFE-like)
   │ Relations   (order → lines → batches)    │ ──► Template  Markdown or DOCX with {{ holes }} (letters, contracts)
   │ Computed    (Expr per row)               │ ──► Label     one label per row on label media (04)
   │ Groups, sorts, filters (core ViewSpec)   │ ──► Screen    interactive: a Studio screen on YDataView + charts
   │ Totals      (sum, count, running, page)  │
   └──────────────────────────────────────────┘
```

- **Page vs report:** a *page* edits records; a *report* reads a chosen data set and lays it out for reading, printing or
  sending. The **screen layout** is where they meet: the same data part shown interactively (sort, filter, drill-through)
  as a Studio screen, while the print layout of the same definition makes the PDF. A page can embed a report
  (`YReportView`, UI plan), and a print layout can embed page widgets that draw into a page scene (charts, a data view
  table).
- One definition can carry several layouts: "Sales by store" has a screen (dashboard), a print layout (PDF for the
  monthly meeting) and a template (the e-mail summary).

## 2. The definition (⚑RP1)

```csharp
// YFex.Reports — immutable, JSON (source-generated), revisioned (⚑RP23); keys are identities declared once
public sealed record ReportDefinition(
    ReportKey Key, DefinitionVersion Version,
    DataPart Data,
    ImmutableArray<ReportLayout> Layouts,                 // closed family: PrintLayout | FormLayout | TemplateLayout | LabelLayout | ScreenLayout
    ReportAudience Audience,                              // permission, who may run, export, print
    ImmutableDictionary<MessageKey, ImmutableDictionary<string, string>> Texts);   // dynamic texts per culture (Studio pattern)

public sealed record DataPart(
    ParameterSet Parameters,                              // shape → a generated or run-time form (Forms)
    ImmutableArray<DataSource> Sources,                   // closed family (§3.2) — shared with Studio's DataSourceSet (⚑RP2)
    ImmutableArray<Relation> Relations,
    ImmutableArray<ComputedField> Computed,               // Expr per row
    ViewSpec View,                                        // core: sort, filters, grouping of the main source
    ImmutableArray<TotalDefinition> Totals);
```

## 3. The data part

### 3.1 Parameters

A parameter set is a form shape (dates, a store picker, a customer suggest box), validated by YFex.Validation, shown by
`YForm` in the viewer. Developer reports declare a `[Form]` record; user reports build a run-time `FormShape` (Forms
extension field shapes, ⚑DZ30). Parameters are expressions' variables (`{"var":"$From"}`).

### 3.2 Sources (⚑RP2)

| Kind | What | Who may use it |
|---|---|---|
| `Query` | a Cqrs query by capability key, arguments bound from parameters; runs through the invoker table **as the caller** | developers; users when the query is opened to `CapabilityUse.UserBuilt` |
| `CurrentView` | the rows a data view shows now (`ViewSpec` from `YDataGrid.CurrentView`, ⚑DG28): "print this list as I see it" | everyone who sees the list |
| `Record` | the record a page shows (an `IReadableRecord<T>`): "print this order" | the page's developer |
| `Sample` | recorded or generated rows for the designer's preview | designer only |
| `File` | JSON or CSV through YFex.Files | developers, admins |
| `Sql` | SQL text through YFex.Data (its dialect services, ⚑CE6) | developers only, never users |
| app kinds | an extension point (`IReportSourceKind`) | per app |

Studio's `ScreenDefinition.Sources` (`DataSourceSet`, studio 02 §5) describes the same thing for screens; one shape for
both (Studio request, ⚑RP2) keeps "the same data for the screen and the PDF" true.

### 3.3 Shape and relations

Rows are typed records: `IReadableRecord<T>` (Validation `[Readable]`, built) for developer data, run-time shapes for
user data. Nested collections (an order's lines) come from the record itself or from a `Relation` between two sources by
key. The designer's fields tree is this shape.

### 3.4 Computed fields and bindings (⚑RP3)

Every value in a layout is an `Expr` (YFex.Expressions), bound **once per run** to the row shape by field id
(`RecordFieldReader<T>`, Studio ⚑C44 request) and compiled to an `ExprProgram`; per row, evaluation reads fields by id with
no allocation. `ExprText` shows them in the designer; `ExprJson` stores them.

### 3.5 Groups, sorts, filters (⚑RP4)

The main source's `ViewSpec` (core, exists: sort, search; filters and grouping by their DG phases) says the order. A
query that can group on the server (SQL `GROUP BY` through YFex.Data) gets the grouping in its `ViewSpec`; otherwise the
runner groups a sorted stream (one pass, no buffering of the whole set). Group keys are expressions; each group level
has its own header and footer bands.

### 3.6 Totals

`TotalDefinition(Key, Aggregate, Expr Value, TotalScope Scope, Expr? When)`: `Sum`, `Count`, `CountDistinct`, `Average`,
`Min`, `Max`, `First`, `Last`, running variants; scopes `Group(level)`, `Page`, `Report`. **Page totals and carried
totals** ("a transportar" / "transporte" on Brazilian forms: the running sum printed at the foot of a page and repeated at
the top of the next) are page-scope totals the layout resolves per page. Core `GroupSummary` (⚑DG20, planned) is the
shared shape for group results the screen layout also shows.

## 4. Layouts

### 4.1 Print layout (⚑RP5)

Bands, top to bottom: `ReportHeader`, `PageHeader`, `GroupHeader(1…n)`, `Detail`, `GroupFooter(n…1)`, `ReportFooter`,
`PageFooter`, plus `Background` (watermark, letterhead).

| Band option | Meaning |
|---|---|
| `CanGrow` / `CanShrink` | the band's height follows its content |
| `KeepTogether` | the band (or a group with its header) moves to the next page instead of splitting |
| `NewPage` before / after | group starts on a new page |
| `RepeatOnEveryPage` | a group header repeats when its group continues on a new page |
| `PrintWhen` | an `Expr` (a band only for orders with discounts) |
| `Columns` | detail in N columns (phone lists, labels on sheets) |

Items inside a band are placed absolutely (mm, snapped) or stacked (flow); both become `Frame`s in the document.

### 4.2 Fixed forms (⚑RP6)

A `FormLayout` is a page template of fixed regions (boxes with captions, as on a DANFE) plus one **detail region** that
holds the repeating lines. When the lines overflow, the runner continues on a **continuation page** with its own template
(a reduced header, the detail region taller) until the lines end; the last page gets the totals regions. Page "1/3"
fields and carried totals work as in §3.6. Fiscal builds DANFE, DANFE NFC-e (A4), DACTE and DAMDFE on this in its own
repository; nothing fiscal enters YFex.Reports (infrastructure rule).

### 4.3 Document templates (⚑RP7)

A Markdown or DOCX document with template holes ([§5](#5-templates-and-the-template-dialect-do25)). The runner fills it
per record (letters, contracts, quotes) or once with lists (`{{#each Lines}}` makes table rows). Output: the filled DOCX
(still editable in Word), Markdown/HTML (e-mail bodies) or PDF.

### 4.4 Label layout

One label per row on label media, copies per row by expression, N across: [04](04-labels-and-printers.md).

### 4.5 Screen layout (⚑RP8)

A Studio screen definition (template `Dashboard` or `List`) bound to the report's data part: `YDataView` with the groups
and totals, charts, filters from the parameters, drill-through to a record's page (NavigatR route) or to a sub-report.
It is designed in Studio's page design mode (⚑DZ), not in the report designer; the report designer links to it.

## 5. Templates and the template dialect (⚑DO25)

Owned by YFex.Expressions (request). One dialect everywhere text is bound to data:

```markdown
---
title: Quote {{ Number }}
---
# Quote {{ Number }} for {{ Customer.Name }}

Valid until **{{ ValidUntil:d }}**. {{#if Discount > 0}}Includes a {{ Discount:P0 }} discount.{{/if}}

| Item | Qty | Total |
|---|---:|---:|
{{#each Lines}}| {{ Name }} | {{ Quantity }} | {{ Total:C2 }} |
{{/each}}

**Total: {{ sum(Lines.Total):C2 }}**
```

- A hole is any expression the schema binds; `:format` is a .NET format string applied in the run's culture (`C2` with
  `Money` uses its currency). `{{#each}}` iterates a collection field; `{{#if}}…{{else}}…{{/if}}` uses an `Expr` condition.
- In DOCX, a hole can be literal `{{ … }}` text, a `MERGEFIELD`, or a content control tagged with the expression; Word
  splits runs unpredictably, so the reader joins runs of one paragraph before finding holes.
- Label templates use the same holes (04 §6).
- What Expressions must add: `ExprTemplate` (parse, bind, render with a culture, diagnostics with spans for the editor),
  `format`, `concat`/`&`, `padLeft`/`padRight` (fixed-width receipts), `join`, `text`.

## 6. Items in print, form and label layouts

| Item | Properties |
|---|---|
| Text | static text (message key) or a template; style; wrap, ellipsis, auto-shrink to a minimum size |
| Field | one `Expr` + format (shortcut of a one-hole text) |
| Image | image key or an `Expr` giving a key (product photo); fit |
| Barcode / QR | symbology, data `Expr`, module size, human-readable text (04 §8) |
| Line, box, ellipse | stroke, fill, corner radius |
| Table | columns from fields (the grid's column model when the source is `CurrentView`), header/footer rows, totals row |
| Chart | series from groups and totals, drawn through `IChartRenderer<SceneBuilder>` (⚑RP21) |
| Rich text | a Markdown block with holes (a terms paragraph inside a form) |
| Sub-report | another report over a related source, inside a band (⚑RP20) |
| Page fields | page n of m, printed at, printed by, report title |

Conditional formatting: rules `when Expr → style` per item (authored with `YConditionBuilder`); visibility: `Visible when`.

## 7. Developer reports (⚑RP9)

```csharp
// Before: each app hand-codes PDFs with a third-party library, or exports CSV and lets users format in Excel.

// After: a typed report in C# (no reflection: rows are [Readable] records; bindings compile to field-id readers)
[Report("sales.by-store")]                                       // identity declared once; generated ReportKeys.SalesByStore
public sealed partial class SalesByStoreReport : IReport<SalesByStoreParameters, SaleRow>
{
    public static void Define(ReportBuilder<SalesByStoreParameters, SaleRow> r) => r
        .Source(q => q.Query(SalesQueries.ByPeriod, a => a.Bind(x => x.From, p => p.From).Bind(x => x.To, p => p.To)))
        .GroupBy(s => s.Store.Name)
        .Total("store", Aggregate.Sum, s => s.Total, TotalScope.Group(1))
        .Print(PageSetup.A4(), p => p
            .PageHeader(b => b.Text(ReportText.SalesByStoreTitle, Styles.Title).Field(FieldKind.PrintedAt))
            .GroupHeader(1, b => b.Field(s => s.Store.Name, Styles.Heading2))
            .Detail(b => b.Row(s => s.Date, s => s.Customer.Name, s => s.Total))
            .GroupFooter(1, b => b.Total("store"))
            .PageFooter(b => b.PageNumberOfCount()))
        .Screen(ScreenTemplate.Dashboard);                          // optional interactive layout over the same data
}

// run
await reports.RenderAsync(ReportKeys.SalesByStore, parameters, ReportOutput.Pdf(stream), ct);
```

A report designed in the designer is a `.report.json` file in the project; the Reports generator compiles it into the same
typed code (bindings checked at build time, diagnostics on bad fields), the way compiled rules work and Studio ⚑C36
describes: the description stays the source of truth. Developers pick C# or the designer per report.

Cons: two authoring paths. They share one definition type and one runner, and the JSON is what the designer and Studio
write, so the C# builder is the only extra API.

## 8. Runs (⚑RP17, RP18)

```
 parameters ─► check (Validation) ─► fetch sources (Cqrs, as the caller) ─► bind + compile Exprs (once)
   ─► stream rows ─► group / total ─► bands → Document blocks (streamed) ─► layout → PageScene pages (streamed)
   ─► writer (PDF page by page | printer | preview) ─► snapshot (optional) ─► audit fact
```

- **Progressive preview:** the viewer shows page 1 while page 2 renders, with "page 37 of …" until the end.
- **Sample mode:** the designer runs on `Sample` rows (recorded from a real run, scrubbed by Privacy, or generated from the
  shape) so design never needs live data.
- **Cancellation:** a new parameter set or a closed viewer cancels the run.
- **Explain a value:** clicking a value in the preview shows its expression, its inputs and the row (a `YWhy` over the
  evaluation trace); later, not in the first phases.

## 9. User reports in Studio (⚑RP10)

Studio's levels apply to reports as they do to pages:

| Level | For reports |
|---|---|
| 1 overlay | on a developer report, where the developer allows it: logo, header texts, hide or reorder columns, a different page size; per scope, layered, lockable |
| 2 copy | copy a developer report into a scope's own definition and change it freely; same data part |
| 3 eject | the copy becomes C# for a developer (rare) |
| new | a report over catalog queries opened to `UserBuilt`, built in the designer |

Revisions, checks against the catalog, enact with permission, audit and revert are Studio's (`YFex.Revisions`). Reports
supplies the definition, the checks a definition must pass (fields exist, expressions bind, totals are valid) and the
design session (`YFex.Reports.Designer`, UI plan ⚑DE28).

## 10. Schedules and delivery (⚑RP12, RP13)

- **Schedule:** a Jobs template `reports.run` (report key, parameters, culture, output, delivery), admins create instances
  (cron in the scope's time zone, YFex.Time).
- **Delivery steps:** e-mail with the file attached (**Notifications lacks attachments**: request), a file store or partner
  folder (Files), a printer (Documents.Printing), an in-app notification with a link to the snapshot.
- **Snapshots:** `ReportSnapshot(ReportKey, Version, ParametersHash, Culture, OutputKey, Hash256, CreatedAt, CreatedBy)`
  kept per report's retention (fiscal outputs long, ad-hoc exports short), erasable through Privacy.

## 11. Security (⚑RP11, RP14, RP15)

- **Permissions:** run, export, print, reprint and design per report (Authorization); a report is a capability
  (`reports.<key>.run`) so the search bar, the command palette and AI find it with the same gate.
- **Run-as:** interactive runs as the caller (the server filters and masks what they may see); scheduled runs as the
  author with Studio's run-as (⚑C11: actor = author, real actor `report:{key}`, `ActorKind.Job`).
- **Privacy:** values masked for the caller stay masked in every output; export strips personal metadata (author names in
  XMP) unless asked; an optional watermark "printed by Ana · 29/11/2026 14:02"; samples scrubbed.
- **Audit:** run, export, print and reprint facts (report, parameters hash, output hash, who, where).

## 12. Decisions ⚑RP

| ⚑ | Topic | Proposal (recommended) | Rejected alternatives | Where |
|---|---|---|---|---|
| RP1 | Definition shape | one `ReportDefinition` = `DataPart` + several layouts (Print, Form, Template, Label, Screen) | a definition per output (data defined twice, drift) | §1–2 |
| RP2 | Data sources | closed kinds `Query` (as the caller), `CurrentView`, `Record`, `Sample`, `File`, `Sql` (developers only) + an app extension point; **one data-source shape shared with Studio's `DataSourceSet`** (Studio request) | free SQL for users; a report-only source list next to Studio's | §3.2 |
| RP3 | Bindings | `Expr` bound once per run by field id (`RecordFieldReader<T>`, Studio ⚑C44) and compiled; no reflection, no per-row allocation | path lookups per row; reflection | §3.4 |
| RP4 | Grouping and totals | server grouping when the query supports it, else one-pass grouping of a sorted stream; aggregates incl. running, page and carried totals; group results in core `GroupSummary` (⚑DG20) | buffering every row; totals as expressions over the whole set | §3.5–3.6 |
| RP5 | Print layout | banded (report/page/group headers and footers, detail, background) with grow/shrink, keep together, new page, repeat header, print when, columns | a free canvas without bands (no repeating structure) | §4.1 |
| RP6 | Fixed forms | `FormLayout`: fixed regions + one detail region + continuation page template + last-page regions | forcing forms into bands (DANFE's continuation pages do not fit) | §4.2 |
| RP7 | Document templates | Markdown and DOCX with the template dialect; DOCX holes as text, `MERGEFIELD` or tagged content controls; runs joined before matching | a separate mail-merge engine | §4.3, §5 |
| RP8 | Screen layout | a Studio screen bound to the report's data part, designed in Studio's page design mode; the report designer links to it | an interactive mode inside the report designer | §4.5 |
| RP9 | Developer reports | C# builder over typed rows **and** `.report.json` compiled by a Reports generator to the same typed code | JSON loaded at run time only (no build-time checks, reflection risk); C# only (no designer for developers) | §7 |
| RP10 | User reports | a Studio level (overlay, copy, eject, new) over catalog queries opened to `UserBuilt`; Reports supplies definition, checks and the design session | user reports outside Studio (a second revision and catalog system) | §9 |
| RP11 | Run-as | interactive as the caller; scheduled as the author through Studio's run-as (⚑C11) | a service account for all report runs | §11 |
| RP12 | Schedules and delivery | Jobs `reports.run`; delivery by Notifications (attachments: request), Files, printers, in-app link; bridges `YFex.Reports.Jobs`, `.Notifications`, `.Files` | a report scheduler inside Reports | §10 |
| RP13 | Snapshots | optional `ReportSnapshot` with retention per report and Privacy erasure; device cache for offline reprint (Persistence) | always keep everything; never keep | §10 |
| RP14 | Audit | run, export, print, reprint facts | logs only | §11 |
| RP15 | Discovery | each report is a capability with its parameter shape (search, palette, AI) | a report menu per app | §11 |
| RP16 | Culture | per run (`ReportRun.Culture`: the recipient's), texts from message keys or the dynamic layer | the server's culture | §2 |
| RP17 | Preview | progressive pages; sample mode in the designer; explain-a-value later | wait for the whole run | §8 |
| RP18 | Streaming | rows → blocks → pages → writer, bounded memory, cancellable | in-memory build | §8 |
| RP19 | Outputs per layout | Print/Form → PDF, print, raster; Template → DOCX, Markdown, HTML, chat text, PDF; Label → printer languages, PDF; Screen → interactive only | DOCX from banded layouts | 02 §5 |
| RP20 | Sub-reports | a band item over a related source | none (nested data only through tables) | §6 |
| RP21 | Charts | chart items drawn by the core chart layout through `IChartRenderer<SceneBuilder>` (same charts as `YChart`) | a second chart engine for paper | §6 |
| RP22 | New report wizard | data → fields → groups → totals → layout → style, on `YWizard` (UI plan) | an empty canvas only | UI 04 |
| RP23 | Revisions | report definitions as a `YFex.Revisions` kind (draft → check → enact → revert) | a report-only version store | §9 |
