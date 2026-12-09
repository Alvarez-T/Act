using YFex.Canonical;
using YFex.Tests.Values.OptIns;

namespace YFex.Tests.Values;

/// <summary>VO-P4: the INewId, ICanonicalValue and IRawValue opt-ins written by YFex.Values.Generator.</summary>
public sealed class GeneratedOptInTests
{
    // Golden canonical bytes, one row per backing type (⚑VO11; build details in primitive values log VO-P4). A change here is a
    // change of a signed and hashed format.

    [Fact]
    public void Canonical_bytes_of_integers_are_fixed_width_big_endian()
    {
        Canonical(ByteValue.From(0xAB)).Should().Equal(0xAB);
        Canonical(SByteValue.From(-2)).Should().Equal(0xFE);
        Canonical(Int16Value.From(0x1234)).Should().Equal(0x12, 0x34);
        Canonical(Int16Value.From(-2)).Should().Equal(0xFF, 0xFE);
        Canonical(UInt16Value.From(0xABCD)).Should().Equal(0xAB, 0xCD);
        Canonical(Int32Value.From(0x01020304)).Should().Equal(0x01, 0x02, 0x03, 0x04);
        Canonical(Int32Value.From(-1)).Should().Equal(0xFF, 0xFF, 0xFF, 0xFF);
        Canonical(UInt32Value.From(0xDEADBEEF)).Should().Equal(0xDE, 0xAD, 0xBE, 0xEF);
        Canonical(Int64Value.From(0x0102030405060708)).Should().Equal(0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08);
        Canonical(UInt64Value.From(0xFFFF_FFFF_FFFF_FFFE)).Should().Equal(0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFE);
    }

