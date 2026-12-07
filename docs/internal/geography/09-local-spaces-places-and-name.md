# 09 — Beyond GPS: local plans, places, custom maps, cartography and the name

## 1. The question and the verdict

The user (2026-12-05) asked whether the library should only handle GPS, or also cartography, small local spaces such as
shelves with an addressing of their own, and custom maps (the company's shelves, an architectural plan of a building),
and whether that changes its name or is out of context.

Verdict: **in scope, as one spatial model with two kinds of frame** (⚑GEO41):

- **the Earth**: WGS-84 degrees, `GeoPoint`, `GeoArea`, tiles, routes on roads (parts 03–06);
- **a local plan**: a floor of a store, a stockroom, a building level, a seat map, in metres from a corner of the plan;
  GPS is useless there (5–50 m error indoors, shelves 1–2 m apart).

**Places** sit on either frame: a named space with a code of the organisation's own scheme (store › stockroom › aisle 03 ›
bay 02 › level B), an optional shape on a plan or an area on the Earth. The two frames meet at the plan's georeference
(§3), so a store's shelves can also be shown on the world map.

Out of scope (§9): BIM/IFC models, CAD editing, 3D, GIS production, and everything about *what* is at a place (stock,
capacity, reservations), which is domain.

## 2. What already exists

| Piece | Where | Notes |
|---|---|---|
| `Point2`, `Size2`, `RectD`, `MatrixD` | `YFex.UI/src/Core/YFex.UI/Drawing/Geometry.cs:7` | planar world coordinates **without a unit** |
| `Camera` (world ↔ screen, zoom to fit) | `YFex.UI/src/Core/YFex.UI/Drawing/Camera.cs:12` | pan/zoom of every drawing surface |
| `UniformGridSpatialIndex<T>` | `YFex.UI/src/Core/YFex.UI/Drawing/UniformGridSpatialIndex.cs:18` | dynamic grid index for hit tests and culling |
| `CameraSurfaceBase`, `Surface`, `YGeometryCanvas` | `YFex.UI/src/Avalonia/YFex.Avalonia.Drawing/` | the shared camera and input base; mass rendering of items through `IItemProjection` (interactive-geometry design, ⚑IG) |
| `FloorPlanControl : Surface` | `YFex.UI/src/Avalonia/YFex.Avalonia.Drawing/Controls/FloorPlanControl.cs:12` | "floor/table plans, planograms, warehouse maps, seat maps" with grid snapping; no metres, no background plan, no levels |
| Gallery "Warehouse shelves", "Delivery dispatch" | `YFex.UI/src/Avalonia/YFex.Avalonia.Gallery/Drawing/BusinessExamples.cs:135` | a `ShelfBin` with a location string built by hand (`"A1-L3"`); routes simulated |
| Hierarchy keys with a fixed separator | hierarchies 05 §1 (⚑HR2) | `IHierarchyKey` with a static `Separator`; no code scheme an admin defines at run time |

New duplications: **D5** the gallery's location codes are free strings (every product would invent its own);
**D6** a planar spatial index exists in YFex.UI core and the library proposes another (⚑GEO51 explains why both stay).

## 3. Local frames: plans in metres (⚑GEO43)

```csharp
public readonly record struct PlanPoint(double X, double Y);           // metres from the plan's origin, Y up
public sealed record Plan(PlanId Id, string Name, PlanExtent Extent, IReadOnlyList<PlanLevel> Levels,
    PlanGeoreference? Georeference = null);
public sealed record PlanLevel(int Index, string Name, double ElevationMetres, PlanBackground? Background);
public abstract record PlanGeoreference                                // plan metres ↔ Earth
{
    public sealed record Anchored(GeoPoint Origin, double RotationDegrees) : PlanGeoreference;            // similarity
    public sealed record ControlPoints(IReadOnlyList<(PlanPoint Plan, GeoPoint Earth)> Pairs) : PlanGeoreference; // affine, ≥ 3
}
// plan.ToGeo(p) / plan.ToPlan(g): local tangent plane (03 §7) plus the rotation or the affine fit
```

- Shapes on a plan reuse the planar algorithms of 03 without the Earth step: `PlanPolygon`, `PlanRect`, point-in-polygon,
  area, simplification, the packed R-tree.
