using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex.Filters;

/// <summary>
/// JSON of <see cref="TimeWindow"/> (⚑FL118, 03 §4, 05 §4): <see langword="null"/> (no filter),
/// <c>{ "timeOfDay": ["22:00", "06:00"] }</c> with <c>"empty": true</c> beside it, <c>{ "empty": "only" }</c>,
/// <c>{ "empty": false }</c>, <c>{ "nothing": true }</c>. Times are written as in the text. Refused JSON throws
/// <see cref="FilterJsonException"/> (⚑FL85).
/// </summary>
public sealed class TimeWindowJsonConverter : JsonConverter<TimeWindow>
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override TimeWindow Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("A time window is null or an object.");

        TimeOnly? start = null, end = null;
        var empties = new JsonEmpties();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a time window key.");
            var key = reader.GetString()!;
            reader.Read();
            if (empties.TryRead(key, ref reader)) continue;
            if (key != FilterJsonNames.Keys.TimeOfDay) throw FilterJson.Malformed($"\"{key}\" is not a time window key.");
            if (start is not null) throw FilterJson.Malformed("A time window has one \"timeOfDay\".");
            if (reader.TokenType != JsonTokenType.StartArray) throw FilterJson.Malformed("\"timeOfDay\" takes [start, end].");
            start = ReadTime(ref reader);
            end = ReadTime(ref reader);
            if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray) throw FilterJson.Malformed("\"timeOfDay\" takes [start, end].");
            if (start == end) throw FilterJson.Malformed("A time window's ends differ.");
        }

        if (empties.TryAlone(start is not null, out var alone)) return alone;
        if (start is not { } first || end is not { } last)
            return empties.AcceptsEmpty ? default : throw FilterJson.Malformed("A time window object needs \"timeOfDay\".");
        return TimeWindow.FromEnds(first, last, empties.AcceptsEmpty);
    }

    private static TimeOnly ReadTime(ref Utf8JsonReader reader)
    {
        if (!reader.Read() || reader.TokenType != JsonTokenType.String || !TimeWindow.TryParseTime(reader.GetString(), out var time))
            throw FilterJson.Malformed("\"timeOfDay\" takes [start, end], each a time such as \"22:00\".");
        return time;
    }

    public override void Write(Utf8JsonWriter writer, TimeWindow value, JsonSerializerOptions options)
    {
        if (!value.HasWindow)
        {
            FilterJson.WriteEmpties(writer, value.IsUnrestricted, value.AllowsNothing, value.AcceptsEmpty);
            return;
        }
        Span<char> buffer = stackalloc char[16];
        writer.WriteStartObject();
        writer.WritePropertyName(FilterJsonNames.TimeOfDay);
        writer.WriteStartArray();
        TimeWindow.TryFormatTime(value.Start, buffer, out var written);
        writer.WriteStringValue(buffer[..written]);
        TimeWindow.TryFormatTime(value.End, buffer, out written);
        writer.WriteStringValue(buffer[..written]);
        writer.WriteEndArray();
        if (value.AcceptsEmpty) writer.WriteBoolean(FilterJsonNames.Empty, true);
        writer.WriteEndObject();
    }
}
