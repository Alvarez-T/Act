# 01 — Document model, units, fonts, layout and the page scene

> Part of the [documents family](README.md). Decisions ⚑DO4–DO12, DO24, DO26–DO29 ([decisions.md](decisions.md)). Code below is the
> proposed API shape, not existing code.

## 1. The pipeline

```
 Markdown ─┐                                     ┌─► Avalonia (preview, editor)   YFex.Avalonia.Documents
 DOCX ─────┤   reader            layout          ├─► PDF writer                    YFex.Documents.Pdf
 report ───┼──────────► Document ────────► PageScene ─► printer: GDI / CUPS / ZPL… YFex.Documents.Printing (+ Devices)
 C# builder┘   (model, immutable)  (fonts,    (per page   ├─► raster (thumbnails, label dots)
                                    styles)    display list)└─► (writers that need structure, not pages:
                                                                  Markdown, HTML, DOCX, chat text, read the Document)
```

Two kinds of writers: **structure writers** (Markdown, HTML, DOCX, chat text) read the `Document`; **page writers**
(PDF, printers, raster, preview) read the `PageScene`. The layout engine runs once per change and every page writer draws
its result.

## 2. The model (⚑DO4)

```csharp
// YFex.Documents — immutable; every node has a stable NodeId; edits return a new Document (one undo point each)
public sealed record Document(DocumentId Id, DocumentInfo Info, StyleSheet Styles, ImmutableArray<Section> Sections);

public sealed record Section(NodeId Id, PageSetup Page, HeaderFooterSet HeadersFooters, ImmutableArray<Block> Blocks);

public abstract record Block(NodeId Id, StyleRef Style);              // closed family (yfex-csharp: closed record hierarchy)
//   Paragraph(Inlines)            Heading(Level, Inlines)            ListBlock(ListKind, Start, Items)  ListItem(Blocks, Checked?)
//   Table(Columns, Rows, HeaderRows, Look)  Row(Cells, KeepTogether)  Cell(Blocks, ColSpan, RowSpan, Look)
//   ImageBlock(ImageRef, Size, AltText)     CodeBlock(LanguageId, Text)  Quote(Blocks)  Callout(CalloutKind, Blocks)
//   ThematicBreak  PageBreak  Frame(Bounds, Anchor, Blocks | Items)    BarcodeBlock(Barcode)  ChartBlock(ChartSpec)
//   Embed(EmbedKey, Size)         // developer drawing hook (a chart engine, a signature pad image) rendered into the scene

public abstract record Inline;                                        // closed family
//   Text(string Value, StyleRef Style)   Link(LinkTarget, Inlines)   InlineImage(ImageRef, Size, AltText)
//   LineBreak   Tab   Field(FieldKind, Format)   FootnoteRef(NodeId)   CodeSpan(string)   Span(SpanRole, Inlines)
```

- **Flow content** is blocks in reading order (Markdown, DOCX, letters). **Fixed content** is a `Frame` with absolute
  `Bounds` on the page and fixed items inside (text box, line, box, ellipse, image, barcode): forms like DANFE, report
  bands, labels. Both live in one model; a page can mix them (a letterhead frame over flowing text).
- `CodeBlock` keeps its `LanguageId`; the layout colors it with the same tokenizer the code editor uses (UI plan 01), so a
  code sample in a PDF is highlighted like the editor.
- `Span(SpanRole, …)` carries meanings the model does not own (a mention, a glossary term); styles map roles to looks.
- **No data in the model** (06 §4 boundary 1): a report produces `Text` and `Frame`s; it never puts a binding here.

Edits are records of one closed family, like `DesignEdit`:

```csharp
public abstract record DocumentEdit
{
    public sealed record InsertText(TextPosition At, string Text, StyleRef? Style) : DocumentEdit;
    public sealed record DeleteRange(TextRange Range) : DocumentEdit;
    public sealed record SetStyle(TextRange Range, StyleRef Style) : DocumentEdit;
    public sealed record SetBlockKind(NodeId Block, BlockKind Kind) : DocumentEdit;   // paragraph ↔ heading ↔ list item
    public sealed record InsertBlock(NodeId Parent, int Index, Block Block) : DocumentEdit;
    public sealed record MoveBlock(NodeId Block, NodeId Parent, int Index) : DocumentEdit;
    public sealed record RemoveBlock(NodeId Block) : DocumentEdit;
    public sealed record SetTableShape(NodeId Table, TableShapeChange Change) : DocumentEdit; // add/remove row/column, merge
    public sealed record SetPageSetup(NodeId Section, PageSetup Page) : DocumentEdit;
}
// DocumentEditor.Apply(document, edit) → (document', ChangedNodes) — the layout cache uses ChangedNodes (§8)
```

