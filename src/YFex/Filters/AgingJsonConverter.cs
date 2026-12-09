using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex.Filters;

/// <summary>
/// JSON of <see cref="Aging"/> (⚑FL29, ⚑FL114, 05 §4), mirroring its text: <see langword="null"/> (no filter),
/// <c>{ "olderThan": { "days": 90 } }</c>, <c>{ "aging": { "edges": [0, 30, 60, 90] } }</c> (every band),
/// <c>{ "aging": { "edges": [0, 30, 60, 90], "bands": [2, 3] } }</c>, <c>"direction": "future"</c> inside it (past is never
/// written) and <c>"empty": true</c> beside it. Refused JSON throws <see cref="FilterJsonException"/> (⚑FL85).
/// </summary>
public sealed class AgingJsonConverter : JsonConverter<Aging>
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override Aging Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("An aging is null or an object.");

        Span<int> edges = stackalloc int[Aging.MaxEdges + 1];
        Span<int> bands = stackalloc int[Aging.MaxEdges + 1];
        int edgeCount = 0, bandCount = 0;
        var direction = AgingDirection.Past;
        string? kind = null;
        bool acceptsEmpty = false, hasEmpty = false;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected an aging key.");
            var key = reader.GetString()!;
            reader.Read();
            switch (key)
            {
                case FilterJsonNames.Keys.OlderThan or FilterJsonNames.Keys.Aging:
                    if (kind is not null) throw FilterJson.Malformed($"An aging has one of \"olderThan\", \"aging\"; \"{kind}\" and \"{key}\" were read.");
                    kind = key;
                    if (key == FilterJsonNames.Keys.OlderThan)
                    {
                        edges[edgeCount++] = ReadDays(ref reader);
                        bands[bandCount++] = 1;
                    }
                    else ReadBands(ref reader, edges, bands, out edgeCount, out bandCount, out direction);
                    break;
                case FilterJsonNames.Keys.Empty:
                    if (hasEmpty || reader.TokenType is not (JsonTokenType.True or JsonTokenType.False))
                        throw FilterJson.Malformed("\"empty\" beside an aging is true or false.");
                    acceptsEmpty = reader.TokenType == JsonTokenType.True;
                    hasEmpty = true;
                    break;
                default:
                    throw FilterJson.Malformed($"\"{key}\" is not an aging key.");
            }
        }
        if (kind is null) throw FilterJson.Malformed("An aging object needs \"olderThan\" or \"aging\".");
        var problem = Aging.Make(direction, edges[..edgeCount], bands[..bandCount], acceptsEmpty, out var aging);
        return problem == FilterProblem.None
            ? aging
            : throw FilterJson.Refused(problem,
                $"Aging edges are 1 to {Aging.MaxEdges} whole days from 0 to {Aging.MaxDays}, strictly increasing; band indexes are 0 to the edge count.");
    }

    // { "days": n }
    private static int ReadDays(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("\"olderThan\" is { \"days\": count }.");
        reader.Read();
        if (reader.TokenType != JsonTokenType.PropertyName || !reader.ValueTextEquals(FilterJsonNames.Days.EncodedUtf8Bytes))
            throw FilterJson.Malformed("\"olderThan\" is { \"days\": count }.");
        reader.Read();
        var days = ReadInteger(ref reader, FilterJsonNames.Keys.Days);
        reader.Read();
        if (reader.TokenType != JsonTokenType.EndObject) throw FilterJson.Malformed("\"olderThan\" has one key, \"days\".");
        return days;
    }

    // { "edges": [...], "bands": [...], "direction": "past" | "future" }; "edges" required.
    private static void ReadBands(ref Utf8JsonReader reader, scoped Span<int> edges, scoped Span<int> bands, out int edgeCount,
        out int bandCount, out AgingDirection direction)
    {
        if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("\"aging\" is { \"edges\": [ … ], \"bands\": [ … ] }.");
        edgeCount = bandCount = 0;
        direction = AgingDirection.Past;
        bool hasEdges = false, hasBands = false, hasDirection = false;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var key = reader.GetString();
            reader.Read();
            switch (key)
            {
                case FilterJsonNames.Keys.Edges when !hasEdges:
                    edgeCount = ReadList(ref reader, edges, key, FilterProblem.TooManyValues);
                    hasEdges = true;
                    break;
                case FilterJsonNames.Keys.Bands when !hasBands:
                    bandCount = ReadList(ref reader, bands, key, FilterProblem.Malformed);
                    hasBands = true;
                    break;
                case FilterJsonNames.Keys.Direction when !hasDirection:
                    direction = reader.TokenType != JsonTokenType.String ? throw FilterJson.Malformed("\"direction\" is \"past\" or \"future\".")
                        : reader.ValueTextEquals(FilterJsonNames.Past.EncodedUtf8Bytes) ? AgingDirection.Past
                        : reader.ValueTextEquals(FilterJsonNames.Future.EncodedUtf8Bytes) ? AgingDirection.Future
                        : throw FilterJson.Malformed("\"direction\" is \"past\" or \"future\".");
                    hasDirection = true;
                    break;
                default:
                    throw FilterJson.Malformed($"\"{key}\" is not a key of \"aging\", or it is repeated.");
            }
        }
        if (!hasEdges) throw FilterJson.Malformed("\"aging\" needs \"edges\".");
    }

    // A non-empty array of whole numbers that fits values; tooMany when it does not.
    private static int ReadList(ref Utf8JsonReader reader, scoped Span<int> values, string what, FilterProblem tooMany)
    {
        if (reader.TokenType != JsonTokenType.StartArray) throw FilterJson.Malformed($"\"{what}\" is an array of whole numbers.");
        var count = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (count == values.Length) throw FilterJson.Refused(tooMany, $"\"{what}\" has too many values.");
            values[count++] = ReadInteger(ref reader, what);
        }
        return count > 0 ? count : throw FilterJson.Malformed($"\"{what}\" has at least one value.");
    }

    private static int ReadInteger(ref Utf8JsonReader reader, string what)
        => reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var value)
            ? value
            : throw FilterJson.Malformed($"\"{what}\" holds whole numbers.");

    public override void Write(Utf8JsonWriter writer, Aging value, JsonSerializerOptions options)
    {
        if (value.IsUnrestricted)
        {
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        var edges = value.Edges;
        if (value.IsOlderThan)
        {
            writer.WritePropertyName(FilterJsonNames.OlderThan);
            writer.WriteStartObject();
            writer.WriteNumber(FilterJsonNames.Days, edges[0]);
            writer.WriteEndObject();
        }
        else
        {
            writer.WritePropertyName(FilterJsonNames.Aging);
            writer.WriteStartObject();
            writer.WriteStartArray(FilterJsonNames.Edges);
            foreach (var edge in edges) writer.WriteNumberValue(edge);
            writer.WriteEndArray();
            if (!value.HasEveryBand)
            {
                writer.WriteStartArray(FilterJsonNames.Bands);
                for (var band = 0; band < value.BandCount; band++)
                    if (value.IsSelected(band)) writer.WriteNumberValue(band);
                writer.WriteEndArray();
            }
            if (value.Direction == AgingDirection.Future) writer.WriteString(FilterJsonNames.Direction, FilterJsonNames.Future);
            writer.WriteEndObject();
        }
        if (value.AcceptsEmpty) writer.WriteBoolean(FilterJsonNames.Empty, true);
        writer.WriteEndObject();
    }
}
