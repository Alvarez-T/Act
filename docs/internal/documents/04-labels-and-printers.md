# 04 — Labels, printer languages, printing and barcodes

> Part of the [documents family](README.md). Decisions **⚑LP1–LP15** (§14) and **⚑BC1–BC4** (§8), all pending.
> Origin: the user, 2026-11-29: labels for Zebra and other thermal printers "that print labels and have their own code";
> convert their files; maybe YFex.Expressions helps.

## 1. Two ways to make a label

| | **Designed label** | **Raw template** |
|---|---|---|
| What the user has | nothing yet, or a file we could import | a working `.zpl`/`.prn`/`.txt` from ZebraDesigner, BarTender "print to file" or a vendor tool |
| Stored as | a label layout in a report definition (03 §4.4) → our document model | the printer's own text with `{{ expr }}` holes (§6.2) |
| Prints on | any printer we support (ZPL, EPL, DPL, TSPL, ESC/POS raster, office printers, PDF) | printers of that language only |
| Edited in | the label designer (UI plan 04) | the code editor with the language's highlighting and a live preview |
| Converts | to every language (§7) | to a designed label through import (§7), with a report of what did not map |

Raw templates are the fastest migration for shops that already have labels; designed labels are what we build on.

## 2. Label media and the label model (⚑LP3)

```csharp
// YFex.Documents (fixed layout model: a label is a Frame page with media)
public sealed record LabelMedia(
    PageLength Width, PageLength Height,          // Height = PageLength.Zero for continuous media (roll, height from content)
    MediaTracking Tracking,                       // Gap | BlackMark | Continuous
    PageLength GapOrMark, PrinterResolution Resolution,   // 8 dots/mm (203 dpi), 12 dots/mm (300 dpi), 24 dots/mm (600 dpi)
    PrintMethod Method,                           // DirectThermal | ThermalTransfer
    int Across, PageLength AcrossGap,             // labels side by side on one liner
    LabelOrientation Orientation, PageLength OffsetX, PageLength OffsetY,
    int? Darkness, int? SpeedInchesPerSecond, MediaHandling Handling);   // Tear | Peel | Cut | Rewind
```

Items are the document's fixed items with dots-exact placement: text (printer font or ours), barcode, box, line, ellipse,
image, counter, date/time. Positions are `PageLength` and round to whole dots at the media's resolution once, when the
page is written for a printer.

## 3. Printer languages (⚑LP2)

| Language | Vendors and emulations | Shape | Order |
|---|---|---|---|
| **ZPL II** | Zebra; emulated by many others (Argox **PPLZ**, Honeywell ZSim, TSC, iDPRT, Godex, Bixolon…) | `^` and `~` commands: `^XA … ^XZ` | **first**: the common denominator |
| **EPL2** | Zebra/Eltron desktop (older models), Argox **PPLB** (EPL-like) | one command per line, letter + comma parameters (`A50,50,0,3,1,1,N,"text"`) | second |
| **DPL** | Datamax / Honeywell; Argox **PPLA** (DPL-like) | `STX` (0x02) prefixed control commands, fixed-width label records | second |
| **TSPL / TSPL2** | TSC and many generic printers (Xprinter, Gprinter, iDPRT…) | plain words: `SIZE`, `GAP`, `CLS`, `TEXT`, `BARCODE`, `QRCODE`, `BITMAP`, `PRINT` | second |
| ESC/POS raster | receipt printers printing labels or tickets | `GS v 0` raster (exists in `EscPosBuilder`) | with LP-P1 (already there) |
| CPCL | Zebra mobile printers | `! 0 200 200 h 1` header, line commands | on demand (handhelds) |
| SBPL | SATO | `ESC` (0x1B) prefixed, `ESC A … ESC Z` | on demand |
| EZPL | Godex | — | on demand |
| IPL, Fingerprint / Direct Protocol | Intermec / Honeywell | — | on demand |
| Brother template / raster | Brother label printers | — | on demand |

