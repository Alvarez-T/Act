using YFex;
using YFex.Canonical;
using YFex.Cryptography;
using YFex.Diagnostics;
using YFex.Installations;
using YFex.Privacy;
using YFex.Values.AotSmoke;

var failures = new List<string>();

void Check(bool condition, string what)
{
    if (!condition) failures.Add(what);
}

Guid g = Guid.CreateVersion7();
Check(Generic.ReadBack<KeyId, Guid>(g) == g, "KeyId through the marker");
Check(Generic.ReadBack<InstallationId, Guid>(g) == g, "InstallationId through the marker");

Percentual p = Percentual.From(47.5000m);
Check(p.DecimalPlaces == 4 && Generic.ValueOf<Percentual, decimal>(p).Scale == 4, "Percentual keeps its scale");
Check(Generic.ValueOf<Percentual, decimal>(Percentual.FromPercentage(47.5m, 2)).Scale == 2, "Percentual pads Value");

Check(Generic.IsValid<Bin, int>(-1) && Generic.Normalize<Bin, int>(-1) == -1, "marker defaults");

Span<byte> buffer = stackalloc byte[256];
var w = new LogWriter(buffer);
w.Write(0, Bin.From(42));
w.Write(1, Badge.From(1234));
var r = new LogFieldReader(w.Written);
Check(r.TryRead(out LogField bin) && bin.Kind == LogValueKind.Text && bin.GetText(out _).SequenceEqual("42"), "marker log default");
Check(r.TryRead(out LogField badge) && badge.Kind == LogValueKind.Omitted && badge.GetOmission() == LogOmission.Sensitive,
    "sensitive type omitted");

// Generated values (VO-P2).
Check(CustomerId.From(42) < CustomerId.From(43) && default(CustomerId).ToString() == "" && CustomerId.Parse("7").Value == 7, "generated int id");
Check(!CustomerId.TryFrom(-1, out _) && Sku.From(" ab ").Value == "AB" && (string)Sku.From("x") == "X", "generated checks");
Check((Weight.From(1.5m) + Weight.From(2m)).Value == 3.5m && (Weight.From(3m) * 2m).Value == 6m, "generated arithmetic");
Span<byte> utf8 = stackalloc byte[64];
Check(OrderId.From(g).TryFormat(utf8, out int utf8Length) && OrderId.TryParse(utf8[..utf8Length], null, out OrderId order) && order.Value == g,
    "generated UTF-8");

var log = new LogWriter(buffer);
log.Write(0, CustomerId.From(42));
var logged = new LogFieldReader(log.Written);
Check(logged.TryRead(out LogField id) && id.Kind == LogValueKind.Int32 && id.GetInt32() == 42, "generated log writer");

var envelope = new Envelope(CustomerId.From(42), Sku.From("ab"), OrderId.From(g), Weight.From(1.50m), Day.From(new DateOnly(2026, 12, 9)),
    new Dictionary<CustomerId, int> { [CustomerId.From(1)] = 2 });
string json = System.Text.Json.JsonSerializer.Serialize(envelope, SmokeJson.Default.Envelope);
string expected = "{\"Customer\":42,\"Sku\":\"AB\",\"Order\":\"" + g + "\",\"Weight\":1.50,\"Day\":\"2026-12-09\",\"Counts\":{\"1\":2}}";
Check(json == expected, "source-generated JSON wrote " + json);
var read = System.Text.Json.JsonSerializer.Deserialize(json, SmokeJson.Default.Envelope);
Check(read is not null && read.Customer == envelope.Customer && read.Sku == envelope.Sku && read.Order == envelope.Order
    && read.Weight == envelope.Weight && read.Day == envelope.Day && read.Counts[CustomerId.From(1)] == 2, "source-generated JSON read");

// Opt-ins (VO-P4): new ids, canonical bytes, raw values.
var at = new DateTimeOffset(2026, 12, 9, 13, 45, 30, 123, TimeSpan.Zero);
TicketId ticket = TicketId.New(new FixedTime(at));
Span<byte> canonical = stackalloc byte[16];
Check(ticket.Value.Version == 7 && TicketId.TryWriteCanonical(ticket, canonical, out int ticketLength) && ticketLength == 16
    && (((long)canonical[0] << 40) | ((long)canonical[1] << 32) | ((long)canonical[2] << 24) | ((long)canonical[3] << 16) | ((long)canonical[4] << 8) | canonical[5])
        == at.ToUnixTimeMilliseconds(), "generated New with a fake clock");
