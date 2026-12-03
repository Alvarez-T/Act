# YFex.Interchange — data interchange files (fixed-position, delimited, XML, JSON) — Stub

> **Status:** STUB 2026-12-01, so the idea is not lost. No design, no code. Decisions ⚑IX1–IX8 are all pending; prefix
> `⚑IX` checked unused on 2026-12-01.
> **Origin:** the user, 2026-12-01, in the reference and family review: reports need structured outputs (JSON, CSV, XML,
> Brazilian fixed-position TXT), and Finance/Fiscal must **read** such files with no report involved (bank return
> files, SPED imports). Wanted: separate libraries per format with **shared contracts on top**, the way `YFex.Data`
> carries contracts and `YFex.Data.Sqlite` and the other providers implement them.

## 1. In one paragraph

A family of libraries that read and write **typed records** to and from data interchange files. One contracts library
says what a record file is (a layout of record types and fields, a reader, a writer, errors with line and column,
encoding, streaming, trailer counts and totals). One library per **syntax** implements it: fixed-position, delimited
(CSV, SPED pipes), XML (`YFex.Xml`, exists), JSON (over System.Text.Json source generation). **Layout families** (CNAB,
SPED, NF-e XML) are domain libraries built on a syntax. Consumers (Reports' export layout, Datasets' file source, Jobs,
Studio imports, AI) use any format through the same contracts.

```
 YFex.Interchange                 contracts + shared parts: record layout, IRecordReader<T>/IRecordWriter<T>,
   │                              errors → Violation (line, column, field), encoding, line endings, streaming, trailers
   ├── YFex.Interchange.FixedWidth     positions, padding/alignment/fill, several record types per file (header, batch, segments, trailer)
   ├── YFex.Interchange.Delimited      CSV (RFC 4180, quoting, header row), pipe-delimited records with a type column (SPED)
   ├── YFex.Xml (exists, core repo)    XSD → typed models, AOT serializer; adapter to the contracts (⚑IX3)
   └── YFex.Interchange.Json           typed records over System.Text.Json source generation (JSON Lines for streams)

 Layout families (domain: Brazilian banking and tax; ⚑IX2)
   YFex.Cnab   CNAB 240 / 400 per bank, remittance (remessa) and return (retorno)   → FixedWidth
   YFex.Sped   EFD ICMS/IPI, EFD Contribuições, blocks and record counts (bloco 9)  → Delimited
   NF-e / NFC-e XML (YFex.Fiscal, exists)                                            → Xml

 Consumers
   YFex.Reports  export layout: data part → records → any syntax (bridge package, optional)
   YFex.Datasets file source: a file read as rows (design pending, see the 2026-12-01 review)
   YFex.Files    Exchange moves the bytes only; it never parses a layout (files README §2)
   YFex.Jobs     import and export jobs; Studio and AI: a user-mapped CSV import (later)
```

## 2. Boundaries (first cut)

1. Infrastructure stays domain-free: the `YFex.Interchange*` libraries know positions, delimiters, records and
   trailers, never a bank or a tax form. CNAB and SPED layouts are domain libraries (⚑IX2).
2. One model per file: a typed record family (generated from attributes, no reflection, AOT) or a layout described as
   data (JSON) for layouts built at run time; both read and write through the same contracts.
3. Visual output is not here: pages, fonts and PDF are YFex.Documents. Spreadsheets (XLSX) are not here yet (⚑IX6,
   documents ⚑DO22).
4. Reading reports problems as `Violation`s with a `FieldPath` plus line and column, so forms, imports and the AI show
   them like any other validation result.

## 3. Pending decisions

| ⚑ | Topic | Proposal (recommended first) |
|---|---|---|
| IX1 | Family name | `YFex.Interchange` (data interchange files); alternatives `YFex.Formats`, `YFex.FileFormats`, `YFex.Records`. The user rejected the working name `YFex.FlatFiles` |
| IX2 | Where CNAB and SPED live | domain packages `YFex.Cnab` in YFex.Finance and `YFex.Sped` in YFex.Fiscal (infrastructure stays domain-free); alternative: their own domain repositories |
| IX3 | `YFex.Xml` in the family | moves out of the core repository into the family's repository and implements the contracts; staying in the core repo while referencing `YFex.Interchange` would make a repository cycle (core repo → Interchange → core) |
| IX4 | Contracts and syntaxes in one repository | yes, one repository `YFex.Interchange` with one package per syntax (apps reference only the syntaxes they use), like YFex.Data and its providers |
| IX5 | Layout declaration | attributes on record types + a generator (typed readers/writers), and a JSON layout description for run-time layouts, read by the same engine |
| IX6 | Spreadsheets | out for now; XLSX later as a syntax package if a real case needs it (documents ⚑DO22) |
| IX7 | Reports' export layout | a sixth layout kind `Export` in YFex.Reports (records out of the data part) through an optional bridge `YFex.Reports.Interchange`; request to record in documents 03 ⚑RP |
| IX8 | Record shape | records use the shared record shape from Validation (2026-12-01 review, point 1), so a form, a dataset and a file layout name the same fields |

## 4. Not designed yet

Record family model, streaming API, trailer/total rules, encodings and BOMs, error recovery, performance budget,
AOT smoke, per-OS differences (none expected), ecosystem fit table, phases.
