using System.Globalization;
using System.Text;
using System.Text.Json;
using YFex.Diagnostics;
using YFex.Tests.Values.Generated;
using static YFex.Tests.Values.PrimitiveValueMarkerTests;

namespace YFex.Tests.Values;

/// <summary>VO-P2: members written by YFex.Values.Generator, beside hand-written twins.</summary>
public sealed class GeneratedPrimitiveValueTests
{
    public static TheoryData<string> ShelfTexts => [" a12 ", "B7", "b 7", "", "  ", "x"];

    [Theory]
    [MemberData(nameof(ShelfTexts))]
    public void Generated_string_twin_behaves_as_the_hand_written_one(string text)
    {
        bool handOk = ShelfCode.TryParse(text, null, out ShelfCode hand);
        bool genOk = GenShelfCode.TryParse(text, null, out GenShelfCode gen);
        genOk.Should().Be(handOk);
        GenShelfCode.TryParse(text.AsSpan(), null, out _).Should().Be(handOk);
        if (!handOk)
        {
            Action from = () => GenShelfCode.From(text);
            from.Should().Throw<ArgumentException>().Which.Message.Should().Contain(nameof(GenShelfCode));
            return;
        }
        gen.Value.Should().Be(hand.Value);
        gen.ToString().Should().Be(hand.ToString());
        gen.Should().Be(GenShelfCode.From(text));
        (gen == GenShelfCode.From(hand.Value)).Should().BeTrue();
        gen.GetHashCode().Should().Be(GenShelfCode.From(hand.Value).GetHashCode());
        Format(gen).Should().Be(Format(hand));
        JsonSerializer.Serialize(gen).Should().Be(JsonSerializer.Serialize(hand));
        JsonSerializer.Deserialize<GenShelfCode>(JsonSerializer.Serialize(hand)).Should().Be(gen);
        ((string)gen).Should().Be(hand.Value);
    }

    [Theory]
    [InlineData("42")]
    [InlineData("-7")]
    [InlineData("x")]
    [InlineData("")]
    public void Generated_int_twin_behaves_as_the_hand_written_one(string text)
    {
        bool handOk = Bin.TryParse(text, CultureInfo.InvariantCulture, out Bin hand);
        GenBin.TryParse(text, null, out GenBin gen).Should().Be(handOk);
        if (!handOk) return;
        gen.Value.Should().Be(hand.Value);
        gen.ToString().Should().Be(hand.ToString());
        Format(gen).Should().Be(Format(hand));
        JsonSerializer.Serialize(gen).Should().Be(JsonSerializer.Serialize(hand));
        JsonSerializer.Deserialize<GenBin>("17").Value.Should().Be(JsonSerializer.Deserialize<Bin>("17").Value);
    }

    [Fact]
    public void Generated_log_writers_write_the_value_itself()
    {
        Span<byte> buffer = stackalloc byte[512];
        var w = new LogWriter(buffer);
        Guid g = Guid.CreateVersion7();
        w.Write(0, GenBin.From(42));
        w.Write(1, GenShelfCode.From("c3"));
        w.Write(2, OrderId.From(g));
        w.Write(3, Level.From(7));
        w.Write(4, Ticket.From(ulong.MaxValue));
        w.Write(5, Weight.From(1.5m));
        w.Write(6, Nickname.From("Maria"));

        var r = new LogFieldReader(w.Written);
        Next(ref r, LogValueKind.Int32).GetInt32().Should().Be(42);
        Next(ref r, LogValueKind.Text).GetText(out _).ToString().Should().Be("C3");
        Next(ref r, LogValueKind.Guid).GetGuid().Should().Be(g);
        Next(ref r, LogValueKind.Int32).GetInt32().Should().Be(7);
        Next(ref r, LogValueKind.UInt64).GetUInt64().Should().Be(ulong.MaxValue);
        Next(ref r, LogValueKind.Decimal).GetDecimal().Should().Be(1.5m);
        var masked = Next(ref r, LogValueKind.Text).GetText(out LogTextFlags flags).ToString();
        masked.Should().NotContain("aria");
        flags.Should().HaveFlag(LogTextFlags.Masked);
    }

    [Fact]
    public void Empty_value_opt_in()
    {
        default(CustomerId).IsEmpty.Should().BeTrue();
        default(CustomerId).ToString().Should().Be("");
        CustomerId.From(0).IsEmpty.Should().BeTrue();
        CustomerId.From(5).IsEmpty.Should().BeFalse();
        CustomerId.TryParse("", null, out CustomerId parsed).Should().BeTrue();
        parsed.IsEmpty.Should().BeTrue();

        default(Sku).IsEmpty.Should().BeTrue();
        default(Sku).Value.Should().Be("");
        Sku.TryParse("", null, out Sku sku).Should().BeTrue();
        sku.Should().Be(default(Sku));
        default(OrderId).ToString().Should().Be("");
        Format(default(OrderId)).Should().Be("");
    }