- `PlanPoint` stays in the library, not core, until a second boundary must name it (core's rule); UI's `Point2` stays the
  screen-world type and converts at the control (§6).
- A georeference is optional: a seat map never needs one; a store plan with one shows its shelves on the world map and
  turns a delivery address into "door B of the warehouse".

## 4. Places and an addressing of one's own (⚑GEO44, ⚑GEO45)

A **place** is a named space an organisation defines: site, building, level, room, zone, aisle, bay, shelf level, slot;
also a hospital bed, an office desk, a restaurant table, a parking bay, an event seat, a cold room.

```csharp
public sealed record Place(PlaceId Id, PlaceCode Code, string Name, PlaceKind Kind,   // Kind: the app's own catalogue
    PlaceId? Parent, PlanId? Plan, int? Level, PlanShape? Footprint, GeoArea? Area, TenancyPath? Scope);

// the organisation's scheme, defined by an admin at run time (request to hierarchies, ⚑GEO53)
var scheme = CodeScheme.Parse("{Zona:A-Z}-{Corredor:00}-{Módulo:00}-{Nível:A-F}");
PlaceCode code = scheme.Parse("B-03-02-C");      // levels: Zona B › Corredor 03 › Módulo 02 › Nível C
code.Parent;                                     // "B-03-02"; IsWithin("B-03") is true
scheme.Format(zone: "B", aisle: 3, bay: 2, level: "C");
```

- The code is a hierarchy key, so "everything in aisle B-03" is one range query and one filter
  (`HierarchyFilter<PlaceCode>`, hierarchies ⚑HR28), and a tree grid shows the places by level.
- A runtime **segmented code scheme** (per level: label, width, character class, separator) is wider than places: charts
  of accounts (`9.9.99.999`), cost centres and product categories use the same masks. It belongs in hierarchies beside
  `IHierarchyKey`; places use it (request ⚑GEO53).
- **Labels**: a location label carries the code as a barcode (YFex.Barcodes) and prints on label printers (Devices
  `Peripherals.Printing`); scanning it is how a handheld "knows where it is" indoors (§8).
- **Domain stays out**: stock per place, capacity, put-away rules, reservations and planograms' product facings are
  domain (Farma stock, a WMS). The place model has no quantities.
- **Tenancy**: a place belongs to a scope (`TenancyPath`, the store); a store scope may name its site place. A shelf is
  never a tenancy scope (⚑GEO52).

**Storage on the hierarchies pattern (⚑GEO55).** Places are a tree stored the way
[hierarchies](../hierarchies/README.md) stores every tree, so the place table gains nothing of its own:

| Column | Holds | Why |
|---|---|---|
| `id`, `parent_id` | the place and its parent | the parent link stays the truth (hierarchies' rule) |
| `path` | node **ids** joined by `/` (`12/57/203`) | "everything under" is one index range, `path >= p + '/' AND path < p + '0'`; stable when a place is renumbered |
| `depth`, `child_count` | kept by `YFex.Data.Hierarchies` | levels and tree grid counts without extra queries |
| `code` | the full formatted code `B-03-02-C`, unique per site | what people type, scan and print |
| `segment` | this level's part (`C`) | the code is rebuilt from the segments along the path |
| `scheme_id` | the code scheme the site uses | a store and a warehouse may number differently |

- **Ids in the path, not codes.** Renumbering aisle 03 to 04 rewrites the codes of that subtree (one `UPDATE` over its
  path range) and nothing else; a path of codes would also sort correctly with fixed-width segments, but every
  renumbering would rewrite paths, and moving a bay to another aisle would too.
- **Query by code**: "everything in B-03" looks up the node with code `B-03` (unique index on site + code), then reads
  its path range; no `LIKE` over codes. A scan of a label goes code → node in one indexed read.
- **What comes from hierarchies unchanged**: `HierarchyFilter<PlaceCode>` in queries, `ITreeSource` for a tree grid
  loading one level at a time, `TreeChange` events when a place moves or is renumbered, and `HierarchyIndex` in memory,
  so a handheld keeps a store's few thousand bins offline and answers "within B-03" without the server.
- **Open for the code scheme request** (⚑GEO53): optional levels (a zone with no Módulo level, so `A-01-C` and
  `B-03-02-C` coexist), one scheme per site, and changing a site's scheme (every code re-formatted from its segments; the
  printed labels must be reprinted, which the app reports).

## 5. Custom maps: plans of buildings and shelves (⚑GEO46)

| Background | Support | Notes |
|---|---|---|
| Image (PNG, JPEG, WebP) | yes | a photo or scan of the architect's plan |
| SVG | yes | vector, crisp at every zoom; drawn through YFex.UI's drawing stack |
| PDF page | yes, through YFex.Documents' PDF rasterizer (documents DO-P6) | architects deliver PDFs |
| DXF | later, an adapter | open CAD exchange text; layers to shapes |
| DWG, IFC/BIM, Revit | no | proprietary or very large models; export to PDF or DXF first |

**Calibration**: the user clicks two points on the background and types the real distance (scale), and optionally marks
north; three or more points with known Earth positions give the georeference (§3). **Drawing places**: the user draws
footprints over the background (rectangles for shelves, polygons for rooms), with snapping and repeat ("12 bays of
1.2 m"), then the code scheme numbers them in order. **Display**: footprints coloured by the app's state (empty, low
stock, occupied) through the existing `IItemProjection`; layers for routes, heat and labels; level switcher.

## 6. One camera for the world map and the plans (⚑GEO47)

`FloorPlanControl` and the proposed `YMapView` (06 §4) are the same control family: one camera, pan and zoom, layers,
selection, editing. Proposal: both on YFex.UI's `CameraSurfaceBase` with a **frame projection**:

- plan frame: world units are metres (`PlanPoint` ↔ `Point2` 1:1, Y flipped), background from §5, levels, snapping in
  metres, scale bar;
- Earth frame: Web Mercator world units, raster tiles (06 §4);
- a georeferenced plan can be shown inside the Earth frame as an overlay at high zoom.

This is a request to the interactive-geometry design that owns `Surface` and `FloorPlanControl` (⚑GEO54), next to the map
control request ⚑GEO38.

## 7. Paths and picking inside a building (⚑GEO48)

The walkways are a graph drawn on the plan (aisle centre lines, doors, stairs and lifts between levels with a cost). A*
over it (⚑GEO28) gives the walking distance between any two places; the distance matrix feeds the same `StopPlanner` as
deliveries (⚑GEO27), so a picking list of 25 bins becomes a walking order with the same code. One-way aisles and
forbidden areas are graph edges and costs, not a second engine.

**Costs and options (⚑GEO56).** The same `RouteOptions` as roads (06 §2) choose the cost on the walkway graph; A* does
not change, only the edge cost function:

| Option | Edge cost |
|---|---|
| `Fastest` | length ÷ walking speed of the profile, plus fixed costs (door 3 s, stairs per level, lift wait) |
| `Shortest` | length in metres |
| `Avoid.Stairs`, profile `Cart` | stair edges removed; a cart or pallet truck uses lifts and ramps only |
| one-way aisles, forbidden or closed areas | directed edges; edges removed while an area is closed (cleaning, cold room door) |

- **Floors**: stairs, lifts and ramps are edges between the levels of a plan, each with its time; a lift adds a fixed
  waiting penalty (default 30 s, per plan). The A* heuristic uses the straight-line distance on the level plus the
  cheapest level change, so it stays admissible.
- **Alternatives**: Yen's k-shortest paths gives the best two or three walking paths when an aisle is blocked or a
  person asks "another way"; paths too similar to a better one are dropped (06 §2).

**Stops in the middle indoors (⚑GEO57).** The constraints of 06 §2 cover the picking cases: the packing station as a
`Depot` when the cart is full (capacity in items or volume), an urgent bin `Pinned` first, items to collect before a
replenishment drop (`Before`), and a new line added to a running pick list (`Replan` with the picked bins frozen).

**Speed for picking (⚑GEO59).** A 25-bin pick list needs about 600 point-to-point distances; one A* over a store graph
takes well under a millisecond, so even that is fast, but handhelds recompute often:

- **Distance table per plan revision**: all-pairs distances between the graph's access nodes (aisle ends, doors, level
  changes; a few hundred) computed once with one Dijkstra per node, cached until the plan or a closure changes. A
  bin-to-bin distance is then the walk to its aisle's ends plus a table lookup: no search per pair.
