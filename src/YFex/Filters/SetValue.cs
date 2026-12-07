using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using YFex.Extensions;

namespace YFex.Filters;

// How ValueSet<T> reaches a value's text and raw form while T is only notnull (filters ⚑FL82): one route per T, chosen
// once. BCL types by JIT-constant type tests (the same text as ValueRange), enums by their [EnumCode], other T through
// IRawValue<T>. A T with none still matches, combines and goes through JSON; text, terms and hashes throw.
internal static class SetValue<T> where T : notnull
{
    private enum Route : byte { None, Bcl, Enum, Raw }

    private static readonly Route s_route = typeof(T).IsEnum ? Route.Enum
        : IsBcl ? Route.Bcl
        : RawConverterCache<T>.Get() is not null ? Route.Raw
        : Route.None;

    // Ordered sets sort their values and search them; Money's CompareTo throws across currencies, so a partitioned type
    // is kept unordered.
    internal static readonly bool IsOrdered = typeof(T) == typeof(string) || typeof(T).IsEnum
        || (typeof(IComparable<T>).IsAssignableFrom(typeof(T)) && !typeof(IPartitionedComparable<T>).IsAssignableFrom(typeof(T)));

    internal static bool HasForm => s_route != Route.None;

    private static bool IsBcl
        => typeof(T) == typeof(int) || typeof(T) == typeof(long) || typeof(T) == typeof(short) || typeof(T) == typeof(byte)
        || typeof(T) == typeof(decimal) || typeof(T) == typeof(double) || typeof(T) == typeof(float) || typeof(T) == typeof(bool)
        || typeof(T) == typeof(Guid) || typeof(T) == typeof(string) || typeof(T) == typeof(DateOnly) || typeof(T) == typeof(TimeOnly)
        || typeof(T) == typeof(DateTime) || typeof(T) == typeof(DateTimeOffset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Compare(T a, T b)
        => typeof(T) == typeof(string)
            ? string.CompareOrdinal(Unsafe.As<T, string>(ref a), Unsafe.As<T, string>(ref b))
            : Comparer<T>.Default.Compare(a, b);

    // An empty field, never a value of a set (01 §9): "" for text, an empty value object.
    internal static bool IsEmptyValue(T value)
        => typeof(T) == typeof(string) ? Unsafe.As<T, string>(ref value).Length == 0 : value is IValueObject { IsEmpty: true };

    internal static FilterTermUnavailableException Unavailable()
        => new(typeof(T), $"{typeof(T).Name} is not a BCL value, an enum or an IRawValue<{typeof(T).Name}> type (filters ⚑FL82).");

    /// <exception cref="FilterTermUnavailableException">T has no raw form, or this value has none (its <c>ToRaw</c> throws).</exception>
    internal static RawValue ToRaw(T value)
    {
        switch (s_route)
        {
            case Route.Enum:
                var number = EnumBits<T>.ToInt64(value);
                return RawValue.FromParts(ValueKind.EnumCode, unchecked((ulong)number), 0, EnumCodes<T>.CodeOf(number), 0, 0);
            case Route.Bcl:
            case Route.Raw:
                try
                {
                    return RawValueConvert.From(value);
                }
                catch (InvalidOperationException e)
                {
                    throw new FilterTermUnavailableException(typeof(T), e.Message, e);
                }
            default:
                throw Unavailable();
        }
    }

    internal static bool TryFromRaw(in RawValue raw, out T value)
    {
        if (s_route == Route.Enum)
        {
            value = default!;
            if (!raw.TryGet(out long number)) return false;
            value = EnumBits<T>.FromInt64(number);
            return true;
        }
        if (s_route == Route.None)
        {
            value = default!;
            return false;
        }
        return RawValueConvert.TryGet(in raw, out value);
    }

    /// <summary>The value's invariant text, unescaped.</summary>
    /// <exception cref="FilterTermUnavailableException">T has no text form.</exception>
    internal static bool TryFormat(T value, Span<char> destination, out int written)
    {
        var invariant = CultureInfo.InvariantCulture;
        written = 0;
        switch (s_route)
        {
            case Route.Enum:
                return Copy(EnumCodes<T>.CodeOf(EnumBits<T>.ToInt64(value)), destination, out written);
            case Route.Bcl:
                if (typeof(T) == typeof(string)) return Copy(Unsafe.As<T, string>(ref value), destination, out written);
                if (typeof(T) == typeof(bool)) return Copy(Unsafe.As<T, bool>(ref value) ? "true" : "false", destination, out written);
                if (typeof(T) == typeof(int)) return Unsafe.As<T, int>(ref value).TryFormat(destination, out written, default, invariant);
                if (typeof(T) == typeof(long)) return Unsafe.As<T, long>(ref value).TryFormat(destination, out written, default, invariant);
                if (typeof(T) == typeof(short)) return Unsafe.As<T, short>(ref value).TryFormat(destination, out written, default, invariant);
                if (typeof(T) == typeof(byte)) return Unsafe.As<T, byte>(ref value).TryFormat(destination, out written, default, invariant);
                if (typeof(T) == typeof(decimal)) return Unsafe.As<T, decimal>(ref value).TryFormat(destination, out written, default, invariant);
                if (typeof(T) == typeof(double)) return Unsafe.As<T, double>(ref value).TryFormat(destination, out written, default, invariant);
                if (typeof(T) == typeof(float)) return Unsafe.As<T, float>(ref value).TryFormat(destination, out written, default, invariant);
                if (typeof(T) == typeof(Guid)) return Unsafe.As<T, Guid>(ref value).TryFormat(destination, out written);
                if (typeof(T) == typeof(DateOnly)) return Unsafe.As<T, DateOnly>(ref value).TryFormat(destination, out written, "O", invariant);
                if (typeof(T) == typeof(TimeOnly)) return Unsafe.As<T, TimeOnly>(ref value).TryFormat(destination, out written, "O", invariant);
                if (typeof(T) == typeof(DateTime)) return Unsafe.As<T, DateTime>(ref value).TryFormat(destination, out written, "O", invariant);
                return Unsafe.As<T, DateTimeOffset>(ref value).TryFormat(destination, out written, "O", invariant);
            case Route.Raw:
                // Money: the wire text with its currency (USD 100.00); a set has no field partition (⚑FL87).
                if (value is IPartitionedComparable<T> partitioned) return partitioned.TryFormatInvariant(destination, out written, withPartition: true);
                return TryFormatStorage(ToRaw(value), destination, out written);
            default:
                throw Unavailable();
        }
    }

    /// <summary>Reads a value's invariant text (already unescaped). False for an empty field ("" or an empty value object).</summary>
    /// <exception cref="FilterTermUnavailableException">T has no text form.</exception>
    internal static bool TryParse(ReadOnlySpan<char> text, out T value)
    {
        var invariant = CultureInfo.InvariantCulture;
        value = default!;
        bool ok;
        switch (s_route)
        {
            case Route.Enum:
                ok = EnumCodes<T>.TryParse(text, out value);
                break;
            case Route.Bcl:
                ok = TryParseBcl(text, invariant, ref value);
                break;
            case Route.Raw when default(T) is IPartitionedComparable<T> partitioned:
                ok = partitioned.TryParseInvariant(text, out value, out _);   // a bare amount is in default(T)'s partition (BRL)
                break;
            case Route.Raw:
                var converter = RawConverterCache<T>.Get()!;
                ok = TryParseStorage(text, converter.Type.Storage, out var raw) && converter.TryFromRaw(in raw, out value);
                break;
            default:
                throw Unavailable();
        }
        return ok && !IsEmptyValue(value);
    }

    private static bool TryParseBcl(ReadOnlySpan<char> text, IFormatProvider invariant, ref T value)
    {
        if (typeof(T) == typeof(string))
        {
            Unsafe.As<T, string>(ref value) = new string(text);
            return true;
        }
        if (typeof(T) == typeof(bool)) return bool.TryParse(text, out Unsafe.As<T, bool>(ref value));
        if (typeof(T) == typeof(int)) return int.TryParse(text, NumberStyles.Integer, invariant, out Unsafe.As<T, int>(ref value));
        if (typeof(T) == typeof(long)) return long.TryParse(text, NumberStyles.Integer, invariant, out Unsafe.As<T, long>(ref value));
        if (typeof(T) == typeof(short)) return short.TryParse(text, NumberStyles.Integer, invariant, out Unsafe.As<T, short>(ref value));
        if (typeof(T) == typeof(byte)) return byte.TryParse(text, NumberStyles.Integer, invariant, out Unsafe.As<T, byte>(ref value));
        if (typeof(T) == typeof(decimal)) return decimal.TryParse(text, NumberStyles.Number, invariant, out Unsafe.As<T, decimal>(ref value));
        if (typeof(T) == typeof(double)) return double.TryParse(text, NumberStyles.Float, invariant, out Unsafe.As<T, double>(ref value));
        if (typeof(T) == typeof(float)) return float.TryParse(text, NumberStyles.Float, invariant, out Unsafe.As<T, float>(ref value));
        if (typeof(T) == typeof(Guid)) return Guid.TryParse(text, out Unsafe.As<T, Guid>(ref value));
        if (typeof(T) == typeof(DateOnly)) return DateOnly.TryParse(text, invariant, DateTimeStyles.None, out Unsafe.As<T, DateOnly>(ref value));
        if (typeof(T) == typeof(TimeOnly)) return TimeOnly.TryParse(text, invariant, DateTimeStyles.None, out Unsafe.As<T, TimeOnly>(ref value));
        // DateTime.TryParse would turn a UTC "...Z" into local time; keep the kind the text says (as ValueRange does).
        if (typeof(T) == typeof(DateTime)) return DateTime.TryParse(text, invariant, DateTimeStyles.RoundtripKind, out Unsafe.As<T, DateTime>(ref value));
        return DateTimeOffset.TryParse(text, invariant, DateTimeStyles.None, out Unsafe.As<T, DateTimeOffset>(ref value));
    }

    // An IRawValue type's text is its storage's invariant text: its RawType formatter is for people (R$ 1.234,50) and
    // does not read back.
    private static bool TryFormatStorage(RawValue raw, Span<char> destination, out int written)
    {
        var invariant = CultureInfo.InvariantCulture;
        written = 0;
        switch (raw.Kind)
        {
            case ValueKind.Bool:
                return raw.TryGet(out bool b) && Copy(b ? "true" : "false", destination, out written);
            case ValueKind.Int32:
            case ValueKind.Int64:
                return raw.TryGet(out long l) && l.TryFormat(destination, out written, default, invariant);
            case ValueKind.Decimal:
                return raw.TryGet(out decimal m) && m.TryFormat(destination, out written, default, invariant);
            case ValueKind.Double:
                return raw.TryGet(out double d) && d.TryFormat(destination, out written, default, invariant);
            case ValueKind.Date:
                return raw.TryGet(out DateOnly day) && day.TryFormat(destination, out written, "O", invariant);
            case ValueKind.Time:
                return raw.TryGet(out TimeOnly time) && time.TryFormat(destination, out written, "O", invariant);
            case ValueKind.DateTime:
                return raw.TryGet(out DateTime instant) && instant.TryFormat(destination, out written, "O", invariant);
            case ValueKind.Guid:
                return raw.TryGet(out Guid g) && g.TryFormat(destination, out written);
            default:
                return raw.TryGet(out string? s) && Copy(s, destination, out written);
        }
    }

    private static bool TryParseStorage(ReadOnlySpan<char> text, ValueKind storage, out RawValue raw)
    {
        var invariant = CultureInfo.InvariantCulture;
        raw = default;
        switch (storage)
        {
            case ValueKind.Bool when bool.TryParse(text, out var b): raw = RawValue.From(b); return true;
            case ValueKind.Int32 when int.TryParse(text, NumberStyles.Integer, invariant, out var i): raw = RawValue.From(i); return true;
            case ValueKind.Int64 when long.TryParse(text, NumberStyles.Integer, invariant, out var l): raw = RawValue.From(l); return true;
            case ValueKind.Decimal when decimal.TryParse(text, NumberStyles.Number, invariant, out var m): raw = RawValue.From(m); return true;
            case ValueKind.Double when double.TryParse(text, NumberStyles.Float, invariant, out var d): raw = RawValue.From(d); return true;
            case ValueKind.Date when DateOnly.TryParse(text, invariant, DateTimeStyles.None, out var day): raw = RawValue.From(day); return true;
            case ValueKind.Time when TimeOnly.TryParse(text, invariant, DateTimeStyles.None, out var time): raw = RawValue.From(time); return true;
            case ValueKind.DateTime when DateTime.TryParse(text, invariant, DateTimeStyles.RoundtripKind, out var instant): raw = RawValue.From(instant); return true;
            case ValueKind.Guid when Guid.TryParse(text, out var g): raw = RawValue.From(g); return true;
            case ValueKind.Text: raw = RawValue.From(new string(text)); return true;
            default: return false;
        }
    }

    private static bool Copy(string? text, Span<char> destination, out int written)
    {
        text ??= "";
        written = text.Length;
        if (text.AsSpan().TryCopyTo(destination)) return true;
        written = 0;
        return false;
    }
}

// The [EnumCode] of each member (else its name) for an enum known only as an unconstrained T (filters ⚑FL82). Core's
// EnumCache<TEnum> needs `where TEnum : struct, Enum`, which ValueSet<T> cannot name.
internal static class EnumCodes<T> where T : notnull
{
    private static readonly long[] s_values;           // defined members, ascending
    private static readonly string[] s_codes;           // the code of s_values[i]
    private static readonly FrozenDictionary<string, long> s_byCode;
    private static readonly FrozenDictionary<string, long> s_byCodeIgnoringCase;

