using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Filters;

/// <summary>
/// Days of the week, as a filter and as a calendar's work week (filters ⚑FL30, 03 §4; time T-P6): a 7-bit set plus the
/// empties bit every filter type has. <see langword="default"/> is no filter. Applied to an instant field, the day is read
/// in the calendar's zone (FL-P2 step 6).
/// </summary>
/// <remarks>
/// Text (02 §2 style): <c>""</c> no filter, <c>sat,sun</c>, <c>mon,fri|empty</c> (empty fields too), <c>empty</c>,
/// <c>!empty</c>, <c>nothing</c>; days are written Monday first. JSON: <see langword="null"/>,
/// <c>{ "weekdays": ["sat", "sun"] }</c> with <c>"empty": true</c> beside it, and the empties shortcuts of every filter.
/// </remarks>
/// <example><code>
/// new SalesSearch(At: WeekdaySet.Weekend);
/// new ShiftSearch(Start: [DayOfWeek.Monday, DayOfWeek.Friday]);    // collection expression
/// var open = calendar.WorkWeek &amp; !WeekdaySet.Of(DayOfWeek.Friday);
/// </code></example>
[JsonConverter(typeof(WeekdaySetJsonConverter))]
[UnionCaseJson(Keys = [FilterJsonNames.Keys.Weekdays], SharedKeys = [FilterJsonNames.Keys.Empty, FilterJsonNames.Keys.Nothing])]
[CollectionBuilder(typeof(WeekdaySet), nameof(Create))]
public readonly struct WeekdaySet : IFilter<WeekdaySet, DayOfWeek>, ILogValue<WeekdaySet>
{
    // What is rejected, so that default (0) rejects nothing: bit (int)day for each day, bit 7 for empty fields.
    private const byte AllDays = 0x7F;
    private const byte RejectsEmpty = 0x80;

    private const string EmptySuffix = "|empty";
    private const string EmptyText = "empty";
    private const string NotEmptyText = "!empty";
    private const string NothingText = "nothing";

    // Monday first, as people read a week; DayOfWeek numbers Sunday 0.
    private static readonly DayOfWeek[] s_order =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday,
        DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    private readonly byte _rejects;

    private WeekdaySet(byte rejects) => _rejects = rejects;

    private WeekdaySet(byte allowedDays, bool acceptsEmpty)
        => _rejects = (byte)((~allowedDays & AllDays) | (acceptsEmpty ? 0 : RejectsEmpty));

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static WeekdaySet Unrestricted => default;

    /// <summary>No day and no empty field passes.</summary>
    public static WeekdaySet Nothing => new(AllDays | RejectsEmpty);

    /// <summary>Saturday and Sunday.</summary>
    public static WeekdaySet Weekend => Of(DayOfWeek.Saturday, DayOfWeek.Sunday);

    /// <summary>Monday to Friday: the default work week of a calendar.</summary>
    public static WeekdaySet MondayToFriday => Of(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday);

    /// <summary>Exactly <paramref name="days"/>; empty fields do not pass. No day allows nothing.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value is not a day of the week.</exception>
    public static WeekdaySet Of(params ReadOnlySpan<DayOfWeek> days) => new(Bits(days), acceptsEmpty: false);

    /// <summary>
    /// The collection-expression builder: <c>[DayOfWeek.Monday, DayOfWeek.Friday]</c> is <see cref="Of"/>, and <c>[]</c> is
    /// no filter, as for <see cref="ValueSet{T}"/>.
    /// </summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static WeekdaySet Create(ReadOnlySpan<DayOfWeek> days) => days.IsEmpty ? default : Of(days);

    /// <summary>No filter: every day and every empty field passes.</summary>
    public bool IsUnrestricted => _rejects == 0;

    /// <summary>No day and no empty field passes.</summary>
    public bool AllowsNothing => _rejects == (AllDays | RejectsEmpty);

    /// <summary>An empty field (a <see cref="Nullable{T}"/> day with no value) passes.</summary>
    public bool AcceptsEmpty => (_rejects & RejectsEmpty) == 0;

    /// <summary>No filter (<see cref="IValueObject"/>): a form shows it as an empty editor.</summary>
    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>How many days pass.</summary>
    public int Count => System.Numerics.BitOperations.PopCount((uint)(~_rejects & AllDays));

    /// <summary>Whether <paramref name="day"/> passes. Never boxes, allocates or throws.</summary>
    public bool Matches(in DayOfWeek day) => (uint)day <= 6 && (_rejects & (1 << (int)day)) == 0;

    /// <summary>Whether <paramref name="day"/> is one of the set's days.</summary>
    public bool Contains(DayOfWeek day) => Matches(day);

    /// <summary>Both must hold. Always one <see cref="WeekdaySet"/>.</summary>
    public static bool TryIntersect(in WeekdaySet a, in WeekdaySet b, out WeekdaySet result)
    {
        result = a & b;
        return true;
    }

    /// <summary>Every day and empty field <paramref name="other"/> lets pass, this lets pass too.</summary>
    public bool Covers(in WeekdaySet other) => (_rejects & ~other._rejects) == 0;

    /// <summary>Already canonical: one value per meaning.</summary>
    public WeekdaySet Canonical() => this;

    /// <summary>Appends the type and its meaning to a stable hash (05 §2.4).</summary>
    public void AppendTo(ref StableHash64 hash)
    {
        FilterHash.Begin(ref hash, FilterTypeTag.WeekdaySet);
        hash.Append(_rejects);
    }

    /// <summary>
    /// The untyped twin, as <see cref="ValueSet{T}"/> of <see cref="DayOfWeek"/> writes it: <see cref="FilterTerm.In"/> of the
    /// days, or <see cref="FilterTerm.All"/> / <see cref="FilterTerm.Nothing"/> with the empties bit.
    /// </summary>
    public FilterTerm ToTerm() => (byte)(~_rejects & AllDays) switch
    {
        0 => AcceptsEmpty ? FilterTerm.EmptyOnly : FilterTerm.None,
        AllDays => AcceptsEmpty ? FilterTerm.Unrestricted : FilterTerm.NotEmpty,
        _ => ToValueSet().ToTerm(),
    };

    /// <summary>Intersection: the days of both; an empty field passes only when it passes both.</summary>
    public static WeekdaySet operator &(WeekdaySet a, WeekdaySet b) => new((byte)(a._rejects | b._rejects));

    /// <summary>Union: the days of either; an empty field passes when it passes either.</summary>
    public static WeekdaySet operator |(WeekdaySet a, WeekdaySet b) => new((byte)(a._rejects & b._rejects));

    /// <summary>The complement: the other days, and the empties bit flips (as <see cref="ValueSet{T}"/>'s, ⚑FL83).</summary>
    public static WeekdaySet operator !(WeekdaySet a) => new((byte)~a._rejects);

    /// <summary>One day; empty fields do not pass.</summary>
    public static implicit operator WeekdaySet(DayOfWeek day) => Of(day);

    /// <summary><see cref="Filter.Empty"/>, <see cref="Filter.NotEmpty"/>: the target picks the type (01 §9).</summary>
    public static implicit operator WeekdaySet(EmptyMatch match)
        => new(match.AcceptsPresent ? AllDays : (byte)0, match.AcceptsEmpty);

    public static bool operator ==(WeekdaySet a, WeekdaySet b) => a._rejects == b._rejects;

    public static bool operator !=(WeekdaySet a, WeekdaySet b) => a._rejects != b._rejects;

    public bool Equals(WeekdaySet other) => _rejects == other._rejects;

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is WeekdaySet other && Equals(other);

    public override int GetHashCode() => _rejects;

    /// <summary>The days that pass, Monday first.</summary>
    public Enumerator GetEnumerator() => new(_rejects);

    /// <summary>Enumerates the days that pass, Monday first, without allocating.</summary>
    public struct Enumerator
    {
        private readonly byte _rejects;
        private int _index;

        internal Enumerator(byte rejects)
        {
            _rejects = rejects;
            _index = -1;
        }

        public readonly DayOfWeek Current => s_order[_index];

        public bool MoveNext()
        {
            while (++_index < s_order.Length)
                if ((_rejects & (1 << (int)s_order[_index])) == 0) return true;
            return false;
        }
    }

    // bit (int)day set for each day that passes
    internal static WeekdaySet FromDays(byte days, bool acceptsEmpty) => new(days, acceptsEmpty);

    internal ValueSet<DayOfWeek> ToValueSet()
    {
        var days = new DayOfWeek[Count];
        var count = 0;
        foreach (var day in this) days[count++] = day;
        return ValueSet<DayOfWeek>.Build(days, count, SetFlags.In | (AcceptsEmpty ? 0 : SetFlags.RejectsEmpty));
    }

    internal static WeekdaySet FromValueSet(in ValueSet<DayOfWeek> set)
    {
        byte listed = 0;
        foreach (var day in set) listed |= (byte)(1 << (int)day);
        return new(set.IsNegated ? (byte)(~listed & AllDays) : listed, set.AcceptsEmpty);
    }

    private static byte Bits(ReadOnlySpan<DayOfWeek> days)
    {
        byte bits = 0;
        foreach (var day in days)
        {
            if ((uint)day > 6) throw new ArgumentOutOfRangeException(nameof(days), day, "Not a day of the week.");
            bits |= (byte)(1 << (int)day);
        }
        return bits;
    }

    /// <summary>The compact text: <c>sat,sun</c>, <c>mon|empty</c>, <c>empty</c>, <c>!empty</c>, <c>nothing</c>; <c>""</c> is no filter.</summary>
    public override string ToString()
    {
        Span<char> buffer = stackalloc char[64];
        TryFormat(buffer, out var written, default, null);
        return new string(buffer[..written]);
    }

    /// <summary>The compact text; <paramref name="format"/> and <paramref name="formatProvider"/> are ignored (always invariant).</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        charsWritten = 0;
        var days = (byte)(~_rejects & AllDays);
        if (_rejects == 0) return true;
        if (days == 0) return Append(destination, ref charsWritten, AcceptsEmpty ? EmptyText : NothingText);
        if (days == AllDays) return Append(destination, ref charsWritten, NotEmptyText);
        var first = true;
        foreach (var day in this)
        {
            if (!first && !Append(destination, ref charsWritten, ",")) return false;
            if (!Append(destination, ref charsWritten, Name(day))) return false;
            first = false;
        }
        return !AcceptsEmpty || Append(destination, ref charsWritten, EmptySuffix);
    }

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Span<char> chars = stackalloc char[64];
        TryFormat(chars, out var written, format, provider);
        // The text is ASCII: one byte per character.
        return Encoding.UTF8.TryGetBytes(chars[..written], utf8Destination, out bytesWritten);
    }

    private static bool Append(Span<char> destination, ref int written, string text)
    {
        if (!text.TryCopyTo(destination[written..])) return false;
        written += text.Length;
        return true;
    }

    internal static string Name(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => FilterJsonNames.Keys.Monday,
        DayOfWeek.Tuesday => FilterJsonNames.Keys.Tuesday,
        DayOfWeek.Wednesday => FilterJsonNames.Keys.Wednesday,
        DayOfWeek.Thursday => FilterJsonNames.Keys.Thursday,
        DayOfWeek.Friday => FilterJsonNames.Keys.Friday,
        DayOfWeek.Saturday => FilterJsonNames.Keys.Saturday,
        _ => FilterJsonNames.Keys.Sunday,
    };

    internal static bool TryDay(ReadOnlySpan<char> name, out DayOfWeek day)
    {
        foreach (var candidate in s_order)
            if (name.Equals(Name(candidate), StringComparison.OrdinalIgnoreCase))
            {
                day = candidate;
                return true;
            }
        day = default;
        return false;
    }

    public static WeekdaySet Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static WeekdaySet Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new FormatException($"\"{s}\" is not a set of weekdays.");

    public static WeekdaySet Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a set of weekdays.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out WeekdaySet result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>Reads the compact text, ignoring case and white space around names; <c>""</c> is no filter.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out WeekdaySet result)
        => TryParse(s, provider, out result, out _);

    /// <inheritdoc cref="IFilter{TSelf, TValue}.TryParse(ReadOnlySpan{char}, IFormatProvider?, out TSelf, out FilterProblem)"/>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out WeekdaySet result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = s.Trim();
        if (s.IsEmpty) return true;
        if (s.Equals(EmptyText, StringComparison.OrdinalIgnoreCase)) return Found(new(0, acceptsEmpty: true), out result);
        if (s.Equals(NotEmptyText, StringComparison.OrdinalIgnoreCase)) return Found(new(AllDays, acceptsEmpty: false), out result);
        if (s.Equals(NothingText, StringComparison.OrdinalIgnoreCase)) return Found(Nothing, out result);

        var acceptsEmpty = false;
        if (s.EndsWith(EmptySuffix, StringComparison.OrdinalIgnoreCase))
        {
            acceptsEmpty = true;
            s = s[..^EmptySuffix.Length].TrimEnd();
        }
        byte days = 0;
        foreach (var range in s.Split(','))
        {
            if (!TryDay(s[range].Trim(), out var day))
            {
                problem = FilterProblem.Malformed;
                return false;
            }
            days |= (byte)(1 << (int)day);
        }
        return Found(new(days, acceptsEmpty), out result);
    }

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out WeekdaySet result)
    {
        Span<char> chars = stackalloc char[64];
        if (utf8Text.Length > chars.Length || !Ascii.IsValid(utf8Text))
        {
            result = default;
            return false;
        }
        var written = Encoding.ASCII.GetChars(utf8Text, chars);
        return TryParse(chars[..written], provider, out result);
    }

    private static bool Found(WeekdaySet value, out WeekdaySet result)
    {
        result = value;
        return true;
    }

    /// <summary>
    /// The filter as a <see cref="FilterSpec"/> of <paramref name="path"/> (⚑FL88), as <see cref="ValueSet{T}"/> of
    /// <see cref="DayOfWeek"/> writes it: <c>OneOf</c> the day names, the empties shortcuts, or <see langword="null"/>.
    /// </summary>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Count is 0 or 7
            ? FilterSpecs.Empties(path, this, IsUnrestricted, AllowsNothing, AcceptsEmpty)
            : ToValueSet().ToFilterSpec(path);
    }

    /// <summary>
    /// Reads <c>Rule</c> (this type's text), <c>IsEmpty</c>, <c>IsNotEmpty</c>, and what a <see cref="ValueSet{T}"/> of
    /// <see cref="DayOfWeek"/> reads (<c>OneOf</c>, <c>Equals</c>, <c>NotEquals</c>); any other operator is
    /// <see cref="FilterProblem.NotSupported"/>.
    /// </summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out WeekdaySet result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (FilterSpecs.TryCommon<WeekdaySet, DayOfWeek>(spec, out result, out problem, out var handled) || handled)
            return problem == FilterProblem.None;
        if (!ValueSet<DayOfWeek>.TryFromFilterSpec(spec, out var set, out problem)) return false;
        result = FromValueSet(set);
        return true;
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<WeekdaySet>.Write(in WeekdaySet value, ref LogWriter writer, ushort field)
    {
        Span<char> buffer = stackalloc char[64];
        value.TryFormat(buffer, out var written, default, null);
        writer.Write(field, buffer[..written]);
    }
}

