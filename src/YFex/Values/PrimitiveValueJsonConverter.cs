using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex;

/// <summary>
/// JSON for a primitive value (primitive values ⚑VO8): integers and <see cref="decimal"/> as JSON numbers, <see cref="bool"/> as
/// <c>true</c>/<c>false</c>, <see cref="Guid"/>, <see cref="string"/> and <see cref="DateOnly"/> (<c>yyyy-MM-dd</c>) as strings;
/// dictionary keys as the type's text. Reading goes through <c>From</c>, so a refused value is a <see cref="JsonException"/>, and
/// JSON <c>null</c> is one too (a <c>Nullable</c> property reads it as no value). An <see cref="IValueObject"/> type reads the
/// empty <typeparamref name="T"/> (<c>0</c>, <c>""</c>) back as its empty value without checking it. No reflection: source-generated
/// contexts and Native AOT use it as is.
/// <para>A type with <see cref="PrimitiveFormatAttribute"/> (<c>HasTextFormat</c>) is written as its text in a JSON string
/// (<c>"VID_0403"</c>) and read only from a JSON string, through its parse; a JSON number is refused.</para>
/// <para>Attach it with a hand-written attribute, so the System.Text.Json source generator sees it (YFPV0004 warns without it).</para>
/// </summary>
/// <example><code>
/// [JsonConverter(typeof(PrimitiveValueJsonConverter&lt;CustomerId, int&gt;))]
/// public readonly partial struct CustomerId : IPrimitiveValue&lt;CustomerId, int&gt;;
///
/// JsonSerializer.Serialize(new { Customer = CustomerId.From(42) });   // {"Customer":42}
/// </code></example>
public sealed class PrimitiveValueJsonConverter<TSelf, T> : JsonConverter<TSelf>
    where TSelf : struct, IPrimitiveValue<TSelf, T>
    where T : notnull, IEquatable<T>
{
    private const int TextLength = 128;

    private static readonly bool s_emptyIsDefault = typeof(IValueObject).IsAssignableFrom(typeof(TSelf));

    /// <inheritdoc/>
    public override TSelf Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) throw Refused(null);
        if (TSelf.HasTextFormat) return ReadFormattedText(ref reader);
        if (typeof(T) == typeof(string))
        {
            if (reader.TokenType != JsonTokenType.String) throw Refused(null);
            return Wrap((T)(object)reader.GetString()!);
        }
        if (typeof(T) == typeof(bool))
        {
            if (reader.TokenType is not (JsonTokenType.True or JsonTokenType.False)) throw Refused(null);
            bool value = reader.GetBoolean();
            return Wrap(Unsafe.As<bool, T>(ref value));
        }
        if (typeof(T) == typeof(Guid) || typeof(T) == typeof(DateOnly)) return ReadText(ref reader);
        if (reader.TokenType == JsonTokenType.String && (options.NumberHandling & JsonNumberHandling.AllowReadingFromString) != 0)
            return ReadText(ref reader);
        if (reader.TokenType != JsonTokenType.Number) throw Refused(null);
        try
        {
            return ReadNumber(ref reader);
        }
        catch (FormatException e)
        {
            throw Refused(e);
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options)
    {
        if (TSelf.HasTextFormat)
        {
            Span<char> formatted = stackalloc char[TextLength];
            if (value.TryFormat(formatted, out int length, default, CultureInfo.InvariantCulture)) writer.WriteStringValue(formatted[..length]);
            else writer.WriteStringValue(value.ToString(null, CultureInfo.InvariantCulture));
            return;
        }
        T v = value.Value;
        if (typeof(T) == typeof(string)) writer.WriteStringValue((string)(object)v);
        else if (typeof(T) == typeof(bool)) writer.WriteBooleanValue(Unsafe.As<T, bool>(ref v));
        else if (typeof(T) == typeof(Guid)) writer.WriteStringValue(Unsafe.As<T, Guid>(ref v));
        else if (typeof(T) == typeof(DateOnly))
        {
            Span<char> text = stackalloc char[10];
            Unsafe.As<T, DateOnly>(ref v).TryFormat(text, out int written, "O", CultureInfo.InvariantCulture);
            writer.WriteStringValue(text[..written]);
        }
        else if (typeof(T) == typeof(decimal)) writer.WriteNumberValue(Unsafe.As<T, decimal>(ref v));
        else if (typeof(T) == typeof(ulong)) writer.WriteNumberValue(Unsafe.As<T, ulong>(ref v));
        else if (typeof(T) == typeof(uint)) writer.WriteNumberValue(Unsafe.As<T, uint>(ref v));
        else if (typeof(T) == typeof(ushort)) writer.WriteNumberValue(Unsafe.As<T, ushort>(ref v));
        else if (typeof(T) == typeof(byte)) writer.WriteNumberValue(Unsafe.As<T, byte>(ref v));
        else if (typeof(T) == typeof(long)) writer.WriteNumberValue(Unsafe.As<T, long>(ref v));
        else if (typeof(T) == typeof(int)) writer.WriteNumberValue(Unsafe.As<T, int>(ref v));
        else if (typeof(T) == typeof(short)) writer.WriteNumberValue(Unsafe.As<T, short>(ref v));
        else if (typeof(T) == typeof(sbyte)) writer.WriteNumberValue(Unsafe.As<T, sbyte>(ref v));
        else throw Unsupported();
    }

    /// <inheritdoc/>
    public override TSelf ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string text = reader.GetString()!;
        if (s_emptyIsDefault && text.Length == 0) return default;
        return TSelf.TryParse(text, CultureInfo.InvariantCulture, out TSelf value) ? value : throw Refused(null);
    }

    /// <inheritdoc/>
    public override void WriteAsPropertyName(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options)
    {
        if (typeof(T) == typeof(string) && !TSelf.HasTextFormat)
        {
            writer.WritePropertyName((string)(object)value.Value);
            return;
        }
        Span<char> text = stackalloc char[TextLength];
        if (value.TryFormat(text, out int written, default, CultureInfo.InvariantCulture)) writer.WritePropertyName(text[..written]);
        else writer.WritePropertyName(value.ToString(null, CultureInfo.InvariantCulture));
    }

    private static TSelf ReadNumber(ref Utf8JsonReader reader)
    {
        if (typeof(T) == typeof(decimal)) { decimal v = reader.GetDecimal(); return Wrap(Unsafe.As<decimal, T>(ref v)); }
        if (typeof(T) == typeof(ulong)) { ulong v = reader.GetUInt64(); return Wrap(Unsafe.As<ulong, T>(ref v)); }
        if (typeof(T) == typeof(uint)) { uint v = reader.GetUInt32(); return Wrap(Unsafe.As<uint, T>(ref v)); }
        if (typeof(T) == typeof(ushort)) { ushort v = reader.GetUInt16(); return Wrap(Unsafe.As<ushort, T>(ref v)); }
        if (typeof(T) == typeof(byte)) { byte v = reader.GetByte(); return Wrap(Unsafe.As<byte, T>(ref v)); }
        if (typeof(T) == typeof(long)) { long v = reader.GetInt64(); return Wrap(Unsafe.As<long, T>(ref v)); }
        if (typeof(T) == typeof(int)) { int v = reader.GetInt32(); return Wrap(Unsafe.As<int, T>(ref v)); }
        if (typeof(T) == typeof(short)) { short v = reader.GetInt16(); return Wrap(Unsafe.As<short, T>(ref v)); }
        if (typeof(T) == typeof(sbyte)) { sbyte v = reader.GetSByte(); return Wrap(Unsafe.As<sbyte, T>(ref v)); }
        throw Unsupported();
    }

    /// <summary>A JSON string read through the type's parse (Guid, date, numbers allowed as strings).</summary>
    private static TSelf ReadText(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.String) throw Refused(null);
        Span<char> text = stackalloc char[64];
        int length = reader.HasValueSequence ? checked((int)reader.ValueSequence.Length) : reader.ValueSpan.Length;
        if (length > text.Length) throw Refused(null);
        int written = reader.CopyString(text);
        if (s_emptyIsDefault && written == 0) return default;
        return TSelf.TryParse(text[..written], CultureInfo.InvariantCulture, out TSelf value) ? value : throw Refused(null);
    }

    /// <summary>A JSON string read through the type's own parse (<see cref="PrimitiveFormatAttribute"/>): prefix, hex, digits.</summary>
    private static TSelf ReadFormattedText(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.String) throw Refused(null);
        int length = reader.HasValueSequence ? checked((int)reader.ValueSequence.Length) : reader.ValueSpan.Length;
        if (typeof(T) == typeof(string) || length > TextLength)
        {
            string s = reader.GetString()!;
            if (s_emptyIsDefault && s.Length == 0) return default;
            return TSelf.TryParse(s, CultureInfo.InvariantCulture, out TSelf parsed) ? parsed : throw Refused(null);
        }
        Span<char> text = stackalloc char[TextLength];
        int written = reader.CopyString(text);
        if (s_emptyIsDefault && written == 0) return default;
        return TSelf.TryParse(text[..written], CultureInfo.InvariantCulture, out TSelf value) ? value : throw Refused(null);
    }

    private static TSelf Wrap(T value)
    {
        if (s_emptyIsDefault && IsEmptyValue(value)) return default;
        try
        {
            return TSelf.From(value);
        }
        catch (ArgumentException e)
        {
            throw Refused(e);
        }
    }

    private static bool IsEmptyValue(T value)
        => typeof(T) == typeof(string) ? ((string)(object)value).Length == 0 : EqualityComparer<T>.Default.Equals(value, default!);

    private static JsonException Refused(Exception? inner) => new("The JSON value is not a valid " + typeof(TSelf).Name + ".", inner);

    private static NotSupportedException Unsupported()
        => new(typeof(TSelf).Name + " is backed by " + typeof(T).Name + ", which primitive values do not support.");
}
