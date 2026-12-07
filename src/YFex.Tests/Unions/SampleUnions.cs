using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex.Tests.Unions;

public readonly record struct Point(int X, int Y);

public sealed record Denied(string Reason);

public readonly record struct Allowed;

/// <summary>A default case that writes JSON null, as filters' NoFilter does.</summary>
[JsonConverter(typeof(NullCaseConverter<NoAmount>))]
public readonly record struct NoAmount;

[JsonConverter(typeof(NullCaseConverter<AnySeller>))]
public readonly record struct AnySeller;

public sealed record SellerName(string Name);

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

// Generated unions (unions 01 §2).
public readonly partial struct Shape : IUnionCases<Point, int>;

// Two object cases: never read from JSON here, so no classifier.
#pragma warning disable YFU0005
public readonly partial struct Verdict : IUnionCases<Allowed, Denied>;
#pragma warning restore YFU0005

public readonly partial struct Amount : IUnionCasesWithDefault<NoAmount, int, string>;

public readonly partial struct Seller : IUnionCasesWithDefault<AnySeller, SellerName>;

public sealed record Order(Shape Shape, Amount Amount, Seller Seller);

[JsonConverter(typeof(NullCaseConverter<AnyPlace>))]
public readonly record struct AnyPlace;

/// <summary>Reads an object with a <c>Name</c> as <see cref="SellerName"/>, any other object as <see cref="Point"/>.</summary>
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

/// <summary>A library marker naming its classifier, as filters' IFilterUnion does (unions ⚑UN14).</summary>
[UnionJsonClassifier(typeof(PlaceClassifier))]
public interface IPlaceUnion<T1, T2> : IUnionCasesWithDefault<AnyPlace, T1, T2>;

/// <summary>Two object cases: only the marker's classifier can tell them apart.</summary>
public readonly partial struct Place : IPlaceUnion<Point, SellerName>;

/// <summary>The hand-written twin of <see cref="Shape"/>, in the shape of the yfex-csharp skill's minimal union.</summary>
[Union]
public readonly struct HandShape : IUnion, IEquatable<HandShape>
{
    private readonly Point _point;
    private readonly int _number;
    private readonly byte _tag;

    public HandShape(Point value) { _point = value; _tag = 1; }
    public HandShape(int value) { _number = value; _tag = 2; }

    public object? Value => _tag switch { 1 => _point, 2 => _number, _ => null };
    public bool HasValue => _tag != 0;
    public bool TryGetValue(out Point value) { value = _point; return _tag == 1; }
    public bool TryGetValue(out int value) { value = _number; return _tag == 2; }

    public bool Equals(HandShape other) => _tag == other._tag && _tag switch { 1 => _point == other._point, 2 => _number == other._number, _ => true };
    public override bool Equals(object? obj) => obj is HandShape other && Equals(other);
    public override int GetHashCode() => _tag switch { 1 => HashCode.Combine(1, _point), 2 => HashCode.Combine(2, _number), _ => 0 };
    public override string ToString() => _tag switch { 1 => _point.ToString(), 2 => _number.ToString(), _ => "" };
}

/// <summary>Lists the case types only: the generated unions come from <c>GeneratedUnions</c> (unions ⚑UN9).</summary>
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Point))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(NoAmount))]
[JsonSerializable(typeof(AnySeller))]
[JsonSerializable(typeof(SellerName))]
[JsonSerializable(typeof(HandShape))]
[JsonSerializable(typeof(AnyPlace))]
public partial class UnionJsonContext : JsonSerializerContext;

[SuppressMessage("Usage", "CA1812", Justification = "Holds the switch shapes the compiler checks.")]
internal static class Describe
{
    public static string Of(Shape shape) => shape switch
    {
        Point p => $"point {p.X},{p.Y}",
        int n => $"number {n}",
        null => "none",
    };

    public static string Of(HandShape shape) => shape switch
    {
        Point p => $"point {p.X},{p.Y}",
        int n => $"number {n}",
        null => "none",
    };

    public static string Of(Verdict verdict) => verdict switch
    {
        Allowed => "allowed",
        Denied d => d.Reason,
        null => "undecided",
    };

    public static string Of(Amount amount) => amount switch
    {
        NoAmount => "none",
        int n => $"{n}",
        string s => s,
    };
}
