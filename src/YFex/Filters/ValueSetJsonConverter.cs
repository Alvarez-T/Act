using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace YFex.Filters;

/// <summary>
/// JSON of <see cref="ValueSet{T}"/> (filters ⚑FL47, 05 §4): <see langword="null"/> (no filter), an array (in; <c>[]</c> is
/// no filter, a cleared checklist), <c>{ "in": [...] }</c>, <c>{ "notIn": [...] }</c>, plus <c>"empty": true</c> (empty
/// fields pass too), <c>{ "empty": "only" }</c>, <c>{ "empty": false }</c> (not empty) and <c>{ "nothing": true }</c>.
/// Values are written by <typeparamref name="T"/>'s own converter; a source-generated context must list
/// <typeparamref name="T"/> (09 §1). An enum value is written as its code (<c>[EnumCode]</c> or the name), as the text
/// does, and read from its code or name (⚑FL97): a saved view survives renumbering.
/// </summary>
/// <remarks>
/// Refused JSON throws <see cref="FilterJsonException"/> (⚑FL85): <see cref="FilterProblem.TooManyValues"/> above
/// <see cref="ValueSet.MaxValues"/>, <see cref="FilterProblem.Malformed"/> otherwise.
/// </remarks>
public sealed class ValueSetJsonConverter<T> : JsonConverter<ValueSet<T>> where T : notnull
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override ValueSet<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        var info = IsEnum ? null : ValueInfo(options);
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            var values = ReadValues(ref reader, info);
            return values.Count == 0 ? default : ValueSet<T>.Build([.. values], values.Count, SetFlags.In | SetFlags.RejectsEmpty);
        }
        if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("A set is null, an array or an object.");

        List<T>? listed = null;
        var negated = false;
        var empties = new JsonEmpties();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a set key.");
            var key = reader.GetString()!;
            reader.Read();
            if (empties.TryRead(key, ref reader)) continue;
            if (key is not (FilterJsonNames.Keys.In or FilterJsonNames.Keys.NotIn)) throw FilterJson.Malformed($"\"{key}\" is not a set key.");
            if (listed is not null) throw FilterJson.Malformed("A set has one \"in\" or one \"notIn\".");
            if (reader.TokenType != JsonTokenType.StartArray) throw FilterJson.Malformed($"\"{key}\" takes an array.");
            listed = ReadValues(ref reader, info);
            negated = key == FilterJsonNames.Keys.NotIn;
        }

        if (empties.TryAlone(listed is not null, out var alone)) return alone;
        if (listed is null) return empties.AcceptsEmpty ? default : throw FilterJson.Malformed("A set object needs \"in\" or \"notIn\".");
        var acceptsEmpty = empties.AcceptsEmpty;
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
            FilterJson.WriteEmpties(writer, isUnrestricted: false, value.AllowsNothing, value.AcceptsEmpty);
            return;
        }
        var info = IsEnum ? null : ValueInfo(options);
        if (!value.IsNegated && !value.AcceptsEmpty)
        {
            WriteValues(writer, value, info);
            return;
        }
        writer.WriteStartObject();
        writer.WritePropertyName(value.IsNegated ? FilterJsonNames.NotIn : FilterJsonNames.In);
        WriteValues(writer, value, info);
        if (value.AcceptsEmpty) writer.WriteBoolean(FilterJsonNames.Empty, true);
        writer.WriteEndObject();
    }

    private static readonly bool IsEnum = typeof(T).IsEnum;

    private static JsonTypeInfo<T> ValueInfo(JsonSerializerOptions options) => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));

    private static List<T> ReadValues(ref Utf8JsonReader reader, JsonTypeInfo<T>? info)
    {
        var values = new List<T>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (values.Count == ValueSet.MaxValues)
                throw FilterJson.Refused(FilterProblem.TooManyValues, $"A set lists at most {ValueSet.MaxValues} values.");
            var value = info is null ? ReadCode(ref reader) : FilterJson.ReadValue(ref reader, info, "A set value");
            if (SetValue<T>.IsEmptyValue(value)) throw FilterJson.Malformed("An empty field is not a value of a set; use \"empty\": true.");
            values.Add(value);
        }
        return values;
    }

    private static T ReadCode(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.String) throw FilterJson.Malformed($"A value of {typeof(T).Name} is its code or name, a string.");
        var text = reader.GetString()!;
        return EnumCodes<T>.TryParse(text, out var value) ? value : throw FilterJson.Malformed($"\"{text}\" is not a {typeof(T).Name}.");
    }

    private static void WriteValues(Utf8JsonWriter writer, ValueSet<T> value, JsonTypeInfo<T>? info)
    {
        writer.WriteStartArray();
        foreach (var item in value)
        {
            if (info is null) writer.WriteStringValue(EnumCodes<T>.CodeOf(EnumBits<T>.ToInt64(item)));
            else JsonSerializer.Serialize(writer, item, info);
        }
        writer.WriteEndArray();
    }
}