- **Bidirectional A*** for single paths shown on screen: a cheap gain on long multi-floor paths.
- **ALT (landmarks)** only for campus-sized graphs (more than ~100 k nodes); contraction hierarchies are not used indoors.

## 8. Where a person or device is, indoors (⚑GEO49)

Scanning the location label is exact, costs nothing and already fits a handheld's workflow, so it is the default.
Bluetooth beacons, UWB anchors and Wi-Fi RTT give 1–5 m at the cost of hardware per store and calibration; not planned. If
a product ever needs them, the readings come through YFex.Devices as `IPositionSource` readings in a plan frame.

## 9. Cartography: what the library does and does not (⚑GEO50)

| In | Out |
|---|---|
| styled layers (fill, stroke, symbol, label per feature) for both frames | automatic label placement and collision engines |
| thematic maps: choropleth by region or IBGE city, heat layer, proportional symbols | generalization (simplifying coastlines per scale beyond 03 §4) |
| legend, scale bar, north arrow, attribution | topographic production, contour lines, terrain |
| a printable map: the control renders an image that YFex.Reports places on a page | print-quality cartographic layout tools |
| import: GeoJSON, KML (zones drawn in Google My Maps or Earth), GeoPackage (a SQLite file); export GeoJSON and KML | shapefile (later adapter), any CRS by EPSG code (ProjNet adapter, ⚑GEO14), 3D |

