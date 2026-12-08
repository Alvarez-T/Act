using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex.Filters;

// Every PeriodUnit is named in these switches; Period refuses any other value.
#pragma warning disable CS8524

/// <summary>
/// JSON of <see cref="Period"/> (⚑FL28, ⚑FL111, 05 §4), mirroring its text: <see langword="null"/> (no filter),
/// <c>"today"</c>, <c>"yesterday"</c>, <c>"tomorrow"</c>, <c>{ "this": "month" }</c>, <c>{ "last": "month" }</c>,
/// <c>{ "next": "week" }</c>, <c>{ "toDate": "month" }</c>, <c>{ "last": { "days": 30 } }</c>,
/// <c>{ "next": { "days": 15 } }</c>, <c>{ "previous": { "months": 3 } }</c>, <c>{ "toDate": { "months": 3 } }</c> (the last
/// three months to date), with <c>"shift"</c> (units), <c>"shiftYears"</c> and <c>"empty": true</c> beside them. Refused JSON
/// throws <see cref="FilterJsonException"/> (⚑FL85).
/// </summary>
public sealed class PeriodJsonConverter : JsonConverter<Period>
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override Period Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return default;
            case JsonTokenType.String:
                var offset = reader.ValueTextEquals(FilterJsonNames.Today.EncodedUtf8Bytes) ? 0
                    : reader.ValueTextEquals(FilterJsonNames.Yesterday.EncodedUtf8Bytes) ? -1
                    : reader.ValueTextEquals(FilterJsonNames.Tomorrow.EncodedUtf8Bytes) ? 1
                    : throw FilterJson.Malformed("A period word is \"today\", \"yesterday\" or \"tomorrow\".");
                return Period.Create(PeriodUnit.Day, offset, 1);
            case JsonTokenType.StartObject:
                break;
            default:
                throw FilterJson.Malformed("A period is null, a word or an object.");
        }

        string? kind = null;
        PeriodUnit unit = default;
        long count = 0;
        long shift = 0, years = 0;
        bool hasShift = false, hasYears = false, acceptsEmpty = false, hasEmpty = false;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a period key.");
            var key = reader.GetString()!;
            reader.Read();
            switch (key)
            {
                case FilterJsonNames.Keys.This or FilterJsonNames.Keys.Last or FilterJsonNames.Keys.Next
                    or FilterJsonNames.Keys.Previous or FilterJsonNames.Keys.ToDate:
                    if (kind is not null) throw FilterJson.Malformed($"A period has one of \"this\", \"last\", \"next\", \"previous\", \"toDate\"; \"{kind}\" and \"{key}\" were read.");
                    kind = key;
                    count = ReadUnit(ref reader, out unit);
                    break;
                case FilterJsonNames.Keys.Shift:
                    if (hasShift) throw FilterJson.Malformed("A period has one \"shift\".");
                    shift = ReadInteger(ref reader, key);
                    hasShift = true;
                    break;
                case FilterJsonNames.Keys.ShiftYears:
                    if (hasYears) throw FilterJson.Malformed("A period has one \"shiftYears\".");
                    years = ReadInteger(ref reader, key);
                    hasYears = true;
                    break;
                case FilterJsonNames.Keys.Empty:
                    if (hasEmpty || reader.TokenType is not (JsonTokenType.True or JsonTokenType.False))
                        throw FilterJson.Malformed("\"empty\" beside a period is true or false.");
                    acceptsEmpty = reader.TokenType == JsonTokenType.True;
                    hasEmpty = true;
                    break;
                default:
                    throw FilterJson.Malformed($"\"{key}\" is not a period key.");
            }
        }
        if (kind is null) throw FilterJson.Malformed("A period object needs \"this\", \"last\", \"next\", \"previous\" or \"toDate\".");

        // count 0: one unit named by a string; otherwise { "<units>": n }.
        long offset0, length;
        var toDate = kind == FilterJsonNames.Keys.ToDate;
        if (count == 0)
        {
            length = 1;
            offset0 = kind switch
            {
                FilterJsonNames.Keys.Last or FilterJsonNames.Keys.Previous => -1,
                FilterJsonNames.Keys.Next => 1,
                _ => 0,
            };
        }
        else
        {
            length = count;
            offset0 = kind switch
            {
                FilterJsonNames.Keys.Last or FilterJsonNames.Keys.ToDate => 1 - count,
                FilterJsonNames.Keys.Next => 0,
                FilterJsonNames.Keys.Previous => -count,
                _ => throw FilterJson.Malformed("\"this\" takes a unit name, not a count."),
            };
        }
        var problem = Period.Make(unit, offset0 + shift, length, toDate, years, acceptsEmpty, out var period);
        return problem == FilterProblem.None
            ? period
            : throw FilterJson.Refused(problem, $"The period reaches beyond {Period.MaxYears} years of {unit}, or its count is below 1.");
    }

    // A unit name ("month", returns 0) or { "months": n } (returns n, at least 1).
    private static long ReadUnit(ref Utf8JsonReader reader, out PeriodUnit unit)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            if (!TryUnit(reader.GetString(), plural: false, out unit)) throw FilterJson.Malformed($"\"{reader.GetString()}\" is not a period unit.");
            return 0;
        }
        if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("A period unit is a name or { \"<units>\": count }.");
        reader.Read();
        if (reader.TokenType != JsonTokenType.PropertyName || !TryUnit(reader.GetString(), plural: true, out unit))
            throw FilterJson.Malformed("A period count is { \"days\" | \"weeks\" | \"months\" | \"quarters\" | \"years\" | \"fiscalYears\" | \"businessDays\": count }.");
        reader.Read();
        var count = ReadInteger(ref reader, "count");
        if (count < 1) throw FilterJson.Malformed("A period count is 1 or more.");
        reader.Read();
        if (reader.TokenType != JsonTokenType.EndObject) throw FilterJson.Malformed("A period count has one unit.");
        return count;
    }

    private static long ReadInteger(ref Utf8JsonReader reader, string what)
        => reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var value)
            ? value
            : throw FilterJson.Malformed($"\"{what}\" is a whole number.");

    private static bool TryUnit(string? name, bool plural, out PeriodUnit unit)
    {
        for (unit = PeriodUnit.Day; unit <= PeriodUnit.BusinessDay; unit++)
            if (name == Name(unit, plural).Value) return true;
        return false;
    }

    private static JsonEncodedText Name(PeriodUnit unit, bool plural) => unit switch
    {
        PeriodUnit.Day => plural ? FilterJsonNames.Days : FilterJsonNames.Day,
        PeriodUnit.Week => plural ? FilterJsonNames.Weeks : FilterJsonNames.Week,
        PeriodUnit.Month => plural ? FilterJsonNames.Months : FilterJsonNames.Month,
        PeriodUnit.Quarter => plural ? FilterJsonNames.Quarters : FilterJsonNames.Quarter,
        PeriodUnit.Year => plural ? FilterJsonNames.Years : FilterJsonNames.Year,
        PeriodUnit.FiscalYear => plural ? FilterJsonNames.FiscalYears : FilterJsonNames.FiscalYear,
        PeriodUnit.BusinessDay => plural ? FilterJsonNames.BusinessDays : FilterJsonNames.BusinessDay,
    };

    public override void Write(Utf8JsonWriter writer, Period value, JsonSerializerOptions options)
    {
        if (value.IsUnrestricted)
        {
            writer.WriteNullValue();
            return;
        }
        int offset = value.Offset, length = value.Length;
        if (value.Unit == PeriodUnit.Day && length == 1 && offset is -1 or 0 or 1 && value.YearOffset == 0 && !value.AcceptsEmpty)
        {
            writer.WriteStringValue(offset switch { -1 => FilterJsonNames.Yesterday, 1 => FilterJsonNames.Tomorrow, _ => FilterJsonNames.Today });
            return;
        }

        // The same named forms as the text: one unit by name, several by count; "shift" is what the name leaves over.
        writer.WriteStartObject();
        long shift;
        if (length == 1)
        {
            JsonEncodedText key;
            if (value.IsToDate) (key, shift) = (FilterJsonNames.ToDate, offset);
            else (key, shift) = offset switch
            {
                -1 => (FilterJsonNames.Last, 0L),
                1 => (FilterJsonNames.Next, 0L),
                _ => (FilterJsonNames.This, (long)offset),
            };
            writer.WriteString(key, Name(value.Unit, plural: false));
        }
        else
        {
            var previous = !value.IsToDate && offset == -length;
            var next = !value.IsToDate && offset == 0;
            var key = value.IsToDate ? FilterJsonNames.ToDate
                : previous ? FilterJsonNames.Previous
                : next ? FilterJsonNames.Next
                : FilterJsonNames.Last;
            shift = previous || next ? 0 : offset + length - 1L;
            writer.WritePropertyName(key);
            writer.WriteStartObject();
            writer.WriteNumber(Name(value.Unit, plural: true), length);
            writer.WriteEndObject();
        }
        if (shift != 0) writer.WriteNumber(FilterJsonNames.Shift, shift);
        if (value.YearOffset != 0) writer.WriteNumber(FilterJsonNames.ShiftYears, value.YearOffset);
        if (value.AcceptsEmpty) writer.WriteBoolean(FilterJsonNames.Empty, true);
        writer.WriteEndObject();
    }
}
