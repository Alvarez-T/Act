# 01 — Primitive values: the marker, what you write, what is generated

Part of the [primitive-values design](README.md): why YFex writes its own single-value types instead of using Vogen, what
Vogen and StronglyTypedId offer, the core marker, the declaration and the generated code, the opt-ins, JSON, what other
generators see, and which existing types move.

## 1. Why

- data-schema ⚑DS35 (decided 2026-12-09) maps a struct that implements core `IPrimitiveValue<TSelf, T>` to `T`'s column.
  The marker does not exist yet; DS-P10 (YFex.Data) waits for it, and hierarchies HR-P2 waits for DS-P10.
- Core references Vogen 8.0.4 (`src/YFex/YFex.csproj`) but declares no type with it. The only Vogen type in the ecosystem is
  `YFex.Farma`'s `CustomerId` (`[ValueObject<int>]`, its own package reference).
- Vogen's output is invisible to the YFex generators (Logging, Privacy, Data, Validation, Filters): generators never see each
  other's output, so a Vogen id logs through `ToString()` (allocates), gets Privacy's "MaskFormat ignored" warning and is
  YFSCH103 in `[DataTable]`. Its conventions (`Validate` by name, `Instance` attributes, `VogenDefaults`) are not YFex's.
- About 96 hand-written single-value types in 24 repositories repeat parse (about 45), `IsEmpty` (40), constructor checks
  (55), format (35), a JSON converter that only parses and writes `.Value` (30), `implicit operator string` (12), `New()`
  with `Guid.CreateVersion7` (12) and comparison operators (15). Authentication's `AccountId`, `SessionId`, `ChallengeId`
  are the same 35 lines three times (inventory in §8).
- YFex.Devices had a generator of this kind: `[DeviceValue<T>]` (`YFex.Devices.Generators`, 13 types) with prefix,
  hex digits, ignore-case and UTF-8. It added its interface `IDeviceValue<TSelf>` only in generated code, so the other
  generators could not see it either; its types now implement the marker (⚑VO19).

## 2. What other generators offer

YFex.Devices' former `[DeviceValue<T>]` (in the ecosystem) offered: storage, equality and comparison, span and UTF-8 format and parse,
a JSON converter as text and dictionary key, `Prefix`, `Format` (decimal, hex, custom), `Digits`, `MaxLength`, `IgnoreCase`,
and convention methods `IsValid`, `TryFormatValue`, `TryParseValue` (⚑VO19, ⚑VO20).

| Feature | Vogen 8 | StronglyTypedId 1.0 | YFex proposal |
|---|---|---|---|
| Declaration | `[ValueObject<int>] partial struct X` | `[StronglyTypedId(Template.Int)] partial struct X` | `readonly partial struct X : IPrimitiveValue<X, int>` (⚑VO2, ⚑VO3) |
| Prefix, hex, digits, ignore-case | no | no | optional `[PrimitiveFormat]` (⚑VO20) |
| Backing types | any | Guid, int, long, string, templates | Guid, integers, decimal, string, DateOnly, bool (⚑VO3) |
| Validation | `private static Validation Validate(T)` by name | none | `static virtual bool IsValid(T)` on the marker (⚑VO4) |
| Normalization | `NormalizeInput(T)` by name | none | `static virtual T Normalize(T)` on the marker (⚑VO4) |
| `TryFrom` / error | `TryFrom`, `ValueObjectOrError<T>` | none | `TryFrom(T, out X)` (⚑VO4) |
| Default value | analyzer forbids `default` / `new X()` | allowed | `IValueObject` opt-in: `default` is the empty value (⚑VO6) |
| Named instances | `[Instance("Unspecified", -1)]` | none | static members you write (`public static X None { get; } = From(-1)`) |
| Equality, `ToString` | yes | yes | yes, ordinal for string (⚑VO3) |
| Comparison | `Comparison` option | `IComparable` | `IComparable<X>` opt-in, plus comparison operators (⚑VO7) |
| Arithmetic | no | no | listed BCL operator interfaces (⚑VO7) |
| Parse, format | `IParsable`, `ISpanFormattable` when `T` has them | `IParsable` | span and string always; UTF-8 opt-in (⚑VO2, ⚑VO7) |
| Casts | explicit both ways (configurable) | none | `implicit operator string` for string identities, nothing else (⚑VO5) |
| JSON | STJ and Newtonsoft converters, nested | STJ converter, nested | core `PrimitiveValueJsonConverter<X, T>`, attribute written by hand (⚑VO8) |
| `TypeConverter` | yes | yes | no (not trim-safe; all-projects "Types") |
| EF Core, Dapper, Linq2Db, Bson, Orleans | converters | converters | YFex.Data ⚑DS35 reads the marker; EF is a request (⚑VO13) |
| Swagger / OpenAPI | schema filter | none | not now: no OpenAPI library in the ecosystem (⚑VO15) |
| New id | no | `New()` for Guid | `New(TimeProvider?)` for Guid, version 7 (⚑VO9) |
| Logging, masking, canonical bytes, rule values | no | no | `ILogValue` from the marker; `[Sensitive]` masks; `ICanonicalValue` and `IRawValue` opt-in (⚑VO10–VO12) |

