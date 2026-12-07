using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex.Filters;

/// <summary>
/// JSON of <see cref="TextMatch"/> (filters ⚑FL47, 05 §4): <see langword="null"/> or <c>""</c> (no filter), <c>"silva"</c>
/// (contains, folded), <c>{ "contains" | "startsWith" | "endsWith" | "equals" | "words": "…", "fold": "ignoreCase" | "exact" }</c>
/// (<c>"fold"</c> left out for folded), <c>{ "not": { … } }</c> (negated, empty fields still rejected), plus
/// <c>"empty": true</c> beside them (empty fields pass too), <c>{ "empty": "only" }</c>, <c>{ "empty": false }</c> (not empty)
/// and <c>{ "nothing": true }</c>.
/// </summary>
/// <remarks>
/// Refused JSON throws <see cref="FilterJsonException"/> (⚑FL85): <see cref="FilterProblem.TextTooLong"/> above
/// <see cref="TextMatch.MaxLength"/>, <see cref="FilterProblem.Malformed"/> otherwise.
/// </remarks>
public sealed class TextMatchJsonConverter : JsonConverter<TextMatch>
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override TextMatch Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return default;
            case JsonTokenType.String:
                return Checked(TextMatch.Contains(reader.GetString()));
            case JsonTokenType.StartObject:
                break;
            default:
                throw FilterJson.Malformed("A text filter is null, a string or an object.");
        }

        TextMatch? test = null;
        var empties = new JsonEmpties();
        TextFold? fold = null;
        TextMatchMode mode = default;
        string? text = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a text filter key.");
            var key = reader.GetString()!;
            reader.Read();
            if (empties.TryRead(key, ref reader)) continue;
            switch (key)
            {
                case "not":
                    if (test is not null || text is not null) throw FilterJson.Malformed("A text filter has one test or one \"not\".");
                    if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("\"not\" takes an object with one test.");
                    test = ReadNot(ref reader);
                    break;
                case "fold":
                    fold = ReadFold(ref reader);
                    break;
                default:
                    if (!TryMode(key, out var keyMode)) throw FilterJson.Malformed($"\"{key}\" is not a text filter key.");
                    if (test is not null || text is not null) throw FilterJson.Malformed("A text filter has one test or one \"not\".");
                    mode = keyMode;
                    text = ReadText(ref reader, key);
                    break;
            }
        }

        if (empties.TryAlone(test is not null || text is not null || fold is not null, out var alone)) return alone;
        if (text is not null) test = Build(mode, text, fold ?? TextFold.Folded);
        else if (fold is not null) throw FilterJson.Malformed("\"fold\" goes beside a test.");
        if (test is not { } found) return empties.AcceptsEmpty ? default : throw FilterJson.Malformed("A text filter object needs a test or \"not\".");
        return empties.AcceptsEmpty ? found.OrEmpty() : found;
    }

    // { "contains": "x", "fold": "exact" } inside "not".
    private static TextMatch ReadNot(ref Utf8JsonReader reader)
    {
        TextFold fold = TextFold.Folded;
        TextMatchMode mode = default;
        string? text = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a text filter key.");
            var key = reader.GetString()!;
            reader.Read();
            if (key == "fold") fold = ReadFold(ref reader);
            else if (TryMode(key, out var keyMode) && text is null)
            {
                mode = keyMode;
                text = ReadText(ref reader, key);
            }
            else throw FilterJson.Malformed($"\"not\" holds one test and \"fold\", not \"{key}\".");
        }
        if (text is null) throw FilterJson.Malformed("\"not\" needs a test.");
        return Build(mode, text, fold).WithNegation();
    }

    private static TextMatch Build(TextMatchMode mode, string text, TextFold fold)
    {
        var built = Checked(TextMatch.Create(mode, text, fold));
        return built.IsUnrestricted ? throw FilterJson.Malformed($"A text filter's \"{mode}\" needs a text that is not empty.") : built;
    }

    private static TextMatch Checked(TextMatch value) => value.Check() == FilterProblem.TextTooLong
        ? throw FilterJson.Refused(FilterProblem.TextTooLong, $"A text filter has at most {TextMatch.MaxLength} characters.")
        : value;

    private static string ReadText(ref Utf8JsonReader reader, string key) => reader.TokenType == JsonTokenType.String
        ? reader.GetString()!
        : throw FilterJson.Malformed($"\"{key}\" takes a string.");

    private static TextFold ReadFold(ref Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            if (reader.ValueTextEquals("folded"u8)) return TextFold.Folded;
            if (reader.ValueTextEquals("ignoreCase"u8)) return TextFold.IgnoreCase;
            if (reader.ValueTextEquals("exact"u8)) return TextFold.Exact;
        }
        throw FilterJson.Malformed("\"fold\" is \"folded\", \"ignoreCase\" or \"exact\".");
    }

    private static bool TryMode(string key, out TextMatchMode mode)
    {
        (var found, mode) = key switch
        {
            "contains" => (true, TextMatchMode.Contains),
            "startsWith" => (true, TextMatchMode.StartsWith),
            "endsWith" => (true, TextMatchMode.EndsWith),
            "equals" => (true, TextMatchMode.Equals),
            "words" => (true, TextMatchMode.Words),
            _ => (false, default),
        };
        return found;
    }

    public override void Write(Utf8JsonWriter writer, TextMatch value, JsonSerializerOptions options)
    {
        if (value.IsUnrestricted)
        {
            writer.WriteNullValue();
            return;
        }
        if (value.Text.Length == 0)
        {
            FilterJson.WriteEmpties(writer, isUnrestricted: false, value.AllowsNothing, value.AcceptsEmpty);
            return;
        }
        if (value is { IsNegated: false, Mode: TextMatchMode.Contains, Fold: TextFold.Folded, AcceptsEmpty: false })
        {
            writer.WriteStringValue(value.Text);
            return;
        }
        writer.WriteStartObject();
        if (value.IsNegated)
        {
            writer.WritePropertyName("not");
            writer.WriteStartObject();
            WriteTest(writer, value);
            writer.WriteEndObject();
        }
        else WriteTest(writer, value);
        if (value.AcceptsEmpty) writer.WriteBoolean("empty", true);
        writer.WriteEndObject();
    }

    private static void WriteTest(Utf8JsonWriter writer, TextMatch value)
    {
        writer.WriteString(value.Mode switch
        {
            TextMatchMode.StartsWith => "startsWith",
            TextMatchMode.EndsWith => "endsWith",
            TextMatchMode.Equals => "equals",
            TextMatchMode.Words => "words",
            _ => "contains",
        }, value.Text);
        if (value.Fold != TextFold.Folded) writer.WriteString("fold", value.Fold == TextFold.Exact ? "exact" : "ignoreCase");
    }
}