    static EnumCodes()
    {
        var names = Enum.GetNames(typeof(T));
        var underlying = Enum.GetValuesAsUnderlyingType(typeof(T));
        var pairs = new (long Value, string Code, string Name)[names.Length];
        for (var i = 0; i < names.Length; i++)
        {
            var number = ToInt64Boxed(underlying.GetValue(i)!);
            pairs[i] = (number, CodeAttribute(names[i]) ?? names[i], names[i]);
        }
        Array.Sort(pairs, (a, b) => a.Value.CompareTo(b.Value));
        // Aliases (two names, one value) keep the first, as Enum.GetName does.
        var values = new List<long>(pairs.Length);
        var codes = new List<string>(pairs.Length);
        var byCode = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var (value, code, name) in pairs)
        {
            if (values.Count == 0 || values[^1] != value)
            {
                values.Add(value);
                codes.Add(code);
            }
            byCode.TryAdd(code, value);
            byCode.TryAdd(name, value);
        }
        s_values = [.. values];
        s_codes = [.. codes];
        s_byCode = byCode.ToFrozenDictionary(StringComparer.Ordinal);
        var ignoringCase = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var (code, value) in byCode) ignoringCase.TryAdd(code, value);
        s_byCodeIgnoringCase = ignoringCase.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2090", Justification = "Only reached for an enum T: the trimmer keeps every " +
        "field of an enum, which core's EnumCache<TEnum> relies on in the same way (filters ⚑FL82).")]
    private static string? CodeAttribute(string name) => typeof(T).GetField(name)?.GetCustomAttribute<EnumCodeAttribute>()?.Code;

    private static long ToInt64Boxed(object value) => value switch
    {
        ulong u => unchecked((long)u),
        _ => Convert.ToInt64(value, CultureInfo.InvariantCulture),
    };

    /// <summary>The code, or the number for a value no member has (a flags combination).</summary>
    internal static string CodeOf(long value)
    {
        var index = Array.BinarySearch(s_values, value);
        return index >= 0 ? s_codes[index] : value.ToString(CultureInfo.InvariantCulture);
    }

    internal static bool TryParse(ReadOnlySpan<char> text, out T value)
    {
        var key = new string(text);
        if (s_byCode.TryGetValue(key, out var number) || s_byCodeIgnoringCase.TryGetValue(key, out number)
            || long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
        {
            value = EnumBits<T>.FromInt64(number);
            return true;
        }
        value = default!;
        return false;
    }
}