Brazilian shops mostly run Zebra (ZPL; some models also EPL), Argox-family printers with PPLA/PPLB/PPLZ (Argox's
drivers list all three for models such as OS-214D; rebranded models sold under other brands, Elgin among them, are to be
confirmed per model in the profile catalog) and TSC/generic TSPL printers. ZPL + EPL/PPLB + DPL/PPLA + TSPL covers them.

## 4. Fonts on printers (⚑LP4, LP15)

| `TextOutput` | Printer gets | Exact? | When |
|---|---|---|---|
| `PrinterFont` | the language's font command with a resident font (ZPL `^A0` scalable font 0, TSPL `"3"`, DPL font ids) | yes on paper; the preview approximates the shape and says so | default when the printer profile lists a font that fits |
| `DownloadedFont` | our TTF sent once (ZPL `~DY` + `^A@`, TSPL download) and used by name | yes, same as the preview | brand fonts, accents a resident font lacks |
| `Image` | the text rasterized at the printer's dots (`^GF`, `BITMAP`, `GW`) | yes | small runs, rotated text a language cannot do, any fallback |

Vendor fonts (Zebra's CG Triumvirate and others) are licensed and never shipped (⚑LP15); previews of resident fonts use
the closest OFL face with an "approximate" mark. UTF-8: ZPL `^CI28`, TSPL `CODEPAGE UTF-8` where the profile says the
printer supports it; otherwise the writer encodes to the printer's code page and reports characters it cannot print
(the ESC/POS code-page tables in Devices are the pattern).

## 5. Barcodes on printers (⚑LP5)

A barcode item keeps its symbology and data in the page scene (01 §6), so a printer writer can use the language's own
command (ZPL `^BC` Code 128, `^BE` EAN-13, `^B2` ITF, `^BQ` QR, `^BX` DataMatrix, `^B7` PDF417; TSPL `BARCODE`, `QRCODE`,
`DMATRIX`; EPL `B`/`b`; DPL barcode ids) with module width and height in dots. When the language lacks the symbology or
the parameters (GS1 DataMatrix on an old EPL printer), the writer draws the module matrix from YFex.Barcodes as an image
with whole-dot modules (never scaled, so scanners read it).

## 6. Variable data and YFex.Expressions

### 6.1 Where Expressions helps

The user asked whether YFex.Expressions could help. It does, for **the data**, not for parsing printer languages:

| Need | With Expressions |
|---|---|
| field values | `Product.Name`, `Price`, `Batch`: holes bound to the label's data part |
| formats | `{{ Price:C2 }}`, `{{ Expiry:MM/yyyy }}` (template dialect, ⚑DO25) |
| conditions | print the "PROMO" box when `Discount > 0` (`Visible when`) |
| computed values | `round(Price * (1 - Discount / 100), 2)`, `upper(Name)` |
| copies | `copies = Quantity` per row |
| GS1 data | `gs1("01", Gtin, "17", Expiry, "10", Batch)` → the element string with FNC1 separators, as an app function YFex.Barcodes registers in the function catalog |
| check digits | `ean13(Code12)` → with its check digit (Barcodes function) |

Parsing ZPL, EPL, TSPL or DPL is a printer-language reader, which belongs with the printer protocol in YFex.Devices (§7).

### 6.2 Raw templates (⚑LP7)

```zpl
^XA^CI28
^FO40,30^A0N,36,36^FD{{ Product.Name }}^FS
^FO40,80^A0N,60,60^FD{{ Price:C2 }}^FS
^FO40,160^BY2^BCN,80,Y,N,N^FD{{ Product.Ean }}^FS
{{#if Discount > 0}}^FO320,30^GB120,50,50^FS^FO330,40^FR^A0N,30,30^FDPROMO^FS{{/if}}
^PQ{{ Copies }}
^XZ
```

The runner evaluates each hole and **escapes it for the language** (ZPL: `^FH` hex escapes for `^`, `~` and `_`; EPL and
TSPL: quotes; DPL: control characters) so data can never inject printer commands. The code editor shows the ZPL with
highlighting, hover help per command, problems (unknown command, bad parameter) and a live preview.

## 7. Import and conversion (⚑LP6)

```
 .zpl/.prn ─► ZplReader (Devices: commands + spans) ─► LabelImporter (Documents.Printing) ─► label layout + ImportReport
                                                                                              │
              designed label ─► page scene ─► ZPL | EPL | DPL | TSPL | ESC/POS raster | PDF ◄──┘
```

| ZPL | Becomes |
|---|---|
| `^PW`, `^LL`, `^LH`, `^LS`, `^LT`, `^MN`, `^MT`, `^MM`, `^PO`, `^MD`/`~SD`, `^PR` | `LabelMedia` |
| `^FO`/`^FT` + `^A`/`^CF` + `^FD`/`^FB` + `^FH` + `^FR` | text item (printer font, block wrap, reverse) |
| `^GB`, `^GC`, `^GE`, `^GD` | box, circle, ellipse, diagonal line |
| `^GF` (hex, binary, ACS, `:Z64:`, `:B64:`), `~DG` + `^XG`, `^IM` | image (decoded) |
| `^BY` + `^BC`, `^BE`, `^B8`, `^BU`, `^B9`, `^B3`, `^B2`, `^BQ`, `^BX`, `^B7`, `^BO` | barcode item with symbology and parameters |
| `^FN` in `^DF` stored formats, `^XF` recall | variables (holes) of the label |
| `^SN`, `^SF` | counter item |
| `^PQ` | copies |
| anything else | kept in the report: command, line, "not converted" |

The `ImportReport` lines appear as problems in the code editor and the designer. Readers for EPL, TSPL and DPL follow the
same shape in LP-P2.

## 8. Barcodes (BC)

Today: `YQrCode` with an internal `QrEncoder`/`QrMatrix` in YFex.UI core (`Drawing/QrEncoder.cs`), `QrErrorCorrection`
twice (YFex.UI core `QrErrorCorrection.cs:5`, YFex.Devices `EscPosBuilder.cs:70`), `BarcodeSymbology` in YFex.Devices
scanners (`BarcodeScan.cs:4`), ESC/POS native barcodes in `EscPosBuilder.Barcode`. Documents, Reports, labels, Fiscal
(NFC-e QR, Code 128 access key) and Finance (boleto ITF) all need encoders.

```csharp
// YFex.Barcodes — encoders only; no drawing (each renderer draws modules its own way)
public static class Barcode
{
    public static BarcodeResult Encode(BarcodeSymbology symbology, ReadOnlySpan<char> data, in BarcodeOptions options);
}
// BarcodeResult (union struct, hot path): Matrix (2D modules) | Bars (1D module widths) | Problem (MessageKey, position)
// BarcodeOptions: QR error correction and version, DataMatrix size, PDF417 columns/security, Code 128 code set, GS1 mode,
// quiet zone, human-readable text
```

| ⚑ | Topic | Proposal (recommended) | Rejected alternatives |
|---|---|---|---|
| BC1 | Owner of encoders | new small library **`YFex.Barcodes`** (QR moved from YFex.UI, plus Code 128/GS1-128, EAN-13/8, UPC-A/E, ITF/ITF-14, Code 39, DataMatrix ECC 200 and GS1 DataMatrix, PDF417; Aztec later); YFex.UI, Documents, Devices (image fallback) and Fiscal reference it | encoders inside YFex.Documents (UI and Devices would reference Documents for barcodes); left in YFex.UI core (Documents and Devices cannot use it) |
| BC2 | Shared vocabulary | `BarcodeSymbology` and one `QrErrorCorrection` move to **YFex core** (types several libraries name); Devices scanners and ESC/POS and YFex.UI switch to them | each library keeps its own enum (three copies drift) |
| BC3 | Expressions functions | Barcodes ships `gs1(...)`, `ean13(...)`, `checkDigitMod10(...)` as `ExprFunction`s that Reports registers in its function catalog | functions written inside Reports |
| BC4 | `YQrCode` | `YBarcode` (`Symbology`, `Value`, `Options`) draws any `BarcodeResult`; `YQrCode` stays as a preset (UI plan ⚑DE19) | a control per symbology |

## 9. Preview at printer dots (⚑LP9)

The label preview rasterizes the page at the media's resolution (01 §6.3): 1-bit, images dithered as the printer will
(`MonochromeBitmap`, Devices), zoomable to single dots, resident-font text marked approximate. A ruler shows dots and
mm; the printable area and the liner are drawn.

## 10. Printer profiles and detection (⚑LP8)

Label printer models are YFex.Devices profiles (`Catalog/Profiles/*.devprofile.json`, compiled and checked at build):
language and emulations, resolution, max print width, resident fonts with metrics, supported symbologies and limits,
UTF-8 support, memory, status commands, USB ids. Detection, always with a manual override (infrastructure rule):

- USB printer class: vendor/product ids → profile.
- TCP 9100 / Bluetooth: ZPL `~HI` (host identification) and `~HS` (host status); other languages' identification
  commands per profile; SNMP Printer MIB through YFex.Networking for model and status on the LAN.
- Spooler queues: the driver name maps to a profile; writes are RAW (`WindowsSpoolerTransport`, exists; v4 XPS-only drivers
  refuse RAW, already documented in Devices 09).

## 11. Sending jobs (⚑LP12–LP14)

- **Transports:** Devices `PrinterEndpoint` (COM, TCP 9100, USB printer class, spooler RAW; Bluetooth added for mobile
  printers).
- **Batches:** rows stream to the printer in chunks; between chunks the writer reads status where the transport reads
  back (paper out, head open, ribbon out → pause the batch and ask the user; resume where it stopped).
- **Counters and copies:** printer-side counters (`^SN`) when the profile has them, host-side otherwise; copies per row.
- **Retries:** Resilience policies on connect and write; a failed batch reports the last label printed.
- **Handhelds:** the same label definition prints from Android handhelds over Bluetooth or TCP (Zebra ZQ mobile printers
  speak ZPL and CPCL).
- **Audit:** prints and reprints (03 §11).

## 12. Office printing and label sheets (⚑LP10, LP11)

Avalonia has no printing API, so printing pages to office printers is ours, per OS, in `YFex.Documents.Printing.*`.
Windows comes first (LP-P3) because GDI draws the page scene directly; the other systems print PDF, so they come with
LP-P5, after the PDF writer (PDF is the last part of the plan):

| OS | How | Notes |
|---|---|---|
| Windows | GDI print job: `StartDoc`/`StartPage`, paths, images, glyphs by index from fonts loaded in memory | every driver supports GDI; a bitmap mode per printer as fallback; spike in LP-P3 |
| Linux, macOS | IPP to CUPS (`application/pdf`, HTTP to the local CUPS) | CUPS prints PDF natively; no process spawn |
| Android | `PrintManager` with a `PrintDocumentAdapter` writing our PDF | system dialog |
| iOS | `UIPrintInteractionController` with PDF data | system dialog |

Queues and their capabilities (paper sizes, duplex, color, trays) are listed through Devices' `IPrinterPortProvider`
(extended with page printers). The print dialog is ours (`YPrintDialog`, UI plan): printer, copies, range, paper,
orientation, duplex, preview. **Label sheets:** A4/Letter sheets of labels (Pimaco, Avery codes as media profiles with the
vendors' dimensions) lay labels N × M per page and print on office printers or as PDF.

## 13. Where the code lives

| Piece | Place |
|---|---|
| `ZplBuilder`, `ZplReader`, ZPL status and identification; then `Epl*`, `Dpl*`, `Tspl*` | YFex.Devices `Peripherals.Printing.Zpl` / `.Epl` / `.Dpl` / `.Tspl` (namespaces in the main package, its rule) |
| label printer profiles | YFex.Devices `Catalog/Profiles` |
| Bluetooth printer endpoint, page printer queues | YFex.Devices (+ `.Windows`, …) |
| label model, media, fixed items | YFex.Documents |
| page scene → ZPL/EPL/DPL/TSPL/ESC-POS raster writers; label importer; office printing per OS | `YFex.Documents.Printing` (+ OS packages) |
| label layout (rows, copies, holes), raw templates | YFex.Reports |
| ZPL/EPL/TSPL/DPL language services for the code editor | `YFex.Documents.Editing` over the Devices readers |
| encoders | YFex.Barcodes |

## 14. Decisions ⚑LP

| ⚑ | Topic | Proposal (recommended) | Rejected alternatives | Where |
|---|---|---|---|---|
| LP1 | Where printer languages live | YFex.Devices namespaces (builders, readers, status), next to ESC/POS; the mapping from a page to commands in the `YFex.Documents.Printing` bridge | languages in YFex.Documents (Devices already owns printer protocols); everything in Devices (it would reference the document model) | §13 |
| LP2 | Languages and order | ZPL first; EPL2/PPLB, DPL/PPLA, TSPL next; ESC/POS raster with the first; CPCL, SBPL, EZPL, IPL/Fingerprint, Brother on demand | every language at once; ZPL only | §3 |
| LP3 | Label model | the Documents fixed model with `LabelMedia`; no second label model | a label-only object model | §2 |
| LP4 | Text on printers | per item `TextOutput = PrinterFont \| DownloadedFont \| Image`; default printer font when the profile has a fitting one, else image | always images (slow, large jobs); always resident fonts (no accents on some, preview mismatch) | §4 |
| LP5 | Barcodes on printers | native commands when the language supports the symbology and parameters, else whole-dot images from YFex.Barcodes | always images; always native (some printers lack GS1 DataMatrix) | §5 |
| LP6 | Import | readers for ZPL (then EPL, TSPL, DPL) → label layout + `ImportReport`; graphics decoded (hex, ACS, Z64, B64); stored formats and `^FN` become holes | no import; a black-box "print the file as is" only | §7 |
| LP7 | Raw templates | the customer's printer text with template holes, escaped per language; same language only; convertible later | requiring every label to be redrawn in the designer | §6.2 |
| LP8 | Profiles and detection | Devices device profiles; detection by USB ids, `~HI`/`~HS`, SNMP (Networking), driver names; manual override always | a hard-coded model list; detection without override | §10 |
| LP9 | Preview | rasterized at the printer's dots, 1-bit, dithered as printed, resident fonts marked approximate | a smooth preview that hides what the head prints | §9 |
| LP10 | Office printing | per OS: Windows GDI, CUPS over IPP (PDF), Android `PrintManager`, iOS `UIPrintInteractionController`; our own print dialog | printing through a browser or a PDF viewer; the OS dialog only (no preview, no Avalonia API) | §12 |
| LP11 | Label sheets | Pimaco/Avery sheet codes as media profiles, N × M per page | label sheets laid out by hand per report | §12 |
| LP12 | Batches and status | chunked jobs with status between chunks, pause/resume, last printed label reported | fire and forget | §11 |
| LP13 | Handhelds | Bluetooth/TCP mobile printers through Devices endpoints, same definitions | a separate mobile label path | §11 |
| LP14 | Queue and retries | Resilience policies; a site print-queue module in YFex.Hosting later | a private retry loop | §11 |
| LP15 | Vendor fonts | never shipped; OFL approximations marked in previews | bundling vendor fonts | §4 |