`TextPosition` is (node id, offset in the node's text), never a global character index, so positions survive edits in
other blocks.

## 3. `PageLength` (⚑DO5)

```csharp
public readonly record struct PageLength(long Emu) :
    IAdditionOperators<PageLength, PageLength, PageLength>, IMultiplyOperators<PageLength, int, PageLength>,
    IComparisonOperators<PageLength, PageLength, bool> /* … generic math */
{
    public const long EmuPerInch = 914_400, EmuPerPoint = 12_700, EmuPerMillimetre = 36_000, EmuPerTwip = 635;
    public static PageLength Mm(decimal v); public static PageLength Pt(decimal v); public static PageLength In(decimal v);
    public static PageLength Dots(int dots, PrinterResolution dpi);   // 8 dots/mm → 4 500 EMU per dot, exact
    public double Points { get; }   public int ToDots(PrinterResolution dpi, MidpointRounding rounding);
    public static implicit operator PageLength(Length length);       // core Length at the API edges (0.1 mm scale)
}
```

| Unit | EMU | Exact |
|---|---|---|
| 1 mm | 36 000 | yes |
| 1 pt (PDF) | 12 700 | yes |
| 1 twip (DOCX) | 635 | yes |
| 1 dot at 8 dots/mm (the "203 dpi" head) | 4 500 | yes |
| 1 dot at 12 dots/mm (the "300 dpi" head, 304.8 dpi) | 3 000 | yes |
| 1 dot at 600 dpi | 1 524 | yes |

Why not core `Length`: it stores decimal metres at 0.1 mm, while a 300 dpi dot is 0.0847 mm and glyph positions need
about 1/1000 pt; decimal arithmetic is also too slow for the layout's inner loop. Core `Length` stays the type for
physical sizes in business data (product dimensions) and converts implicitly at the builder API.

## 4. Content details

### 4.1 Blocks and their rules

| Block | Layout rules |
|---|---|
| `Paragraph`, `Heading` | alignment (start, center, end, justify), indents, spacing before/after, line height, tab stops, keep with next (headings default true), keep lines together, widow/orphan control (2 lines) |
| `ListBlock` | bullet, ordered (start, style: 1. a. i.), task (checked); nesting by `ListItem` blocks; markers from the style sheet |
| `Table` | column widths: fixed, percent, auto (min/max content); header rows repeat on each page; rows split across pages unless `KeepTogether`; spans; borders and shading per cell or by table look |
| `Frame` | absolute bounds relative to the page, margin box or a band; fixed items; can grow (height follows content) or clip |
| `ImageBlock` | fit: none, contain, cover, width; DPI from the image or set; alternative text required for tagged output |
| `BarcodeBlock` | symbology + data + module size (in `PageLength` or dots); human-readable text on/off; quiet zone; drawn from YFex.Barcodes matrices (04 §8) |
| `ChartBlock` | a chart spec drawn by the core chart layout through an `IChartRenderer<SceneBuilder>` (03 §6, ⚑RP21) |

### 4.2 Fields (⚑DO26)

`Field(FieldKind, Format)`: `PageNumber`, `PageCount`, `SectionPageNumber`, `SectionPageCount`, `Date`, `Title`,
`Continued` (the "continued on next page" marker of fixed forms). The layout resolves them per page. A page count is
laid out with the width of the previous pass's count; only when the count gains a digit (99 → 100) is the document laid
out again from the first page that shows a count.

### 4.3 Styles (⚑DO24)

```csharp
public sealed record StyleSheet(TextStyle Default, ImmutableDictionary<StyleKey, Style> Styles);
public sealed record TextStyle(FontFamilyKey? Family, PageLength? Size, FontWeight? Weight, bool? Italic,
    Underline? Underline, bool? Strike, DocColor? Color, DocColor? Background, PageLength? Tracking, BaselineShift? Shift);
public sealed record ParagraphStyle(TextAlign? Align, PageLength? IndentStart, PageLength? IndentFirst, PageLength? Before,
    PageLength? After, LineHeight? Line, bool? KeepWithNext, bool? KeepTogether, BorderSet? Borders, DocColor? Shading);
// Style(StyleKey Key, StyleKey? BasedOn, StyleKind Kind, TextStyle Text, ParagraphStyle? Paragraph, TableLook? Table)
```

`DocumentTheme.FromBrand(fontFamily, accent)` builds the built-in style set (Title, Heading 1–6, Body, Caption, Quote,
Code, Table header…) in print sizes; apps and tenants override styles by key. `DocColor` is sRGB (CMYK and spot colors
only if a print shop case appears).

### 4.4 Images (⚑DO11)

`ImageRef(ImageKey)` resolved through `IImageSource.OpenAsync(key)` → bytes + media type. JPEG is passed to PDF as is
(only its header is read); PNG is decoded with `ZLibStream` and unfiltered (alpha becomes a soft mask in PDF); SVG later as
a path subset. The model never holds a file path or a URL (06 §4 boundary 6); the app's image store (Files,
Persistence, resources) implements the source.

