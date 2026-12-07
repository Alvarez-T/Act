# 02 — Use cases and usability

## 1. Scenarios ranked by real need

Rank: **1** a product needs it in its first versions; **2** a product feature that needs a provider or a dataset;
**3** possible, but not a product need, so not built (an app may still call a provider directly).

| Scenario | Who asks | Rank | What it needs | Built by |
|---|---|---|---|---|
| A coordinate on an address (customer, supplier, store) | Farma, Brain, every ERP record | 1 | `GeoPoint?` on the record, two columns | core, Data (04 §2) |
| Nearest store / nearest pharmacy with stock | Farma, e-commerce, marketplace | 1 | distance, box prefilter, k-nearest | core, `YFex.Geography`, Data |
| Delivery radius and delivery fee by zone | Farma delivery, retail | 1 | `GeoArea` (circle, polygon), point-in-area, zones drawn on a map | core, `YFex.Geography`, UI |
| Spatial filter in a query or report ("customers within 5 km of store 12", "sales in zone North") | reports, Datasets, filters | 1 | `GeoArea` filter value, SQL push-down | core, filters, Data (⚑FL40) |
| Map in a form or detail page (show the address, pick a point) | forms, CRM screens | 1 | map control, raster tiles, marker, pick | YFex.UI, tile provider |
| Address → coordinates (geocoding), CEP → address | address entry, imports | 2 | `IGeocoder`, a provider; CEP lookup is Brazilian | providers, Domain |
| Coordinates → address (reverse geocoding) | handheld check-in, delivery proof | 2 | `IGeocoder.ReverseAsync` | providers |
| GPS positions from a receiver or the phone | handhelds, delivery staff, vehicles | 2 | position readings from NMEA or the platform | Devices (⚑GEO17) |
| GPS tracks: distance travelled, stops, time on route | delivery proof, mileage refunds, field sales | 2 | `GeoTrack`, simplification, stop detection | `YFex.Geography` |
| Geofencing (arrive at store, leave delivery zone, clock-in on site) | handhelds, HR clock-in, delivery | 2 | areas + engine with hysteresis; a hint, never proof (⚑GEO18) | `YFex.Geography` |
| Route between two points (time, distance, line) | delivery fee by road distance, ETA | 2 | `IRouter` + routing engine | providers (OSRM, …) |
| Delivery route for a few stops ("trajetória" suggestion) | pharmacy motoboy, field sales visits | 2 | distance matrix + stop ordering ≤ 50 stops | `YFex.Geography.Routing` + `IRouter` |
| Offline map on a handheld | field sales, deliveries in poor coverage | 2 | MBTiles region pack, offline nearest search | UI, Persistence, Files |
| Map-matching a GPS track to roads | mileage audit, fraud check | 3 | HMM matcher over a road graph | provider only (OSRM `match`) |
| Fleet vehicle routing (hundreds of stops, many vehicles, capacities) | logistics products | 3 | VRP solver | external service (⚑GEO27) |
| Turn-by-turn navigation with voice | — | 3 | a navigation app | the phone's map app through a deep link |
| Heat maps and sales by region | BI, reports | 2 | group by region, geohash cell or IBGE city | Datasets, Reports, `YFex.Geography` |
| Cartography: projections, printed maps, GIS layers | — | 3 | PROJ, shapefiles, styling | not built (⚑GEO14) |
| Region hierarchy (country > state > city > neighbourhood > zone) | sales regions, tax by city | 1 | named areas in a tree | hierarchies (⚑GEO34) |
| Indoor or warehouse paths (picking order in a stockroom) | stock picking | 2 | small graph, A*/Dijkstra | `YFex.Geography.Routing` (⚑GEO28) |

## 2. Usability principles

- **One type everywhere.** A record, a filter, a chat part, an NMEA fix and a map marker all hold the same `GeoPoint`;
  the developer never converts between `(lat, lon)` tuples, two `double?` fields and GeoJSON arrays.
- **Latitude first in our API, longitude first only in GeoJSON.** The order mistake is the most common geography bug
  (`[lon, lat]` in GeoJSON, `POINT(lon lat)` in WKT, `ST_MakePoint(lon, lat)` in PostGIS, `geography::Point(lat, lon,
  4326)` in SQL Server). Constructors take named parts (`new GeoPoint(latitude: -23.55, longitude: -46.63)`); only the
  format writers emit the other order (⚑GEO5).
- **Units are types.** A radius is a core `Length`, never a `double` in an unknown unit; a speed is metres per second in
  readings and formatted by the UI.
- **No provider in the call site.** "Route from A to B" is `router.RouteAsync(a, b)`; whether OSRM, Valhalla or Google
  answers is composition (⚑GEO24).
- **The same answer in memory and in SQL.** A `GeoArea` filter returns the same rows from a list and from a table; where
  an engine's native function differs, the bridge prefilters in SQL and finishes in memory (⚑GEO22).
- **Location is personal data.** A person's position logs masked and keeps a retention period (⚑GEO10, ⚑GEO19).
- **Works offline.** Distances, areas, geofences, tracks and nearest search over local data need no network; only
  geocoding, road routing and online tiles do, and each says so in its contract.

## 3. Where a usability problem shows up today

- An app that wants "within 5 km" today writes haversine again or references YFex.Devices for `GeoPosition`.
- A Farma address is one string, so neither geocoding nor delivery zones nor a map can use it (D2).
- A filter author cannot offer a location filter at all (⚑FL40 deferred).
- A screen that wants a map has no control and no tile contract; a WebView with Leaflet is the only way out, and it
  does not run under AOT on every platform YFex.UI targets.
