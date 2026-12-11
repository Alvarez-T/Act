# 11 — Filter dialect and mapping for `YFex.Data.Filtering` (DS-P9)

The filters design's request (12 §5.4, ⚑DS22) asks this repository for a bridge package that writes core filter terms
(`FilterTerm`, [filters 05 §1](../filters/05-algebra-and-projections.md)) as parameterized SQL, plus the dialect and mapping
pieces it needs. The package and its writer are built by filters phase FL-P3 ([filters 07 §3](../filters/07-phases-and-acceptance.md));
this file holds the Data-side design: what each engine writes and where it lives. Every name here is a proposal until its
⚑DS row is answered.

## 1. Where the filter SQL of each engine lives (⚑DS23)

A capability interface **`IFilterDialect`** in `YFex.Data`, beside `IRowSecurityDialect`, `IBulkWriteDialect` and
`ISchemaDialect` (12 §2 principle 3: `IQueryDialect` stays small). `SqlDialect` (ANSI) and the four engine dialects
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
    string? InList(string column, string listParameter, ValueKind kind, bool instants = false);   // null: no list parameter
    object ListParameterValue(ReadOnlySpan<RawValue> values, ValueKind kind, bool instants = false); // the bound value (§3, ⚑DS53)
    string? LocalTimeOfDay(string instantColumn, string zoneParameter);           // comparable with TimeOfDayValue
    object TimeOfDayValue(TimeOnly time);
    string? LocalDayOfWeek(string instantColumn, string zoneParameter);           // 0 = Sunday, as DayOfWeek
    string? ZoneParameterValue(string ianaZoneId);                                // null: the engine does not know the zone
    string? FoldedFallback(string column);                                        // case- and accent-insensitive text (§5)
    string? BinaryText(string expression);   // Exact and IgnoreCase folds; SQLite null (⚑DS55)
    bool PrefixAsRange { get; }              // SQLite: starts-with as an indexed range (⚑DS55)
    bool EmptyTextIsNull { get; }            // Oracle: empty text is `col IS NULL` alone (⚑DS56)
    bool LikeBrackets { get; }               // SQL Server: `[` is escaped in LIKE too (⚑DS60)
    bool DecimalsAsText { get; }             // SQLite: decimal ranges compare CAST(col AS REAL) (⚑DS61)
}
```

- `LIKE` escapes `\`, `%` and `_` with `\` and writes `ESCAPE '\'` on every engine (filters 09 §2); `[` only where
  `LikeBrackets` (SQL Server): Oracle refuses an escape before any other character (ORA-01424, ⚑DS60). The writer owns it.
- Values bind as the schema stores them, in each dialect's `BindParameter`, for every caller (⚑DS52): Oracle `Guid` as
  `RAW(16)`, `bool` as 1/0, `double` as `BINARY_DOUBLE`, instants as UTC `TIMESTAMP WITH TIME ZONE` (⚑DS53); SQLite and
  PostgreSQL bind instants in UTC, and SQLite's bulk writer writes them in UTC (⚑DS54).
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

### 3.1 Engine limits found while building (⚑DS30–DS32, ⚑DS34)

- **SQL Server decimals (⚑DS30, FL-P3 step 3).** `InList` sees only the kind, and no `decimal(p, s)` holds every .NET
  decimal. `decimal(38, 10)` with an exception above 10 places or 28 integer digits; the writer then goes inline. Costs of
  the alternatives: no list parameter for decimals makes `InList` `null` (a plan per count, at most 2 100 values);
  `decimal(38, 18)` leaves 20 integer digits, so a large amount overflows; `float` is inexact (0.1 misses).
- **SQL Server below level 130 (⚑DS31, FL-P3 step 3).** `InList` answered `OPENJSON` on every SQL Server database, so on
  such a database a list above 32 values failed when the query ran. The user chose the `HasOpenJson` init property over
  the proposal (no option; `InList` documents that it needs level 130). Reading `compatibility_level` when a connection
  opens is I/O and a cache in a dialect that has none, as ⚑DS29 rejected.