// An enum's underlying value as long and back, without boxing: the mask test of ValueSet<T>.Matches.
internal static class EnumBits<T> where T : notnull
{
    private static readonly bool s_signed = Type.GetTypeCode(Enum.GetUnderlyingType(typeof(T))) is TypeCode.SByte or TypeCode.Int16
        or TypeCode.Int32 or TypeCode.Int64;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static long ToInt64(T value)
    {
        if (Unsafe.SizeOf<T>() == 1) return s_signed ? Unsafe.As<T, sbyte>(ref value) : Unsafe.As<T, byte>(ref value);
        if (Unsafe.SizeOf<T>() == 2) return s_signed ? Unsafe.As<T, short>(ref value) : Unsafe.As<T, ushort>(ref value);
        if (Unsafe.SizeOf<T>() == 4) return s_signed ? Unsafe.As<T, int>(ref value) : Unsafe.As<T, uint>(ref value);
        return Unsafe.As<T, long>(ref value);
    }

    internal static T FromInt64(long value)
    {
        T result = default!;
        if (Unsafe.SizeOf<T>() == 1) Unsafe.As<T, byte>(ref result) = unchecked((byte)value);
        else if (Unsafe.SizeOf<T>() == 2) Unsafe.As<T, ushort>(ref result) = unchecked((ushort)value);
        else if (Unsafe.SizeOf<T>() == 4) Unsafe.As<T, uint>(ref result) = unchecked((uint)value);
        else Unsafe.As<T, long>(ref result) = value;
        return result;
    }
}
