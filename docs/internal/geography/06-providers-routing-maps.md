# 06 — Providers, routing, geofences and maps

## 1. Provider contracts (⚑GEO24)

In `YFex.Geography.Public` (contracts only, so an app or a Domain adapter implements them without the engine):

```csharp
public interface IGeocoder
{
    ValueTask<IReadOnlyList<GeocodeResult>> ForwardAsync(GeocodeQuery query, CancellationToken ct = default);
    ValueTask<IReadOnlyList<GeocodeResult>> ReverseAsync(GeoPoint point, CancellationToken ct = default);
}
public sealed record GeocodeQuery(string? Text = null, AddressParts? Parts = null, Country? Country = null,
    GeoBox? Bias = null, int Max = 5);
public sealed record GeocodeResult(GeoPoint Point, AddressParts Parts, GeocodePrecision Precision,  // Rooftop, Street, PostalCode, City
    double Confidence, string Provider);
public sealed record AddressParts(string? Street, string? Number, string? District, string? City,
    string? Region, string? PostalCode, Country? Country);              // plain parts: the library is country-neutral

public interface IRouter
{
    ValueTask<Route> RouteAsync(ReadOnlyMemory<GeoPoint> via, RouteProfile profile, CancellationToken ct = default);
    ValueTask<RouteMatrix> MatrixAsync(ReadOnlyMemory<GeoPoint> from, ReadOnlyMemory<GeoPoint> to,
        RouteProfile profile, CancellationToken ct = default);
}
public sealed record Route(Length Distance, TimeSpan Duration, GeoLine Line, IReadOnlyList<RouteLeg> Legs);

public interface IMapMatcher { ValueTask<MatchedTrack> MatchAsync(GeoTrack track, RouteProfile profile, CancellationToken ct = default); }
public interface ITileSource { ValueTask<TileImage?> GetAsync(TileId id, CancellationToken ct = default); TileSourceInfo Info { get; } }
```

- HTTP implementations go over **YFex.Web** (per-scope endpoints and keys, OAuth where a provider needs it), with
  **YFex.Resilience** policies; geocode and route answers cache through Cqrs query caching or Persistence, within each
  provider's terms (⚑GEO25).
- One package per provider: `YFex.Geography.Osrm`, `.Valhalla`, `.Nominatim`, `.Google`, `.Here`, `.Mapbox` (only those
  a product asks for; first two in ⚑GEO25).
- Country data stays out of the library: the Brazilian CEP lookup (ViaCEP, BrasilAPI; CEP → street, district, city, some
  give coordinates) is a Domain adapter in `YFex.Location` that implements `IGeocoder` for postal codes (⚑GEO31).

## 2. Routing and route suggestion (⚑GEO26–GEO28)

- **Road routing is a service.** OSRM (BSD-2, fastest, car/bike/foot profiles, `route`, `table`, `match`, `trip`) or
  Valhalla (MIT, time-dependent costs, isochrones, `trace_route`) run over an OpenStreetMap extract of Brazil, self-hosted
  by the vendor (Provisioning creates the server; a daily or weekly data refresh is a Jobs job). Paid APIs (Google Routes,
  HERE, Mapbox) are alternative providers behind the same `IRouter`.
- **Stop ordering is built** (`YFex.Geography.Routing.StopPlanner`): a pharmacy motoboy with 8–30 deliveries, a field
  salesperson with 10 visits. Input: start, optional end, stops with optional time windows and service times, a matrix
  from `IRouter.MatrixAsync` (or haversine × a road factor offline). Nearest neighbour, then 2-opt and Or-opt until no
  gain; under 50 ms for 50 stops. Output: order, ETAs, late stops. Beyond one vehicle or 50 stops: an external VRP
  service (VROOM, OR-Tools) behind an `IStopPlanner` implementation.
- **Small graphs are built**: `Dijkstra` and `AStar` over an app-supplied `IGraph<TNode>` (stockroom aisles, campus
  paths); the haversine or Euclidean heuristic. Not used for roads.
- **Turn-by-turn** goes to the phone's navigation app through a deep link (`geo:`, Google Maps, Waze URLs) built by
  `NavigationLinks` (NavigatR-like, no SDK).

**Route options (⚑GEO56).** "Fastest" depends on what is being minimised, so every route request carries its costs:

```csharp
public sealed record RouteOptions(RouteProfile Profile,              // Car, Motorcycle, Bicycle, Foot, Cart (indoors)
    RouteGoal Goal = RouteGoal.Fastest,                              // Fastest (time) | Shortest (distance)
    RouteAvoid Avoid = RouteAvoid.None,                              // flags: Tolls, Highways, Ferries, Unpaved; Stairs, Lifts (indoors)
    int Alternatives = 0,                                            // 0 = the best route only; at most 3
    DateTimeOffset? DepartAt = null);                                // time-dependent costs when the provider has them
Task<IReadOnlyList<Route>> RouteAsync(IReadOnlyList<Waypoint> waypoints, RouteOptions options, CancellationToken ct);
// Route: Distance, Duration, Geometry (GeoLine), Legs (one per pair of waypoints, each with its distance and duration)
```

- Roads: profiles and avoid flags map to the provider (OSRM: one server profile per vehicle, `exclude` classes; Valhalla:
  costing options per request). A flag the provider cannot honour is an error, not a silent ignore.
- Alternatives on roads come from the provider (OSRM `alternatives`, which works only between two waypoints; Valhalla
  alternates). Indoors, Yen's k-shortest paths over the walkway graph, keeping only paths that share less than ~70 % of
  their length with a better one (09 §7).
- Live traffic is not part of the design: it comes only from paid providers (Google Routes, HERE) behind the same
  `IRouter`, and `DepartAt` passes through to them.