Check(Generic.NewOf<TicketId>(new FixedTime(at)).Value.Version == 7, "New through INewId");
Check(StoreNumber.TryWriteCanonical(StoreNumber.From(0x01020304), canonical, out int storeLength)
    && canonical[..storeLength].SequenceEqual(new byte[] { 1, 2, 3, 4 }), "canonical int");
Check(Markup.TryWriteCanonical(Markup.From(10.50m), canonical, out int rateLength) && canonical[..rateLength].SequenceEqual(new byte[] { 0, 1, 0x69 }),
    "canonical decimal");
Check(RawValue.From(StoreNumber.From(42)).As<StoreNumber>() == StoreNumber.From(42) && !StoreNumber.TryFromRaw(RawValue.From(0), out _),
    "raw int round trip");
Check(RawValue.From(Markup.From(1.25m)).As<Markup>() == Markup.From(1.25m), "raw decimal round trip");
Check(RawValue.From(ticket).As<TicketId>() == ticket, "raw Guid round trip");
Check(RawValue.From(Opening.From(new DateOnly(2026, 12, 9))).As<Opening>().Value == new DateOnly(2026, 12, 9), "raw date round trip");

// Text formats (VO-P5): prefix, hex digits, ignore-case, JSON as text.
Check(VendorId.From(0x0403).ToString() == "VID_0403" && VendorId.Parse("vid_403").Value == 0x0403 && VendorId.Parse("0x403"u8).Value == 0x0403,
    "hex text with prefix");
Check(Port.From(7).ToString() == "COM7" && Port.Parse("com7") == Port.From(7) && !Port.TryParse("COM", null, out _), "decimal text with prefix");
Check(DeviceName.From("Usb/A") == DeviceName.From("USB/a") && DeviceName.From("Usb/A").GetHashCode() == DeviceName.From("usb/a").GetHashCode(),
    "string ignoring case");
Check(VendorId.From(0x0403).TryFormat(utf8, out int vendorLength) && utf8[..vendorLength].SequenceEqual("VID_0403"u8), "hex UTF-8");
var device = new DeviceEnvelope(VendorId.From(0x10C4), Port.From(3), DeviceName.From("usb/x"), new Dictionary<VendorId, int> { [VendorId.From(1)] = 2 });
string deviceJson = System.Text.Json.JsonSerializer.Serialize(device, SmokeJson.Default.DeviceEnvelope);
Check(deviceJson == "{\"Vendor\":\"VID_10C4\",\"Port\":\"COM3\",\"Name\":\"usb/x\",\"Counts\":{\"VID_0001\":2}}", "text JSON wrote " + deviceJson);
var deviceRead = System.Text.Json.JsonSerializer.Deserialize(deviceJson, SmokeJson.Default.DeviceEnvelope);
Check(deviceRead is not null && deviceRead.Vendor == device.Vendor && deviceRead.Port == device.Port && deviceRead.Name == DeviceName.From("USB/X")
    && deviceRead.Counts[VendorId.From(1)] == 2, "text JSON read");
bool refused = false;
try { System.Text.Json.JsonSerializer.Deserialize("{\"Vendor\":1027}", SmokeJson.Default.DeviceEnvelope); }
catch (System.Text.Json.JsonException) { refused = true; }
Check(refused, "text JSON refuses a number");

Check(Release.Parse("r12"u8).Value == 12 && Release.TryParse(System.Text.Encoding.UTF8.GetBytes(new string(' ', 300) + "r7"), out Release far) && far.Value == 7,
    "UTF-8 parse over hand-written text (VO24)");
Check(Port.TryParse("com5", out Port five) && five == Port.From(5) && VendorId.TryParse("vid_0403"u8, out VendorId vendor) && vendor.Value == 0x0403
    && !Port.TryParse("COM0".AsSpan(), out _), "TryParse without a provider (VO25)");
Check(Ticket.Parse("#ab") == Ticket.Parse("#ab".AsSpan()) && Ticket.Parse("#ab").Value == "AB" && Ticket.TryParse("#ab"u8, out Ticket fromUtf8) && fromUtf8.Value == "AB"
    && !Ticket.TryParse("ab", out _) && System.Text.Json.JsonSerializer.Deserialize("\"#ab\"", SmokeJson.Default.Ticket).Value == "AB",
    "string text over a hand-written span parse (VO27)");