## 3. The marker

```csharp
namespace YFex;

/// A struct with exactly one value of type T. YFex.Data maps it to T's column (data-schema ⚑DS35); the YFex.Values generator
/// writes its members when the declaration is `readonly partial struct X : IPrimitiveValue<X, T>;`.
public interface IPrimitiveValue<TSelf, T> :
    IEquatable<TSelf>, IEqualityOperators<TSelf, TSelf, bool>,
    ISpanFormattable, ISpanParsable<TSelf>,
    ILogValue<TSelf>
    where TSelf : struct, IPrimitiveValue<TSelf, T>
    where T : notnull, IEquatable<T>
{
    /// The value. Never null: a string-backed default returns "".
    T Value { get; }

    /// Normalizes, checks and wraps value; throws ArgumentException when IsValid says no. Storage readers call it.
    static abstract TSelf From(T value);

    /// The type's check, called by generated From/TryFrom/Parse after Normalize. Default: every value.
    static virtual bool IsValid(T value) => true;

    /// The type's normal form (trim, case), applied before IsValid. Default: the value as given.
    static virtual T Normalize(T value) => value;

    /// Logs the formatted value (stack buffer); [Sensitive] types are written as omitted. Generated types write T itself.
    static void ILogValue<TSelf>.Write(in TSelf value, ref LogWriter writer, ushort field) { … }
}
```

- The base interfaces are on the marker, not only in the generated code, so every generator sees them on the declaration's
  `AllInterfaces` (§7). The filters marker does the same (`IFilter<TSelf, TValue>` inherits `IValueObject`, `IEquatable`,
  the span and UTF-8 parse and format interfaces).
- A derived interface can implement a base's static abstract member (`static void ILogValue<TSelf>.Write`): checked
  2026-12-09 on .NET 11 preview, a hand-written struct without its own `Write` logs through the marker's.
- Hand-written implementers (`KeyId`, `InstallationId`, `Percentual`) keep their storage and members and add `From`;
  their own `ILogValue` stays (a class member beats an interface default).
- `Percentual` holds a value and its decimal places: `From(decimal)` keeps the decimal's own scale
  (`new Percentual(d, d.Scale)`), so a `decimal(p, 4)` column reads back with 4 places.

Cons: the marker asks every implementer for format and parse, also when nothing parses it; `T : IEquatable<T>` leaves out
arrays (`byte[]` is no primitive value; `Hash256` stays hand-written).

## 4. What you write, what is generated

```csharp
// before: Vogen (YFex.Farma) — invisible to the YFex generators
[ValueObject<int>]
public readonly partial struct CustomerId;

// after
[JsonConverter(typeof(PrimitiveValueJsonConverter<CustomerId, int>))]
public readonly partial struct CustomerId : IPrimitiveValue<CustomerId, int>, IComparable<CustomerId>, IValueObject;
```

