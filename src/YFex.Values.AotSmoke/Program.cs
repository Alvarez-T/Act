using YFex;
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

    internal sealed record Envelope(CustomerId Customer, Sku Sku, OrderId Order, Weight Weight, Day Day, Dictionary<CustomerId, int> Counts);

    [JsonSerializable(typeof(Envelope))]
    internal sealed partial class SmokeJson : JsonSerializerContext;

    internal static class Generic
    {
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