- **Oracle lists over 32 767 bytes (⚑DS32, FL-P3 step 4).** About 4 000 GUIDs or 3 000 eight-digit ids reach the limit
  (checked); `JSON_TABLE` reads a `CLOB` (checked with 600 KB). Costs of the alternatives: an internal list value only
  `BindParameter` knows is narrower, but a caller binding it on an `OracleCommand` by hand gets ORA errors; every list as
  `CLOB` costs a temporary LOB per query, also for 33 values; throwing above 32 767 bytes and going inline allows at most
  65 535 values, one plan per count.
- **Oracle instants in a list (⚑DS34, FL-P3 step 4).** `InList` sees only `ValueKind.DateTime`; inline `DateTime`
  parameters miss the same way (checked). `SYS_EXTRACT_UTC(column)` against the list matches (checked); the instant
  column is decided in step 6 with SQLite's same case (FL-P3 step 1 Gotchas). Costs of the alternatives: a
  `TIMESTAMP WITH TIME ZONE` list with UTC values written with `Z` is right for instant columns, but a `TIMESTAMP`
  column is then converted in the session zone (wrong rows, no index); setting the session zone to UTC on every
  connection is I/O in a dialect and changes `CURRENT_TIMESTAMP` and `SYSDATE` arithmetic for the host's other SQL.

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

### 4.1 Oracle's weekday before the Gregorian reform (⚑DS33)

Checked: 0001-01-01 is a Monday in .NET and a Saturday in Oracle; 1582-10-04 is a Monday and a Thursday; the two agree
from 1582-10-15 on. The Gregorian weekday worked out from the date's year, month and day (Sakamoto's rule) in SQL would
equal .NET for every date, but it is three times longer, with the zone conversion written three times. Not pushable was
the other option: the writer cannot tell from the filter which dates the rows hold.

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

## 7. Mapping metadata (FL-P3 step 5; ⚑DS39–DS44, filters ⚑FL145, ⚑FL146)

What the SQL writer of FL-P3 step 6 needs from the mapping, added without changing any existing column, checksum or
caller (DS-P9 is additive), after DS-P10 (⚑DS35), which changes the same generator files. The rows were decided as recommended (user, 2026-12-09).

### 7.1 Typed column symbols (⚑DS39)

Generated `Columns.X` are bare `SqlIdentifier`s: the writer cannot tell a column's type (SqlClient binds `DateTime` as
legacy `datetime`, step 3; PostgreSQL `AT TIME ZONE` is right only on `timestamptz`, step 2; Oracle needs
`SYS_EXTRACT_UTC` on an instant column, ⚑DS34), its folded copy or its unit column.

```csharp
public readonly record struct SqlColumn(SqlIdentifier Name, ColumnType Type, bool IsNullable = false)
{
    public SqlIdentifier FoldedColumn { get; init; }   // <column>_folded (§7.3); empty when none
    public SqlIdentifier UnitColumn { get; init; }     // <column>_unit (§7.4); empty when none
    public bool HoldsInstants => Type.Kind == BulkColumnType.DateTimeOffset;
    public string Value => Name.Value;                 // so Columns.X.Value keeps compiling
    public static implicit operator SqlIdentifier(SqlColumn column) => column.Name;
}
```

Cost: `Columns.X.Should().Be(SqlIdentifier.Parse(…))` compares objects and fails (one YFex.Data test changes);
`new[] { Columns.A, Columns.B }` becomes `SqlColumn[]`. Alternatives: keep `Columns.X` and add a second nested class of
symbols (no break at all; two names per column, filter calls use the new one); a sealed class instead of a struct (one
reference per column, no copies; null checks); the writer reads `Schema` by name at run time (a lookup per filter; the
folded and unit links need a model change).

### 7.2 Date and time of day (⚑DS40)

`BulkColumnType.Date` and `Time`, appended (existing kinds keep their byte, so checksums stay), `ColumnType.Date` and
`ColumnType.Time`, `DateOnly` and `TimeOnly` members of `[DataTable]` rows, `BulkRowWriter.WriteDate` / `WriteTime`.

