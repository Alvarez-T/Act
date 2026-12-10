using System.Text;
using System.Text.Json;
using YFex.Diagnostics;
using YFex.Tests.Values.Formats;

namespace YFex.Tests.Values;

/// <summary>VO-P5: <see cref="PrimitiveFormatAttribute"/> read by YFex.Values.Generator and the JSON converter (⚑VO20).</summary>
public sealed class GeneratedFormatTests
{
    private static readonly Guid s_device = Guid.Parse("01927c4e-1111-7000-8000-00000000abcd");

    [Fact]
    public void Each_style_formats_its_declared_text()
    {
        ComPort.From(7).ToString().Should().Be("COM7");
        VendorId.From(0x0403).ToString().Should().Be("VID_0403");
        VendorId.From(0xABCDE & 0xFFFF).ToString().Should().Be("VID_BCDE");
        Offset.From(-1).ToString().Should().Be("FFFFFFFF", "a signed hex value is its two's complement");
        Offset.From(255).ToString().Should().Be("FF");
        Lane.From(7).ToString().Should().Be("L007");
        Lane.From(-12).ToString().Should().Be("L-012");
        Lane.From(12345).ToString().Should().Be("L12345", "Digits is a minimum");
        OrderCode.From("A1").ToString().Should().Be("ORD-A1");
        DeviceKey.From(s_device).ToString().Should().Be("dev:" + s_device.ToString("D"));
        ReleaseDay.From(new DateOnly(2026, 12, 9)).ToString().Should().Be("R2026-12-09");
        Fee.From(1.50m).ToString().Should().Be("R$1.50");
        BuildNumber.From(1_234_567).ToString().Should().Be("1,234,567");
        $"{ComPort.From(3)}|{VendorId.From(0x10C4)}".Should().Be("COM3|VID_10C4");
    }

    [Fact]
    public void An_empty_value_writes_nothing()
    {
        default(ComPort).ToString().Should().BeEmpty();
        default(OrderCode).ToString().Should().BeEmpty();
        default(HardwareId).ToString().Should().BeEmpty();
        Span<char> chars = stackalloc char[8];
        default(ComPort).TryFormat(chars, out int written).Should().BeTrue();
        written.Should().Be(0);
    }

    [Fact]
    public void Another_format_writes_the_value_alone()
    {
        VendorId.From(0x0403).ToString("x", null).Should().Be("403");
        VendorId.From(0x0403).ToString("D", null).Should().Be("1027");
        ComPort.From(7).ToString("D3", null).Should().Be("007");
        $"{Lane.From(7):D5}".Should().Be("00007");
    }

    [Theory]
    [InlineData("VID_0403", 0x0403)]
    [InlineData("vid_0403", 0x0403)]
    [InlineData("Vid_403", 0x0403)]
    [InlineData("0403", 0x0403)]
    [InlineData("0x403", 0x0403)]
    [InlineData("VID_0X403", 0x0403)]
    [InlineData("  VID_ffff ", 0xFFFF)]
    public void Hex_parses_with_or_without_prefix_in_any_case(string text, int expected)
    {
        VendorId.Parse(text).Value.Should().Be((ushort)expected);
        VendorId.Parse(text.AsSpan()).Value.Should().Be((ushort)expected);
        VendorId.Parse(Encoding.UTF8.GetBytes(text)).Value.Should().Be((ushort)expected);
    }

    [Theory]
    [InlineData("VID_")]
    [InlineData("VID_-1")]
    [InlineData("VID_10000")]
    [InlineData("VID_ 403")]
    [InlineData("PID_0403")]
    [InlineData("0x")]
    [InlineData("")]
    public void Hex_refuses_other_text(string text)
    {
        VendorId.TryParse(text, null, out _).Should().BeFalse();
        VendorId.TryParse(Encoding.UTF8.GetBytes(text), null, out _).Should().BeFalse();
    }