## 5. Fonts (⚑DO6, DO7)

`YFex.Documents.Fonts`:

| Piece | Does |
|---|---|
| `OpenTypeFont` | reads `cmap`, `head`, `hhea`, `hmtx`, `OS/2`, `name`, `post`, `glyf`/`loca`, `CFF ` (pass-through), `kern`, `GPOS` pair kerning, `GSUB` standard ligatures (optional) |
| `TextShaper` | Unicode text → glyph ids and advances: cmap lookup, kerning, optional ligatures, fallback chain per character (emoji and missing glyphs from a fallback family) |
| `FontSubsetter` | TrueType `glyf` subsets for PDF embedding (only used glyphs), CFF kept whole first |
| `IFontSource` | families by key: the bundled package (`YFex.Fonts`, ⚑DO7), app fonts from resources, tenant fonts from a store, OS fonts (Windows Fonts folder, `/usr/share/fonts` + fontconfig paths on Linux, `/System/Library/Fonts` on macOS, `/system/fonts` on Android) as an opt-in fallback |

Line breaking follows UAX #14 (a compact table generated from the Unicode data); bidirectional text and complex scripts
(Arabic, Hebrew, Indic, Thai) come with the optional HarfBuzz shaper (`YFex.Documents.Fonts.HarfBuzz`, on demand).
Hyphenation is off by default and optional later (pattern licenses to check per language).

**Why it matters:** the preview draws glyph ids at positions the engine computed, with the same font bytes, so a line
never breaks differently on screen and on paper, on the server and on the handheld (DO-P0 spike proves it pixel for
pixel).

## 6. `PageScene` and its renderers (⚑DO8)

```csharp
public sealed class PageScene        // one page; immutable once built; items in paint order
{
    public PageSize Size { get; }  public PageKind Kind { get; }                       // Fixed | Flow | Roll
    public ReadOnlySpan<SceneItem> Items { get; }
    public SourceMapSlice Sources { get; }                                             // node id ↔ item ranges (hit tests, sync)
}
// SceneItem (closed): GlyphRun(FontKey, size, glyphs, advances, offsets, text, cluster map, color, source range)
//   Path(geometry, fill, stroke) · Image(ImageKey, rect, interpolation) · Link(rect, target)
//   Barcode(symbology, data, options, rect, module size)        — semantics kept for native printer commands
//   Text(printer font name, size, text, rect)                    — labels: printer-resident font (04 §4)
//   Tag(begin/end, StructureRole, alt text)                      — tagged PDF reading order (⚑DO27)
```

### 6.1 Avalonia (preview and editor)

