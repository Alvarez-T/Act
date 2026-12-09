# 11 — Filter dialect and mapping for `YFex.Data.Filtering` (DS-P9)

The filters design's request (README §7, ⚑DS22) asks this repository for a bridge package that writes core filter terms
(`FilterTerm`, [filters 05 §1](../filters/05-algebra-and-projections.md)) as parameterized SQL, plus the dialect and mapping
pieces it needs. The package and its writer are built by filters phase FL-P3 ([filters 07 §3](../filters/07-phases-and-acceptance.md));
this file holds the Data-side design: what each engine writes and where it lives. Every name here is a proposal until its
⚑DS row is answered.

## 1. Where the filter SQL of each engine lives (⚑DS23)

A capability interface **`IFilterDialect`** in `YFex.Data`, beside `IRowSecurityDialect`, `IBulkWriteDialect` and
`ISchemaDialect` (README §3 principle 3: `IQueryDialect` stays small). `SqlDialect` (ANSI) and the four engine dialects
implement it; `YFex.Data.Filtering` asks `dialect as IFilterDialect` and reports a filter as not pushable when the dialect
does not implement it or answers `null` for a piece.

```csharp
// YFex.Data.Filtering, inside SqlFilterWriter (sketch)
if (dialect is not IFilterDialect filters || filters.LocalTimeOfDay(column, zone) is not { } local)
    return FilterSql.NotPushable(term, FilterSqlReason.LocalTime);   // SQLite: the leftover rule of filters 05 §6
```

Rejected: members on `IQueryDialect` (breaking for any dialect outside this repository; every dialect must answer even
when it has no use for filters); the engine SQL inside `YFex.Data.Filtering`, picked by the dialect's type (a type
switch the infrastructure rules forbid, and engine knowledge leaves the engine packages).

## 2. Members (⚑DS24)

```csharp
public interface IFilterDialect          // (sketch)
{
    int MaxParameters { get; }           // per command: SQL Server 2 098, SQLite 32 766, PostgreSQL 65 535, Oracle 65 535
    int MaxInlineValues { get; }         // above it an IN list becomes one list parameter (§3)
    string? InList(string column, string listParameter, ValueKind kind);          // null: no list parameter
    object ListParameterValue(ReadOnlySpan<RawValue> values, ValueKind kind);     // the bound value (§3)
    string? LocalTimeOfDay(string instantColumn, string zoneParameter);           // comparable with TimeOfDayValue
    object TimeOfDayValue(TimeOnly time);
    string? LocalDayOfWeek(string instantColumn, string zoneParameter);           // 0 = Sunday, as DayOfWeek
    string? ZoneParameterValue(string ianaZoneId);                                // null: the engine does not know the zone
    string? FoldedFallback(string column);                                        // case- and accent-insensitive text (§5)
}
```

