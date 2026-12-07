# 01 — Survey and verdict

## 1. What exists today

Surveyed 2026-12-05 across every `YFex*` repository (grep for coordinate, address, postal, IBGE, spatial, map and
tile names; `_Backup`, `_ignore` and worktrees left out).

| Piece | Where | What it is |
|---|---|---|
| `GeoPosition(double Latitude, double Longitude)` | `YFex.Devices/src/YFex.Devices/Protocols/Nmea/NmeaData.cs:31` | WGS-84 signed degrees; `Offset`, `DistanceTo` (haversine, mean radius 6 371 008.8 m), `BearingTo`; used by `GgaData`, `RmcData`, `NmeaWriter`, `SimulatedGps` |
| `TryParseLatitude` / `TryParseLongitude` | `YFex.Devices/src/YFex.Devices/Protocols/Nmea/NmeaSentence.cs:181` | NMEA `ddmm.mmmm` + hemisphere to signed degrees |
| `GnssFix`, `SimulatedGps` | `YFex.Devices/src/YFex.Devices/Protocols/Nmea/SimulatedGps.cs:32` | a fix (position, altitude, speed, course, satellites) and a software receiver that moves along a bearing |
| `Cep`, `City`, `CodigoMunicipioIbge`, `UF`, `BrazilianState`, `BrazilianCities` | `YFex.Domain/src/YFex.Location.Public/` (`Cep.cs:20`, `City.cs`, `UF.cs`) | Brazilian postal code, IBGE municipality table (embedded `ibge-localidades.json`), states; namespace `YFex.Location`; AOT; localized messages |
| `YStateInput`, `YCityInput`, `YCepInput`, `YCodigoMunicipioIbgeInput` | `YFex.Domain/src/YFex.Domain.Avalonia/LocationInputs.cs:14` | Avalonia inputs for those types |
| `EntityAddress` | `YFex.Brain/YFex.Brain.Entity/Entities/EntityAddress.cs:6` | strings `Street`, `Number`, `Complement`, `District`, `City`, `State`, `ZipCode`, `Country`; `double? Latitude`, `double? Longitude` |
| `Address` (record) | `YFex.Payment/src/YFex.Payment.Public/Payer.cs:22` | strings `ZipCode`, `Street`, `Number`, `Complement`, `District`, `City`, `State`, `Country = "BR"` |
| `CustomerModel.Address`, `.Cep`; supplier, lab, convênio models | `YFex.Farma/app/YFexFarma.Desktop.Presentation/Customers/Models/CustomerModel.cs:20` | one free-text address line and a string CEP; no coordinates |
| `TEndereco`, `TEnderEmi`, `TLocal` | `YFex.Fiscal/src/YFex.NFe/Generated/…/TEndereco.g.cs:12` | NF-e wire address generated from the XSD (`cMun`, `UF`, `CEP`); stays as it is: a fiscal wire shape |
| `LocationPart(double Latitude, double Longitude, string Label)` | `YFex.UI/docs/plans/chat/05-contracts-structure-and-phases.md` (chat ⚑CH plan, not built) | a chat message part showing a place |
| Semantic types `Latitude`, `Longitude`, `BrCep`, `BrUf`, `BrMunicipioCode` | `YFex.Data/docs/PROJECT-CONFIG.md` (DataMining anchor packs) | names used to recognize and validate migrated columns |
| `DataCategory.Location` (`Personal`) | `YFex/src/YFex/Privacy/DataCategory.cs:31`; name rule in `YFex.Privacy/src/YFex.Privacy/Properties/NameConventions.cs:199` | `latitude`, `longitude`, `geolocation` properties are classified personal location data |
| `Length` (metres, `decimal`, 0.1 mm), `Country` | `YFex/src/YFex/Length.cs:49`, `YFex/src/YFex/Country.cs:28` | core value types a radius and an address can use |
| Planar figures (`PolygonFigure`, `Circle`, `DistanceMeasurement`) | `YFex.UI/src/Core/YFex.UI/Drawing/Geometry/Figures.cs` | an interactive planar construction tool for drawing; not geography (screen units, no earth model) |
| Site presence | `YFex/docs/internal/installations/11-mobile-handhelds.md` 5 (⚑I30) | "this handheld is in the store" from a signed statement of a store machine; the network is only a hint |
| `geography` column type | `YFex/docs/internal/data-schema/02-schema-model.md` | the portable schema model has no spatial type; such a column needs a raw `SqlStep` |
| Map beside address fields | `YFex/docs/internal/forms/12-ideas-pitfalls-and-rules.md` | named as an example of a custom form region; no control exists |
| Map data view | `YFex.UI/docs/plans/data-and-logic/08-data-views-and-board.md` 3.6 (⚑DV4) | "map (items with coordinates)" listed as a later view |
| `GeoArea` filter | `YFex/docs/internal/filters/04-context-and-structure.md` 9 (⚑FL40, deferred) | circle / box / polygon; waits for a core coordinate type |

