using YFex.Canonical;

namespace YFex.Tests.Values.OptIns;

// One declaration per backing type with the VO-P4 opt-ins: canonical bytes (⚑VO11) and raw values (⚑VO12, ⚑VO23).

internal readonly partial struct FlagValue : IPrimitiveValue<FlagValue, bool>, ICanonicalValue<FlagValue>, IRawValue<FlagValue>
{
    public static RawType RawType { get; } = RawType.Define<FlagValue>("test.vo-p4.flag", ValueKind.Bool);
}

internal readonly partial struct ByteValue : IPrimitiveValue<ByteValue, byte>, ICanonicalValue<ByteValue>, IRawValue<ByteValue>
{
    public static RawType RawType { get; } = RawType.Define<ByteValue>("test.vo-p4.byte", ValueKind.Int64);
}

internal readonly partial struct SByteValue : IPrimitiveValue<SByteValue, sbyte>, ICanonicalValue<SByteValue>, IRawValue<SByteValue>
{
    public static RawType RawType { get; } = RawType.Define<SByteValue>("test.vo-p4.sbyte", ValueKind.Int64);
}

internal readonly partial struct Int16Value : IPrimitiveValue<Int16Value, short>, ICanonicalValue<Int16Value>, IRawValue<Int16Value>
{
    public static RawType RawType { get; } = RawType.Define<Int16Value>("test.vo-p4.int16", ValueKind.Int64);
}

internal readonly partial struct UInt16Value : IPrimitiveValue<UInt16Value, ushort>, ICanonicalValue<UInt16Value>, IRawValue<UInt16Value>
{
    public static RawType RawType { get; } = RawType.Define<UInt16Value>("test.vo-p4.uint16", ValueKind.Int64);
}

/// <summary>Refuses 0 and negatives, so a raw value its check refuses reads back as false.</summary>
internal readonly partial struct StoreNumber : IPrimitiveValue<StoreNumber, int>, ICanonicalValue<StoreNumber>, IRawValue<StoreNumber>
{
    public static RawType RawType { get; } = RawType.Define<StoreNumber>("test.vo-p4.store-number", ValueKind.Int64, RawType.SpanFormatter<StoreNumber>());
    static bool IPrimitiveValue<StoreNumber, int>.IsValid(int value) => value > 0;
}

internal readonly partial struct Int32Value : IPrimitiveValue<Int32Value, int>, ICanonicalValue<Int32Value>, IRawValue<Int32Value>
{
    public static RawType RawType { get; } = RawType.Define<Int32Value>("test.vo-p4.int32", ValueKind.Int64);
}

internal readonly partial struct UInt32Value : IPrimitiveValue<UInt32Value, uint>, ICanonicalValue<UInt32Value>, IRawValue<UInt32Value>
{
    public static RawType RawType { get; } = RawType.Define<UInt32Value>("test.vo-p4.uint32", ValueKind.Int64);
}

internal readonly partial struct Int64Value : IPrimitiveValue<Int64Value, long>, ICanonicalValue<Int64Value>, IRawValue<Int64Value>
{
    public static RawType RawType { get; } = RawType.Define<Int64Value>("test.vo-p4.int64", ValueKind.Int64);
}

internal readonly partial struct UInt64Value : IPrimitiveValue<UInt64Value, ulong>, ICanonicalValue<UInt64Value>, IRawValue<UInt64Value>
{
    public static RawType RawType { get; } = RawType.Define<UInt64Value>("test.vo-p4.uint64", ValueKind.Decimal);
}

internal readonly partial struct RateValue : IPrimitiveValue<RateValue, decimal>, ICanonicalValue<RateValue>, IRawValue<RateValue>
{
    public static RawType RawType { get; } = RawType.Define<RateValue>("test.vo-p4.rate", ValueKind.Decimal);
}

internal readonly partial struct TicketId : IPrimitiveValue<TicketId, Guid>, INewId<TicketId>, ICanonicalValue<TicketId>, IRawValue<TicketId>
{
    public static RawType RawType { get; } = RawType.Define<TicketId>("test.vo-p4.ticket-id", ValueKind.Guid);
}

internal readonly partial struct DayValue : IPrimitiveValue<DayValue, DateOnly>, ICanonicalValue<DayValue>, IRawValue<DayValue>
{
    public static RawType RawType { get; } = RawType.Define<DayValue>("test.vo-p4.day", ValueKind.Date);
}

internal readonly partial struct LabelValue : IPrimitiveValue<LabelValue, string>, IValueObject, ICanonicalValue<LabelValue>, IRawValue<LabelValue>
{
    public const int MaxLength = 8;
    public static RawType RawType { get; } = RawType.Define<LabelValue>("test.vo-p4.label", ValueKind.Text);
    static string IPrimitiveValue<LabelValue, string>.Normalize(string value) => value.Trim();
}

/// <summary>A non-Guid id that writes <c>New</c> itself (⚑VO9 changed 2026-12-09): a Snowflake-shaped long.</summary>
internal readonly partial struct EventKey : IPrimitiveValue<EventKey, long>, INewId<EventKey>
{
    public static EventKey New(TimeProvider? time = null) => From((time ?? TimeProvider.System).GetUtcNow().ToUnixTimeMilliseconds() << 22);
}

/// <summary>A clock that always reads <paramref name="now"/>.</summary>
internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
