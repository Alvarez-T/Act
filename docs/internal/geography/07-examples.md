# 07 — Examples, before and after

API names are proposals (05, 06); none is built.

## 1. Nearest store with stock

```csharp
// Before: haversine copied into the app, every store loaded, no index
var nearest = stores
    .Select(s => (s, km: Haversine(me.Lat, me.Lon, s.Lat, s.Lon)))   // the app's own helper; units in a comment
    .Where(x => x.s.HasStock(sku)).OrderBy(x => x.km).Take(3).ToList();

// After: core GeoPoint on the row, YFex.Geography for distance, Data for the box prefilter
var near = GeoArea.Circle(me, Length.Kilometres(10));
var stores = await db.Stores.Where(near, s => s.Location).Where(s => s.Stock(sku) > 0).ToListAsync(ct);
var nearest = stores.OrderBy(s => s.Location.MetresTo(me)).Take(3);
```

Cons: two columns per point in every table that stores one; the app still decides the search radius (a ring search
`NearestAsync(me, k: 3, max: 50 km)` is a GEO-P3 option).

## 2. Delivery fee by zone

```csharp
// Before: fee by CEP prefix in a hand-kept table
var fee = cepPrefixFees.FirstOrDefault(f => cep.StartsWith(f.Prefix))?.Fee ?? defaultFee;

// After: zones drawn on YMapView and stored as GeoPolygon rows; an in-memory packed R-tree per store
var zones = GeoIndex.Build(store.DeliveryZones, z => z.Area);          // YFex.Geography, rebuilt when zones change
var zone = zones.FirstContaining(customer.Home ?? await geocoder.LocateAsync(customer.Address, ct));
var fee = zone?.Fee ?? (Money?)null;                                    // null: outside every zone, no delivery
```

Cons: needs a coordinate for the customer: geocoding costs a provider call per new address (cached), and a CEP alone
gives only street-level precision.

## 3. Location filter in a query (⚑FL40)

```csharp
// Before: impossible; a custom parameter pair per query
public sealed record CustomerSearch(TextMatch? Name, double? NearLat, double? NearLon, double? RadiusKm);

// After: one typed parameter, any shape, every projection of filters
public sealed record CustomerSearch(TextMatch? Name, GeoArea? Home) : IQuery<PagedList<CustomerRow>>;
// link: /customers?home=circle:-23.5505,-46.6333,5km
```

## 4. NMEA receiver to a track and a geofence

```csharp
// Before: GeoPosition lives in the NMEA parser; no tracks, no fences
if (RmcData.TryParse(sentence, out var rmc) && rmc.Position is { } p) Save(p.Latitude, p.Longitude);

// After: Devices exposes an IPositionSource; the app watches fences and records a track
await foreach (var e in monitor.WatchAsync(gps.ReadAsync(ct), ct))
    await bus.PublishAsync(new DeliveryGeofenceEvent(order.Id, e.Kind, e.Reading.At), ct);
track.Add(reading);                                    // GeoTrack; stored as an encoded polyline at the end of the route
```

## 5. Route suggestion for a motoboy

```csharp
var stops = orders.Select(o => new Stop(o.Id, o.Home!.Value, window: o.Window, service: TimeSpan.FromMinutes(3)));
var matrix = await router.MatrixAsync([store.Location, .. stops.Select(s => s.Point)], RouteProfile.Motorcycle, ct);
var plan = StopPlanner.Plan(start: store.Location, stops, matrix, returnToStart: true);
// plan.Order, plan.Etas, plan.Late; plan.NavigationLink(0) opens the phone's map app at the first stop
```

Cons: the matrix needs a routing service (self-hosted OSRM or a paid API); offline, `HaversineMatrix(points, roadFactor:
1.3)` gives a usable but rough order.

Stops in the middle (06 §2): a product collected at another branch, a full bag, a new order halfway.

```csharp
var plan = StopPlanner.Plan(start: store.Location, stops, matrix, end: store.Location,
    constraints: [Before(pickup: "branch-2", drop: "order-118"), Pinned("bank", position: 3)],
    capacity: new(Vehicle: 8, Depot: store.Location));             // a return to the store when the bag is full
// halfway: order 131 arrives; visited stops stay, the stop being driven to stays, 131 is inserted where cheapest
plan = plan.Replan(at: gps.Last.Point, visited: done, added: [new Stop("order-131", o131.Home!.Value)], matrix: m2);

// a pharmacy with stock on the way, at most 4 minutes extra
var options = await DetourSearch.FindAsync(route, candidates: stockIndex, budget: TimeSpan.FromMinutes(4), router, ct);
```

## 6. Address with a map in a form

```csharp
// Before (Farma): Address and Cep as strings
public string Address { get; set; }  public string Cep { get; set; }

// After: Domain Address (⚑GEO31) with typed parts and an optional point; the form shows YMapView beside the fields
public Address? Address { get; set; }       // Street, Number, Complement, District, City, Cep, Point (GeoPoint?)
```

```xml
<y:YMapView Center="{Binding Address.Point}" Zoom="16" Pick="{Binding PickPointCommand}" Height="220" />
```
