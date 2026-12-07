# Geography — positions, areas, distances, routes and maps — Decisions

## Verdict and placement

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO1 | open 2026-12-05 | Own library | yes, thin: core shapes + new repository `YFex.Geography` (algorithms, contracts, route helpers, providers); no road routing engine, geocoding dataset, tile server or vector renderer of our own | no library (each app its own: D1–D4 stay); a full GIS library (NetTopologySuite-sized, unused by the products); our own routing engine | [01 §3](01-survey.md) |
| ⚑GEO2 | open 2026-12-05 | Placement | core namespace `YFex.Geography` holds the shapes only; behaviour as extension members in package `YFex.Geography` (repo YFex.Geography, foundation library candidate); Data, UI, Devices and Domain parts in their owners | all in core (math in core, against core's rule); all in the new repo (core filters cannot name `GeoArea`); keep in Devices (filters and Data cannot reference Devices) | [08 §1](08-placement-and-phases.md), [05 §1](05-core-types-and-filters.md) |
| ⚑GEO3 | open 2026-12-05 | Name of the coordinate | `GeoPoint` for coordinates; "position" stays for a reading with time and accuracy (`GeoReading`) | keep `GeoPosition` (fewer renames, mixes a point with a reading); `LatLng`; `Coordinate` (clashes with planar geometry names) | 05 §1, 05 §2 |
| ⚑GEO4 | open 2026-12-05 | Representation | two `double`s, WGS-84 degrees, validated, longitude normalized to [−180, 180); absence is `GeoPoint?` | int32 E7 (8 bytes, 1.1 cm; conversions everywhere); `decimal` (slow trigonometry); `default` as empty ((0, 0) is a real place) | 05 §1 |
| ⚑GEO5 | open 2026-12-05 | Text and JSON | text latitude first, invariant, 6 decimals; JSON object `{ "lat", "lon" }`; longitude-first order only in the GeoJSON and WKT writers | JSON array `[lat, lon]` (confused with GeoJSON's `[lon, lat]`); GeoJSON everywhere | 05 §1, [02 §2](02-use-cases.md) |
| ⚑GEO6 | open 2026-12-05 | Distance model | sphere of mean radius (haversine) by default; Karney geodesic later in `YFex.Geography` when a survey-grade need appears | Vincenty (fails near antipodal points); ellipsoid by default (≈ 50× slower, unneeded at retail scale) | [03 §2](03-algorithms.md) |
| ⚑GEO7 | open 2026-12-05 | Area shapes | `GeoArea` union: `Circle(GeoPoint, Length)` \| `GeoBox` \| `GeoPolygon` (outer ring + holes, always valid, outer ring counter-clockwise) | no holes; multipolygons (a zone of several pieces becomes several rows); polygons only (a circle as a 64-gon is not exact) | 05 §1, 03 §3 |
| ⚑GEO8 | open 2026-12-05 | Polygon edges | straight lon/lat edges (planar, as GeoJSON and PostGIS `geometry`); polygons crossing ±180° refused | great-circle edges (match `geography`, differ from GeoJSON tools and map editors) | 03 §3, [04 §4](04-storage-and-queries.md) |
| ⚑GEO9 | open 2026-12-05 | Units | radius and distances as core `Length`; `MetresTo` returns `double` for hot loops; speeds in metres per second | `double` metres everywhere (unit mistakes); a new `Distance` type (duplicates `Length`) | 05 §2 |
| ⚑GEO10 | open 2026-12-05 | Privacy | `GeoPoint` logs as `DataCategory.Location`, rounded to 2 decimals (~1 km) unless the log field is marked safe; a person's tracks get a retention period through YFex.Privacy | log raw coordinates; never log them | 05 §3, 02 §2 |

## Algorithms

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO11 | open 2026-12-05 | Third-party geometry | build the set in 03 without NetTopologySuite; NTS only through an adapter if polygon boolean operations are ever needed | NetTopologySuite as the base (BSD-3, large, planar-only model, its types in every API) | 03 §1, 03 §3 |
| ⚑GEO12 | open 2026-12-05 | Spatial indexes | geohash keys and a static packed R-tree (`GeoIndex`, STR) | dynamic R*-tree; KD-tree (points only); geohash only | 03 §5 |
| ⚑GEO13 | open 2026-12-05 | H3 and S2 | not built; an adapter later if analytics need hexagon bins | port H3 (large); port S2 | 03 §5 |
| ⚑GEO14 | open 2026-12-05 | Projections | Web Mercator and local tangent plane built; UTM later; any EPSG code only through a ProjNet or PROJ adapter | ProjNet as a dependency now; native PROJ | 03 §7 |
| ⚑GEO15 | open 2026-12-05 | Geometry formats | GeoJSON, WKT and WKB/EWKB readers and writers in `YFex.Geography`, AOT | NetTopologySuite IO; GeoJSON only (Data needs WKB for native columns) | 03 §7 |

## Positions, tracks and geofences

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO16 | open 2026-12-05 | Readings and tracks | `GeoReading` (point, time, accuracy, altitude, speed, heading, source) and `GeoTrack` in `YFex.Geography`; smoothing later | Devices' `GnssFix` as the reading (NMEA fields everywhere); readings in core (one boundary names them today) | 05 §4 |
| ⚑GEO17 | open 2026-12-05 | Position sources | contract `IPositionSource` in `YFex.Geography.Public`; implementations in YFex.Devices (NMEA, Windows, Android, Apple, Linux GeoClue, simulator) | contract in Devices (an app reading positions takes all of Devices); platform code in the geography repo (Devices owns platform adapters) | [06 §5](06-providers-routing-maps.md) |
| ⚑GEO18 | open 2026-12-05 | Geofences | `GeofenceMonitor` with accuracy-aware hysteresis and dwell, events through Messaging; a geofence is a hint (`GeoPresenceHint`), never a replacement for Installations `SitePresence` | platform geofencing APIs (Google Play services on Android, count limits); a geofence as presence proof (GPS is spoofable) | 06 §3 |
| ⚑GEO19 | open 2026-12-05 | Track storage and retention | encoded polyline (or delta varint) per track segment; Persistence on devices, Data centrally; retention and erasure through YFex.Privacy | one row per reading (large); no retention rule | 05 §4, 02 §2 |

## Storage and queries

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO20 | open 2026-12-05 | Default storage | two `double` columns + composite index on every engine; native spatial column opt-in per property; SQLite R*Tree opt-in; SpatiaLite not used; a geohash column only if GEO-P0 shows a gain | native types always (SQLite has none; customer servers may lack PostGIS); SpatiaLite (native extension per platform); geohash only | 04 §2, 04 §3 |
| ⚑GEO21 | open 2026-12-05 | EF Core | `GeoPoint` as two scalar properties through a complex type; no NetTopologySuite; native columns only through the Data mapper | EF's NTS spatial mapping (NTS types in entities) | 04 §5 |
| ⚑GEO22 | open 2026-12-05 | Same rows in SQL and memory | native distance for circles with a documented ±0.3 % boundary tolerance and an `exact` opt-in; planar `geometry` for polygons and boxes; the fallback always prefilters by box and finishes in memory | always finish in memory (reads more rows); always native (results differ by engine) | 04 §4 |
| ⚑GEO23 | open 2026-12-05 | Offline nearest on devices | in-memory `GeoIndex` rebuilt at start now; a geohash layout in Persistence once the ordered prefix scan ([⚑HR38](../hierarchies/decisions.md)) exists | a spatial store of our own; SQLite R*Tree on devices (fine where the app already uses SQLite) | 04 §1, 04 §5 |

## Providers and routing

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO24 | open 2026-12-05 | Provider contracts | `IGeocoder`, `IRouter`, `IMapMatcher`, `ITileSource`, `IStopPlanner` in `.Public`; HTTP over YFex.Web with YFex.Resilience; one package per provider; caching through Cqrs or Persistence | one hard-wired provider; providers inside `YFex.Geography` | 06 §1 |
| ⚑GEO25 | open 2026-12-05 | First providers | OSRM (route, matrix, match) and Nominatim (geocoding), self-hosted by the vendor; Google, HERE, Mapbox on demand; caching within each provider's terms | Google first (terms limit caching and use with other maps; cost per call); public OpenStreetMap servers in production (their usage policy forbids it) | 06 §1, 06 §2 |
| ⚑GEO26 | open 2026-12-05 | Road routing engine | not built; services only | contraction hierarchies of our own over OpenStreetMap (a project of its own); Itinero (.NET, maintenance uncertain) | 03 §6, 06 §2 |
| ⚑GEO27 | open 2026-12-05 | Route suggestion | built `StopPlanner` (nearest neighbour + 2-opt + Or-opt, time windows, ≤ 50 stops, one vehicle); beyond that an external VRP service behind `IStopPlanner` | always external (a server call for 10 stops); a full VRP solver of our own | 06 §2, 03 §6 |
| ⚑GEO28 | open 2026-12-05 | Small-graph search | Dijkstra and A* over `IGraph<TNode>` in `YFex.Geography.Routing` | a general `YFex.Graphs` library (one consumer today); in core | 03 §6, 06 §2 |

## UI, addresses and other libraries

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO29 | open 2026-12-05 | Map control | own `YMapView` in YFex.UI: raster tiles, Web Mercator, `DrawingContext` layers, editing, MBTiles; no vector tiles | Mapsui (MIT, Avalonia, brings BruTile and NTS; AOT to verify in GEO-P0); WebView + Leaflet (no AOT WebView on every platform) | 06 §4 |
| ⚑GEO30 | open 2026-12-05 | Tiles and offline packs | `ITileSource` with URL template, MBTiles and caches; self-hosted or paid tiles in production, public OSM tiles only in development with attribution; region packs through YFex.Files | public OSM tiles in production; tiles bundled in installers | 06 §4 |
| ⚑GEO31 | open 2026-12-05 | Postal address | structured `Address` in Domain `YFex.Location.Public` (typed `Cep`, `City`, `UF`, `Country`, `GeoPoint? Point`) and the CEP geocoder adapter there; `YFex.Geography` stays country-neutral (`AddressParts`) | `Address` in core (an international address model is large: per-country formats); in `YFex.Geography` (Brazilian rules in infrastructure) | 06 §1, [07 §6](07-examples.md) |
| ⚑GEO32 | open 2026-12-05 | Duplications D1–D4 | Brain `EntityAddress`, chat `LocationPart` and DataMining `Latitude`/`Longitude` move to `GeoPoint`; Brain, Payment and Farma addresses to the Domain `Address`; DataMining `BrCep`/`BrUf`/`BrMunicipioCode` validate with the Domain types; atlas finding F54 | leave each owner as it is | 01 §2 |
| ⚑GEO33 | open 2026-12-05 | Map data view | a "map" data view over any list with a `GeoPoint` field, on `YMapView` (data-and-logic ⚑DV4's later view) | a map only as a standalone control | 06 §4 |
| ⚑GEO34 | open 2026-12-05 | Regions | named regions are `GeoArea` rows; region trees use hierarchies' `HierarchyPath`; no boundary data bundled; IBGE municipality meshes as an optional Domain dataset | IBGE meshes in the library (hundreds of MB, Brazil only); a region type with its own parent links | 02 §1 |
| ⚑GEO35 | open 2026-12-05 | Datasets and Reports | group by geohash cell, region or IBGE city; heat layer drawn from grouped counts | spatial aggregation inside the map control | 04 §5 |
| ⚑GEO36 | open 2026-12-05 | Search "near me" | YFex.Search providers may rank by distance through `YFex.Geography`; no Search change now | a geographic search provider of our own | 02 §1 |

## Requests to other libraries

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO37 | open 2026-12-05 | Request to YFex.Filters (GeoArea) | depend on YFex.Filters: answer ⚑FL40 by naming core `GeoArea` (circle with a `Length` radius, box, polygon) as the filter parameter type; in-memory match through `YFex.Geography`; SQL through `YFex.Data.Filtering` with the rules of 04 §4; text and JSON forms of 05 §3 | keep ⚑FL40 deferred (no location filter); a filter-only area type (a second area type beside geofences and zones) | → [⚑FL72](../filters/decisions.md), 05 §3 |
| ⚑GEO38 | open 2026-12-05 | Request to YFex.UI (map control, map data view) | depend on YFex.UI: YMapView (raster tiles from ITileSource, Web Mercator, layers, editing of areas, MBTiles, caches) and the map data view over any list with a GeoPoint field (⚑DV4's later view); chat LocationPart carries core GeoPoint; recorded as data-and-logic ⚑DG133 | WebView with Leaflet; Mapsui (⚑GEO29) | → [⚑DG133](../../../../YFex.UI/docs/plans/data-and-logic/decisions.md), 06 §4 |
| ⚑GEO39 | open 2026-12-05 | Request to YFex.Devices (GeoPoint, position sources) | depend on YFex.Devices: NMEA GeoPosition replaced by core GeoPoint (parser, writer, simulator, manager app, sample, docs); IPositionSource implemented for NMEA receivers and platform location (Windows, Android, Apple, Linux GeoClue) with mock-location flags; in the YFex.Devices README requests section | keep GeoPosition in Devices (filters, Data, UI cannot name it); a converter between two types for one thing | → [YFex.Devices README](../../../../YFex.Devices/README.md), 05 §2, 06 §5 |
| ⚑GEO40 | open 2026-12-05 | Request to YFex.Data (spatial columns, GeoArea SQL) | depend on YFex.Data: GeoPoint column kind (two doubles, optional native type per engine), spatial index DDL and SQLite R*Tree, IQueryDialect geo members, GeoPoint? row mapping, GeoArea in YFex.Data.Filtering, EF complex type without NetTopologySuite; in the data-schema README requests table | a raw SqlStep per spatial column (today); NetTopologySuite through EF Core | → [data-schema README](../data-schema/README.md), 04 §2, 04 §5 |

## Local plans, places and the name

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO41 | open 2026-12-05 | Scope beyond GPS | one spatial model with two frames, the Earth and local plans in metres, plus places and custom maps; what is at a place (stock, capacity) stays domain | Earth only (UI keeps unitless plans, apps keep free-text location codes); a separate library for places and plans (two libraries share every algorithm) | [09 §1](09-local-spaces-places-and-name.md) |
| ⚑GEO42 | open 2026-12-05 | Library name | `YFex.Spatial` (repo, packages, core namespace); Earth types keep `Geo*`, plan types `Plan*`, places `Place*`; the design folder renamed `spatial` after the answer, ids keep GEO | `YFex.Geography` (wrong for plans and seats); `YFex.Places` (hides routes and maps); `YFex.Locations` (clashes with Domain `YFex.Location`); `YFex.Maps` (UI only); `YFex.Cartography` | 09 §10 |
| ⚑GEO43 | open 2026-12-05 | Local frames | `PlanPoint` (metres) and `Plan` (levels with elevation, extent, optional georeference: anchor + rotation, or affine from ≥ 3 control points) in the library; planar algorithms shared with the Earth ones; not in core until a second boundary names them | unitless world points (UI `Point2` today); plan types in core now | 09 §3 |
| ⚑GEO44 | open 2026-12-05 | Places | `Place` tree (code, name, app-defined kind, parent, plan and level, footprint or `GeoArea`, owning scope) in `YFex.Spatial.Places`; no quantities | places in Domain (each product its own); places as tenancy scopes | 09 §4 |
| ⚑GEO45 | open 2026-12-05 | Own addressing | place codes from a runtime segmented `CodeScheme` (per level: label, width, character class, separator), owned by hierarchies (also for account and cost-centre masks); location labels through Barcodes and Devices printers | a scheme private to places (accounts get a second one); free-text codes (today's gallery) | 09 §4 |
| ⚑GEO46 | open 2026-12-05 | Custom map backgrounds | image, SVG and PDF page (YFex.Documents rasterizer); calibration by two points and a distance, georeference by control points; DXF later as an adapter; no DWG, IFC or BIM | DWG/IFC import (proprietary or very large); image only | 09 §5 |
| ⚑GEO47 | open 2026-12-05 | One camera for maps and plans | `YMapView` and `FloorPlanControl` on YFex.UI's `CameraSurfaceBase` with a frame projection (plan metres or Web Mercator); plans get metres, background, levels, scale bar; georeferenced plans overlay the world map | two independent controls (two cameras, two layer models) | 09 §6 |
| ⚑GEO48 | open 2026-12-05 | Indoor paths and picking | walkway graph drawn on the plan; A* for walking distances; the same `StopPlanner` orders pick lists | a picking optimizer of its own | 09 §7 |
| ⚑GEO49 | open 2026-12-05 | Indoor position | scanning location labels; BLE, UWB and Wi-Fi RTT not planned (through Devices `IPositionSource` in a plan frame if ever) | beacons now (hardware and calibration per store) | 09 §8 |
| ⚑GEO50 | open 2026-12-05 | Cartography scope | styled layers, thematic maps (choropleth, heat, proportional symbols), legend, scale bar, north arrow, a map image for Reports; import GeoJSON, KML, GeoPackage, export GeoJSON and KML; shapefile later | a GIS cartography toolkit (label engine, generalization, terrain); GeoJSON only | 09 §9 |
| ⚑GEO51 | open 2026-12-05 | Planar index in UI and library | keep both: UI's dynamic `UniformGridSpatialIndex` for rendering and hit tests while items move; the library's packed R-tree for data queries | one index for both (a packed tree rebuilt on every drag; a grid too coarse for millions of points) | 09 §2 |
| ⚑GEO52 | open 2026-12-05 | Places and tenancy | a place carries its owning scope (`TenancyPath`); a store scope may name its site place; a shelf is never a scope | places as tenancy scopes (settings and permissions per shelf); no link | 09 §4 |
| ⚑GEO53 | open 2026-12-05 | Request to hierarchies (runtime code scheme) | depend on YFex.Hierarchies: a runtime segmented CodeScheme beside IHierarchyKey: levels defined by an admin at run time (label, width, character class, separator), e.g. {Zona:A-Z}-{Corredor:00}-{Módulo:00}-{Nível:A-F} or an account mask 9.9.99.999; parse, format, validate, Parent, IsWithin and the ordinal range for codes of a scheme; used by places (09 §4) and account or cost-centre codes; also optional levels and one scheme per site | — | — |
| ⚑GEO54 | open 2026-12-05 | Request to interactive geometry (plans in metres) | depend on YFex.UI: plan view on the shared CameraSurfaceBase: FloorPlanControl gains world units in metres (PlanPoint 1:1, Y up), a background (image, SVG, PDF page), two-point calibration, levels, scale bar, snapping in metres, drawing and numbering footprints, styled and thematic layers; the same base carries YMapView with a Web Mercator frame and tiles (⚑GEO38), and georeferenced plans overlay the world map; 09 §5, 09 §6 | — | — |

## Place storage and routing options

| ⚑ | State | Topic | Decision | Alternatives | Where |
|---|---|---|---|---|---|
| ⚑GEO55 | open 2026-12-06 | Place storage | the hierarchies pattern: id, parent_id, path of ids, depth, child_count, code unique per site, segment, scheme; a code lookup then the path range; HierarchyFilter, ITreeSource, TreeChange and HierarchyIndex reused | a path of codes (renumbering or moving a bay rewrites paths); nested sets (every insert renumbers); codes only, queried with LIKE | [09 §4](09-local-spaces-places-and-name.md) |
| ⚑GEO56 | open 2026-12-06 | Route options | RouteOptions on every route: profile, Fastest or Shortest, avoid flags (tolls, highways, ferries; stairs, lifts indoors), up to 3 alternatives, departure time; roads map them to the provider, an unsupported flag is an error; indoors the edge cost changes and Yen's k-shortest gives alternatives | one fixed profile per provider; alternatives computed by us on roads (needs the road graph) | 06 §2, 09 §7 |
| ⚑GEO57 | open 2026-12-06 | Stops in the middle | via points as ordered waypoints with one leg each; StopPlanner constraints: fixed end, pinned positions, sequences, collect-before-deliver pairs, capacity with depot reloads; Replan during the route (visited and current stop frozen, cheapest insertion, 2-opt on the rest); constraints checked inside every move | order only, constraints left to the app; an external VRP service for any constraint (a server call for 10 stops) | 06 §2, 09 §7 |
| ⚑GEO58 | open 2026-12-06 | Stops along the way | DetourSearch: candidates in a corridor around the route from the GeoIndex, ranked by the extra time of their cheapest insertion (one matrix call), kept under a budget | a radius around the current position (suggests places behind the driver); a provider's search along the route (Google only, paid) | 06 §2 |
| ⚑GEO59 | open 2026-12-06 | Indoor routing speed | all-pairs distance table between access nodes per plan revision, cached until the plan or a closure changes; bidirectional A* for single paths; floors as stair, lift and ramp edges with a lift waiting penalty; ALT only past ~100 k nodes | A* per pair every time (fine once, wasteful on handhelds that recompute); contraction hierarchies indoors (preprocessing for a few hundred nodes) | 09 §7 |