- `LIKE` needs no member: one rule works on every engine (filters 09 §2): escape `\`, `%`, `_`, `[` with `\` and write
  `ESCAPE '\'`. The writer owns it.
- `ValueKind` and `RawValue` are core types (YFex.Data already references core).
- Bitwise *and* and `WITH TIES` are left to FL-P7 (⚑DS28, §6).

## 3. Large `IN` lists (⚑DS25)

Up to `MaxInlineValues` values: `col IN (@f0, @f1, …)`, one parameter each. Above it, one list parameter:

| Engine | SQL | Bound value |
|---|---|---|
| PostgreSQL | `col = ANY(@f0)` (every count: one plan) | a typed array |
| SQL Server | `col IN (SELECT value FROM OPENJSON(@f0) WITH (value <type> '$'))` | JSON array text |
| SQLite | `col IN (SELECT value FROM json_each(@f0))` | JSON array text |
| Oracle | `col IN (SELECT v FROM JSON_TABLE(:f0, '$[*]' COLUMNS (v <type> PATH '$')) WHERE v IS NOT NULL)` | JSON array text (`CLOB` above 32 767 bytes, ⚑DS32) |

- `MaxInlineValues`: PostgreSQL 0 (always the array), SQL Server, SQLite and Oracle 32. Each distinct count of inline
  values is a plan of its own in the engine's cache; the list parameter is one plan, with a worse row estimate on SQL
  Server.
- `<type>` comes from the values' `ValueKind`. Negated: `NOT IN`, or `<> ALL(@f0)` on PostgreSQL.
- Oracle by `JSON_TABLE` (12.2) instead of the request's "Oracle collections": a collection needs a `CREATE TYPE` in the
  schema and ODP.NET's UDT mapping, which is not checked under AOT; Oracle's 1 000-expression `IN` limit is avoided too.
- Oracle types each list by its kind: `NUMBER` (booleans as 1 and 0, integers, enum codes, decimals: every .NET decimal
  exactly, so no limit like ⚑DS30's), `BINARY_DOUBLE`, `VARCHAR2(4000 CHAR)` (the longest the schema generator writes),
  `DATE`, `INTERVAL DAY(0) TO SECOND(7)` (ISO durations `PT6H30M0.0000000S`), `TIMESTAMP(9)`, and GUIDs as hex
  `VARCHAR2(32)` read through `HEXTORAW(v)` (`JSON_TABLE` reads no `RAW`; bytes in `Guid.ToByteArray` order, as the bulk
  writer stores `RAW(16)`). `WHERE v IS NOT NULL` keeps `NOT (…)` working: Oracle reads `''` as NULL. Oracle allows
  65 535 bind variables per statement (checked).
- ODP.NET binds a string as `VARCHAR2`, which fails above 32 767 bytes (ORA-01460): `OracleDialect.BindParameter` binds
  a longer string as `CLOB` (⚑DS32).
- A `TIMESTAMP(9)` list matches `TIMESTAMP` columns; against a `TIMESTAMP WITH TIME ZONE` column Oracle converts it in the
  session time zone, which ODP.NET sets to the client's zone, so UTC values miss: the writer compares
  `SYS_EXTRACT_UTC(col)` or decides otherwise in FL-P3 step 6, with SQLite's same case (⚑DS34).
- SQL Server `OPENJSON` needs compatibility level 130 (2016); on a lower level the host sets
  `new SqlServerDialect { HasOpenJson = false }` and `InList` answers `null` (⚑DS31). SQL Server's limit is 2 100
  parameters per request, and SqlClient's `sp_executesql` takes 2 of them: a command carries 2 098 (checked).
- OPENJSON rounds a decimal with more than 10 places to fit `decimal(38, 10)` with no error (checked), hence ⚑DS30's
  exception; places are counted without trailing zeros.
- SQL Server types each list by its kind: `bit`, `int`, `bigint` (also enum codes), `float`, `decimal(38, 10)` (⚑DS30),
  `nvarchar(max)` (a shorter type truncates longer values silently), `date`, `time(7)`, `datetime2(7)`, `uniqueidentifier`.
  A `varchar` column compared with `nvarchar` values converts the column, so its index is scanned, not sought.

## 4. Local time of day and weekday in a zone (⚑DS26)

For `FilterTerm.Local` ([filters ⚑FL120](../filters/decisions.md)) over an instant column (`BulkColumnType.DateTimeOffset`).
The zone is a parameter, never text in the SQL.

| Engine | Time of day | Day of week (0 = Sunday) | Zone value |
|---|---|---|---|
| PostgreSQL | `(col AT TIME ZONE @z)::time` | `EXTRACT(DOW FROM col AT TIME ZONE @z)` | IANA id |
| SQL Server | `CAST(col AT TIME ZONE @z AS time)` | `(DATEDIFF(day, '19000107', CAST(col AT TIME ZONE @z AS date)) % 7 + 7) % 7` (the `+ 7` keeps dates before 1900 non-negative) | Windows id (`TimeZoneInfo.TryConvertIanaIdToWindowsId`; a Windows id unchanged) |
| Oracle | `CAST(col AT TIME ZONE (:z) AS TIMESTAMP) - TRUNC(CAST(col AT TIME ZONE (:z) AS DATE))`, an interval compared with a `TimeSpan` parameter (ODP.NET binds `INTERVAL DAY TO SECOND`) | `MOD(MOD(TRUNC(CAST(col AT TIME ZONE (:z) AS DATE)) - DATE '1900-01-07', 7) + 7, 7)`; Oracle's own weekday before 1582-10-15 (⚑DS33) | IANA id (a Windows id converted) |
| SQLite | none: not pushable | none | — |

- Oracle needs the parentheses: a bare bind variable after `AT TIME ZONE` does not parse (ORA-00907). Before
  1582-10-15 Oracle's dates are Julian and ODP.NET stores .NET's year, month and day unchanged, so the weekday there is
  Oracle's, not .NET's (⚑DS33).
- The weekday never depends on session settings (`DATEFIRST`, `NLS_TERRITORY`): it counts days from a Sunday.
- The engine applies its own zone rules (SQL Server: the server's Windows zone data; PostgreSQL and Oracle: their tz
  files). A rule change the client's ICU data has and the server's lacks gives a different hour around that change.

## 5. Folded text without a folded column (⚑DS27)

The folded copy `<column>_folded` with a binary collation is the indexed route (filters ⚑FL19, ⚑FL68; mapping in
step 5 of FL-P3). A column without one gets the engine's fallback, with no index:

| Engine | Fallback |
|---|---|
| SQL Server | `col COLLATE Latin1_General_100_CI_AI` |
| PostgreSQL | `unaccent(lower(col))` only when the dialect is told the database has the `unaccent` extension (⚑DS29: `new PostgresDialect { HasUnaccent = true }`); otherwise not pushable |
| Oracle | `col COLLATE BINARY_AI` (12.2) |
| SQLite | none: not pushable |

The fallbacks fold `ø ß æ œ ł đ` and ligatures, which `TextFolding` does not (filters 09 §2): on those letters they
return rows `Matches` rejects, so the filter-record warning "no folded copy" stays ([filters 02](../filters/02-value-filters.md) §3.2).

## 6. Members whose consumer comes later (⚑DS28)

Bitwise *and* (`FlagsMatch`, a `Flags` term) and `FETCH … WITH TIES` (`TopN`) have no consumer before FL-P7: core has no
`Flags` term kind yet and `TopN` is unbuilt. SQL Server writes `TOP (n) WITH TIES` after `SELECT`, not at the end, so
the member's shape depends on how `SqlQueryBuilder` takes a `TopN`. They are built with their consumers in FL-P7.

## 7. Mapping metadata (FL-P3 step 5; decisions asked before that step)

- Column collation in the schema model (binary for folded copies), the folded copy itself (`.Searchable()` on the fluent
  builder, an attribute on a `[DataTable]` member, written on insert and update by the generated mapper).
- `Money` as amount and currency columns.
- Date (`DateOnly`) and time of day (`TimeOnly`) column types, which `BulkColumnType` lacks today.
- Typed column symbols: generated `Columns.X` are bare `SqlIdentifier`s today, which tell the writer neither the folded
  copy nor the currency column.
