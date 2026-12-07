# 05 — Core types and the GeoArea filter

## 1. What core gets, and what it does not

Core's rule (`YFex/AGENTS.md`): a type goes to core when more than one boundary must name it; behaviour goes to the
owning library. Filters (core `YFex.Filters`), Devices (NMEA), Data (mapping), UI chat, Brain, Domain addresses and
Privacy all name a coordinate, and filters must name an area. So core gets the **shapes**, namespace `YFex.Geography`
(⚑GEO2, ⚑GEO3):

| Type | Shape | Core keeps |
|---|---|---|
| `GeoPoint` | `readonly record struct (double Latitude, double Longitude)`, WGS-84 degrees | range checks (latitude −90…90, longitude normalized to [−180, 180)), no NaN; parse/format; JSON; `ICanonicalValue`; `ILogValue` (masked, ⚑GEO10); `IValueObject` |
| `GeoBox` | `(double South, double West, double North, double East)`; `West > East` crosses ±180° | the same; `Contains(GeoPoint)` (comparisons only, no math) |
| `GeoPolygon` | sealed class: outer ring + holes, `ReadOnlyMemory<GeoPoint>` each; always valid (⚑GEO7) | construction checks that need no geometry library (closed, ≥ 3 points, no ±180° crossing); the self-intersection check runs in `YFex.Geography` (`GeoPolygon.Create` there) |
| `GeoArea` | generated non-boxing union (core `Unions`): `Circle(GeoPoint Center, Length Radius)` \| `GeoBox` \| `GeoPolygon` | text and JSON forms, canonical bytes, equality |

Not in core: distance, bearing, offset, point-in-polygon, circle bounding box, readings, tracks, indexes, formats other
than its own text/JSON. They are extension members in `YFex.Geography`, so a call site reads `a.DistanceTo(b)` once that
package is referenced, and core stays free of math that needs tests of its own (⚑GEO2).

```csharp
namespace YFex.Geography;   // core assembly

public readonly record struct GeoPoint : IValueObject, ISpanParsable<GeoPoint>, ISpanFormattable,
    ICanonicalValue<GeoPoint>, YFex.Diagnostics.ILogValue<GeoPoint>
{
    public GeoPoint(double latitude, double longitude) { … }   // throws on out-of-range or NaN; normalizes longitude
    public double Latitude { get; }
    public double Longitude { get; }
    public static bool TryCreate(double latitude, double longitude, out GeoPoint point);
}
// text "G": "-23.550500,-46.633300" (latitude first, invariant, 6 decimals ≈ 11 cm); "D": 23°33′01.8″S 46°37′59.9″W
// JSON: { "lat": -23.5505, "lon": -46.6333 }  — never a bare array (⚑GEO5)
```

`default(GeoPoint)` is (0, 0), a real place in the Gulf of Guinea, so absence is `GeoPoint?`, never `default` (⚑GEO4).

## 2. Moving `GeoPosition` out of Devices

| Today (YFex.Devices) | After |
|---|---|
| `YFex.Devices.Protocols.Nmea.GeoPosition(double Latitude, double Longitude)` | core `YFex.Geography.GeoPoint` (⚑GEO3) |
| `GeoPosition.DistanceTo`, `BearingTo`, `Offset` | `YFex.Geography` extension members `DistanceTo` (→ `Length`), `MetresTo` (→ `double`, hot loops), `BearingTo`, `Offset(bearing, Length)` |
| `GeoPosition.EarthRadiusMeters` | `Geodesy.MeanEarthRadius` (`YFex.Geography`) |
| `GgaData.Position`, `RmcData.Position`, `GnssFix.Position` as `GeoPosition?` | `GeoPoint?` |
| `SimulatedGps.Move(bearing, meters)` | unchanged signature; uses the `YFex.Geography` offset |

Devices then references core (it already does) and `YFex.Geography` for the moving simulator only; the NMEA parser needs
nothing but `GeoPoint`. Breaking for Devices callers (the Devices manager app, the VirtualCom sample, docs 06 and 07):
a rename, done in one change (request ⚑GEO39).

## 3. The `GeoArea` filter (⚑FL40)

Filters keep their rule: a filter parameter is a value named after the field it filters. `GeoArea` is an **area value**
used by geofences, delivery zones and regions, not only by filters, so it lives with the geography types in core;
the filter design names it as a parameter type, the way `Period` or `ValueRange<T>` are named (request ⚑GEO37).

```csharp
// The query declares one parameter per filterable field (filters 01)
public sealed record CustomerSearch(TextMatch? Name, ValueSet<StoreId>? Store, GeoArea? Home)
    : IQuery<PagedList<CustomerRow>>;

// The caller picks the shape at run time
new CustomerSearch(Home: GeoArea.Circle(store12.Location, Length.Kilometres(5)));
new CustomerSearch(Home: zoneNorth.Area);                       // a GeoPolygon stored as a delivery zone

// The handler writes one line, as for every other filter (filters 04 §10)
.Where(q.Home, c => c.Home, ctx)   // SQL through YFex.Data.Filtering (⚑GEO40), in memory through YFex.Geography
```

| Projection | Form |
|---|---|
| in memory | `area.Contains(point)` (`YFex.Geography`); the filters engine (YFex.Filters repo) references `YFex.Geography` |
| SQL | 04 §3 and §4 through `YFex.Data.Filtering` |
| compact text (links, saved views) | `circle:-23.5505,-46.6333,5km` · `box:-23.6,-46.7,-23.5,-46.6` · polygons only by id or JSON |
| JSON | `{ "circle": { "center": { "lat": …, "lon": … }, "radius": "5 km" } }` · `{ "box": { … } }` · `{ "polygon": [[…]] }` (rings of `{lat, lon}`) |
| localized sentence | "within 5 km of Av. Paulista, 1000" (label from the caller, else coordinates) |
| algebra | intersect of two circles or boxes is a box prefilter + both checks; `covers` is exact for box in box, circle in circle; polygons answer "unknown" (filters' algebra already allows that) |
| empty point | a row with no coordinate (`null`) never matches an area; `EmptyMatch` selects it explicitly |

Privacy: a filter on a masked location field is refused as filters ⚑FL59 proposes; the area itself is not personal
unless it is centred on a person (the caller's own location in "near me"), so filters log it rounded (⚑GEO10).

## 4. Readings and tracks (in `YFex.Geography`, not core)

```csharp
public readonly record struct GeoReading(GeoPoint Point, DateTimeOffset At, Length? Accuracy = null,
    double? AltitudeMetres = null, double? SpeedMetresPerSecond = null, double? HeadingDegrees = null,
    GeoReadingSource Source = GeoReadingSource.Unknown);   // Gnss, Network, Platform, Manual, Simulated

public sealed class GeoTrack   // readings in time order; struct enumerator; encoded-polyline and delta storage forms
{
    public Length Length { get; }
    public IReadOnlyList<GeoStop> Stops(Length radius, TimeSpan minimum);
    public GeoTrack Simplify(Length tolerance);
}
```

A reading has time and accuracy; a point does not. Devices' `GnssFix` keeps the NMEA-specific fields (satellites, DOP,
fix quality) and converts to a `GeoReading` (⚑GEO16, ⚑GEO17). Readings carry trusted time when a decision depends on it
(YFex.Time; a geofence hint does not).