    [Fact]
    public void Decimal_text_with_prefix_and_digits_reads_back()
    {
        ComPort.Parse("COM7").Should().Be(ComPort.From(7));
        ComPort.Parse("com7").Should().Be(ComPort.From(7));
        ComPort.Parse("7").Should().Be(ComPort.From(7));
        ComPort.Parse(" COM12 ").Should().Be(ComPort.From(12));
        ComPort.TryParse("COM", null, out _).Should().BeFalse("text that is only the prefix is refused");
        ComPort.TryParse("COM0", null, out _).Should().BeFalse("IsValid still applies");
        ComPort.TryParse("COM+", null, out _).Should().BeFalse();
        ComPort.TryParse("", null, out ComPort empty).Should().BeTrue();
        empty.IsEmpty.Should().BeTrue();
        Lane.Parse("L007").Value.Should().Be(7);
        Lane.Parse("L7").Value.Should().Be(7, "padding is not required");
        Lane.Parse("L-012").Value.Should().Be(-12);
        Offset.Parse("FFFFFFFF").Value.Should().Be(-1);
        Fee.Parse("r$1.50").Value.Should().Be(1.50m);
        ReleaseDay.Parse("R2026-12-09").Value.Should().Be(new DateOnly(2026, 12, 9));
        ReleaseDay.Parse("2026-12-09").Value.Should().Be(new DateOnly(2026, 12, 9));
        DeviceKey.Parse("DEV:" + s_device).Value.Should().Be(s_device);
        DeviceKey.Parse(s_device.ToString()).Value.Should().Be(s_device);
        BuildNumber.Parse("1,234,567").Value.Should().Be(1_234_567UL);
    }

    [Fact]
    public void Every_style_round_trips_through_UTF16_and_UTF8()
    {
        RoundTrip(ComPort.From(4096)).Should().Be("COM4096");
        RoundTrip(VendorId.From(0x0403)).Should().Be("VID_0403");
        RoundTrip(Offset.From(int.MinValue)).Should().Be("80000000");
        RoundTrip(Lane.From(-7)).Should().Be("L-007");
        RoundTrip(OrderCode.From("ZÉ9")).Should().Be("ORD-ZÉ9");
        RoundTrip(DeviceKey.From(s_device)).Should().Be("dev:" + s_device);
        RoundTrip(ReleaseDay.From(new DateOnly(1, 1, 1))).Should().Be("R0001-01-01");
        RoundTrip(Fee.From(-0.01m)).Should().Be("R$-0.01");
    }

    [Fact]
    public void Hand_written_text_reads_from_UTF8_through_the_hand_written_parse()
    {
        RoundTrip(PackedVersion.From((3UL << 32) | 14)).Should().Be("3.14");
        PackedVersion.Parse("10.2"u8).Value.Should().Be((10UL << 32) | 2, "VO24: the UTF-8 text goes to the hand-written parse, not to ulong");
        string padded = new string(' ', 300) + "1.2";
        PackedVersion.TryParse(Encoding.UTF8.GetBytes(padded), null, out PackedVersion pooled).Should().BeTrue("text past the stack buffer is transcoded into a pooled one");
        pooled.Should().Be(PackedVersion.Parse("1.2"));
        PackedVersion.TryParse("1.x"u8, null, out _).Should().BeFalse();
        PackedVersion.TryParse([0xFF, 0x31], null, out _).Should().BeFalse("ill-formed UTF-8");
        JsonSerializer.Deserialize<PackedVersion>("\"7.1\"").Should().Be(PackedVersion.Parse("7.1"));
    }

