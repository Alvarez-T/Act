# Geography — positions, areas, distances, routes and maps — Design

> Status: proposed 2026-12-05 · prefix ⚑GEO1–GEO59 · open 59 · next user
> Kind: infrastructure (core types + new repo + packages in owner libraries) · Repos: YFex, YFex.Geography (proposed), YFex.Data, YFex.Devices, YFex.UI, YFex.Domain · Origin: 2026-12-05, the user (filters ⚑FL40) asked for a broad analysis of geography and maps as its own library before deciding where `GeoArea`'s coordinate type lives

## Now

- next: GEO-P0 — answers to the decisions; spikes (SQLite R*Tree, box prefilter plans, native vs library boundaries, map control under AOT)
- waiting on user: ⚑GEO1–GEO59
- blocked: GEO-P0, GEO-P1, GEO-P2, GEO-P3, GEO-P4, GEO-P5, GEO-P6, GEO-P7, GEO-P8, GEO-P9 by ⚑GEO1

## Goal

One coordinate type, one area type and one set of geographic algorithms for the whole ecosystem, so a customer's
location, "nearest store", delivery zones and fees, a location filter, a GPS track, a geofence, a delivery route for a
few stops and a map in a form all use the same values and give the same answers in memory and in SQL. Core gets the
shapes (`GeoPoint`, `GeoBox`, `GeoPolygon`, `GeoArea`) so filters, Devices, Data, UI and Domain can name them; a new thin
repository `YFex.Geography` holds the math, tracks, indexes, geofences, formats and provider contracts; Data, UI, Devices
and Domain add their parts in their own repositories.
The same model covers local spaces: plans of a store, stockroom or building in metres, places (shelves, rooms, seats)
with an addressing scheme the organisation defines, custom maps over an architect's plan, and walking routes for picking
(09); the library name follows from that (⚑GEO42, `YFex.Spatial` recommended).
Not: a GIS, a road routing engine, a geocoding dataset, a tile server or a vector map renderer: those are services behind
the provider contracts (01 §3); turn-by-turn navigation (the phone's map app).

## Files

| File | Answers |
|---|---|
| [01-survey.md](01-survey.md) | every geography piece in the repositories with evidence; duplications D1–D4; what does not exist; the verdict |
| [02-use-cases.md](02-use-cases.md) | scenarios ranked by real need; usability principles; where usability fails today |
| [03-algorithms.md](03-algorithms.md) | distances, boxes, areas, lines and tracks, spatial indexes, graphs and routes, projections and formats: build or use a service |
| [04-storage-and-queries.md](04-storage-and-queries.md) | spatial types per engine; the two-column default; the fallback query; same rows in SQL and memory; Data, Filters, Persistence, Datasets |
| [05-core-types-and-filters.md](05-core-types-and-filters.md) | what core gets; moving `GeoPosition` out of Devices; the `GeoArea` filter and its projections; readings and tracks |
| [06-providers-routing-maps.md](06-providers-routing-maps.md) | provider contracts; routing and route suggestion, route options, stops in the middle and along the way; geofences; the map control and tiles; position sources |
| [07-examples.md](07-examples.md) | before/after: nearest store, delivery fee by zone, location filter, NMEA to track and geofence, motoboy route, address with a map |
| [08-placement-and-phases.md](08-placement-and-phases.md) | where each package lives and its references; phase contents and acceptance |
| [09-local-spaces-places-and-name.md](09-local-spaces-places-and-name.md) | beyond GPS: local plans in metres, places with an addressing of their own stored as a hierarchy, custom maps (shelves, building plans), indoor paths, costs and picking, cartography scope, the library name |
| [decisions.md](decisions.md) | every ⚑GEO decision |
| [log.md](log.md) | what was built, when, commits, tests |

## Phases

Contents and acceptance in 08 §2.

| Phase | State | Needs | Builds | Done when |
|---|---|---|---|---|
| GEO-P0 | blocked 2026-12-05 by ⚑GEO1 | ⚑GEO1, ⚑GEO2 | decisions; spikes: SQLite R*Tree, box prefilter plans on four engines, native vs library boundaries, `YMapView` prototype vs Mapsui under AOT | spike notes in this folder; 04 §4 tolerance confirmed or corrected |
| GEO-P1 | blocked 2026-12-05 by ⚑GEO1 | GEO-P0, ⚑GEO1, ⚑GEO2, ⚑GEO3, ⚑GEO4, ⚑GEO5, ⚑GEO7, ⚑GEO10 | core `GeoPoint`, `GeoBox`, `GeoPolygon`, `GeoArea`; Devices moved onto `GeoPoint` | format and canonical tests, AOT smoke, Devices tests green |
| GEO-P2 | blocked 2026-12-05 by ⚑GEO1 | GEO-P1, ⚑GEO1, ⚑GEO6, ⚑GEO8, ⚑GEO9, ⚑GEO11, ⚑GEO12, ⚑GEO14, ⚑GEO15, ⚑GEO16, ⚑GEO17, ⚑GEO18, ⚑GEO19 | `YFex.Geography` + `.Public`: geodesy, areas, tracks, simplification, polyline, geohash, `GeoIndex`, geofences, projections, formats | reference values within tolerance; index benchmarks; AOT smoke |
| GEO-P3 | blocked 2026-12-05 by ⚑GEO1 | GEO-P2, ⚑GEO1, ⚑GEO20, ⚑GEO21, ⚑GEO22, ⚑GEO23 | Data geography package; `GeoArea` filter SQL | same rows as memory on four engines and the SQLite fallback |
| GEO-P4 | blocked 2026-12-05 by ⚑GEO1 | GEO-P2, ⚑GEO1, ⚑GEO24, ⚑GEO25, ⚑GEO31 | geocoding: Nominatim provider, Domain CEP adapter, caching | recorded-response tests; cache within provider terms |
| GEO-P5 | blocked 2026-12-05 by ⚑GEO1 | GEO-P4, ⚑GEO1, ⚑GEO26, ⚑GEO27, ⚑GEO28, ⚑GEO56, ⚑GEO57, ⚑GEO58 | OSRM provider with route options, via points and alternatives; `StopPlanner` with stop constraints and replanning; detour search; small-graph search; navigation links | 50 stops under 50 ms; optimum on ≤ 9 stops, constraints included |
| GEO-P6 | blocked 2026-12-05 by ⚑GEO1 | GEO-P2, ⚑GEO1, ⚑GEO29, ⚑GEO30, ⚑GEO33 | `YMapView`, tile sources, MBTiles, map data view (YFex.UI) | gallery page, probes, smooth pan, AOT on three platforms |
| GEO-P7 | blocked 2026-12-05 by ⚑GEO1 | GEO-P1, ⚑GEO1, ⚑GEO31, ⚑GEO32 | duplications D1–D4 moved to the shared types | owners' tests green; atlas F54 closed |
| GEO-P8 | blocked 2026-12-05 by ⚑GEO1 | GEO-P2, ⚑GEO1, ⚑GEO41, ⚑GEO42, ⚑GEO43, ⚑GEO44, ⚑GEO45, ⚑GEO48, ⚑GEO52, ⚑GEO55, ⚑GEO59 | `Plan`, `PlanPoint`, georeference, `Place` tree with scheme codes stored on the hierarchies pattern, walkway graph with costs, floors, Yen alternatives and a cached distance table | plan ↔ Earth round trip under 1 cm on a store plan; place range queries on 100 k places; pick order equal to brute force on ≤ 9 bins; a 25-bin pick list without a search per pair |
| GEO-P9 | blocked 2026-12-05 by ⚑GEO1 | GEO-P6, GEO-P8, ⚑GEO1, ⚑GEO46, ⚑GEO47, ⚑GEO49, ⚑GEO50, ⚑GEO51 | plan view on the shared camera: metres, backgrounds (image, SVG, PDF page), calibration, levels, drawing and numbering footprints, styled and thematic layers, legend and scale bar; GeoJSON, KML, GeoPackage import | gallery warehouse on a calibrated PDF plan with scheme codes; AOT on three platforms |

## Ecosystem fit

| Library | Outcome | Role | ⚑ |
|---|---|---|---|
| YFex core | used, better placement | home of `GeoPoint`, `GeoBox`, `GeoPolygon`, `GeoArea`; reuses `Length`, `Country`, `Unions`, `ICanonicalValue`, `ILogValue`, `IValueObject`, `DataCategory.Location`, `Consent` | ⚑GEO2, ⚑GEO9, ⚑GEO10 |
| YFex.Filters (core types + repo) | used, lacks the GeoArea parameter | names core `GeoArea` as a filter type (⚑FL40); its engine matches through `YFex.Geography` | ⚑GEO7 |
| YFex.Devices | better placement, used | `GeoPosition` moves to core as `GeoPoint`; Devices implements `IPositionSource` (NMEA, platform location) | ⚑GEO3, ⚑GEO17 |
| YFex.Data | used, lacks spatial columns | two-column mapping, native columns, spatial DDL, dialect members, `GeoArea` SQL in `YFex.Data.Filtering`; DataMining semantic types | ⚑GEO20, ⚑GEO21, ⚑GEO22, ⚑GEO32 |
| YFex.Persistence | used, lacks ordered prefix scan | track storage on devices; geohash layout after [⚑HR38](../hierarchies/decisions.md); tile disk cache | ⚑GEO19, ⚑GEO23 |
| YFex.UI | used, lacks a map control and plans in metres | `YMapView`, map data view; chat `LocationPart` takes `GeoPoint`; the interactive-geometry `CameraSurfaceBase` and `FloorPlanControl` become the plan view (metres, backgrounds, levels); its grid index stays for rendering | ⚑GEO29, ⚑GEO33, ⚑GEO32, ⚑GEO47, ⚑GEO51 |
| YFex.Domain (`YFex.Location.Public`) | better placement | structured `Address` with `GeoPoint? Point`; CEP geocoder adapter; IBGE meshes as an optional dataset | ⚑GEO31, ⚑GEO34 |
| YFex.Web | used | HTTP clients of the providers, per-scope endpoints and keys | ⚑GEO24 |
| YFex.Resilience | used | retries and timeouts of provider calls | ⚑GEO24 |
| YFex.Cqrs | used | geocode and route queries cached by the query cache | ⚑GEO24 |
| YFex.Messaging | used | geofence events between modules and nodes | ⚑GEO18 |
| YFex.Privacy | used | location is personal data: masking in logs, track retention and erasure | ⚑GEO10, ⚑GEO19 |
| YFex.Installations | used | geofence gives a `GeoPresenceHint` only; `SitePresence` stays the proof | ⚑GEO18 |
| YFex.Authentication | fits later | the off-site rule may show the hint; no change asked | ⚑GEO18 |
| YFex.Hierarchies (design) | used, lacks a runtime code scheme | region trees and place codes as hierarchy keys; place filters through `HierarchyFilter`; a segmented `CodeScheme` defined at run time | ⚑GEO34, ⚑GEO45 |
| YFex.Datasets (stub), YFex.Reports (design) | fits later | group by cell, region, city or place; thematic layers; a map image placed on report pages | ⚑GEO35, ⚑GEO50 |
| YFex.Search | fits later | distance ranking for "near me" | ⚑GEO36 |
| YFex.Files (design) | used | offline map region packs | ⚑GEO30 |
| YFex.Jobs | used | refresh of self-hosted routing and geocoding data; track compaction | ⚑GEO25 |
| YFex.Provisioning (design) | fits later | creates the self-hosted OSRM, Nominatim and tile servers | ⚑GEO25 |
| YFex.Studio (design) | fits later | Reactions on geofence events; map on user-built screens | ⚑GEO18, ⚑GEO33 |
| YFex.Time | used | trusted time on readings when a decision depends on them | ⚑GEO16 |
| YFex.Validation | used | range checks of `GeoPoint` fields in specs; no new feature | — |
| YFex.Localization | used | coordinate and distance formats and messages through its catalogs | — |
| YFex.Expressions | not used | no geographic functions in the language for now | — |
| YFex.Rules | not used | a rule reads a precomputed `InZone` fact, not geometry | — |
| YFex.Tenancy (+ Registry) | used | a place carries its owning scope; a store scope may name its site place; a shelf is never a scope | ⚑GEO52 |
| YFex.State, YFex.Mvvm, YFex.NavigatR | not used | the map binds like any control; deep links may carry `circle:` text | — |
| YFex.Capabilities | not used | — | — |
| YFex.Authorization, YFex.Licensing, YFex.CustomLogic | not used | — | — |
| YFex.Actors, YFex.Audit | not used | location changes are audited as ordinary changes | — |
| YFex.Cryptography | not used | `GeoPoint` canonical bytes use core's form; no keys | — |
| YFex.Logging | used | logs `GeoPoint` through its `ILogValue` | ⚑GEO10 |
| YFex.Notifications | not used | a WhatsApp location message could carry a `GeoPoint` later | — |
| YFex.Offline | not used | offline needs only the device-side index and tiles | — |
| YFex.Orchestration, YFex.EventSourcing | not used | a delivery route is an app process | — |
| YFex.Networking | not used | network location is not geography | — |
| YFex.Profiling, YFex.Security, YFex.System | not used | location telemetry is not proposed | — |
| YFex.Automation | not used | — | — |
| YFex.Documents (design) | used | PDF pages of architects' plans as plan backgrounds through its rasterizer (DO-P6) | ⚑GEO46 |
| YFex.Barcodes (design) | used | location labels carry the place code as a barcode; Devices printers print them | ⚑GEO45, ⚑GEO49 |
| YFex.Xml, YFex.Interchange | not used | KML is read and written by the library's own small reader (no XSD model needed) | ⚑GEO50 |
| YFex.Backup, YFex.Cluster, YFex.Hosting, YFex.Installer | not used | — | — |
| Outside libraries | not used | NetTopologySuite, ProjNet, H3, Mapsui only through adapters if chosen | ⚑GEO11, ⚑GEO13, ⚑GEO14, ⚑GEO29 |

## Requests

| ⚑ | Owner | Owner ⚑ | Change | Breaking | Needed by |
|---|---|---|---|---|---|
| ⚑GEO37 | YFex.Filters | [⚑FL72](../filters/decisions.md) | ⚑FL40: name core GeoArea (Circle with a Length radius, GeoBox, GeoPolygon; core namespace YFex.Geography, geography ⚑GEO2, ⚑GEO7) as the filter parameter type; in-memory match through YFex.Geography's Contains; SQL through YFex.Data.Filtering with the rules of geography 04 §4 (native for circles with a tolerance, planar geometry for polygons, else box prefilter + memory finish); text circle:lat,lon,5km and box:s,w,n,e; JSON as geography 05 §3 | no | GEO-P3 |
| ⚑GEO38 | YFex.UI (data-and-logic) | [⚑DG133](../../../../YFex.UI/docs/plans/data-and-logic/decisions.md) | `YMapView` (raster tiles from `ITileSource`, Web Mercator, layers, editing of areas, MBTiles, caches) and the map data view over any list with a `GeoPoint` field (⚑DV4's later view); chat `LocationPart` carries core `GeoPoint`; 06 §4 | no (new control) | GEO-P6 |
| ⚑GEO39 | YFex.Devices | — | NMEA `GeoPosition` replaced by core `GeoPoint` (parser, writer, simulator, manager app, VirtualCom sample, docs 06 and 07); `IPositionSource` for NMEA receivers and platform location (Windows, Android, Apple, Linux GeoClue) with mock-location flags; in the [YFex.Devices README](../../../../YFex.Devices/README.md) requests section; 05 §2, 06 §5 | yes (rename of `GeoPosition` for Devices callers) | GEO-P1, GEO-P2 |
| ⚑GEO40 | YFex.Data | [⚑DS46](../data-schema/decisions.md) | `GeoPoint` column kind (two doubles, optional native type per engine), spatial index DDL and the SQLite R*Tree table, `IQueryDialect` geo members, `GeoPoint?` row mapping, `GeoArea` in `YFex.Data.Filtering`, EF complex type without NetTopologySuite; in [data-schema 12](../data-schema/12-overview.md) §5.2, ⚑DS46; 04 §2, 04 §5 | no (additive) | GEO-P3 |
| ⚑GEO53 | YFex.Hierarchies | ⚑HR40 | a runtime segmented CodeScheme beside IHierarchyKey: levels defined by an admin at run time (label, width, character class, separator), e.g. {Zona:A-Z}-{Corredor:00}-{Módulo:00}-{Nível:A-F} or an account mask 9.9.99.999; parse, format, validate, Parent, IsWithin and the ordinal range for codes of a scheme; used by places (09 §4) and account or cost-centre codes; also optional levels and one scheme per site | no | GEO-P8 |
| ⚑GEO54 | YFex.UI | ⚑IG2 | plan view on the shared CameraSurfaceBase: FloorPlanControl gains world units in metres (PlanPoint 1:1, Y up), a background (image, SVG, PDF page), two-point calibration, levels, scale bar, snapping in metres, drawing and numbering footprints, styled and thematic layers; the same base carries YMapView with a Web Mercator frame and tiles (⚑GEO38), and georeferenced plans overlay the world map; 09 §5, 09 §6 | no | GEO-P9 |