`YFex.Avalonia.Documents` draws a scene with `DrawingContext`: glyph runs from an `IGlyphTypeface` created from the same
font bytes (Avalonia 12 API to confirm in DO-P0 with the Avalonia MCP), paths as `StreamGeometry`, images as bitmaps,
barcodes as rectangles from their matrix. Pages are recorded once into drawing groups and composited, so zoom and scroll
never re-lay out (the `avalonia-2d-drawing` skill's rules).

### 6.2 PDF

The writer walks the scene: glyph runs → `Tj`/`TJ` with Identity-H and the subset's glyph ids, ToUnicode from the run's
text and cluster map (copy and search work), paths → path operators, images → XObjects, links → annotations, tags →
marked content and a structure tree (DO-P5). Details in [02 §4](02-formats.md#4-pdf).

### 6.3 Raster (⚑DO12)

A managed scanline rasterizer for glyph outlines (from `glyf`/`CFF`) and paths: 8-bit anti-aliased for thumbnails and
server-side previews; exact-dot, no anti-aliasing, for labels at the printer's resolution, then
`MonochromeBitmap.FromGray8(…, DitherMode)` (YFex.Devices, exists) to pack 1-bit for printer graphics.

### 6.4 Printers

`YFex.Documents.Printing` maps scene items to printer commands (labels) or to OS print jobs (office printers):
[04](04-labels-and-printers.md).

## 7. Flow, pages and rolls (⚑DO9)

| `PageKind` | Size | Used by |
|---|---|---|
| `Fixed` | the section's page size (A4, Letter, label media) | PDF, DOCX preview, reports, labels |
| `Flow` | width = the viewer's width, height unbounded; re-laid out on resize | reading Markdown, e-mail-like previews, phones |
| `Roll` | fixed width (58/80 mm, roll labels), height grows to the content (+ a minimum) | ESC/POS receipts, continuous labels |

## 8. The layout engine (⚑DO10, DO29)

- **Per block:** shape runs, break lines (UAX #14 + tab stops + justification), place inline images and fields; tables
  measure min/max content per column, then distribute.
- **Pagination:** blocks flow into the page's content box; keep-with-next, keep-together, widows/orphans, table header
  repeat and row splitting; frames placed at their bounds; header/footer per section (first page and odd/even variants).
- **Cache:** results per block keyed by (node id, node version, available width, style hash). An edit invalidates its
  nodes (`ChangedNodes` from §2); pagination restarts from the first page holding a changed node and stops as soon as a
  page break lands where it was before (the rest of the pages are reused).
- **Threads:** layout is pure (no UI types) and runs off the UI thread; a new edit cancels the running pass.
- **Streaming:** `LayoutEngine.Stream(IAsyncEnumerable<Block>)` lays out pages as blocks arrive and yields finished pages;
  reports and the PDF writer consume them one by one with bounded memory.
- **Budgets** (DO-P1, gallery machine, Release): a 20-page Markdown document laid out in ≤ 80 ms; a keystroke in it
  re-laid out in ≤ 8 ms; 1 000-page report streamed at ≥ 200 pages/s with ≤ 64 MB working set.

## 9. Determinism and tests (⚑DO28)

- Object ids, font subset tags and the PDF `/ID` come from content hashes; no clock unless the caller passes a date (PDF/A
  needs one: from YFex.Time). The same input gives the same bytes, so golden files and hashes work.
- Tests: layout snapshot tests (scene as text: page, item kind, position in EMU), PDF golden files, an external PDF/A
  validator run in CI as a developer tool (not a dependency), CommonMark/GFM spec examples, DOCX round trips.

## 10. As a developer sees it

```csharp
// Before (today): nothing; apps would pick QuestPDF/Markdig/OpenXml per project and lay out twice (screen, paper).

// After: one model, any output
var doc = DocumentBuilder.Create(DocumentTheme.FromBrand(BundledFonts.Inter, accent: DocColor.FromHex("#1F6FEB")))   // YFex.Fonts
    .Section(PageSetup.A4(margins: PageLength.Mm(18)), s => s
        .Header(h => h.Frame(PageLength.Mm(0), PageLength.Mm(0), PageLength.Mm(174), PageLength.Mm(12),
                    f => f.Image(Logos.Acme, height: PageLength.Mm(10)).Text("ACME Ltda · CNPJ 12.345.678/0001-90")))
        .Heading(1, "Quote 2026-0412")
        .Paragraph(p => p.Text("Valid until ").Text("15/12/2026", Styles.Strong))
        .Table(t => t.Columns("3*", "1*", "1*").Header("Item", "Qty", "Total").Rows(lines, l => [l.Name, l.Qty, l.Total]))
        .Footer(f => f.Paragraph(p => p.Field(FieldKind.PageNumber).Text(" / ").Field(FieldKind.PageCount))))
    .Build();

await PdfWriter.WriteAsync(doc, stream, new PdfOptions { Conformance = PdfConformance.PdfA2b }, ct);
var md = MarkdownReader.Read(markdownText);                  // → Document + SourceMap + diagnostics
await PdfWriter.WriteAsync(md.Document, other, PdfOptions.Default, ct);
```

Cons: the builder above is a third way to make documents next to Markdown and reports; it stays thin (it only builds the
model) and reports use it underneath, so there is one model and one layout behind all three.