    [Fact]
    public void TryParse_without_a_provider_reads_the_same_text()
    {
        ComPort.TryParse("com3", out ComPort port).Should().BeTrue();
        port.Should().Be(ComPort.From(3));
        VendorId.TryParse("vid_0403".AsSpan(), out VendorId vendor).Should().BeTrue();
        VendorId.TryParse("VID_0403"u8, out VendorId fromUtf8).Should().BeTrue();
        fromUtf8.Should().Be(vendor);
        HardwareId.TryParse((string?)null, out _).Should().BeFalse();
        OrderCode.TryParse("ORD-A1", out OrderCode order).Should().BeTrue();
        order.Value.Should().Be("A1");
        PackedVersion.TryParse("1.2"u8, out PackedVersion version).Should().BeTrue();
        version.Should().Be(PackedVersion.Parse("1.2"));
        BuildNumber.TryParse("1,234", out BuildNumber build).Should().BeTrue();
        build.Value.Should().Be(1234UL);
        Lane.TryParse("nope", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("#ab-12", true)]
    [InlineData("  #AB-12 ", true)]
    [InlineData("ab-12", false)]
    [InlineData("#", false)]
    [InlineData("", false)]
    public void String_text_reads_through_the_hand_written_parse_like_span_UTF8_and_JSON(string text, bool valid)
    {
        // ⚑VO27: before, the generated string TryParse went to From, so "ab-12" was a value and "#ab-12" kept its '#'.
        bool fromSpan = TicketCode.TryParse(text.AsSpan(), null, out TicketCode spanValue);
        fromSpan.Should().Be(valid);

        TicketCode.TryParse(text, null, out TicketCode stringValue).Should().Be(fromSpan);
        TicketCode.TryParse(text, out TicketCode noProvider).Should().Be(fromSpan);
        TicketCode.TryParse(text.AsSpan(), out TicketCode spanNoProvider).Should().Be(fromSpan);
        TicketCode.TryParse(Encoding.UTF8.GetBytes(text), null, out TicketCode utf8Value).Should().Be(fromSpan);
        TicketCode.TryParse(Encoding.UTF8.GetBytes(text), out TicketCode utf8NoProvider).Should().Be(fromSpan);
        string json = JsonSerializer.Serialize(text);
        Func<TicketCode> byReflection = () => JsonSerializer.Deserialize<TicketCode>(json);
        Func<TicketCode> bySourceGeneration = () => JsonSerializer.Deserialize(json, FormatJson.Default.TicketCode);
        Func<Dictionary<TicketCode, int>> asKey = () => JsonSerializer.Deserialize("{" + json + ":1}", FormatJson.Default.DictionaryTicketCodeInt32)!;
        Func<TicketCode> parse = () => TicketCode.Parse(text);
        if (!valid)
        {
            byReflection.Should().Throw<JsonException>();
            bySourceGeneration.Should().Throw<JsonException>();
            asKey.Should().Throw<JsonException>();
            parse.Should().Throw<FormatException>();
            return;
        }
        spanValue.Value.Should().Be("AB-12");
        new[] { stringValue, noProvider, spanNoProvider, utf8Value, utf8NoProvider, parse(), byReflection(), bySourceGeneration() }
            .Should().AllBeEquivalentTo(spanValue);
        asKey().Should().ContainKey(spanValue);
        spanValue.ToString().Should().Be("#AB-12");
        JsonSerializer.Serialize(spanValue).Should().Be("\"#AB-12\"");
    }

    [Fact]
    public void A_too_short_destination_writes_nothing()
    {
        Span<char> chars = stackalloc char[6];
        Span<byte> bytes = stackalloc byte[6];
        VendorId.From(0x0403).TryFormat(chars, out int c).Should().BeFalse();
        c.Should().Be(0);
        VendorId.From(0x0403).TryFormat(bytes, out int b).Should().BeFalse();
        b.Should().Be(0);
        OrderCode.From("ABC").TryFormat(chars, out c).Should().BeFalse();
        OrderCode.From("ABC").TryFormat(bytes, out b).Should().BeFalse();
        OrderCode.From("AB").TryFormat(chars, out c).Should().BeTrue();
        c.Should().Be(6);
    }

    [Fact]
    public void A_string_prefix_is_not_part_of_the_value()
    {
        OrderCode code = OrderCode.Parse("ord-A1");
        code.Value.Should().Be("A1");
        ((string)code).Should().Be("A1");
        OrderCode.Parse("A1").Should().Be(code);
        OrderCode.Parse("ORD-ORD-1").Value.Should().Be("ORD-1", "the prefix is removed once");
        OrderCode.TryParse("ORD-", null, out _).Should().BeFalse();
        OrderCode.TryParse("ORD-ABCDEF", null, out OrderCode six).Should().BeTrue("MaxLength counts the value without the prefix");
        six.Value.Should().HaveLength(6);
        OrderCode.TryParse("ORD-ABCDEFG", null, out _).Should().BeFalse();
        OrderCode.Parse("ORD-A1".AsSpan()).Should().Be(code);
        OrderCode.Parse("ord-A1"u8).Should().Be(code);
    }

    [Fact]
    public void Ignoring_case_covers_equality_hash_and_order()
    {
        HardwareId upper = HardwareId.From(@"USB\VID_10C4&PID_EA60");
        HardwareId lower = HardwareId.From(@"usb\vid_10c4&pid_ea60");
        (upper == lower).Should().BeTrue();
        upper.Equals(lower).Should().BeTrue();
        upper.GetHashCode().Should().Be(lower.GetHashCode());
        upper.CompareTo(lower).Should().Be(0);
        (HardwareId.From("a") < HardwareId.From("B")).Should().BeTrue("ordinal would put 'B' first");
        new HashSet<HardwareId> { upper, lower }.Should().ContainSingle();
        lower.Value.Should().Be(@"usb\vid_10c4&pid_ea60", "Value keeps the case it was given");
        lower.ToString().Should().Be(lower.Value);
        (HardwareId.From("a") == HardwareId.From("b")).Should().BeFalse();
    }

    [Fact]
    public void Json_writes_the_text_by_reflection_and_source_generation()
    {
        var envelope = new FormatEnvelope(ComPort.From(7), VendorId.From(0x0403), Offset.From(-1), Lane.From(7),
            HardwareId.From("USB\\X"), OrderCode.From("A1"), DeviceKey.From(s_device), ReleaseDay.From(new DateOnly(2026, 12, 9)),
            Fee.From(1.50m), BuildNumber.From(1_234_567),
            new Dictionary<VendorId, int> { [VendorId.From(0x10C4)] = 2 },
            new Dictionary<OrderCode, int> { [OrderCode.From("B2")] = 3 });
        string expected = """{"Port":"COM7","Vendor":"VID_0403","Offset":"FFFFFFFF","Lane":"L007","Hardware":"USB\\X","Order":"ORD-A1","Device":"dev:DEVICE","Release":"R2026-12-09","Fee":"R$1.50","Build":"1,234,567","Counts":{"VID_10C4":2},"Orders":{"ORD-B2":3}}"""
            .Replace("DEVICE", s_device.ToString());

        JsonSerializer.Serialize(envelope).Should().Be(expected);
        JsonSerializer.Serialize(envelope, FormatJson.Default.FormatEnvelope).Should().Be(expected);

        foreach (var read in new[] { JsonSerializer.Deserialize<FormatEnvelope>(expected)!, JsonSerializer.Deserialize(expected, FormatJson.Default.FormatEnvelope)! })
        {
            read.Port.Should().Be(envelope.Port);
            read.Vendor.Should().Be(envelope.Vendor);
            read.Offset.Should().Be(envelope.Offset);
            read.Lane.Should().Be(envelope.Lane);
            read.Hardware.Should().Be(envelope.Hardware);
            read.Order.Should().Be(envelope.Order);
            read.Device.Should().Be(envelope.Device);
            read.Release.Should().Be(envelope.Release);
            read.Fee.Should().Be(envelope.Fee);
            read.Build.Should().Be(envelope.Build);
            read.Counts.Should().ContainKey(VendorId.From(0x10C4));
            read.Orders.Should().ContainKey(OrderCode.From("B2"));
        }
    }

    [Fact]
    public void Json_reads_the_text_in_any_accepted_form()
    {
        JsonSerializer.Deserialize<VendorId>("\"vid_403\"").Should().Be(VendorId.From(0x0403));
        JsonSerializer.Deserialize<VendorId>("\"0x403\"").Should().Be(VendorId.From(0x0403));
        JsonSerializer.Deserialize<ComPort>("\"7\"").Should().Be(ComPort.From(7));
        JsonSerializer.Deserialize<ComPort>("\"\"").IsEmpty.Should().BeTrue();
        JsonSerializer.Deserialize<OrderCode>("\"A1\"").Should().Be(OrderCode.From("A1"));
        JsonSerializer.Deserialize<VendorId>("\"\\u0056ID_0403\"").Should().Be(VendorId.From(0x0403), "escaped text is unescaped first");
        JsonSerializer.Deserialize<HardwareId>("\"" + new string('x', 300) + "\"").Value.Should().HaveLength(300);
    }

    [Theory]
    [InlineData("7")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("\"COM\"")]
    [InlineData("\"COM0\"")]
    [InlineData("\"LPT1\"")]
    public void Json_refuses_numbers_and_other_text(string json)
    {
        Action act = () => JsonSerializer.Deserialize<ComPort>(json);
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Json_of_long_text_falls_back_to_a_string()
    {
        Func<VendorId> act = () => JsonSerializer.Deserialize<VendorId>("\"VID_" + new string('0', 200) + "403\"");
        act.Should().NotThrow("leading zeros are digits the parse accepts").Which.Should().Be(VendorId.From(0x0403));
    }

    [Fact]
    public void The_log_writes_the_declared_text()
    {
        Span<byte> buffer = stackalloc byte[256];
        var w = new LogWriter(buffer);
        w.Write(0, VendorId.From(0x0403));
        w.Write(1, ComPort.From(7));
        w.Write(2, HardwareId.From("usb\\x"));
        w.Write(3, BuildNumber.From(12));

        var r = new LogFieldReader(w.Written);
        Next(ref r, LogValueKind.Text).GetText(out _).ToString().Should().Be("VID_0403");
        Next(ref r, LogValueKind.Text).GetText(out _).ToString().Should().Be("COM7");
        Next(ref r, LogValueKind.Text).GetText(out _).ToString().Should().Be("usb\\x");
        Next(ref r, LogValueKind.UInt64).GetUInt64().Should().Be(12, "no prefix, hex or digits: the value itself");
    }

    [Fact]
    public void The_stored_forms_hold_the_value_without_prefix()
    {
        VendorId.From(0x0403).Value.Should().Be(0x0403);
        OrderCode.Parse("ORD-A1").Value.Should().Be("A1");
        JsonSerializer.Serialize(Generated.CustomerId.From(42)).Should().Be("42", "a value without [PrimitiveFormat] stays a JSON number");
    }

    [Fact]
    public void Format_and_parse_do_not_allocate()
    {
        Span<char> chars = stackalloc char[64];
        Span<byte> bytes = stackalloc byte[64];
        Span<byte> log = stackalloc byte[256];
        HardwareId a = HardwareId.From("USB\\VID_10C4");
        HardwareId b = HardwareId.From("usb\\vid_10c4");
        OrderCode order = OrderCode.From("A1");
        long sum = 0;

        void Round(Span<char> chars, Span<byte> bytes, Span<byte> log)
        {
            VendorId vendor = VendorId.From(0x0403);
            vendor.TryFormat(chars, out int n);
            VendorId.TryParse(chars[..n], null, out VendorId back);
            vendor.TryFormat(bytes, out int u);
            VendorId.TryParse(bytes[..u], null, out VendorId backUtf8);
            ComPort port = ComPort.From(7);
            port.TryFormat(chars, out n);
            ComPort.TryParse(chars[..n], null, out ComPort portBack);
            port.TryFormat(bytes, out u);
            ComPort.TryParse(bytes[..u], null, out _);
            Lane lane = Lane.From(-7);
            lane.TryFormat(chars, out n);
            Lane.TryParse(chars[..n], null, out _);
            Offset.From(-1).TryFormat(bytes, out u);
            Offset.TryParse(bytes[..u], null, out _);
            DeviceKey key = DeviceKey.From(s_device);
            key.TryFormat(chars, out n);
            DeviceKey.TryParse(chars[..n], null, out _);
            key.TryFormat(bytes, out u);
            DeviceKey.TryParse(bytes[..u], null, out _);
            ReleaseDay.From(new DateOnly(2026, 12, 9)).TryFormat(bytes, out u);
            ReleaseDay.TryParse(bytes[..u], null, out _);
            Fee.From(1.5m).TryFormat(chars, out n);
            Fee.TryParse(chars[..n], null, out _);
            order.TryFormat(chars, out _);
            order.TryFormat(bytes, out _);
            PackedVersion packed = PackedVersion.From((3UL << 32) | 14);
            packed.TryFormat(bytes, out u);
            PackedVersion.TryParse(bytes[..u], out _);
            VendorId.TryParse(chars[..4], out _);
            var writer = new LogWriter(log);
            writer.Write(0, vendor);
            writer.Write(1, port);
            sum += back.Value + backUtf8.Value + portBack.Value + (a == b ? 1 : 0) + (a.GetHashCode() == b.GetHashCode() ? 1 : 0);
        }

        for (int i = 0; i < 20_000; i++) Round(chars, bytes, log);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++) Round(chars, bytes, log);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        allocated.Should().Be(0);
        sum.Should().BePositive();
    }

    private static string RoundTrip<T>(T value) where T : ISpanFormattable, ISpanParsable<T>, IUtf8SpanFormattable, IUtf8SpanParsable<T>, IEquatable<T>
    {
        Span<char> chars = stackalloc char[64];
        value.TryFormat(chars, out int n, default, null).Should().BeTrue();
        T.TryParse(chars[..n], null, out var back).Should().BeTrue();
        back.Should().Be(value);
        T.Parse(value.ToString()!, null).Should().Be(value);

        Span<byte> bytes = stackalloc byte[64];
        value.TryFormat(bytes, out int u, default, null).Should().BeTrue();
        T.TryParse(bytes[..u], null, out var backUtf8).Should().BeTrue();
        backUtf8.Should().Be(value);
        Encoding.UTF8.GetString(bytes[..u]).Should().Be(chars[..n].ToString());
        return chars[..n].ToString();
    }

    private static LogField Next(ref LogFieldReader reader, LogValueKind kind)
    {
        reader.TryRead(out LogField entry).Should().BeTrue();
        entry.Kind.Should().Be(kind);
        return entry;
    }
}