/// <summary>
/// JSON of <see cref="WeekdaySet"/> (03 §4, 05 §4): <see langword="null"/> (no filter), <c>{ "weekdays": ["sat", "sun"] }</c>
/// with <c>"empty": true</c> beside it, <c>{ "empty": "only" }</c>, <c>{ "empty": false }</c>, <c>{ "nothing": true }</c>.
/// Refused JSON throws <see cref="FilterJsonException"/> (⚑FL85).
/// </summary>
public sealed class WeekdaySetJsonConverter : JsonConverter<WeekdaySet>
{
    /// <summary>Reads <see langword="null"/> too, as no filter.</summary>
    public override bool HandleNull => true;

    public override WeekdaySet Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        if (reader.TokenType != JsonTokenType.StartObject) throw FilterJson.Malformed("A set of weekdays is null or an object.");

        byte? days = null;
        var empties = new JsonEmpties();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw FilterJson.Malformed("Expected a weekdays key.");
            var key = reader.GetString()!;
            reader.Read();
            if (empties.TryRead(key, ref reader)) continue;
            if (key != FilterJsonNames.Keys.Weekdays) throw FilterJson.Malformed($"\"{key}\" is not a weekdays key.");
            if (days is not null) throw FilterJson.Malformed("A set of weekdays has one \"weekdays\".");
            if (reader.TokenType != JsonTokenType.StartArray) throw FilterJson.Malformed("\"weekdays\" takes an array of day names.");
            byte read = 0;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                if (reader.TokenType != JsonTokenType.String || !WeekdaySet.TryDay(reader.GetString(), out var day))
                    throw FilterJson.Malformed("A weekday is one of \"mon\", \"tue\", \"wed\", \"thu\", \"fri\", \"sat\", \"sun\".");
                read |= (byte)(1 << (int)day);
            }
            days = read;
        }

        if (empties.TryAlone(days is not null, out var alone)) return alone;
        if (days is not { } listed) return empties.AcceptsEmpty ? default : throw FilterJson.Malformed("A weekdays object needs \"weekdays\".");
        return WeekdaySet.FromDays(listed, empties.AcceptsEmpty);
    }

    public override void Write(Utf8JsonWriter writer, WeekdaySet value, JsonSerializerOptions options)
    {
        if (value.IsUnrestricted || value.Count == 0 || value.Count == 7)
        {
            FilterJson.WriteEmpties(writer, value.IsUnrestricted, value.AllowsNothing, value.AcceptsEmpty);
            return;
        }
        writer.WriteStartObject();
        writer.WritePropertyName(FilterJsonNames.Weekdays);
        writer.WriteStartArray();
        foreach (var day in value) writer.WriteStringValue(WeekdaySet.Name(day));
        writer.WriteEndArray();
        if (value.AcceptsEmpty) writer.WriteBoolean(FilterJsonNames.Empty, true);
        writer.WriteEndObject();
    }
}
