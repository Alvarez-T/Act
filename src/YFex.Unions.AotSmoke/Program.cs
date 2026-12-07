using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using YFex;
using YFex.Unions.AotSmoke;

var failures = new List<string>();

void Check(bool condition, string what)
{
    if (!condition) failures.Add(what);
}

Shape point = new Point(1, 2);
Shape number = 7;
Check(Describe(point) == "point 1,2" && Describe(number) == "number 7" && Describe(default(Shape)) == "none", "switch over IUnionCases");
Check(point == new Shape(new Point(1, 2)) && point != number, "equality");

Amount none = default;
Check(none.TryGetValue(out NoAmount _) && Describe(none) == "none" && Describe(new Amount("five")) == "five", "default case");

var options = new JsonSerializerOptions
{
    TypeInfoResolver = JsonTypeInfoResolver.Combine(YFex.Unions.AotSmoke.GeneratedUnions.Default, SmokeJson.Default),
};
var info = (JsonTypeInfo<Order>)options.GetTypeInfo(typeof(Order));
string[] samples =
[
    """{"Shape":{"X":1,"Y":2},"Amount":5,"Seller":{"Name":"Ana"}}""",
    """{"Shape":7,"Amount":"five","Seller":null}""",
    """{"Shape":null,"Amount":null,"Seller":null}""",
];
foreach (var json in samples)
{
    var written = JsonSerializer.Serialize(JsonSerializer.Deserialize(json, info)!, info);
    Check(written == json, "JSON round trip " + json + " gave " + written);
}

// A union declared through a library marker with [UnionJsonClassifier] (unions ⚑UN14): GeneratedUnions builds the
// classifier with new PlaceClassifier(), no reflection.
var placeInfo = (JsonTypeInfo<Place>)options.GetTypeInfo(typeof(Place));
foreach (var json in new[] { """{"X":1,"Y":2}""", """{"Name":"Ana"}""", "null" })
{
    var place = JsonSerializer.Deserialize(json, placeInfo);
    var expected = json == "null" ? default : json.Contains("Name", StringComparison.Ordinal) ? new Place(new SellerName("Ana")) : new Place(new Point(1, 2));
    Check(place == expected && JsonSerializer.Serialize(place, placeInfo) == json, "library marker classifier " + json);
}

if (failures.Count > 0)
{
    foreach (var failure in failures) Console.Error.WriteLine("FAIL " + failure);
    return 1;
}
Console.WriteLine("ok");
return 0;

static string Describe(object union) => union switch
{
    Shape shape => shape switch { Point p => $"point {p.X},{p.Y}", int n => $"number {n}", null => "none" },
    Amount amount => amount switch { NoAmount => "none", int n => n.ToString(System.Globalization.CultureInfo.InvariantCulture), string s => s },
    _ => "?",
};

namespace YFex.Unions.AotSmoke
{
    public readonly record struct Point(int X, int Y);

    public sealed record SellerName(string Name);

    [JsonConverter(typeof(NullCaseConverter<NoAmount>))]
    public readonly record struct NoAmount;

    [JsonConverter(typeof(NullCaseConverter<AnySeller>))]
    public readonly record struct AnySeller;

    public sealed class NullCaseConverter<T> : JsonConverter<T> where T : struct
    {
        public override bool HandleNull => true;

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            reader.Skip();
            return default;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteNullValue();
    }

    public readonly partial struct Shape : IUnionCases<Point, int>;

    public readonly partial struct Amount : IUnionCasesWithDefault<NoAmount, int, string>;

    public readonly partial struct Seller : IUnionCasesWithDefault<AnySeller, SellerName>;

    public sealed record Order(Shape Shape, Amount Amount, Seller Seller);

    [JsonConverter(typeof(NullCaseConverter<AnyPlace>))]
    public readonly record struct AnyPlace;

    public sealed class PlaceClassifier : JsonTypeClassifierFactory
    {
        public override bool CanClassify(JsonTypeClassifierContext context) => context.Kind == JsonTypeClassifierKind.Union;

        public override JsonTypeClassifier CreateJsonClassifier(JsonTypeClassifierContext context, JsonSerializerOptions options)
            => static (ref reader) =>
            {
                if (reader.TokenType != JsonTokenType.StartObject) return typeof(AnyPlace);
                var copy = reader;
                while (copy.Read() && copy.TokenType == JsonTokenType.PropertyName)
                {
                    if (copy.ValueTextEquals("Name"u8)) return typeof(SellerName);
                    copy.Skip();
                }
                return typeof(Point);
            };
    }

    [UnionJsonClassifier(typeof(PlaceClassifier))]
    public interface IPlaceUnion<T1, T2> : IUnionCasesWithDefault<AnyPlace, T1, T2>;

    public readonly partial struct Place : IPlaceUnion<Point, SellerName>;

    [JsonSerializable(typeof(Order))]
    [JsonSerializable(typeof(Point))]
    [JsonSerializable(typeof(int))]
    [JsonSerializable(typeof(string))]
    [JsonSerializable(typeof(NoAmount))]
    [JsonSerializable(typeof(AnySeller))]
    [JsonSerializable(typeof(SellerName))]
    [JsonSerializable(typeof(AnyPlace))]
    internal sealed partial class SmokeJson : JsonSerializerContext;
}