**Stops in the middle (⚑GEO57).** A route is rarely just A to B. The cases, and who handles each:

| Case | Example | Handled by |
|---|---|---|
| Fixed via points | store → collect a prescription at the clinic → customer | `IRouter.RouteAsync` with the waypoints in order; one leg per pair |
| Free order between a fixed start and end | leave the store, deliver 12 orders, end at the second branch | `StopPlanner` with `End` (already in ⚑GEO27) |
| Pinned stops | the bank deposit is always the third stop; the return to the store is last | `Pinned(stop, position)` or `Last(stop)` |
| Fixed sequences inside a free order | three orders for one condominium, delivered together | `Sequence(a, b, c)`: kept consecutive, the block moved as one |
| Collect before deliver | take a product from another branch, then deliver it | `Before(pickup, drop)`: every move checks the pair still holds |
| Capacity with a reload in the middle | the bag holds 8 orders; 14 to deliver | `Capacity` per stop and vehicle; the planner inserts `Depot` visits where the load runs out |
| A stop added during the route | a new order arrives with the motoboy halfway | `Replan(current position, visited, added, removed)`: visited stops frozen, the stop being driven to kept, cheapest insertion of the new stop, then 2-opt on the rest |
| A stop along the way | "a pharmacy with stock on the way", "fuel without a long detour" | `DetourSearch` (⚑GEO58): candidates in a corridor around the route, ranked by extra time |

- Constraints are checked inside nearest neighbour, 2-opt and Or-opt, so the planner never proposes an order that
  breaks one; when none satisfies all of them, the result names the broken constraint instead of an order.
- Time windows and service times (⚑GEO27) apply to every stop kind, depots included.
- `DetourSearch`: buffer the route line (03 §5 box and polygon tests over the `GeoIndex`), take the candidates inside,
  compute for each the extra cost of the cheapest insertion between two consecutive legs (`cost(a, x) + cost(x, b) −
  cost(a, b)`, from one `MatrixAsync` call), keep those under the budget. A radius around the current position ignores
  direction and suggests places behind the driver.
- Several vehicles, pickups and deliveries at scale, or more than 50 stops stay an external VRP service (VROOM supports
  pickup-and-delivery pairs, capacities and time windows) behind `IStopPlanner`.

## 3. Geofences (⚑GEO18)

```csharp
public sealed record Geofence(string Id, GeoArea Area, Length Margin, TimeSpan Dwell);
public sealed class GeofenceMonitor   // YFex.Geography; fed by IPositionSource readings
{
    public IAsyncEnumerable<GeofenceEvent> WatchAsync(IAsyncEnumerable<GeoReading> readings, CancellationToken ct);
}   // GeofenceEvent: Entered | Dwelling | Left, with the reading that caused it
```

- Inside only when the distance to the area's edge exceeds the reading's accuracy, outside only beyond `Margin`
  (hysteresis): a reading with 80 m accuracy at a 50 m store fence decides nothing.
- Readings with impossible speed or `Source = Simulated` on a production build are ignored; Android mock-location
  readings are flagged by Devices.
- **A geofence is a hint, never proof.** GPS is spoofable exactly like the Wi-Fi name Installations rejects
  ([installations 11](../installations/11-mobile-handhelds.md), section 5.1). "In the store" for permissions stays `SitePresence` (⚑I30); a geofence may add a `GeoPresenceHint` that
  Installations or Authentication may show or log (⚑GEO18).
- Events go out through YFex.Messaging; a clock-in or a delivery-arrived rule reacts through Studio Reactions or a
  Cqrs command.

## 4. Map display in YFex.UI (⚑GEO29, ⚑GEO30)

`YMapView` (YFex.UI, Avalonia first; package name with the UI plan):

- Raster XYZ tiles from `ITileSource` (online URL template, MBTiles file, memory cache + disk cache through Persistence),
  Web Mercator, zoom 0–19, pan and pinch with inertia, keyboard zoom, attribution text from the source (required by
  OpenStreetMap and every provider).
- Layers drawn with `DrawingContext` (avalonia-2d-drawing patterns): markers (`GeoPoint` + template), clusters
  (grid clustering per zoom), lines (`GeoLine`, `GeoTrack`, routes), areas (`GeoArea`), heat layer from grouped counts.
- Editing: pick a point, drag a marker, draw and edit a polygon or circle (delivery zones), snapping and validity
  through `YFex.Geography`.
- Bindings: `Center`, `Zoom`, `Items` + `LocationPath` (a data view "map" over any list with a `GeoPoint` field,
  data-and-logic ⚑DV4 later view), selection like the other data views.
- Offline: MBTiles region packs (raster) downloaded through YFex.Files or the app; size guidance: a city at zoom 0–16 is
  roughly 50–300 MB.
- Not built: vector tile rendering (styles, labels, fonts: a renderer of its own), 3D, globe view.

Tiles: the OpenStreetMap public tile servers forbid heavy or offline use (their tile usage policy); production uses a
self-hosted tile server or a paid provider, development may use the public servers with attribution (⚑GEO30).

## 5. Positions from devices (⚑GEO17)

`IPositionSource` (contract in `YFex.Geography.Public`: `IAsyncEnumerable<GeoReading> ReadAsync(ct)`, `Current`,
`Status`). Implementations belong to YFex.Devices, which owns device protocols and platform adapters: NMEA over a serial
or Bluetooth GPS (today's parser), Windows `Geolocator`, Android `LocationManager` (fused provider without Google Play
services where possible), iOS/macOS CoreLocation, Linux GeoClue over D-Bus, and `SimulatedGps` for tests. Permission
prompts and consent go through the platform adapter and core `Consent` (location is a consent purpose when collected for
profiling, not when the user asks for "near me").