| Engine | `Date` | `Time` |
|---|---|---|
| PostgreSQL | `date` | `time` (microseconds, as `timestamp`) |
| SQL Server | `date` | `time(7)` |
| Oracle | `date` | `interval day(0) to second(7)` (no time-of-day type; the type of step 4's lists) |
| SQLite | `text` `yyyy-MM-dd` | `text` `HH:mm:ss.FFFFFFF` (as Microsoft.Data.Sqlite binds) |

Today `BulkColumnType` has no date kind, so a `DateOnly` member is YFSCH103 and a date lives in a `DateTime` at midnight.
`BulkColumnTypes.ClrType`, `DbType` (`Date`, `Time`) and `FromValue` answer the new kinds; `FromDbType(DbType.Date)` keeps
answering `DateTime`. Alternatives: Oracle time as a `NUMBER` of ticks (unreadable, no interval arithmetic); dates stay
`DateTime` columns (a `DateOnly` range compares with a `DateTime` parameter); `FromDbType(Date)` → `Date` (changes an
existing answer: row-security key types).

### 7.3 The folded copy (⚑DS41, ⚑DS42, ⚑DS44; filters ⚑FL145, ⚑FL146)

`[Searchable]` on a `string` member, or `.Searchable()` after a fluent column, adds `<column>_folded`: same length and
nullability, an ordinal (binary) collation, `ColumnType.OrdinalString(n)` (⚑DS41): PostgreSQL `varchar(n) COLLATE "C"`,
SQL Server `nvarchar(n) COLLATE Latin1_General_100_BIN2`, Oracle `varchar2(n char)` (binary under the default
`NLS_COMP`), SQLite `text`. The generated `BulkMapper` and `MergeAsync`'s row shape write core's fold of the member
(⚑FL145); readers ignore the column; `[DataIndex]` may name it. The model keeps no link: it is a column like any other, so
`SchemaAssert.InSync` prints it as an `AddColumn`. A copy added to a table that has rows starts NULL (⚑DS44). Value
objects by `ISearchableText` wait for ⚑DS35 (⚑FL146).

- **Facet (⚑DS41).** ⚑DS36 chose `ColumnType.OrdinalText(n)` (n UTF-8 bytes), built by hierarchies HR-P2, which ⚑DS35
  blocks; a folded name is Unicode, up to 3 UTF-8 bytes per character. Hence `OrdinalString(n)`, n characters, a bit in
  the canonical flags byte. Oracle: a `COLLATE` clause needs `MAX_STRING_SIZE = EXTENDED` before 23; SQLite is BINARY by
  default. Alternatives: build `OrdinalText` now and give the copy `OrdinalText(3n)` (SQL Server `varchar(max)` above
  2 666 characters, keys 1.5× wider); a general facet `ColumnType.String(n).Collate(TextCollation.Ordinal)` (room for
  other collations; one more type to name).
- **The copy (⚑DS42; filters ⚑FL19, ⚑FL68).** The column comes right after its member's; `.Searchable()` follows a fluent
  column as `PrimaryKey()` does. YFSCH113 when `[Searchable]` is on a member that is not `string` (YFSCH112 went to DS-P10's text values); YFSCH001 / YFSCH109 for
  a long or colliding name. Cost: writes outside the mapping leave it stale (§7.5). Alternatives: `[Folded]` /
  `.Folded()` (names the mechanism, not the use); a link in `ColumnSchema` (canonical bytes and a step for the link);
  parameter objects of a `[DataTable]` type also bind `@<column>_folded` (more interceptor code, an extra parameter in
  every hand-written statement).
- **Rows that exist (⚑DS44).** `AddColumn` leaves NULL there, and SQL cannot compute .NET's fold. The later fill step is a
  portable `FillFolded(table, column)` the migrator runs in .NET in key batches, which `ScriptSchema` cannot script.
  Alternatives: build the fill step in step 5 (migrator, Oracle's partial-apply state, EF bridge, a new step kind in the
  checksum); step 6 writes `col_folded LIKE @p OR (col_folded IS NULL AND <fallback>)` (old rows found without an index,
  every query pays).

### 7.4 `Money` (⚑DS43)

A member whose type implements core `IAmount<T>` and `IPartitionedComparable<T>` (`Money` today; the generator names no
type) maps to `<column>` `Decimal(p, s)` from `[Precision]` and `<column>_unit` `AsciiString(16)`, nullable, holding
`ToRaw().Unit`: NULL is the type's default partition (BRL), as in filters ⚑FL86's raw values, so a BRL range writes
`total_unit IS NULL`. Read back through `T.TryFromRaw(RawValue.Typed(T.RawType, amount, unit))`.

Since DS-P10 a `Money` member with `[StringLength]` is one text column (⚑DS35 rule 2: `ISpanFormattable` and
`ISpanParsable`), and the writer's currency condition needs a column of its own: this rule is checked before ⚑DS35's
(no consumer has a `Money` column). Without `[Precision]` the member is YFSCH104. As one parameter or a scalar: ⚑DS51. Written by bulk and `MergeAsync`. Cost: a DBA sees NULL for BRL; a unit over 16 characters fails at write.
Alternatives: name `Money` in the generator and store `Currency.Code` NOT NULL (`'BRL'` visible; a type list of one,
against infrastructure rules); `<column>_currency` (clearer, a domain word in a generic rule); a ⚑DS35 rule instead
(⚑DS35's two rules map a type to one column, `Money` needs two).

### 7.5 A row before and after

```csharp
// before: a date kept as DateTime at midnight, the currency in a column of its own, no folded copy
[DataTable("sales")]
public sealed partial record SaleRow(
    [property: Key] long Id,
    DateTime SoldOn,
    DateTimeOffset At,
    [property: StringLength(200)] string CustomerName,
    [property: Precision(18, 2)] decimal Total,
    [property: StringLength(3), Ascii] string TotalCurrency);
// Columns.CustomerName is SqlIdentifier "customer_name"; filters see a name only

// after (sketch)
[DataTable("sales")]
[DataIndex("ix_sales_customer_folded", "customer_name_folded")]
public sealed partial record SaleRow(
    [property: Key] long Id,
    DateOnly SoldOn,                                            // date
    TimeOnly OpensAt,                                           // time(7)
    DateTimeOffset At,
    [property: StringLength(200), Searchable] string CustomerName,   // + customer_name_folded
    [property: Precision(18, 2)] Money Total);                  // total + total_unit

// generated
public static readonly SqlColumn CustomerName = new(SqlIdentifier.Parse("customer_name"), ColumnType.String(200))
    { FoldedColumn = SqlIdentifier.Parse("customer_name_folded") };
public static readonly SqlColumn Total = new(SqlIdentifier.Parse("total"), ColumnType.Decimal(18, 2))
    { UnitColumn = SqlIdentifier.Parse("total_unit") };
// BulkMapper.Write: … writer.WriteString(row.CustomerName); writer.WriteString(TextFolding.FoldForMatching(row.CustomerName));
//                   var total = row.Total.ToRaw(); total.TryRead(Money.RawType, out decimal amount);
//                   writer.WriteDecimal(amount); writer.WriteString(total.Unit);

// the same table, fluent
TableSchema.Create("sales", t => t
    .Column("id", ColumnType.Int64).PrimaryKey()
    .Column("sold_on", ColumnType.Date)
    .Column("opens_at", ColumnType.Time)
    .Column("at", ColumnType.DateTimeOffset)
    .Column("customer_name", ColumnType.String(200)).Searchable()
    .Column("total", ColumnType.Decimal(18, 2))
    .Column("total_unit", ColumnType.AsciiString(16), nullable: true)
    .Index("ix_sales_customer_folded", "customer_name_folded"));
```

Writes outside the mapping (a hand-written `UPDATE`, a parameter object, another application) leave the copy stale; a
trigger cannot compute .NET's fold. A folded copy of a `[Sensitive]` member is personal data too: the mapping rewrites it
whenever it writes the member, and an erasure by raw SQL must clear it.
