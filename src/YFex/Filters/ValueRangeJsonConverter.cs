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
/// (09 §1). The operator keys are written as spelled here whatever the encoder; readers also accept them escaped. A range
/// in the field's partition (money in the field's currency, ⚑FL80) adds <c>"fieldPartition": true</c> and its ends keep
/// <typeparamref name="T"/>'s own JSON (⚑FL87).
/// </summary>
/// <remarks>
/// Refused JSON throws <see cref="FilterJsonException"/> with its <see cref="FilterProblem"/> (⚑FL85):
/// <see cref="FilterProblem.Malformed"/>, <see cref="FilterProblem.InvertedRange"/>, <see cref="FilterProblem.EmptyRange"/>
/// or <see cref="FilterProblem.IncomparableEnds"/>.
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
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            var value = ReadEnd(ref reader, info);
            return Built(true, value, false, true, value, false, rejectsEmpty: true, field: false);
        }

        bool hasLow = false, lowExcluded = false, hasHigh = false, highExcluded = false, field = false;
        var empties = new JsonEmpties();
        T low = default!, high = default!;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a range key.");
            var key = reader.GetString()!;
            reader.Read();
            if (empties.TryRead(key, ref reader)) continue;
            switch (key)
            {
                case FilterJsonNames.Keys.AtLeast or FilterJsonNames.Keys.Above:
                    if (hasLow) throw FilterJson.Malformed("The range has two low ends.");
                    (hasLow, lowExcluded, low) = (true, key == FilterJsonNames.Keys.Above, ReadEnd(ref reader, info));
                    break;
                case FilterJsonNames.Keys.AtMost or FilterJsonNames.Keys.Below:
                    if (hasHigh) throw FilterJson.Malformed("The range has two high ends.");
                    (hasHigh, highExcluded, high) = (true, key == FilterJsonNames.Keys.Below, ReadEnd(ref reader, info));
                    break;
                case FilterJsonNames.Keys.Exactly:
                    if (hasLow || hasHigh) throw FilterJson.Malformed("\"==\" cannot be combined with other ends.");
                    low = high = ReadEnd(ref reader, info);
                    hasLow = hasHigh = true;
                    break;
                case FilterJsonNames.Keys.Between:
                    if (hasLow || hasHigh) throw FilterJson.Malformed("\"between\" cannot be combined with other ends.");
                    if (reader.TokenType != JsonTokenType.StartArray) throw FilterJson.Malformed("\"between\" takes [low, high].");
                    reader.Read();
                    if (reader.TokenType == JsonTokenType.EndArray) throw FilterJson.Malformed("\"between\" takes [low, high].");
                    low = ReadEnd(ref reader, info);
                    reader.Read();
                    if (reader.TokenType == JsonTokenType.EndArray) throw FilterJson.Malformed("\"between\" takes [low, high].");
                    high = ReadEnd(ref reader, info);
                    if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray) throw FilterJson.Malformed("\"between\" takes [low, high].");
                    hasLow = hasHigh = true;
                    break;
                case FilterJsonNames.Keys.FieldPartition:
                    field = reader.TokenType switch
                    {
                        JsonTokenType.True => true,
                        JsonTokenType.False => false,
                        _ => throw FilterJson.Malformed("\"fieldPartition\" is true or false."),
                    };
                    break;
                default:
                    throw FilterJson.Malformed($"\"{key}\" is not a range key.");
            }
        }

        if (empties.TryAlone(hasLow || hasHigh || field, out var alone)) return alone;
        if (!hasLow && !hasHigh) return empties.AcceptsEmpty ? default : throw FilterJson.Malformed("A range object needs an end.");
        return Built(hasLow, low, lowExcluded, hasHigh, high, highExcluded, !empties.AcceptsEmpty, field);
    }

    private static ValueRange<T> Built(bool hasLow, T low, bool lowExcluded, bool hasHigh, T high, bool highExcluded, bool rejectsEmpty,
        bool field)
    {
        var problem = ValueRange.Build(hasLow, low, lowExcluded, hasHigh, high, highExcluded, field, rejectsEmpty, out var range);
        return problem == FilterProblem.None ? range : throw FilterJson.Refused(problem, $"Invalid range of {typeof(T).Name}: {problem}.");
    }

    public override void Write(Utf8JsonWriter writer, ValueRange<T> value, JsonSerializerOptions options)
    {
        if (!value.HasLow && !value.HasHigh)
        {
            FilterJson.WriteEmpties(writer, value.IsUnrestricted, value.AllowsNothing, value.AcceptsEmpty);
            return;
        }
        var info = EndInfo(options);
        var exactly = value.HasLow && value.HasHigh && value.LowIncluded && value.HighIncluded && value.Low.CompareTo(value.High) == 0;
        var single = exactly ? value.Low : default!;
        if (exactly && !value.AcceptsEmpty && !value.IsInFieldPartition)
        {
            JsonSerializer.Serialize(writer, single, info);
            return;
        }
        writer.WriteStartObject();
        if (exactly)
        {
            writer.WritePropertyName(FilterJsonNames.Exactly);
            JsonSerializer.Serialize(writer, single, info);
        }
        else if (value.HasLow && value.HasHigh && value.LowIncluded && value.HighIncluded)
        {
            writer.WritePropertyName(FilterJsonNames.Between);
            writer.WriteStartArray();
            JsonSerializer.Serialize(writer, value.Low, info);
            JsonSerializer.Serialize(writer, value.High, info);
            writer.WriteEndArray();
        }
        else
        {
            if (value.HasLow)
            {
                writer.WritePropertyName(value.LowIncluded ? FilterJsonNames.AtLeast : FilterJsonNames.Above);
                JsonSerializer.Serialize(writer, value.Low, info);
            }
            if (value.HasHigh)
            {
                writer.WritePropertyName(value.HighIncluded ? FilterJsonNames.AtMost : FilterJsonNames.Below);
                JsonSerializer.Serialize(writer, value.High, info);
            }
        }
        if (value.IsInFieldPartition) writer.WriteBoolean(FilterJsonNames.FieldPartition, true);
        if (value.AcceptsEmpty) writer.WriteBoolean(FilterJsonNames.Empty, true);
        writer.WriteEndObject();
    }

    private static JsonTypeInfo<T> EndInfo(JsonSerializerOptions options) => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));

    private static T ReadEnd(ref Utf8JsonReader reader, JsonTypeInfo<T> info) => FilterJson.ReadValue(ref reader, info, "A range end");
}