```csharp
// before: 120 hand-written lines (YFex.Rules.Approvals ApprovalMessageName: field, Value, IsEmpty, TryParse ×2, Parse ×2,
// IParsable ×2, IsValid, Equals, GetHashCode, ==, !=, CompareTo, ToString, TryFormat, implicit string, JSON converter class)

// after: only what is specific to the type
[JsonConverter(typeof(PrimitiveValueJsonConverter<ApprovalMessageName, string>))]
public readonly partial struct ApprovalMessageName : IPrimitiveValue<ApprovalMessageName, string>,
    IComparable<ApprovalMessageName>, IValueObject
{
    public const int MaxLength = 512;
    static bool IPrimitiveValue<ApprovalMessageName, string>.IsValid(string value) => !value.AsSpan().ContainsAny(s_whiteSpaceOrControl);
    public static ApprovalMessageName Of<TMessage>() => From(typeof(TMessage).FullName!);
    public bool Is(Type messageType) => string.Equals(Value, messageType.FullName, StringComparison.Ordinal);
}
```

Generated for `CustomerId` (sketch):

```csharp
[DebuggerDisplay("{ToString(),nq}")]
readonly partial struct CustomerId : IComparisonOperators<CustomerId, CustomerId, bool>
{
    private readonly int _value;
    private CustomerId(int value) => _value = value;

    public int Value => _value;
    public bool IsEmpty => _value == 0;                                   // IValueObject listed
    public static CustomerId From(int value)                              // Normalize, IsValid, else ArgumentException
    public static bool TryFrom(int value, out CustomerId result)
    public bool Equals(CustomerId other) … GetHashCode … == … !=
    public int CompareTo(CustomerId other) … < … > … <= … >=               // IComparable<CustomerId> listed
    public override string ToString() => IsEmpty ? "" : _value.ToString(CultureInfo.InvariantCulture);
    public string ToString(string? format, IFormatProvider? provider) … TryFormat …
    public static CustomerId Parse(string s, IFormatProvider? p) … TryParse(string / span) …   // through From
    static void ILogValue<CustomerId>.Write(in CustomerId value, ref LogWriter writer, ushort field) => writer.Write(field, value._value);
}
```

- The declaration has no instance fields and no primary constructor; the generator owns storage, constructor, `Value`,
  `From`, `TryFrom`, equality, `ToString`, format and parse. Static members, constants, methods and XML docs are yours,
  as in unions ⚑UN1.
