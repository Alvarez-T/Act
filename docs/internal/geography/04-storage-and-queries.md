# 04 — Storage and querying

## 1. What each engine offers

| Engine | Spatial type | Index | Within a distance | k nearest | Notes |
|---|---|---|---|---|---|
| PostgreSQL + PostGIS | `geography(Point, 4326)` (spheroid) or `geometry(Point, 4326)` (planar degrees) | GiST (`USING gist`) | `ST_DWithin(geog, @p, @metres)` uses the index | `ORDER BY geog <-> @p LIMIT k` | PostGIS is an extension: present on managed clouds, not on every customer server |
| SQL Server (all editions) | `geography` (ellipsoid, SRID 4326) | spatial grid index | `geo.STDistance(@p) <= @metres` uses the index | `TOP (k) … WHERE geo.STDistance(@p) IS NOT NULL ORDER BY geo.STDistance(@p)` | `geography::Point(lat, lon, 4326)` takes latitude first; WKT takes longitude first |
| Oracle (Spatial, free in every edition since 2019) | `SDO_GEOMETRY` (SRID 4326) | `MDSYS.SPATIAL_INDEX_V2` | `SDO_WITHIN_DISTANCE(col, @p, 'distance=… unit=M') = 'TRUE'` | `SDO_NN` | needs the spatial index created before the operators work |
| SQLite (Microsoft.Data.Sqlite) | none | R*Tree virtual table (`CREATE VIRTUAL TABLE … USING rtree`), compiled into the bundled `e_sqlite3` (to verify, GEO-P0) | box query on the R*Tree joined to the table, exact check after | box rings growing outward, exact sort in memory | SpatiaLite would add types and functions, but it is a native extension to ship per platform (⚑GEO20) |
| MongoDB | GeoJSON `Point` (`[lon, lat]`) | `2dsphere` | `$geoWithin: { $centerSphere: [[lon, lat], radians] }` | `$near` / `$geoNear` | YFex.MongoDb is in YFex.Data |
| Key-value (YFex.Persistence) | none | geohash prefix keys (needs ordered prefix scan, [⚑HR38](../hierarchies/decisions.md)) | cells covering the circle's box, exact check | rings of cells | devices, offline (⚑GEO23) |

## 2. The default storage: two columns (⚑GEO20)

A `GeoPoint` property maps to two `double` columns, `<name>_lat` and `<name>_lon` (`float8`, `float`, `BINARY_DOUBLE`,
`REAL`), nullable together, with a composite B-tree index `(lat, lon)` when the property is queried by area. It works on
every engine and every existing customer database, needs no extension, migrates with the portable schema model, and
reads into the struct without parsing.

A **native spatial column** is opt-in per property (`[GeoColumn(Native = true)]`, name to settle with Data) on engines
that have one: PostGIS `geography`, SQL Server `geography`, Oracle `SDO_GEOMETRY`, MongoDB GeoJSON. The two columns stay
the truth in the portable model; the native column is either computed from them (PostgreSQL and SQL Server generated
columns) or written beside them by the Data mapper. A database that loses the extension still has the two columns.

Polygons and areas (delivery zones, regions) are rows of their own: WKB in a `bytea` / `varbinary(max)` / `BLOB` column plus
the bounding box as four `double` columns for the prefilter; native `geometry`/`geography` opt-in as above.

## 3. Area queries without spatial types (the fallback)

```sql
-- GeoArea.Circle(center, 5 km) on any engine: the box prefilter seeks the (lat, lon) index
WHERE c.home_lat BETWEEN @south AND @north
  AND c.home_lon BETWEEN @west AND @east          -- two OR'ed ranges when the box crosses ±180°
-- then the exact check: in memory over the few rows left, or in SQL where the dialect has trigonometry
  AND 2 * 6371008.8 * ASIN(SQRT(POWER(SIN(RADIANS(c.home_lat - @lat) / 2), 2)
      + COS(RADIANS(@lat)) * COS(RADIANS(c.home_lat)) * POWER(SIN(RADIANS(c.home_lon - @lon) / 2), 2))) <= @metres
```

SQLite has no `ASIN`/`RADIANS` before 3.35 and only with the math functions compiled in; the bridge then finishes in
memory. Polygons always prefilter by the polygon's box and finish with point-in-polygon in memory, unless the column is
native. The box of a 5 km circle keeps about 27 % more area than the circle (4/π), so the in-memory finish reads few
extra rows.

**Geohash column** (optional, ⚑GEO20): a `char(9)` or `bigint` geohash beside the two columns gives one index range per
covering cell; it helps engines whose optimizer does not use the composite index well for two ranges (measured in
GEO-P0 before it is offered).

## 4. In memory and in SQL give the same rows (⚑GEO22)

The library's semantics: sphere of mean radius for circles; straight lon/lat edges for polygons and boxes; a point on
the boundary is inside. Native engines differ: PostGIS `geography` and SQL Server use the ellipsoid (a 5 km radius
differs by up to ~15 m at Brazilian latitudes); `geography` polygons have great-circle edges. Proposal:

- **Circles:** use the native distance with the radius as given; document "boundary tolerance ±0.3 % of the radius";
  `GeoArea.Circle(…, exact: true)` asks the bridge to finish in memory with the library's haversine.
- **Polygons and boxes:** in SQL, `geometry` (planar, PostGIS `ST_Intersects` on `geometry`, SQL Server `geometry`) so
  edges match the library; with a `geography` column, prefilter natively by the box, finish in memory.
- **Fallback:** always box prefilter + in-memory finish, so results equal the library.

## 5. How Data, Filters and Persistence take part

- **YFex.Data** (request ⚑GEO40): a `GeoPoint` column kind in the portable schema model (two columns, or two + native), the
  spatial index DDL per dialect (GiST, SQL Server spatial index with bounding box for `geometry`, Oracle spatial index
  with `USER_SDO_GEOM_METADATA`, SQLite R*Tree table and its triggers), `IQueryDialect` members `GeoWithinCircle`,
  `GeoWithinBox`, `GeoWithinPolygon`, `GeoDistance`, `GeoNearest`, and the row mapper reading two columns into a
  `GeoPoint?`. WKB/EWKB parameters use `YFex.Geography`'s writer (no NetTopologySuite).
- **YFex.Data.Filtering** writes a `GeoArea` filter through those members (⚑FL40, request ⚑GEO37); the Data side is request ⚑GEO40.
- **EF Core** (YFex.Data.EntityFramework): EF's spatial support is built on NetTopologySuite types. Proposal: map
  `GeoPoint` as two scalar properties through a complex type (no NTS); native columns only through the Data mapper
  (⚑GEO21).
- **YFex.Persistence:** a geohash-keyed layout for offline nearest search on devices, which needs the ordered prefix scan
  hierarchies asked for ([⚑HR38](../hierarchies/decisions.md)); until then the device keeps a packed R-tree in memory,
  rebuilt from the store at start (⚑GEO23).
- **YFex.Datasets / Reports:** group by geohash cell, by region (`GeoArea` rows) or by IBGE city code; a heat map is a
  grouped count drawn by the map control (⚑GEO35).
