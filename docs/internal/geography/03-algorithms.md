# 03 — Algorithms: build, or use a service

## 1. Rule of thumb

Build an algorithm when it is small (under ~500 lines), needs no dataset, runs offline and is AOT- and allocation-
friendly. Use an external engine or service when it needs a road graph, an address dataset or rendered map data, or when
a correct implementation is a project of its own (PROJ, contraction hierarchies, H3). Every built algorithm lives in
`YFex.Geography` as extension members on the core types (⚑GEO2), so core keeps only data shapes.

## 2. Distances and directions

| Algorithm | Accuracy | Cost | Decision |
|---|---|---|---|
| Haversine on a sphere of mean radius 6 371 008.8 m | within 0.5 % of the ellipsoid (worst near the poles, about 0.1–0.3 % in Brazil) | ~40 ns, no allocation | build; the default `DistanceTo` (⚑GEO6) |
| Equirectangular approximation | good under ~20 km away from the poles | ~5 ns | build, internal: k-nearest pruning and clustering |
| Vincenty (ellipsoid, iterative) | 0.5 mm, but fails to converge near antipodal points | ~1 µs | not built: Karney replaces it |
| Karney geodesic (GeographicLib algorithm) | 15 nm, always converges | ~2 µs | build later as `Geodesic.Distance` when a survey-grade need appears (⚑GEO6) |
| Initial / final bearing, destination point, midpoint, cross-track distance | spherical | ns | build (move `Offset` and `BearingTo` from Devices) |

## 3. Boxes and areas

| Algorithm | Notes | Decision |
|---|---|---|
| Bounding box of a circle | latitude ± r/R; longitude ± r/(R·cos φ); widened to full longitude near a pole; split in two when it crosses ±180° | build; it is the SQL prefilter of every circle (04 §3) |
| Point in box | with the antimeridian case (`West > East`) | build |
| Point in polygon | crossing-number with the even-odd rule on lon/lat edges (planar, like PostGIS `geometry` and GeoJSON); holes subtract; polygons crossing ±180° are refused at construction (⚑GEO8) | build |
| Polygon area and centroid | spherical excess for the area, planar centroid in a local tangent plane | build |
| Polygon validity | closed ring, at least 3 distinct points, no self-intersection (sweep, O(n log n)), ring orientation normalized (outer counter-clockwise) | build; a `GeoPolygon` is always valid (⚑GEO7) |
| Buffer, union, intersection, difference of polygons | full planar boolean operations are a project of their own (Martinez–Rueda, Vatti) | not built; NetTopologySuite through an adapter if a product ever needs it (⚑GEO11) |
| Convex hull | Andrew's monotone chain | build (cluster outlines on a map) |

## 4. Lines and tracks

| Algorithm | Notes | Decision |
|---|---|---|
| Douglas–Peucker simplification | tolerance in metres, computed in a local tangent plane; iterative (no recursion) | build |
| Visvalingam–Whyatt | better looking for display at low zoom | build |
| Encoded polyline (Google algorithm, precision 5 or 6) | compact text for tracks and routes; most routing APIs answer in it | build |
| Track statistics | length, moving time, stopped time, max speed; outlier rejection by impossible speed and reported accuracy | build |
| Stop detection | stay-point: within D metres for at least T | build |
| Smoothing | a 1-D Kalman filter per axis with the reading's accuracy as noise | build later (⚑GEO16) |
| Map-matching to roads | hidden Markov model over candidate road segments (Newson–Krumm) | external: OSRM `match`, Valhalla `trace_route` (⚑GEO26) |

## 5. Spatial indexes

| Index | Use | Decision |
|---|---|---|
| Geohash (base-32, interleaved bits) | a text or integer key whose prefix is a cell: SQL `LIKE 'prefix%'` or range on engines without spatial types, key-value prefix scan on devices, grouping in reports | build (⚑GEO12) |
| Static packed R-tree (STR, Sort-Tile-Recursive) | in-memory index over thousands to millions of points or polygons; box query and k-nearest; rebuilt, not updated | build (⚑GEO12) |
| Dynamic R*-tree | in-memory inserts and deletes | not built: rebuilding the packed tree is cheaper at our sizes |
| KD-tree | points only | not built: the R-tree covers points and areas |
| H3 (Uber hexagons) | equal-area hexagon analytics | not built; an adapter over the official H3 C library or a .NET port if analytics ask for it (⚑GEO13) |
| S2 (Google cells) | sphere-accurate cell covering | not built (⚑GEO13) |

## 6. Graphs and routes

| Algorithm | Notes | Decision |
|---|---|---|
| Dijkstra, A* (haversine heuristic) over a small in-memory graph | stockroom picking, campus paths, a few thousand nodes; graph given by the app | build in `YFex.Geography.Routing` (⚑GEO28) |
| Contraction hierarchies, multi-level Dijkstra, ALT | road routing over a country (Brazil from OpenStreetMap: ~2 GB PBF, preprocessing in hours, tens of GB of RAM) | not built: OSRM, Valhalla or GraphHopper run it (⚑GEO26) |
| Distance / time matrix | n × m road distances | provider (`IRouter.MatrixAsync`) |
| Stop ordering (open or closed travelling salesman, time windows) | nearest neighbour + 2-opt + Or-opt over a matrix; ≤ 50 stops in under 50 ms | build (⚑GEO27) |
| Stop constraints: pinned positions, sequences, collect-before-deliver pairs, capacity with depot reloads, live replanning | checked inside the same moves; cheapest insertion for an added stop, then 2-opt on the rest (06 §2) | build (⚑GEO57) |
| Detour search (a stop along the way) | corridor around the route over the `GeoIndex`, insertion cost from one matrix call | build (⚑GEO58) |
| k shortest paths, bidirectional A*, all-pairs table between access nodes | indoor alternatives (Yen), faster single paths, picking without a search per pair | build (⚑GEO56, ⚑GEO59) |
| Vehicle routing with several vehicles and capacities | VRP; heuristics plus metaheuristics | external: VROOM or OR-Tools as a service (⚑GEO27) |
| Isochrones (reachable in 15 min) | needs the road graph | provider (Valhalla `isochrone`, OSRM tables + hull) |

## 7. Projections and formats

| Algorithm | Notes | Decision |
|---|---|---|
| Web Mercator (EPSG:3857) ↔ WGS-84, tile x/y/z, ground resolution | the projection of every tile map | build (⚑GEO14) |
| Local tangent plane (ENU) around a point | metres for simplification, buffers and centroids in small areas | build |
| UTM / SIRGAS 2000 zones | Brazilian surveys and IBGE data use SIRGAS 2000 (differs from WGS-84 by centimetres: treated as equal) | build UTM later if a cadastre import needs it (⚑GEO14) |
| Any CRS by EPSG code | datum shifts, grids | not built: ProjNet or PROJ through an adapter (⚑GEO14) |
| GeoJSON, WKT, WKB (+ EWKB SRID) | Utf8JsonWriter / span readers, AOT, no reflection | build (⚑GEO15) |
| MBTiles read | SQLite file of tiles | build in the UI tile source over Microsoft.Data.Sqlite (⚑GEO30) |
| Mapbox Vector Tiles rendering | styles, label placement, fonts | not built (⚑GEO29) |
