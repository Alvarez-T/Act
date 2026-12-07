# 08 — Placement and phases

## 1. Where each piece lives (⚑GEO2)

| Package | Repository | Holds | References |
|---|---|---|---|
| core `YFex` (namespace `YFex.Geography`) | YFex | `GeoPoint`, `GeoBox`, `GeoPolygon`, `GeoArea` union; text, JSON, canonical, log forms | core only |
| `YFex.Geography.Public` | YFex.Geography (new) | `GeoReading`, `GeoLine`, `IPositionSource`, `IGeocoder`, `IRouter`, `IMapMatcher`, `ITileSource`, `IStopPlanner` and their records | core |
| `YFex.Geography` | YFex.Geography | extension members (distance, bearing, offset, boxes, containment, area), `GeoPolygon.Create` validity, `GeoTrack`, simplification, encoded polyline, geohash, packed R-tree `GeoIndex`, `GeofenceMonitor`, Web Mercator and ENU, GeoJSON/WKT/WKB | core, `.Public` |
| `YFex.Geography.Routing` | YFex.Geography | `StopPlanner`, `Dijkstra`/`AStar` over `IGraph<TNode>`, `NavigationLinks` | `YFex.Geography` |
| `YFex.Geography.Osrm`, `.Nominatim` (first), others on demand | YFex.Geography | HTTP providers | `.Public`, YFex.Web, YFex.Resilience |
| `YFex.Data.Geography` (name with Data) | YFex.Data | column kind, DDL, dialect members, mapper, `GeoArea` SQL for `YFex.Data.Filtering` | YFex.Data, `YFex.Geography` |
| map control (`YMapView`, tile sources, MBTiles) | YFex.UI | the control and its layers | YFex.UI, `YFex.Geography` |
| position sources | YFex.Devices | NMEA, platform location adapters | `.Public` |
| `Address`, CEP geocoder adapter | YFex.Domain (`YFex.Location.Public`) | Brazilian address and CEP lookup | core, `.Public` |

Dependency direction: core ← `YFex.Geography.*` ← Data, UI, Devices, Filters engine, Domain. Geography references none of
them; no cycle (00-start-here §2). `YFex.Geography` is a **foundation library** candidate (depends only on core, no I/O,
no hosted service), so any layer may reference it (⚑GEO2).

## 2. Phases

| Phase | Builds | Done when |
|---|---|---|
| GEO-P0 | decisions; spikes: SQLite R*Tree in the bundled `e_sqlite3`, box prefilter plans on four engines with 1 M rows, native vs library boundary differences (04 §4), a raster `YMapView` prototype vs Mapsui under Native AOT on Windows, Android and Linux | spike notes in this folder; 04 §4 tolerance confirmed or corrected |
| GEO-P1 | core types (05 §1); Devices moved onto `GeoPoint` (05 §2) | parse/format/JSON/canonical tests; AOT smoke; Devices tests green; 0 B for `GeoPoint` parse and log |
| GEO-P2 | `YFex.Geography` + `.Public`: geodesy, boxes, polygons, tracks, simplification, polyline, geohash, `GeoIndex`, geofences, projections, formats | reference values from GeographicLib and PostGIS within tolerance; 1 M-point index build and k-nearest benchmarks; AOT smoke |
| GEO-P3 | Data package (04 §5) and the `GeoArea` filter SQL | four engines + SQLite fallback return the same rows as memory on a 100 k-row fixture (04 §4 rules) |
| GEO-P4 | geocoding: contracts implemented by Nominatim and the Domain CEP adapter; caching | recorded-response tests; cache honours provider terms |
| GEO-P5 | routing: OSRM provider (route with options, via points and alternatives, table, match), `StopPlanner` with stop constraints and `Replan` (06 §2), `DetourSearch`, small-graph search, navigation links | 50 stops under 50 ms; plans equal a brute-force optimum on ≤ 9 stops, with constraints; no plan breaks a constraint |
| GEO-P6 | `YMapView` in YFex.UI: tiles, layers, editing, MBTiles; map data view | gallery page, probes, 60 fps pan on the reference laptop, AOT on three platforms |
| GEO-P7 | duplications D1–D3 (01 §2): Brain, chat `LocationPart`, DataMining semantic types, Farma/Payment addresses | owners' tests green; atlas finding closed |
| GEO-P8 | `YFex.Spatial.Places` (name per ⚑GEO42): `Plan`, `PlanPoint`, `PlanGeoreference`, `Place`, codes from hierarchies' `CodeScheme` stored on the hierarchies pattern, walkway graph with costs, floors, Yen alternatives and a cached distance table (09 §3, §4, §7) | plan ↔ Earth round trip under 1 cm on a store-sized plan; range queries on 100 k places; pick order equal to brute force on ≤ 9 bins; a 25-bin pick list without a search per pair |
| GEO-P9 | YFex.UI plan view on the shared camera (09 §5, §6, §9): metres, backgrounds, calibration, levels, footprints, numbering, styled and thematic layers, legend, scale bar; GeoJSON, KML, GeoPackage import | gallery "Warehouse shelves" on a calibrated PDF plan with scheme codes; AOT on Windows, Android, Linux |

Needs per phase are in the README Phases table.