Tenancy has no place, store address or coordinates: a store is a scope (`TenancyPath`) with settings, nothing spatial.
No repository has a map control, tiles, geocoding, routing, spatial SQL, a spatial index or a third-party geography
package (no NetTopologySuite, Mapsui, ProjNet, H3).

## 2. Duplications

| Id | What | Where | Cost today |
|---|---|---|---|
| D1 | four coordinate shapes | `GeoPosition` (Devices), `EntityAddress.Latitude/Longitude` (Brain), `LocationPart` (chat plan), DataMining `Latitude`/`Longitude` | each validates (or not) ranges itself; nothing converts between them; filters cannot name any of them |
| D2 | four postal address shapes | Brain `EntityAddress`, Payment `Address`, Farma string fields, (NF-e `TEndereco` is wire, not counted) | strings where `Cep`, `City` and `UF` exist as typed values in `YFex.Location.Public` |
| D3 | Brazilian code names twice | DataMining `BrCep`, `BrUf`, `BrMunicipioCode` vs Domain `Cep`, `UF`, `CodigoMunicipioIbge` | two validators for the same codes |
| D4 | great-circle math in a device parser | `GeoPosition.DistanceTo/Offset/BearingTo` | any app wanting a distance references YFex.Devices or copies the formula |

D1, D2 and D4 are the subject of ⚑GEO32; D3 belongs to the DataMining anchor packs (⚑GEO32 names it). Local plans and
places add D5 and D6 (09 §2).

## 3. Verdict: does geography deserve its own library?

Yes, but a thin one, and not one package. The evidence splits the field in three:

- **Small, shared, stable** (a coordinate, an area, a distance, a bounding box, point-in-polygon): every product needs it
  the day it stores a customer's location or offers "nearest store", and filters, Devices, Data, UI chat and Privacy
  all need to **name** the same type. That part is core, not a library: core references no sibling, so filters
  (core `YFex.Filters`) can only name a coordinate that lives in core (⚑GEO1, ⚑GEO2).
- **Algorithms and contracts with no I/O** (tracks, simplification, geohash, spatial index, geofence engine, projections
  for display, GeoJSON/WKT/WKB, the geocoder/router/tile contracts, stop ordering): useful to several products, too
  big for core, independent of any provider. That is the new repository `YFex.Geography` (02, 03, 05).
- **Heavy data and engines** (road graphs and their routing engines, geocoding datasets, map tiles and their
  rendering, map-matching): built by others over tens of gigabytes of OpenStreetMap or commercial data. YFex uses them
  through provider packages and never rebuilds them (⚑GEO26, ⚑GEO25).

Usability check against the products (02 §1): for an ERP/retail ecosystem the first real uses are a coordinate on an
address, "nearest store", delivery zones and fees, a map in a form, a geofence hint, a delivery route for a few stops
and spatial filters in reports. All of them fit in core + `YFex.Geography` + two provider packages. Turn-by-turn
navigation, fleet-scale vehicle routing, GIS analysis and cartographic production are not product needs and stay out
(⚑GEO1).
