# 02 — Formats: Markdown, HTML and chat text, DOCX, PDF

> Part of the [documents family](README.md). Decisions ⚑DO13–DO23 ([decisions.md](decisions.md)). Every format is a reader into the model,
> a writer out of it, or both (06 §4 boundary 2).

| Format | Reader | Writer | Editable in our controls | Package |
|---|---|---|---|---|
| Markdown | yes (CommonMark + GFM + extensions) | yes (normalized) | source (code editor) and visual (document editor) | `.Markdown` |
| HTML | clipboard paste only (later, sanitizing) | yes (semantic + e-mail profile) | no (output) | `.Html` |
| WhatsApp / plain / SMS text | no | yes | no (output) | `.Html` |
| DOCX | subset | subset | visual editor (subset), template slots | `.Docx` |
| PDF | structure, text, attachments, form fields; pages through `IPdfRasterizer` | yes (from the scene) | ours: at the source; foreign: page operations, forms, annotations | `.Pdf`, `.Pdf.Pdfium` |
| ZPL, EPL, DPL, TSPL | yes (labels, [04](04-labels-and-printers.md)) | yes | source (code editor) and label designer | Devices + `.Printing` |

## 1. Markdown (⚑DO16, DO17)

### 1.1 Engine

- Block parser (CommonMark's two-phase algorithm: block structure, then inlines), one pass over lines, spans over the
  source text (no copies until a node is built).
- **Source map:** every block and inline keeps its source span (line, column, length). The workspace uses it to sync
  scrolling, put the caret in the source when a preview line is clicked, and show diagnostics at the right place.
- **Incremental re-parse:** an edit re-parses from the start of the block that holds it to the first block boundary that
  matches the old parse; untouched blocks keep their node ids (the layout cache keeps their lines).
- **Writer:** model → Markdown in a normalized style (ATX headings, `-` bullets, `1.` lists, pipe tables, fenced code with
  `~~~` or backticks), used by the visual editor's "save as Markdown" and by conversions.
- **Tests:** the CommonMark 0.31 spec examples and the GFM extension examples run as the test suite; round trip
  (read → write → read gives the same model).

### 1.2 Dialect

| Feature | Status | Model |
|---|---|---|
| CommonMark core | yes | blocks and inlines |
| GFM tables, task lists, strikethrough, autolinks | yes | `Table`, `ListItem.Checked`, `Text` style, `Link` |
| footnotes `[^1]` | yes | `FootnoteRef` + footnote blocks (laid out at the page foot in DO-P3; at the end before) |
| heading ids `{#id}` and auto ids | yes | `Heading.Anchor` (links inside the document, PDF outline) |
| GitHub alerts `> [!NOTE]`, `[!TIP]`, `[!IMPORTANT]`, `[!WARNING]`, `[!CAUTION]` | yes | `Callout(kind)` |
| front matter (`---` YAML subset: scalars, lists, one level of maps) | yes | `DocumentInfo` (title, author, language) + a property bag for templates |
| template holes `{{ expr }}`, `{{#each}}`, `{{#if}}` | with Reports | kept as text by the reader; Reports binds them ([03 §5](03-reports.md#5-templates-and-the-template-dialect-do25)) |
| raw HTML | escaped as text, except `<br>`, `<sub>`, `<sup>`, `<kbd>`, `<u>` mapped to the model | never executed or embedded |
| math (`$…$`), diagrams (mermaid) | later | — |

## 2. HTML and chat text (⚑DO18, DO19)

### 2.1 HTML

- **Semantic profile:** `<h1>`…, `<p>`, `<ul>`/`<ol>`, `<table>` with `<thead>`, `<figure>`, `<pre><code class="language-x">`,
  classes per style key; an optional style sheet from the `StyleSheet`. Used for Blazor flow previews and export.
- **E-mail profile:** inline `style` attributes, table-based layout, images by `cid:` references or absolute URLs the
  caller gives, a plain-text alternative from §2.2. This is what Notifications puts in `HtmlBody` (README#ecosystem-fit).

### 2.2 Chat and plain text

| Writer | Bold | Italic | Strike | Code | Lists | Links |
|---|---|---|---|---|---|---|
| WhatsApp | `*x*` | `_x_` | `~x~` | ```` ```x``` ```` | `- ` / `1. ` | text + URL |
| plain (SMS, logs, search index) | as is | as is | as is | as is | `- ` / `1. ` | text (URL) |

One Markdown template written once becomes the e-mail, the WhatsApp text and the SMS of a notification.

## 3. DOCX (⚑DO20, DO21)

### 3.1 Subset

| Part | Read | Write |
|---|---|---|
| `document.xml` paragraphs and runs: bold, italic, underline, strike, color, highlight, font, size, super/subscript | yes | yes |
| `styles.xml` paragraph/character/table styles, defaults, `basedOn` | yes | yes |
| `numbering.xml` bullets and numbered lists, levels | yes | yes |
| hyperlinks, bookmarks | yes | yes |
| tables: grid, widths, merges, borders, shading, repeated header rows | yes | yes |
| inline pictures (DrawingML) | yes | yes |
| floating pictures and text boxes (anchors) | as inline, reported | later |
| sections: page size, margins, orientation, columns, headers/footers (first, even) | yes | yes |
| page and section breaks | yes | yes |
| fields: `PAGE`, `NUMPAGES`, `DATE`, `MERGEFIELD` | yes (MERGEFIELD → template hole) | yes |
| content controls (SDT) | yes (template slots by tag) | yes |
| footnotes, endnotes | later | later |
| comments, tracked changes | tracked changes read as accepted (import report says so); comments skipped | no |
| macros (`.docm`), OLE objects, ActiveX | refused / skipped (06 §4 boundary 6) | never |

Parts the reader does not understand are kept and written back unchanged when a DOCX template is filled, so a company's
letterhead with shapes we do not model survives a mail merge.

### 3.2 Templates

A Word document with `MERGEFIELD Customer.Name` fields, content controls tagged `{{ Customer.Name }}`, or literal
`{{ … }}` text becomes a Reports document template ([03 §5](03-reports.md#5-templates-and-the-template-dialect-do25)):
fill → DOCX (still editable) or → PDF through our layout.

### 3.3 Import report

Every import returns `ImportResult(Document, SourceMap?, ImportReport)`; the report lists what was approximated or
dropped (floating shape shown inline, tracked changes accepted, unknown field kept as text) with the part and element.
The workspace shows it as problems.

### 3.4 Fidelity (⚑DO21)

A foreign DOCX shown in our viewer is close to Word, not identical (Word's line breaking, compatibility options and
kerning are its own). The viewer says "Preview — layout may differ from Word" for imported DOCX. When a customer needs
exact output of foreign office files, an optional server converter (`IDocumentConverter`, LibreOffice headless) is a
separate decision for that case.

## 4. PDF (⚑DO13–DO15)

### 4.1 Writer

| Area | First cut | Later |
|---|---|---|
| file structure | PDF 1.7 objects, cross-reference **stream**, object streams, Flate (`ZLibStream`) | PDF 2.0 header option |
| text | Type0 + CIDFontType2 (TrueType) / CIDFontType0 (CFF), Identity-H, ToUnicode CMap from the run's text and clusters, subset fonts (`ABCDEF+Inter`) | — |
| graphics | paths, fills, strokes, dashes, clipping, opacity (ExtGState) | gradients, blend modes |
| images | JPEG (DCTDecode pass-through), Flate with PNG predictors, soft masks for alpha | JPX, CCITT for scans |
| navigation | link annotations (URI, internal), outline (bookmarks) from headings, page labels | named destinations per anchor |
| metadata | Info dictionary + XMP (title, author, subject, language, producer) | custom XMP schemas |
| conformance | **PDF/A-2b**, **PDF/A-3b** (sRGB output intent, embedded fonts, XMP, no encryption) | PDF/A-2u/3u, **PDF/UA-1** with tags (end of DO-P5) |
| attachments | embedded files with `AFRelationship` (PDF/A-3): the NF-e XML inside its DANFE, a CSV inside a report | — |
| security | — | AES-256 encryption with permissions (not with PDF/A) |
| signatures | a placeholder `/Sig` field and byte ranges for an external signer | PAdES B-B/B-T through `YFex.Cryptography.Pdf` (request) |
| streaming | pages written as they finish; cross-reference at the end | linearization ("fast web view") if asked |

### 4.2 Why our own writer

The layout and fonts are ours anyway (01 §5), so the writer only serializes a scene; that part is small and well
specified. QuestPDF would bring its own layout (preview ≠ PDF) and a revenue-gated license; SkiaSharp's PDF backend has
no structure tags in its API and measures text with Skia; PdfSharp has its own drawing model. Cost: font subsetting and
PDF/A rules are ours to get right (spikes at the start of DO-P5, validator in CI).

### 4.3 Reader

Structure only, managed: cross-reference tables and streams (with repair of broken offsets), object streams, page tree,
metadata, outline, **text extraction** (content-stream tokenizer, font encodings, ToUnicode), embedded files, AcroForm
fields, signature fields (list and byte ranges; verification is Cryptography's), incremental updates. Uses: search inside
attachments, read the XML from a PDF/A-3 invoice, fill a form, page operations.

### 4.4 Viewing foreign PDFs (⚑DO14)

```csharp
public interface IPdfRasterizer          // YFex.Documents.Pdf
{
    ValueTask<PdfPageInfo[]> OpenAsync(Stream pdf, string? password, CancellationToken ct);
    ValueTask RenderAsync(int page, PageRect area, double scale, IPixelBuffer target, CancellationToken ct);  // tiles
    ValueTask<PdfTextLayer> TextAsync(int page, CancellationToken ct);       // for selection and find; from our reader
}
```

`YFex.Documents.Pdf.Pdfium` implements it with our own `LibraryImport` bindings over the published PDFium binaries (one
native package per OS, Android and iOS included). It is optional: an app that only shows its own documents never needs it,
because the viewer draws our `PageScene`. The text layer comes from our reader, so selection and find behave the same for
our PDFs and foreign ones.

### 4.5 Editing PDFs (⚑DO15)

| Operation | Ours | Foreign |
|---|---|---|
| change text, tables, styles | at the source (Markdown, DOCX, report) and render again | not offered |
| merge, split, reorder, rotate, delete pages | yes | yes (copy objects into a new file) |
| stamp, watermark, page numbers, header text | yes | yes (appended content stream, incremental update) |
| fill form fields, flatten | yes | yes |
| annotations (highlight, note, ink) | yes | yes |
| sign | yes (request to Cryptography) | yes (incremental update keeps earlier signatures) |

## 5. Converter matrix (⚑DO23)

| From → To | Markdown | HTML | Chat text | PDF | DOCX |
|---|---|---|---|---|---|
| Markdown | — | lossless | loses tables (as text), images (as links) | lossless | lossless |
| DOCX | loses colors, fonts, alignment, merges, page setup | loses page setup | as above | close (our layout) | round trip |
| Report (banded/fixed) | not offered | not offered | not offered | lossless | not offered (positioned frames make poor Word files) |
| Report (document template) | lossless (Markdown template) | lossless | per channel | lossless | lossless (DOCX template) |
| Foreign PDF | not offered (text extraction only) | not offered | text only | page operations | not offered |
| Label | not offered | not offered | not offered | lossless (sheet or label size) | not offered |

The UI offers only the "lossless" and "loses …" pairs and shows the loss line before converting.

## 6. Spreadsheets and plain data (⚑DO22)

Out of scope now. A report's data part can be exported later through a tabular seam (`ITabularWriter`: CSV first, XLSX
in its own package or library); the data grid's export command (⚑DG28) would use the same seam.