    [Fact]
    public void Canonical_bytes_of_decimal_bool_Guid_date_and_text()
    {
        Canonical(RateValue.From(10.50m)).Should().Equal(0x00, 0x01, 0x69);                    // 105 at scale 1
        Canonical(RateValue.From(10.5m)).Should().Equal(Canonical(RateValue.From(10.50m)));     // equal decimals, equal bytes
        Canonical(RateValue.From(-1.5m)).Should().Equal(0x01, 0x01, 0x0F);
        Canonical(RateValue.From(300m)).Should().Equal(0x00, 0x00, 0xAC, 0x02);                // LEB128 of 300
        Canonical(RateValue.From(-0.00m)).Should().Equal(0x00, 0x00, 0x00);                    // no negative zero
        Canonical(RateValue.From(decimal.MaxValue)).Should().HaveCount(16);
        Canonical(FlagValue.From(true)).Should().Equal(0x01);
        Canonical(FlagValue.From(false)).Should().Equal(0x00);
        Canonical(TicketId.From(Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"))).Should().Equal(
            0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99, 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF);
        Canonical(DayValue.From(new DateOnly(2026, 12, 9))).Should().Equal(0x00, 0x0B, 0x4A, 0x76);   // day number 739958
        Canonical(DayValue.From(DateOnly.MinValue)).Should().Equal(0x00, 0x00, 0x00, 0x00);
        Canonical(LabelValue.From("Pão")).Should().Equal(0x50, 0xC3, 0xA3, 0x6F);
        Canonical(default(LabelValue)).Should().BeEmpty();
    }

    [Fact]
    public void Canonical_length_bounds_the_output_and_a_short_buffer_writes_nothing()
    {
        StoreNumber.MaxCanonicalLength.Should().Be(4);
        LabelValue.MaxCanonicalLength.Should().Be(LabelValue.MaxLength * 3);
        Canonical(LabelValue.From("ççççççç")).Length.Should().BeLessThanOrEqualTo(LabelValue.MaxCanonicalLength);

        Span<byte> small = stackalloc byte[2];
        StoreNumber.TryWriteCanonical(StoreNumber.From(7), small, out int written).Should().BeFalse();
        written.Should().Be(0);
        LabelValue.TryWriteCanonical(LabelValue.From("abc"), small, out written).Should().BeFalse();
        written.Should().Be(0);
        RateValue.TryWriteCanonical(RateValue.From(300m), small[..2], out written).Should().BeFalse();
        written.Should().Be(0);
        Span<byte> three = stackalloc byte[3];
        RateValue.TryWriteCanonical(RateValue.From(300m), three, out written).Should().BeFalse("300 needs two magnitude bytes");
    }

    // Raw values (⚑VO12, ⚑VO23): typed by the declaration's RawType, read back through RawValue.

    [Fact]
    public void Every_backing_type_round_trips_through_RawValue()
    {
        RoundTrip(FlagValue.From(true));
        RoundTrip(ByteValue.From(200));
        RoundTrip(SByteValue.From(-100));
        RoundTrip(Int16Value.From(-30000));
        RoundTrip(UInt16Value.From(60000));
        RoundTrip(StoreNumber.From(42));
        RoundTrip(Int32Value.From(int.MinValue));
        RoundTrip(UInt32Value.From(uint.MaxValue));
        RoundTrip(Int64Value.From(long.MinValue));
        RoundTrip(UInt64Value.From(ulong.MaxValue));
        RoundTrip(RateValue.From(12.345m));
        RoundTrip(TicketId.From(Guid.Parse("00112233-4455-6677-8899-aabbccddeeff")));
        RoundTrip(DayValue.From(new DateOnly(2026, 12, 9)));
        RoundTrip(LabelValue.From("abc"));
    }

    [Fact]
    public void Raw_values_carry_the_storage_kind_of_the_backing_type()
    {
        StoreNumber.From(42).ToRaw().Kind.Should().Be(ValueKind.Int64);
        UInt64Value.From(ulong.MaxValue).ToRaw().Kind.Should().Be(ValueKind.Decimal);
        RateValue.From(1m).ToRaw().Kind.Should().Be(ValueKind.Decimal);
        FlagValue.From(true).ToRaw().Kind.Should().Be(ValueKind.Bool);
        DayValue.From(new DateOnly(2026, 12, 9)).ToRaw().Kind.Should().Be(ValueKind.Date);
        TicketId.From(Guid.NewGuid()).ToRaw().Kind.Should().Be(ValueKind.Guid);
        LabelValue.From("abc").ToRaw().Kind.Should().Be(ValueKind.Text);
        StoreNumber.From(42).ToRaw().ToString(null, null).Should().Be("42");
    }

    [Fact]
    public void Plain_values_of_the_storage_kind_are_read_through_the_checks()
    {
        StoreNumber.TryFromRaw(RawValue.From(7), out StoreNumber store).Should().BeTrue();
        store.Value.Should().Be(7);
        StoreNumber.TryFromRaw(RawValue.From(7L), out _).Should().BeTrue();
        StoreNumber.TryFromRaw(RawValue.From(0), out _).Should().BeFalse("IsValid refuses 0");
        StoreNumber.TryFromRaw(RawValue.From(1L + int.MaxValue), out _).Should().BeFalse("out of int range");
        ByteValue.TryFromRaw(RawValue.From(256), out _).Should().BeFalse("out of byte range");
        UInt64Value.TryFromRaw(RawValue.From(1.5m), out _).Should().BeFalse("not an integer");
        UInt64Value.TryFromRaw(RawValue.From(-1m), out _).Should().BeFalse("negative");
        LabelValue.TryFromRaw(RawValue.From("  padded "), out LabelValue label).Should().BeTrue();
        label.Value.Should().Be("padded", "Normalize applies");
        LabelValue.TryFromRaw(RawValue.From("much too long"), out _).Should().BeFalse("MaxLength applies");
        DayValue.TryFromRaw(RawValue.From(new DateOnly(2026, 1, 2)), out DayValue day).Should().BeTrue();
        day.Value.Should().Be(new DateOnly(2026, 1, 2));
        FlagValue.TryFromRaw(RawValue.From(true), out FlagValue flag).Should().BeTrue();
        flag.Value.Should().BeTrue();
    }

    [Fact]
    public void A_value_of_another_raw_type_or_kind_is_refused()
    {
        Int32Value.TryFromRaw(StoreNumber.From(7).ToRaw(), out _).Should().BeFalse("typed as store-number");
        StoreNumber.TryFromRaw(RawValue.From("7"), out _).Should().BeFalse();
        DayValue.TryFromRaw(RawValue.From(739958), out _).Should().BeFalse();
        FlagValue.TryFromRaw(RawValue.From(1), out _).Should().BeFalse();
        LabelValue.TryFromRaw(RawValue.None, out _).Should().BeFalse();
    }

    [Fact]
    public void Core_typed_date_and_bool_values_check_the_storage_kind()
    {
        RawValue date = RawValue.Typed(DayValue.RawType, new DateOnly(2026, 12, 9));
        date.Type.Should().BeSameAs(DayValue.RawType);
        date.TryRead(DayValue.RawType, out DateOnly read).Should().BeTrue();
        read.Should().Be(new DateOnly(2026, 12, 9));
        date.TryRead(FlagValue.RawType, out bool _).Should().BeFalse();
        RawValue.Typed(FlagValue.RawType, true).TryRead(FlagValue.RawType, out bool flag).Should().BeTrue();
        flag.Should().BeTrue();
        Action wrong = () => RawValue.Typed(StoreNumber.RawType, true);
        wrong.Should().Throw<ArgumentException>().Which.Message.Should().Contain("Int64");
    }

    // New ids (⚑VO9).

    [Fact]
    public void New_takes_a_version_7_Guid_at_the_given_time()
    {
        var at = new DateTimeOffset(2026, 12, 9, 13, 45, 30, 123, TimeSpan.Zero);
        TicketId id = TicketId.New(new FixedTime(at));
        id.Value.Version.Should().Be(7);
        byte[] bytes = Canonical(id);
        long milliseconds = 0;
        for (int i = 0; i < 6; i++) milliseconds = (milliseconds << 8) | bytes[i];
        milliseconds.Should().Be(at.ToUnixTimeMilliseconds());
        TicketId.New(new FixedTime(at)).Should().NotBe(id, "the rest is random");
    }

    [Fact]
    public void New_ids_sort_by_the_time_they_were_taken()
    {
        var at = new DateTimeOffset(2026, 12, 9, 13, 45, 30, TimeSpan.Zero);
        byte[] earlier = Canonical(TicketId.New(new FixedTime(at)));
        byte[] later = Canonical(TicketId.New(new FixedTime(at.AddMilliseconds(1))));
        earlier.AsSpan().SequenceCompareTo(later).Should().BeNegative();
        TicketId.New().Value.Version.Should().Be(7, "the system clock when no TimeProvider is given");
    }

    [Fact]
    public void Generic_code_creates_ids_through_the_interface()
    {
        var at = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);
        Create<TicketId>(new FixedTime(at)).Value.Version.Should().Be(7);
        Create<EventKey>(new FixedTime(at)).Value.Should().Be(at.ToUnixTimeMilliseconds() << 22, "a non-Guid id writes New itself");
    }

    private static TId Create<TId>(TimeProvider time) where TId : INewId<TId> => TId.New(time);

    private static byte[] Canonical<T>(T value) where T : ICanonicalValue<T>
    {
        Span<byte> buffer = stackalloc byte[T.MaxCanonicalLength];
        T.TryWriteCanonical(in value, buffer, out int written).Should().BeTrue();
        return buffer[..written].ToArray();
    }

    private static void RoundTrip<T>(T value) where T : IRawValue<T>, IEquatable<T>
    {
        RawValue raw = RawValue.From(value);
        raw.Type.Should().BeSameAs(T.RawType);
        raw.As<T>().Should().Be(value);
        raw.TryGet(out T read).Should().BeTrue();
        read.Should().Be(value);
        RawValue.FromParts(Parts(raw, out ulong low, out ulong high, out string? text, out byte aux, out uint type), low, high, text, aux, type)
            .As<T>().Should().Be(value, "the wire parts rebuild the same value");
    }

    private static ValueKind Parts(in RawValue raw, out ulong low, out ulong high, out string? text, out byte aux, out uint type)
    {
        raw.GetParts(out ValueKind kind, out low, out high, out text, out aux, out type);
        return kind;
    }
}