// ⚑VO17 sweep: core single-value types moved onto the marker, through a source-generated JSON context and the marker's From.
var core = new CoreEnvelope(YFex.Networking.MacAddress.From(0x001A_2B3C_4D5EUL), OperationId.From(0x11AB), Currency.USD, Quantity.From(2.5m),
    BundleKind.From("rules.data"), Length.FromMetres(1.5m), Temperature.From(300m), default);
string coreJson = System.Text.Json.JsonSerializer.Serialize(core, SmokeJson.Default.CoreEnvelope);
Check(coreJson == "{\"Mac\":\"00:1A:2B:3C:4D:5E\",\"Operation\":\"00000000000011ab\",\"Currency\":\"USD\",\"Quantity\":2.5,"
    + "\"Kind\":\"rules.data\",\"Length\":1.5,\"Temperature\":300,\"Brl\":\"BRL\"}", "core JSON wrote " + coreJson);
Check(System.Text.Json.JsonSerializer.Deserialize(coreJson, SmokeJson.Default.CoreEnvelope) == core, "core JSON read back");
Check(Generic.ReadBack<Currency, string>("usd") == "USD" && Generic.ReadBack<YFex.Networking.MacAddress, ulong>(5UL) == 5UL
    && Generic.ReadBack<BundleKind, string>("k") == "k", "core types through the marker");

if (failures.Count == 0)
{
    Console.WriteLine("ok");
    return 0;
}
foreach (var failure in failures) Console.WriteLine("FAIL " + failure);
return 1;

namespace YFex.Values.AotSmoke
{
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;
    using System.Numerics;
    using System.Text.Json.Serialization;

    [JsonConverter(typeof(PrimitiveValueJsonConverter<CustomerId, int>))]
    internal readonly partial struct CustomerId : IPrimitiveValue<CustomerId, int>, IComparable<CustomerId>, IValueObject
    {
        static bool IPrimitiveValue<CustomerId, int>.IsValid(int value) => value >= 0;
    }

    [JsonConverter(typeof(PrimitiveValueJsonConverter<Sku, string>))]
    internal readonly partial struct Sku : IPrimitiveValue<Sku, string>
    {
        static string IPrimitiveValue<Sku, string>.Normalize(string value) => value.Trim().ToUpperInvariant();
    }

    [JsonConverter(typeof(PrimitiveValueJsonConverter<OrderId, Guid>))]
    internal readonly partial struct OrderId : IPrimitiveValue<OrderId, Guid>, IUtf8SpanFormattable, IUtf8SpanParsable<OrderId>;

    [JsonConverter(typeof(PrimitiveValueJsonConverter<Weight, decimal>))]
    internal readonly partial struct Weight : IPrimitiveValue<Weight, decimal>, IAdditionOperators<Weight, Weight, Weight>,
        IMultiplyOperators<Weight, decimal, Weight>;

    [JsonConverter(typeof(PrimitiveValueJsonConverter<Day, DateOnly>))]
    internal readonly partial struct Day : IPrimitiveValue<Day, DateOnly>;

    internal readonly partial struct TicketId : IPrimitiveValue<TicketId, Guid>, INewId<TicketId>, ICanonicalValue<TicketId>, IRawValue<TicketId>
    {
        public static RawType RawType { get; } = RawType.Define<TicketId>("smoke.ticket-id", ValueKind.Guid, RawType.SpanFormatter<TicketId>());
    }

    internal readonly partial struct StoreNumber : IPrimitiveValue<StoreNumber, int>, ICanonicalValue<StoreNumber>, IRawValue<StoreNumber>
    {
        public static RawType RawType { get; } = RawType.Define<StoreNumber>("smoke.store-number", ValueKind.Int64, RawType.SpanFormatter<StoreNumber>());
        static bool IPrimitiveValue<StoreNumber, int>.IsValid(int value) => value > 0;
    }

    internal readonly partial struct Markup : IPrimitiveValue<Markup, decimal>, ICanonicalValue<Markup>, IRawValue<Markup>
    {
        public static RawType RawType { get; } = RawType.Define<Markup>("smoke.markup", ValueKind.Decimal, RawType.SpanFormatter<Markup>());
    }

    internal readonly partial struct Opening : IPrimitiveValue<Opening, DateOnly>, IRawValue<Opening>
    {
        public static RawType RawType { get; } = RawType.Define<Opening>("smoke.opening", ValueKind.Date, RawType.SpanFormatter<Opening>());
    }

