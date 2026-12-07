using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace YFex.Filters;

/// <summary>
/// JSON of <see cref="ValueRange{T}"/> (filters ⚑FL47, 05 §4): <see langword="null"/> (no filter), a bare value (exactly),
/// or an object of operator keys <c>"&gt;="</c>, <c>"&gt;"</c>, <c>"&lt;="</c>, <c>"&lt;"</c>, <c>"=="</c>,
/// <c>"between": [a, b]</c>, plus <c>"empty": true</c> (empty fields pass too), <c>{ "empty": "only" }</c>,
/// <c>{ "empty": false }</c> (not empty) and <c>{ "nothing": true }</c>. Ends are written by <typeparamref name="T"/>'s
/// own converter, so <see cref="Money"/> keeps its shape; a source-generated context must list <typeparamref name="T"/>
/// (09 §1).
/// </summary>
/// <remarks>
/// Readers throw <see cref="JsonException"/> for now; FL-P1 step 6 reports a <see cref="FilterProblem"/> with the path
/// across all filter types, picks the encoder for the <c>&lt;</c> / <c>&gt;</c> keys and spells ranges in the field's
/// currency (⚑FL80).
/// </remarks>
public sealed class ValueRangeJsonConverter<T> : JsonConverter<ValueRange<T>>
    where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override ValueRange<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        var info = EndInfo(options);
        if (reader.TokenType != JsonTokenType.StartObject) return ValueRange.Exactly(ReadEnd(ref reader, info));

        bool hasLow = false, lowExcluded = false, hasHigh = false, highExcluded = false, rejectsEmpty = true, emptyOnly = false,
            nothing = false, notEmpty = false;
        T low = default!, high = default!;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException("Expected a range key.");
            var key = reader.GetString();
            reader.Read();
            switch (key)
            {
                case ">=" or ">":
                    if (hasLow) throw new JsonException("The range has two low ends.");
                    (hasLow, lowExcluded, low) = (true, key == ">", ReadEnd(ref reader, info));
                    break;
                case "<=" or "<":
                    if (hasHigh) throw new JsonException("The range has two high ends.");
                    (hasHigh, highExcluded, high) = (true, key == "<", ReadEnd(ref reader, info));
                    break;
                case "==":
                    if (hasLow || hasHigh) throw new JsonException("\"==\" cannot be combined with other ends.");
                    low = high = ReadEnd(ref reader, info);
                    hasLow = hasHigh = true;
                    break;
                case "between":
                    if (hasLow || hasHigh) throw new JsonException("\"between\" cannot be combined with other ends.");
                    if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException("\"between\" takes [low, high].");
                    reader.Read();
                    low = ReadEnd(ref reader, info);
                    reader.Read();
                    high = ReadEnd(ref reader, info);
                    if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray) throw new JsonException("\"between\" takes [low, high].");
                    hasLow = hasHigh = true;
                    break;
                case "empty":
                    switch (reader.TokenType)
                    {
                        case JsonTokenType.True: rejectsEmpty = false; break;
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
                    throw new JsonException($"\"{key}\" is not a range key.");
            }
        }

        if (nothing || emptyOnly || notEmpty)
        {
            if (hasLow || hasHigh || (nothing ? emptyOnly || notEmpty || !rejectsEmpty : emptyOnly && notEmpty))
                throw new JsonException("\"nothing\" and \"empty\": \"only\" / false stand alone.");
            return nothing ? ValueRange<T>.Nothing : emptyOnly ? Filter.Empty : Filter.NotEmpty;
        }
        if (!hasLow && !hasHigh) return rejectsEmpty ? throw new JsonException("A range object needs an end.") : default;
        var problem = ValueRange.Build(hasLow, low, lowExcluded, hasHigh, high, highExcluded, field: false, rejectsEmpty, out var range);
        return problem == FilterProblem.None ? range : throw new JsonException($"Invalid range: {problem}.");
    }

    public override void Write(Utf8JsonWriter writer, ValueRange<T> value, JsonSerializerOptions options)
    {
        if (value.IsUnrestricted)
        {
            writer.WriteNullValue();
            return;
        }
        var info = EndInfo(options);
        if (!value.HasLow && !value.HasHigh)
        {
            writer.WriteStartObject();
            if (value.AllowsNothing) writer.WriteBoolean("nothing", true);
            else if (value.AcceptsEmpty) writer.WriteString("empty", "only");
            else writer.WriteBoolean("empty", false);
            writer.WriteEndObject();
            return;
        }
        var exactly = value.HasLow && value.HasHigh && value.LowIncluded && value.HighIncluded && value.Low.CompareTo(value.High) == 0;
        if (exactly && !value.AcceptsEmpty)
        {
            JsonSerializer.Serialize(writer, value.Low, info);
            return;
        }
        writer.WriteStartObject();
        if (exactly)
        {
            writer.WritePropertyName("==");
            JsonSerializer.Serialize(writer, value.Low, info);
        }
        else if (value.HasLow && value.HasHigh && value.LowIncluded && value.HighIncluded)
        {
            writer.WritePropertyName("between");
            writer.WriteStartArray();
            JsonSerializer.Serialize(writer, value.Low, info);
            JsonSerializer.Serialize(writer, value.High, info);
            writer.WriteEndArray();
        }
        else
        {
            if (value.HasLow)
            {
                writer.WritePropertyName(value.LowIncluded ? ">=" : ">");
                JsonSerializer.Serialize(writer, value.Low, info);
            }
            if (value.HasHigh)
            {
                writer.WritePropertyName(value.HighIncluded ? "<=" : "<");
                JsonSerializer.Serialize(writer, value.High, info);
            }
        }
        if (value.AcceptsEmpty) writer.WriteBoolean("empty", true);
        writer.WriteEndObject();
    }

    private static JsonTypeInfo<T> EndInfo(JsonSerializerOptions options) => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));

    private static T ReadEnd(ref Utf8JsonReader reader, JsonTypeInfo<T> info)
        => JsonSerializer.Deserialize(ref reader, info) ?? throw new JsonException("A range end cannot be null.");
}