- A member you write with the same signature replaces the generated one (`KeyId`'s `"S"` short format), so a type moves
  onto the generator without losing behaviour (⚑VO3). Your `TryParse(ReadOnlySpan<char>, IFormatProvider?, out X)` is
  also what the generated UTF-8 parse calls: it transcodes on the stack, pooled past 256 characters (⚑VO24); on a
  string-backed type, the generated `TryParse(string?, IFormatProvider?, out X)` calls it too, so `Parse(string)`, the
  overloads without a provider and JSON text read string text the same way (⚑VO27).
- Parse comes with and without a provider: `TryParse(s, provider, out x)` of `ISpanParsable`, and `TryParse(s, out x)`
  for `string?`, `ReadOnlySpan<char>` and, with `IUtf8SpanParsable<X>`, UTF-8, which pass a null provider (⚑VO25).
- `MaxLength` (a `public const int` you declare on a string-backed type) is checked by `From` and read by YFex.Data for the
  column length (⚑DS35 rule 2).
- String values compare ordinally; `ToString()` of an empty value is `""` (core `IValueObject`).

## 5. Opt-ins by interface

What a type needs is said in its declaration's base list, where the compiler and every generator see it; the generator writes
the members of each listed interface it knows from `T`, and reports an interface `T` cannot support (YFPV diagnostics, §6).

| You list | The generator writes | From `T` | ⚑ |
|---|---|---|---|
| `IValueObject` | `IsEmpty` (`default(T)`, null string); `ToString()` → `""` when empty | any | ⚑VO6 |
| `IComparable<X>` | `CompareTo`, `IComparisonOperators<X, X, bool>` | `IComparable<T>` | ⚑VO7 |
| `IAdditionOperators<X, X, X>`, `ISubtractionOperators<…>`, `IMultiplyOperators<X, T, X>`, `IAdditiveIdentity<X, X>`… | the operator through `T`'s, result through `From` | `T` has the operator | ⚑VO7 |
| `IUtf8SpanFormattable`, `IUtf8SpanParsable<X>` | UTF-8 format and parse | `T` has them, or string (transcoded) | ⚑VO7 |
| `INewId<X>` (core) | `New(TimeProvider? time = null)`: a version 7 Guid of the clock's UTC now, through `From`; another `T` writes `New` itself | Guid | ⚑VO9 |
| `ICanonicalValue<X>` | `MaxCanonicalLength`, `TryWriteCanonical`: integers fixed width big endian, Guid 16 B big endian, decimal as `CanonicalWriter.WriteDecimal`, bool 1 B, DateOnly day number 4 B big endian, string UTF-8 of `Value` | any; string needs `const int MaxLength` | ⚑VO11 |
| `IRawValue<X>` | `ToRaw`, `TryFromRaw` through the type's checks; you write the one `RawType` line with its stored key and storage kind: integers `Int64`, ulong and decimal `Decimal`, Guid, string `Text`, DateOnly `Date`, bool | any | ⚑VO12, ⚑VO23 |

Never generated: `TypeConverter` (not trim-safe), implicit conversions from `T` (would skip `IsValid`), explicit casts
(`Value` and `From` say it).

### 5.1 Text format

Core `[PrimitiveFormat(Prefix, Style, Digits, IgnoreCase)]` with `PrimitiveTextStyle.Default | Hex` (⚑VO20) shapes the text;
the generator reads it, and writes `static bool IPrimitiveValue<X, T>.HasTextFormat => true`, so
`PrimitiveValueJsonConverter` writes and reads the text as a JSON string instead of a number.

```csharp
[JsonConverter(typeof(PrimitiveValueJsonConverter<UsbVendorId, ushort>))]
[PrimitiveFormat(Prefix = "VID_", Style = PrimitiveTextStyle.Hex, Digits = 4)]
public readonly partial struct UsbVendorId : IPrimitiveValue<UsbVendorId, ushort>, IUtf8SpanFormattable, IUtf8SpanParsable<UsbVendorId>;

UsbVendorId.From(0x0403).ToString();   // "VID_0403"; Parse reads "vid_403", "0403", "0x403"; JSON "VID_0403"
```

| Option | Backing types | Format | Parse |
|---|---|---|---|
| `Prefix` | all but bool | before the value; nothing for an empty value | optional, ASCII case ignored; only the prefix is refused |
| `Style = Hex` | integers | upper-case digits; signed as two's complement | either case, optional `0x` |
| `Digits` | integers | minimum digits, zero padded | any count |
| `IgnoreCase` | string | — | — (equality, hash and order with `OrdinalIgnoreCase`; `Value` keeps its case) |
| none | all but bool | the type's own text (its hand-written `TryFormat`, if any) | the type's own parse (UTF-8 too, ⚑VO24; string text of a string type too, ⚑VO27) |

- Numbers, Guid and dates trim white space before the prefix; strings are left to `Normalize`. A non-empty `format`
  argument formats the value alone, without prefix or padding.
- A prefix is printable ASCII, and its last character is not one the value's text can start with, so text without the
  prefix never reads as another value. A string's `Value` and `MaxLength` exclude the prefix.
- Canonical bytes, raw values and the YFex.Data column hold the value without prefix; the log writes the text when a
  prefix, hex or digits shape it.

## 6. Diagnostics

Prefix `YFPV` (the generator's own range, as `YFU` for unions; `YFV` is Validation's):

- YFPV0001 error: the declaration is not `readonly partial struct`, or declares an instance field or primary constructor.
- YFPV0002 error: `T` is not a supported backing type (§2).
- YFPV0003 error: a listed interface `T` cannot support (`IComparable<X>` over a non-comparable `T`; `ICanonicalValue<X>`
  over a string without `MaxLength`, or over a string with `[PrimitiveFormat(IgnoreCase = true)]`: equal values, different bytes).
- YFPV0004 warning: no `[JsonConverter]` on a public primitive value (it would serialize as `{}`).
- YFPV0005 error: `IRawValue<X>` listed without a `RawType` property, or its `RawType.Define` names another storage kind
  than §5 gives `T`.
- YFPV0006 error: a `[PrimitiveFormat]` option `T` cannot use (§5.1: `Hex` or `Digits` on a non-integer, `Digits` wider
  than `T`, `IgnoreCase` on a non-string, the attribute on bool, a prefix that is not printable ASCII or ends with a
  character the value's text starts with), or the attribute on a hand-written implementer.
- YFPV0007 warning: a static `IsValid(T)` or `Normalize(T)` that does not implement the marker's member (private,
  internal, another shape), so the generated code never calls it (⚑VO26).

## 7. What other generators see

| Generator | Reads from the declaration | Effect |
|---|---|---|
| YFex.Data (⚑DS35 rule 1) | `IPrimitiveValue<X, T>` | column of `T`; `MaxLength` for string |
| YFex.Logging (`CaptureResolver`) | `ILogValue<X>` (from the marker) | calls the generated typed `Write`: no `ToString()` |
| YFex.Privacy (`[Sensitive]` on the declaration) | `ISpanFormattable` (from the marker) | masks the formatted text with no YFPR warning; the marker's log default omits the value, a generated one writes the mask (⚑VO10) |
| YFex.Validation | `IValueObject` (listed) | `[Required]` reads `IsEmpty` |
| YFex.Filters | `IEquatable`, `ISpanFormattable`, `ISpanParsable` (from the marker), `IComparable` (listed) | `ValueSet<X>`, `ValueRange<X>` work |
| System.Text.Json source generator | `[JsonConverter]` (hand-written) | uses the core converter |

## 8. Existing types

Inventory 2026-12-09 over every `YFex*` repository (tests and samples left out); full table in the log entry of that date.

| Group | Fit | Examples |
|---|---|---|
| Single value, infrastructure | moved in one sweep, VO-P8 (⚑VO17); per-type outcome and the types that stay in the log 2026-12-10 VO-P8 | core `KeyId`, `InstallationId`, `Currency`, `OperationId`, `Quantity`, `Length`, `Mass`, `Temperature`, `MacAddress`; Authentication ids and names; Authorization `Role`, `PolicyName`, `ClaimType`; EventSourcing ids; Data `SqlIdentifier`, `SchemaVersionNumber`; Licensing, Notifications, Orchestration, Audit, Backup ids; Rules `ApprovalMessageName`; Validation `RuleCode` |
| Single value, generated already | implement the marker (⚑VO19) | Devices' 13 device values (`UsbVendorId`, `ComPortNumber`, `SerialSettings`, `DeviceInstanceId`…) |
| Single value, domain | follow-up (⚑VO18) | Farma `CustomerId` (Vogen), Fiscal codes (`Cfop`, `Ncm`, `ChaveNFe`…), Domain `Cep`, `City`, `CompanyName`, Payment `PaymentId` |
| Two values | by hand, implements the marker when a column needs it | `Percentual` (⚑VO16), `EmailAddress`, `PhoneNumber`, `TenancyPath`, `MessageKey`, `JobKey` (text plus a cached index: rule 2 of ⚑DS35) |
| Not a fit | stays | `Money`, `PermissionKey`, `TraceId`, `Hash256`, packed `Cpf`/`Cnpj`/`Rg`, unions (`CpfCnpj`), bit sets (`WeekdaySet`, `EmptyMatch`) |

`KeyId`, `InstallationId`, `Percentual` implement the marker by hand in VO-P3 (⚑VO16).
