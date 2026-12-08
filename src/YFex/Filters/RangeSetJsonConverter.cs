using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex.Filters;

/// <summary>
/// JSON of <see cref="RangeSet{T}"/> (filters 05 §4): <see langword="null"/> (no filter), <c>{ "anyOf": [band, …] }</c>,
/// <c>{ "not": band }</c> or <c>{ "not": { "anyOf": [band, …] } }</c> (outside), with <c>"empty": true</c> beside it, and
/// the empties shortcuts of every filter (⚑FL89). Each band is <see cref="ValueRange{T}"/>'s JSON without empties; the
/// reader also takes any <see cref="ValueRange{T}"/> JSON as a set of one band. <c>{ "anyOf": [] }</c> allows no value.
/// </summary>
/// <remarks>
/// Refused JSON throws <see cref="FilterJsonException"/> with its <see cref="FilterProblem"/> (⚑FL85): a band's own
/// problem, <see cref="FilterProblem.IncomparableEnds"/> for bands in two partitions (⚑FL106) or
/// <see cref="FilterProblem.TooManyValues"/> above <see cref="RangeSet.MaxBands"/> bands.
/// </remarks>
public sealed class RangeSetJsonConverter<T> : JsonConverter<RangeSet<T>>
    where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
{
    private static readonly ValueRangeJsonConverter<T> s_band = new();

    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override RangeSet<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        if (!HasSetKey(reader)) return RangeSet<T>.FromRange(s_band.Read(ref reader, typeof(ValueRange<T>), options));

        RangeSet<T>? set = null;
        var empties = new JsonEmpties();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a key of a set of ranges.");
            var key = reader.GetString()!;
            reader.Read();
            if (empties.TryRead(key, ref reader)) continue;
            if (set is not null) throw FilterJson.Malformed("A set of ranges has one \"anyOf\" or \"not\".");
            set = key switch
            {
                FilterJsonNames.Keys.AnyOf => ReadAnyOf(ref reader, options),
                FilterJsonNames.Keys.Not => !ReadInner(ref reader, options),
                _ => throw FilterJson.Malformed($"\"{key}\" is not a key of a set of ranges."),
            };
        }

        if (empties.TryAlone(set is not null, out var alone)) return alone;
        if (set is not { } read) throw FilterJson.Malformed("A set of ranges needs \"anyOf\" or \"not\".");
        return read.WithEmpties(rejectsEmpty: !empties.AcceptsEmpty);
    }

    // The value of "not": one band, or an object holding only "anyOf".
    private static RangeSet<T> ReadInner(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        if (!HasSetKey(reader)) return Built([ReadBand(ref reader, options)]);
        RangeSet<T>? set = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected \"anyOf\".");
            var key = reader.GetString()!;
            reader.Read();
            if (key != FilterJsonNames.Keys.AnyOf || set is not null)
                throw FilterJson.Malformed("Inside \"not\", an object holds one \"anyOf\"; \"empty\" goes beside \"not\".");
            set = ReadAnyOf(ref reader, options);
        }
        return set ?? throw FilterJson.Malformed("Inside \"not\", an object holds one \"anyOf\".");
    }

    private static RangeSet<T> ReadAnyOf(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray) throw FilterJson.Malformed("\"anyOf\" takes an array of ranges.");
        var bands = new List<ValueRange<T>>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (bands.Count == RangeSet.MaxBands)
                throw FilterJson.Refused(FilterProblem.TooManyValues, $"A set of ranges has at most {RangeSet.MaxBands} bands.");
            bands.Add(ReadBand(ref reader, options));
        }
        return Built(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(bands));
    }

    private static ValueRange<T> ReadBand(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        var band = s_band.Read(ref reader, typeof(ValueRange<T>), options);
        if (band.AcceptsEmpty || (!band.HasLow && !band.HasHigh))
            throw FilterJson.Malformed("A band is a range with an end; \"empty\" goes beside \"anyOf\" or \"not\".");
        return band;
    }

    private static RangeSet<T> Built(ReadOnlySpan<ValueRange<T>> bands)
    {
        var problem = RangeSet<T>.FromRanges(bands, out var set);
        return problem == FilterProblem.None ? set : throw FilterJson.Refused(problem, $"Invalid set of ranges of {typeof(T).Name}: {problem}.");
    }

    // Whether the object at the reader holds "anyOf" or "not" (read on a copy; a converter gets the whole value buffered).
    private static bool HasSetKey(Utf8JsonReader probe)
    {
        if (probe.TokenType != JsonTokenType.StartObject) return false;
        while (probe.Read() && probe.TokenType == JsonTokenType.PropertyName)
        {
            if (probe.ValueTextEquals(FilterJsonNames.AnyOf.EncodedUtf8Bytes) || probe.ValueTextEquals(FilterJsonNames.Not.EncodedUtf8Bytes))
                return true;
            probe.Read();
            probe.Skip();
        }
        return false;
    }

    public override void Write(Utf8JsonWriter writer, RangeSet<T> value, JsonSerializerOptions options)
    {
        var bands = value.BandArray;
        if (bands is null || bands.Length == 0)
        {
            FilterJson.WriteEmpties(writer, value.IsUnrestricted, value.AllowsNothing, value.AcceptsEmpty);
            return;
        }
        writer.WriteStartObject();
        if (RangeSet<T>.IsComplementForm(bands))
        {
            var gaps = RangeSet<T>.Gaps(bands);
            writer.WritePropertyName(FilterJsonNames.Not);
            if (gaps.Length == 1) s_band.Write(writer, gaps[0], options);
            else
            {
                writer.WriteStartObject();
                WriteAnyOf(writer, gaps, options);
                writer.WriteEndObject();
            }
        }
        else WriteAnyOf(writer, bands, options);
        if (value.AcceptsEmpty) writer.WriteBoolean(FilterJsonNames.Empty, true);
        writer.WriteEndObject();
    }

    private static void WriteAnyOf(Utf8JsonWriter writer, ValueRange<T>[] bands, JsonSerializerOptions options)
    {
        writer.WritePropertyName(FilterJsonNames.AnyOf);
        writer.WriteStartArray();
        foreach (var band in bands) s_band.Write(writer, band, options);
        writer.WriteEndArray();
    }
}
