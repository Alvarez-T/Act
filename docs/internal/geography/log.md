# Geography — positions, areas, distances, routes and maps — Log

## 2026-12-06 · docs · built

- Built: place storage on the hierarchies pattern (09 §4); route options, stops in the middle and stops along the way
  (06 §2); indoor costs, floors, alternatives, stops in the middle and the cached distance table (09 §7); algorithm rows
  in 03 §6; examples in 07 §5 and 09 §11; decisions ⚑GEO55–GEO59; GEO-P5 and GEO-P8 widened; the code scheme request
  (⚑GEO53, hierarchies ⚑HR40) gains optional levels and one scheme per site
- Decisions: none answered; the user asked how places are stored as a hierarchy for codes like
  `{Zona:A-Z}-{Corredor:00}-{Módulo:00}-{Nível:A-F}`, whether the design finds the fastest way between two points, and
  to cover stops in the middle of a route
- Next: GEO-P0

## 2026-12-05 · docs · built

- Built: part 09 (local plans in metres, places with a runtime code scheme, custom maps over image/SVG/PDF plans, indoor
  paths and picking, cartography scope, the library name); decisions ⚑GEO41–GEO52; phases GEO-P8, GEO-P9; requests
  hierarchies ⚑HR40 (⚑GEO53, runtime `CodeScheme`) and interactive-geometry ⚑IG2 (⚑GEO54, plans in metres on the shared
  camera); Ecosystem fit rows for Hierarchies, UI, Tenancy, Documents, Barcodes, Reports; infrastructure map and
  ecosystem-fit rows widened; atlas F54 gains D5
- Decisions: none answered; the user asked whether the library should go beyond GPS (cartography, shelves with their own
  addressing, custom maps of shelves and buildings) and whether its name should change
- Gotchas: every phase now also needs ⚑GEO1, so Now has one blocked line: `ydoc sync` merges more than ten Now lines into
  one blocked line it then cannot parse, and re-appends lines on every run (YFex.AgentKit `Sync.cs`)
- Next: GEO-P0

## 2026-12-05 · docs · built

- Built: design 01–08, decisions ⚑GEO1–GEO40 (all open), Phases GEO-P0–GEO-P7 with Needs, Ecosystem fit for every
  library of the map; requests recorded with owners: filters ⚑FL72 (⚑GEO37, answers ⚑FL40; a pointer in the filters part 04, section 9),
  data-and-logic ⚑DG133 (⚑GEO38), YFex.Devices README requests section (⚑GEO39), data-schema README requests table
  (⚑GEO40); atlas finding F54 (duplications D1–D4); infrastructure map row and ecosystem-fit owner row; prefix GEO
  registered
- Decisions: none answered; the user asked (filters ⚑FL40 discussion) for a broad analysis of geography and maps as
  its own library (maps, GPS, path finding and route suggestion, cartography) before deciding where the coordinate type
  of `GeoArea` lives
- Not verified: no spike run (GEO-P0); engine behaviour in 04 (SQLite R*Tree in the bundled `e_sqlite3`, native vs
  library boundary differences) and Mapsui's AOT status are from documentation, not measured; API names in 05–07 are
  sketches
- Next: GEO-P0
