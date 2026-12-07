using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace YFex;

/// <summary>
/// Picks the case of a union with a default case (<see cref="IUnionCasesWithDefault{TDefault, T1}"/>) from the JSON
/// value: <c>null</c> reads as <typeparamref name="TDefault"/>, any other value as the one case that reads that JSON
/// kind (object, array, string, number, boolean). The union generator adds it through <c>[JsonUnion]</c> (unions 01 §5).
/// </summary>
/// <remarks>
/// System.Text.Json's built-in classifier refuses a union whose default case has a converter of its own (one that writes
/// <c>null</c>), because such a case could read any kind. Here a default case with its own converter reads only
/// <c>null</c>; one without competes for its JSON kind like any other case. Two cases of the same kind fail when read,
/// as with the built-in classifier: declare a classifier of your own (the generator warns with YFU0005).
/// </remarks>
public sealed class DefaultCaseClassifier<TDefault> : JsonTypeClassifierFactory where TDefault : struct
{
    private const int Object = 0, Array = 1, String = 2, Number = 3, Boolean = 4, Any = 5;
    private static readonly string[] s_names = ["object", "array", "string", "number", "boolean"];

    /// <inheritdoc/>
    public override bool CanClassify(JsonTypeClassifierContext context) => context.Kind == JsonTypeClassifierKind.Union;

    /// <inheritdoc/>
    public override JsonTypeClassifier CreateJsonClassifier(JsonTypeClassifierContext context, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(options);
        var cases = new Type?[5];
        var ambiguous = new bool[5];
        foreach (var unionCase in context.UnionCases)
        {
            var type = unionCase.CaseType;
            foreach (var slot in Slots(type, options, isDefault: type == typeof(TDefault)))
            {
                if (cases[slot] is null) cases[slot] = type;
                else ambiguous[slot] = true;
            }
        }

        var union = context.DeclaringType;
        return (ref reader) =>
        {
            var slot = reader.TokenType switch
            {
                JsonTokenType.Null => -1,
                JsonTokenType.StartObject => Object,
                JsonTokenType.StartArray => Array,
                JsonTokenType.String => String,
                JsonTokenType.Number => Number,
                JsonTokenType.True or JsonTokenType.False => Boolean,
                _ => -2,
            };
            if (slot == -1) return typeof(TDefault);
            if (slot < 0 || cases[slot] is null)
                throw new JsonException($"No case of union '{union}' reads JSON token '{reader.TokenType}'.");
            if (ambiguous[slot])
                throw new JsonException($"JSON value type '{s_names[slot]}' is ambiguous for union type '{union}' because several cases read it. Declare [JsonUnion(TypeClassifier = ...)] on the union.");
            return cases[slot]!;
        };
    }

    private static IEnumerable<int> Slots(Type type, JsonSerializerOptions options, bool isDefault)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        var kind = options.GetTypeInfo(type).Kind;
        switch (kind)
        {
            case JsonTypeInfoKind.Object or JsonTypeInfoKind.Dictionary:
                yield return Object;
                yield break;
            case JsonTypeInfoKind.Enumerable:
                yield return Array;
                yield break;
        }

        var primitive = Primitive(type);
        if (primitive == Any)
        {
            // A converter of its own: the default case writes and reads only null; any other case could read anything.
            if (isDefault) yield break;
            for (var slot = Object; slot <= Boolean; slot++) yield return slot;
            yield break;
        }
        yield return primitive;
        if (type.IsEnum) yield return String;
    }

    private static int Primitive(Type type)
    {
        if (type.IsEnum) return Number;
        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Boolean:
                return Boolean;
            case TypeCode.Char or TypeCode.String or TypeCode.DateTime:
                return String;
            case TypeCode.SByte or TypeCode.Byte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32
                or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal:
                return Number;
        }
        if (type == typeof(Half) || type == typeof(Int128) || type == typeof(UInt128) || type == typeof(BigInteger)
            || type == typeof(nint) || type == typeof(nuint))
            return Number;
        if (type == typeof(Guid) || type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeOnly)
            || type == typeof(TimeSpan) || type == typeof(Uri) || type == typeof(Version) || type == typeof(byte[]))
            return String;
        return Any;
    }
}