    [JsonConverter(typeof(PrimitiveValueJsonConverter<VendorId, ushort>))]
    [PrimitiveFormat(Prefix = "VID_", Style = PrimitiveTextStyle.Hex, Digits = 4)]
    internal readonly partial struct VendorId : IPrimitiveValue<VendorId, ushort>, IUtf8SpanFormattable, IUtf8SpanParsable<VendorId>;

    [JsonConverter(typeof(PrimitiveValueJsonConverter<Port, ushort>))]
    [PrimitiveFormat(Prefix = "COM")]
    internal readonly partial struct Port : IPrimitiveValue<Port, ushort>
    {
        static bool IPrimitiveValue<Port, ushort>.IsValid(ushort value) => value >= 1;
    }

    [JsonConverter(typeof(PrimitiveValueJsonConverter<Release, uint>))]
    [PrimitiveFormat]
    internal readonly partial struct Release : IPrimitiveValue<Release, uint>, IUtf8SpanFormattable, IUtf8SpanParsable<Release>
    {
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
            => destination.TryWrite(CultureInfo.InvariantCulture, $"r{Value}", out charsWritten);

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Release result)
        {
            result = default;
            s = s.Trim();
            return s.StartsWith('r') && uint.TryParse(s[1..], NumberStyles.None, CultureInfo.InvariantCulture, out uint value) && TryFrom(value, out result);
        }
    }

    [JsonConverter(typeof(PrimitiveValueJsonConverter<DeviceName, string>))]
    [PrimitiveFormat(IgnoreCase = true)]
    internal readonly partial struct DeviceName : IPrimitiveValue<DeviceName, string>;

    [JsonConverter(typeof(PrimitiveValueJsonConverter<Ticket, string>))]
    [PrimitiveFormat]
    internal readonly partial struct Ticket : IPrimitiveValue<Ticket, string>, IUtf8SpanParsable<Ticket>
    {
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Ticket result)
        {
            result = default;
            s = s.Trim();
            return s.Length > 1 && s[0] == '#' && TryFrom(s[1..].ToString().ToUpperInvariant(), out result);
        }
    }

    internal sealed record DeviceEnvelope(VendorId Vendor, Port Port, DeviceName Name, Dictionary<VendorId, int> Counts);

    internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    internal sealed record CoreEnvelope(YFex.Networking.MacAddress Mac, OperationId Operation, Currency Currency, Quantity Quantity, BundleKind Kind,
        Length Length, Temperature Temperature, Currency Brl);

    internal sealed record Envelope(CustomerId Customer, Sku Sku, OrderId Order, Weight Weight, Day Day, Dictionary<CustomerId, int> Counts);

    [JsonSerializable(typeof(Envelope))]
    [JsonSerializable(typeof(DeviceEnvelope))]
    [JsonSerializable(typeof(Ticket))]
    [JsonSerializable(typeof(CoreEnvelope))]
    internal sealed partial class SmokeJson : JsonSerializerContext;

    internal static class Generic
    {
        public static TId NewOf<TId>(TimeProvider time) where TId : INewId<TId> => TId.New(time);

        public static T ReadBack<TSelf, T>(T stored) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
            => TSelf.From(stored).Value;

        public static T ValueOf<TSelf, T>(TSelf value) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
            => value.Value;

        public static bool IsValid<TSelf, T>(T value) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
            => TSelf.IsValid(value);

        public static T Normalize<TSelf, T>(T value) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
            => TSelf.Normalize(value);
    }

    internal readonly record struct Bin(int Value) : IPrimitiveValue<Bin, int>
    {
        public static Bin From(int value) => new(value);
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
        public string ToString(string? format, IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
            => Value.TryFormat(destination, out charsWritten, format, provider);
        public static Bin Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static Bin Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Bin result)
            => TryParse(s.AsSpan(), provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Bin result)
        {
            bool ok = int.TryParse(s, provider, out int value);
            result = new Bin(value);
            return ok;
        }
    }

    [Sensitive(DataSensitivity.PersonalIdentifier)]
    internal readonly record struct Badge(int Value) : IPrimitiveValue<Badge, int>
    {
        public static Badge From(int value) => new(value);
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
        public string ToString(string? format, IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
            => Value.TryFormat(destination, out charsWritten, format, provider);
        public static Badge Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static Badge Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Badge result)
            => TryParse(s.AsSpan(), provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Badge result)
        {
            bool ok = int.TryParse(s, provider, out int value);
            result = new Badge(value);
            return ok;
        }
    }
}