    [Fact]
    public void Validation_normalization_and_max_length()
    {
        CustomerId.TryFrom(-1, out _).Should().BeFalse();
        Action negative = () => CustomerId.From(-1);
        negative.Should().Throw<ArgumentException>().Which.Message.Should().NotContain("-1");
        Action parse = () => CustomerId.Parse("-1");
        parse.Should().Throw<FormatException>();

        Sku.From("  AB-1 ").Value.Should().Be("AB-1");
        Sku.TryFrom("123456789", out _).Should().BeFalse();
        Sku.TryFrom(" 12345678 ", out Sku eight).Should().BeTrue();
        eight.Value.Should().Be("12345678");
        Sku.TryFrom(null, out _).Should().BeFalse();
        Action nullFrom = () => Sku.From(null!);
        nullFrom.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Comparison_opt_in()
    {
        (CustomerId.From(1) < CustomerId.From(2)).Should().BeTrue();
        (CustomerId.From(2) >= CustomerId.From(2)).Should().BeTrue();
        Sku.From("a").CompareTo(Sku.From("B")).Should().BePositive("string values compare ordinally");
        (Day.From(new DateOnly(2026, 1, 1)) < Day.From(new DateOnly(2026, 12, 9))).Should().BeTrue();
        (Ticket.From(ulong.MaxValue) > Ticket.From(1)).Should().BeTrue();
        new[] { Level.From(3), Level.From(1), Level.From(2) }.Order().Select(l => l.Value).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Arithmetic_opt_ins_go_through_From()
    {
        Weight a = Weight.From(1.5m), b = Weight.From(2.25m);
        (a + b).Value.Should().Be(3.75m);
        (b - a).Value.Should().Be(0.75m);
        (a * 4m).Value.Should().Be(6m);
        (a / 3m).Value.Should().Be(0.5m);
        (-a).Value.Should().Be(-1.5m);
        Weight.AdditiveIdentity.Value.Should().Be(0m);
        Action tooHeavy = () => _ = Weight.From(999m) * 2m;
        tooHeavy.Should().Throw<ArgumentException>();

        (Level.From(200) + Level.From(55)).Value.Should().Be(255);
        Sum([Weight.From(1m), Weight.From(2m)]).Value.Should().Be(3m);
    }

    [Fact]
    public void Backing_types_format_and_parse_invariantly()
    {
        var pt = CultureInfo.GetCultureInfo("pt-BR");
        Weight.From(1.5m).ToString().Should().Be("1.5");
        Weight.From(1.5m).ToString(null, pt).Should().Be("1,5");
        Weight.Parse("1,5", pt).Value.Should().Be(1.5m);
        Weight.Parse("1.5").Value.Should().Be(1.5m);

        Day day = Day.From(new DateOnly(2026, 12, 9));
        day.ToString().Should().Be("2026-12-09");
        Day.Parse("2026-12-09").Should().Be(day);
        Day.TryParse("09/12/2026", null, out _).Should().BeFalse();

        Enabled.From(true).ToString().Should().Be("True");
        Enabled.Parse("false").Value.Should().BeFalse();

        Guid g = Guid.CreateVersion7();
        OrderId.Parse(g.ToString()).Value.Should().Be(g);
        OrderId.From(g).ToString("N", null).Should().Be(g.ToString("N"));
    }

    [Fact]
    public void Utf8_opt_ins_round_trip()
    {
        Guid g = Guid.CreateVersion7();
        Utf8RoundTrip(OrderId.From(g)).Should().Be(g.ToString());
        Utf8RoundTrip(Sku.From("ação")).Should().Be("ação");
        Utf8RoundTrip(Day.From(new DateOnly(2026, 12, 9))).Should().Be("2026-12-09");
        Utf8RoundTrip(Enabled.From(true)).Should().Be("True");
        Utf8RoundTrip(Level.From(255)).Should().Be("255");
        Level.TryParse("256"u8, null, out _).Should().BeFalse();
        Sku.TryParse([0xC3, 0x28], null, out _).Should().BeFalse("invalid UTF-8 is refused");
    }

    [Fact]
    public void A_hand_written_member_replaces_the_generated_one()
    {
        Guid g = Guid.Parse("01927c4e-1111-7000-8000-000000000000");
        ShortKey key = ShortKey.From(g);
        key.ToString().Should().Be("01927c4e");
        key.ToString(null, null).Should().Be("01927c4e");
        Span<byte> utf8 = stackalloc byte[16];
        key.TryFormat(utf8, out int written).Should().BeTrue();
        Encoding.UTF8.GetString(utf8[..written]).Should().Be("01927c4e");
        JsonSerializer.Serialize(key).Should().Be("\"" + g + "\"", "JSON writes the value, not the display text");
    }

    [Fact]
    public void Json_by_reflection_and_source_generation_agree()
    {
        Guid g = Guid.Parse("01927c4e-1111-7000-8000-000000000000");
        var envelope = new Envelope(CustomerId.From(42), GenShelfCode.From("a1"), OrderId.From(g), Weight.From(1.50m),
            Day.From(new DateOnly(2026, 12, 9)), Enabled.From(true), Level.From(7), Ticket.From(ulong.MaxValue),
            new Dictionary<CustomerId, int> { [CustomerId.From(42)] = 1 }, null);
        const string expected = """{"Customer":42,"Shelf":"A1","Order":"01927c4e-1111-7000-8000-000000000000","Weight":1.50,"Day":"2026-12-09","Enabled":true,"Level":7,"Ticket":18446744073709551615,"Counts":{"42":1},"Missing":null}""";

        JsonSerializer.Serialize(envelope).Should().Be(expected);
        JsonSerializer.Serialize(envelope, ValuesJson.Default.Envelope).Should().Be(expected);

        var read = JsonSerializer.Deserialize(expected, ValuesJson.Default.Envelope)!;
        read.Customer.Should().Be(envelope.Customer);
        read.Shelf.Should().Be(envelope.Shelf);
        read.Order.Should().Be(envelope.Order);
        read.Weight.Should().Be(envelope.Weight);
        read.Day.Should().Be(envelope.Day);
        read.Ticket.Should().Be(envelope.Ticket);
        read.Counts.Should().ContainKey(CustomerId.From(42));
        read.Missing.Should().BeNull();
        JsonSerializer.Deserialize<Envelope>(expected)!.Level.Should().Be(Level.From(7));
    }

    [Theory]
    [InlineData("""{"Customer":-1}""")]
    [InlineData("""{"Customer":"42"}""")]
    [InlineData("""{"Customer":null}""")]
    [InlineData("""{"Shelf":"b 7"}""")]
    [InlineData("""{"Level":300}""")]
    [InlineData("""{"Order":"not a guid"}""")]
    [InlineData("""{"Day":"09/12/2026"}""")]
    public void Json_refuses_invalid_values(string json)
    {
        Action act = () => JsonSerializer.Deserialize<Partial>(json);
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Json_reads_the_empty_value_of_a_value_object_unchecked()
    {
        JsonSerializer.Deserialize<CustomerId>("0").IsEmpty.Should().BeTrue();
        JsonSerializer.Deserialize<Sku>("\"\"").Should().Be(default(Sku));
        JsonSerializer.Deserialize<OrderId>("\"\"").IsEmpty.Should().BeTrue();
        JsonSerializer.Deserialize<CustomerId>("\"7\"", new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString })
            .Value.Should().Be(7);
    }

    [Fact]
    public void From_format_parse_and_log_do_not_allocate()
    {
        Span<char> chars = stackalloc char[64];
        Span<byte> bytes = stackalloc byte[64];
        Span<byte> log = stackalloc byte[256];
        Guid g = Guid.CreateVersion7();
        long sum = 0;

        void Round(Span<char> chars, Span<byte> bytes, Span<byte> log)
        {
            CustomerId id = CustomerId.From(42);
            id.TryFormat(chars, out int n);
            CustomerId.TryParse(chars[..n], null, out CustomerId back);
            OrderId order = OrderId.From(g);
            order.TryFormat(bytes, out int b);
            OrderId.TryParse(bytes[..b], null, out _);
            Weight w = Weight.From(1.5m) + Weight.From(2m);
            w.TryFormat(chars, out _);
            Sku sku = Sku.From("AB");
            sku.TryFormat(bytes, out _);
            Day.From(new DateOnly(2026, 12, 9)).TryFormat(bytes, out _);
            var writer = new LogWriter(log);
            writer.Write(0, id);
            writer.Write(1, sku);
            sum += back.Value + (id == back ? 1 : 0);
        }

        for (int i = 0; i < 20_000; i++) Round(chars, bytes, log);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++) Round(chars, bytes, log);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        allocated.Should().Be(0);
        sum.Should().BePositive();
    }

    private sealed record Partial(CustomerId Customer, GenShelfCode Shelf, Level Level, OrderId Order, Day Day);

    private static TSelf Sum<TSelf>(IEnumerable<TSelf> values) where TSelf : System.Numerics.IAdditionOperators<TSelf, TSelf, TSelf>, System.Numerics.IAdditiveIdentity<TSelf, TSelf>
    {
        TSelf total = TSelf.AdditiveIdentity;
        foreach (TSelf value in values) total += value;
        return total;
    }

    private static string Format<T>(T value) where T : ISpanFormattable
    {
        Span<char> buffer = stackalloc char[64];
        value.TryFormat(buffer, out int written, default, null).Should().BeTrue();
        return buffer[..written].ToString();
    }

    private static string Utf8RoundTrip<T>(T value) where T : IUtf8SpanFormattable, IUtf8SpanParsable<T>, IEquatable<T>
    {
        Span<byte> buffer = stackalloc byte[64];
        value.TryFormat(buffer, out int written, default, null).Should().BeTrue();
        T.TryParse(buffer[..written], null, out T back).Should().BeTrue();
        back.Should().Be(value);
        return Encoding.UTF8.GetString(buffer[..written]);
    }

    private static LogField Next(ref LogFieldReader reader, LogValueKind kind)
    {
        reader.TryRead(out LogField entry).Should().BeTrue();
        entry.Kind.Should().Be(kind);
        return entry;
    }
}
