using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace YFex.Filters;

// What the four filter converters share (filters ⚑FL85, ⚑FL89, 05 §4): the problem they throw and the keys of the empties
// bit. The names are FilterJsonNames', written as spelled whatever the options' encoder says; readers accept them escaped.
internal static class FilterJson
{
    internal static FilterJsonException Malformed(string message, Exception? inner = null) => new(FilterProblem.Malformed, message, inner);

    internal static FilterJsonException Refused(FilterProblem problem, string message) => new(problem, message);

    /// <summary>
    /// One value of <typeparamref name="T"/> read by <typeparamref name="T"/>'s own converter. Whatever that converter throws
    /// (<see cref="JsonException"/>, a <see cref="FormatException"/> from a parse, the reader's
    /// <see cref="InvalidOperationException"/> for a token of the wrong kind) becomes <see cref="FilterProblem.Malformed"/>.
    /// </summary>
    internal static T ReadValue<T>(ref Utf8JsonReader reader, JsonTypeInfo<T> info, string what)
    {
        T? value;
        try
        {
            value = JsonSerializer.Deserialize(ref reader, info);
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException or OverflowException or ArgumentException)
        {
            throw Malformed($"{what} is not a {typeof(T).Name}: {e.Message}", e);
        }
        return value ?? throw Malformed($"{what} cannot be null.");
    }

    /// <summary>
    /// A filter with no test: <see langword="null"/> (no filter), <c>{ "empty": "only" }</c>, <c>{ "empty": false }</c> or
    /// <c>{ "nothing": true }</c>, the same in every filter type (⚑FL89).
    /// </summary>
    internal static void WriteEmpties(Utf8JsonWriter writer, bool isUnrestricted, bool allowsNothing, bool acceptsEmpty)
    {
        if (isUnrestricted)
        {
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        if (allowsNothing) writer.WriteBoolean(FilterJsonNames.Nothing, true);
        else if (acceptsEmpty) writer.WriteString(FilterJsonNames.Empty, FilterJsonNames.Only);
        else writer.WriteBoolean(FilterJsonNames.Empty, false);
        writer.WriteEndObject();
    }
}

/// <summary>
/// The <c>"empty"</c> and <c>"nothing"</c> keys of a filter object: beside a test, <c>"empty": true</c> lets empty fields
/// pass too; alone, <c>{ "empty": "only" }</c>, <c>{ "empty": false }</c> and <c>{ "nothing": true }</c> are the
/// <see cref="EmptyMatch"/> shortcuts.
/// </summary>
internal struct JsonEmpties
{
    private bool _acceptsEmpty;
    private bool _emptyOnly;
    private bool _notEmpty;
    private bool _nothing;

    /// <summary><c>"empty": true</c> was read.</summary>
    public readonly bool AcceptsEmpty => _acceptsEmpty;

    /// <summary>Reads <paramref name="key"/>'s value when it is <c>"empty"</c> or <c>"nothing"</c>; false for any other key.</summary>
    public bool TryRead(string key, ref Utf8JsonReader reader)
    {
        switch (key)
        {
            case FilterJsonNames.Keys.Empty:
                switch (reader.TokenType)
                {
                    case JsonTokenType.True: _acceptsEmpty = true; break;
                    case JsonTokenType.False: _notEmpty = true; break;
                    case JsonTokenType.String when reader.ValueTextEquals(FilterJsonNames.Only.EncodedUtf8Bytes): _emptyOnly = true; break;
                    default: throw FilterJson.Malformed("\"empty\" is true, false or \"only\".");
                }
                return true;
            case FilterJsonNames.Keys.Nothing:
                if (reader.TokenType != JsonTokenType.True) throw FilterJson.Malformed("\"nothing\" is true.");
                _nothing = true;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// The shortcut the keys stand for alone; false when they only qualify a test (or there are none).
    /// </summary>
    /// <exception cref="FilterJsonException">A shortcut beside a test or another shortcut.</exception>
    public readonly bool TryAlone(bool hasTest, out EmptyMatch alone)
    {
        alone = default;
        if (!_nothing && !_emptyOnly && !_notEmpty) return false;
        if (hasTest || (_nothing ? _emptyOnly || _notEmpty || _acceptsEmpty : _emptyOnly && _notEmpty))
            throw FilterJson.Malformed("\"nothing\" and \"empty\": \"only\" / false stand alone.");
        alone = _nothing ? EmptyMatch.Nothing : _emptyOnly ? EmptyMatch.Empty : EmptyMatch.NotEmpty;
        return true;
    }
}
