using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace YFex.Filters;

/// <summary>
/// JSON of <see cref="ValueSet{T}"/> (filters ⚑FL47, 05 §4): <see langword="null"/> (no filter), an array (in; <c>[]</c> is
/// no filter, a cleared checklist), <c>{ "in": [...] }</c>, <c>{ "notIn": [...] }</c>, plus <c>"empty": true</c> (empty
/// fields pass too), <c>{ "empty": "only" }</c>, <c>{ "empty": false }</c> (not empty) and <c>{ "nothing": true }</c>.
/// Values are written by <typeparamref name="T"/>'s own converter; a source-generated context must list
/// <typeparamref name="T"/> (09 §1).
/// </summary>
/// <remarks>
/// Readers throw <see cref="JsonException"/> for now, also above <see cref="ValueSet.MaxValues"/>; FL-P1 step 6 reports a
/// <see cref="FilterProblem"/> with the path across all filter types.
/// </remarks>
public sealed class ValueSetJsonConverter<T> : JsonConverter<ValueSet<T>> where T : notnull
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override ValueSet<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        var info = ValueInfo(options);
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            var values = ReadValues(ref reader, info);
            return values.Count == 0 ? default : ValueSet<T>.Build([.. values], values.Count, SetFlags.In | SetFlags.RejectsEmpty);
        }
        if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("A set is null, an array or an object.");

        List<T>? listed = null;
        bool negated = false, acceptsEmpty = false, emptyOnly = false, notEmpty = false, nothing = false;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException("Expected a set key.");
            var key = reader.GetString();
            reader.Read();
            switch (key)
            {
                case "in" or "notIn":
                    if (listed is not null) throw new JsonException("A set has one \"in\" or one \"notIn\".");
                    if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException($"\"{key}\" takes an array.");
                    listed = ReadValues(ref reader, info);
                    negated = key == "notIn";
                    break;
                case "empty":
                    switch (reader.TokenType)
                    {
                        case JsonTokenType.True: acceptsEmpty = true; break;
                        case JsonTokenType.False: notEmpty = true; break;
                        case JsonTokenType.String when reader.ValueTextEquals("only"u8): emptyOnly = true; break;
                        default: throw new JsonException("\"empty\" is true, false or \"only\".");
                    }
                    break;
                case "nothing":
                    if (reader.TokenType != JsonTokenType.True) throw new JsonException("\"nothing\" is true.");
                    nothing = true;
                    break;
                default:
                    throw new JsonException($"\"{key}\" is not a set key.");
            }
        }

        if (nothing || emptyOnly || notEmpty)
        {
            if (listed is not null || (nothing ? emptyOnly || notEmpty || acceptsEmpty : emptyOnly && notEmpty))
                throw new JsonException("\"nothing\" and \"empty\": \"only\" / false stand alone.");
            return nothing ? ValueSet<T>.Nothing : emptyOnly ? Filter.Empty : Filter.NotEmpty;
        }
        if (listed is null) return acceptsEmpty ? default : throw new JsonException("A set object needs \"in\" or \"notIn\".");
        var meaning = (negated ? 0 : SetFlags.In) | (acceptsEmpty ? 0 : SetFlags.RejectsEmpty);
        return ValueSet<T>.Build([.. listed], listed.Count, meaning);
    }

    public override void Write(Utf8JsonWriter writer, ValueSet<T> value, JsonSerializerOptions options)
    {
        if (value.IsUnrestricted)
        {
            writer.WriteNullValue();
            return;
        }
        if (value.Count == 0)
        {
            writer.WriteStartObject();
            if (value.AllowsNothing) writer.WriteBoolean("nothing", true);
            else if (!value.IsNegated) writer.WriteString("empty", "only");
            else writer.WriteBoolean("empty", false);
            writer.WriteEndObject();
            return;
        }
        var info = ValueInfo(options);
        if (!value.IsNegated && !value.AcceptsEmpty)
        {
            WriteValues(writer, value, info);
            return;
        }
        writer.WriteStartObject();
        writer.WritePropertyName(value.IsNegated ? "notIn" : "in");
        WriteValues(writer, value, info);
        if (value.AcceptsEmpty) writer.WriteBoolean("empty", true);
        writer.WriteEndObject();
    }

    private static JsonTypeInfo<T> ValueInfo(JsonSerializerOptions options) => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));

    private static List<T> ReadValues(ref Utf8JsonReader reader, JsonTypeInfo<T> info)
    {
        var values = new List<T>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (values.Count == ValueSet.MaxValues) throw new JsonException($"A set lists at most {ValueSet.MaxValues} values: {FilterProblem.TooManyValues}.");
            var value = JsonSerializer.Deserialize(ref reader, info) ?? throw new JsonException("A set value cannot be null.");
            if (SetValue<T>.IsEmptyValue(value)) throw new JsonException("An empty field is not a value of a set; use \"empty\": true.");
            values.Add(value);
        }
        return values;
    }

    private static void WriteValues(Utf8JsonWriter writer, ValueSet<T> value, JsonTypeInfo<T> info)
    {
        writer.WriteStartArray();
        foreach (var item in value) JsonSerializer.Serialize(writer, item, info);
        writer.WriteEndArray();
    }
}