## 10. The name (⚑GEO42)

With plans and places inside, "geography" describes only half of the library.

| Name | For | Against |
|---|---|---|
| **`YFex.Spatial`** (recommended) | covers Earth, plans, places and maps; the term databases use (PostGIS, SQL Server "spatial") | generic: says "where", not "maps" |
| `YFex.Geography` | clear for the Earth half | wrong for a seat map or a shelf |
| `YFex.Places` | names the addressing part well | hides distances, routes, tracks and maps |
| `YFex.Locations` | everyday word | clashes with Domain's `YFex.Location` namespace (CEP, IBGE cities) |
| `YFex.Maps` | what users see | the UI part only |
| `YFex.Cartography` | precise | academic, and only the drawing part |

With `YFex.Spatial`: repository `YFex.Spatial`; packages `YFex.Spatial` (Earth and plan geometry, indexes, tracks,
geofences, formats), `YFex.Spatial.Public` (contracts), `YFex.Spatial.Places` (places, code schemes use, plans, walkways),
`YFex.Spatial.Routing`, providers `YFex.Spatial.Osrm`…; core namespace `YFex.Spatial`. Type names keep the frame in the
name: `GeoPoint`, `GeoArea` for the Earth; `PlanPoint`, `PlanShape` for plans; `Place`, `PlaceCode` for places. The design
folder is renamed to `spatial` after the answer; the ids keep the prefix GEO (ids are ids).

## 11. Examples, before and after

```csharp
// Before (gallery): a bin location typed by hand
var bin = new ShelfBin(anchor, $"{(col < 2 ? "A" : "B")}{col % 2 + 1}-L{3 - row}", sku, …);

// After: the organisation's scheme numbers the bays it drew on the plan
var bays = places.DrawRow(plan, start: new PlanPoint(2.0, 5.5), count: 12, width: 1.2, depth: 0.6);
places.Number(bays, scheme, prefix: "B-03");           // B-03-01 … B-03-12, levels A–F below each
```

```csharp
// Picking: walking order through the stockroom, same planner as deliveries
var matrix = walkways.DistanceMatrix(pickList.Select(l => l.Place));     // A* over the walkway graph
var order = StopPlanner.Plan(start: dock, pickList.Select(l => new Stop(l.Id, l.Place)), matrix);

// With a cart: no stairs, the packing station when the cart is full, the urgent bin first
var table = walkways.DistanceTable(stockroom, new RouteOptions(RouteProfile.Cart));   // cached per plan revision
var order2 = StopPlanner.Plan(start: dock, stops, table.Matrix(stops), end: packing,
    constraints: [Pinned("B-03-02-C", position: 1)], capacity: new(Vehicle: 40, Depot: packing));
```

```csharp
// Everything in aisle B-03: code → node → path range (storage in §4)
var aisle = await places.ByCodeAsync(site, PlaceCode.Parse(scheme, "B-03"), ct);
var bins = await db.Places.Where(p => p.Path.StartsWithin(aisle.Path)).ToListAsync(ct);   // path >= p + '/' AND path < p + '0'
```

```xml
<!-- An architect's PDF as the background of a calibrated plan, places coloured by stock state -->
<y:YPlanView Plan="{Binding Stockroom}" Level="0" ItemsSource="{Binding Bays}" Projection="{Binding StockColours}" />
```
