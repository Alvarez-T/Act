using System.Globalization;
using System.Text.Json;
using YFex.Diagnostics;
using YFex.Installations;
using YFex.Networking;

namespace YFex.Tests.Values;

/// <summary>
/// ⚑VO17 sweep of core single-value types onto <see cref="IPrimitiveValue{TSelf, T}"/>: the text, JSON and raw forms each type
/// had before the move. A change here is a change of a wire or display format.
/// </summary>
public sealed class PrimitiveValueSweepTests
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [Fact]
    public void Length_keeps_metres_text_units_and_json_number()
    {
        Length length = Length.Centimetres(150m);
        length.Metres.Should().Be(1.5m);
        length.ToString(null, Invariant).Should().Be("1.5 m");
        length.ToString("cm", Invariant).Should().Be("150 cm");
        length.ToXmlString().Should().Be("1.5");
        Length.FromMetres(1.23456m).Metres.Should().Be(1.2346m);
        Length.Parse("12in", Invariant).Metres.Should().Be(0.3048m);
        Length.Parse("2", Invariant).Metres.Should().Be(2m);
        ((Length)2.5m).Metres.Should().Be(2.5m);
        Length.MaxValue.Metres.Should().Be(decimal.MaxValue);

        JsonSerializer.Serialize(length).Should().Be("1.50");   // the decimal keeps its scale
        JsonSerializer.Deserialize<Length>("1.23456").Metres.Should().Be(1.2346m);
    }

    [Fact]
    public void Mass_keeps_grams_text_units_and_json_number()
    {
        Mass mass = Mass.Kilograms(3.5m);
        mass.Grams.Should().Be(3500m);
        mass.ToString(null, Invariant).Should().Be("3500 g");
        mass.ToString("kg", Invariant).Should().Be("3.5 kg");
        mass.ToXmlString().Should().Be("3.5");
        Mass.Parse("2 kg", Invariant).Grams.Should().Be(2000m);
        ((Mass)1.00005m).Grams.Should().Be(1.0001m);

        JsonSerializer.Serialize(mass).Should().Be("3500.0");
        JsonSerializer.Deserialize<Mass>("12.5").Grams.Should().Be(12.5m);
    }

    [Fact]
    public void Quantity_keeps_rounding_text_and_raw_value()
    {
        Quantity quantity = 3.12345m;
        quantity.Value.Should().Be(3.1235m);
        quantity.ToString(null, Invariant).Should().Be("3.1235");
        quantity.ToXmlString().Should().Be("3.1235");
        Quantity.Parse("2.5", Invariant).Value.Should().Be(2.5m);
        Span<char> text = stackalloc char[16];
        ((Quantity)7m).TryFormat(text, out int written, default, Invariant).Should().BeTrue();
        text[..written].ToString().Should().Be("7");
        RawValue.From((Quantity)2.5m).TryGet(out Quantity raw).Should().BeTrue();
        raw.Value.Should().Be(2.5m);
    }

    [Fact]
    public void Temperature_keeps_kelvin_text_and_json_number()
    {
        Temperature temperature = Temperature.From(21.5m, TemperatureUnit.Celsius);
        temperature.Kelvin.Should().Be(294.65m);
        temperature.ToString("C", Invariant).Should().Be("21.5°C");
        temperature.ToString("F", Invariant).Should().Be("70.7°F");
        temperature.ToString("K", Invariant).Should().Be("294.65 K");
        Temperature.Parse("70.7°F", Invariant).To(TemperatureUnit.Celsius).Should().BeApproximately(21.5m, 0.001m);
        Temperature.TryParse("-300", Invariant, out _).Should().BeFalse();
        FluentActions.Invoking(() => Temperature.From(-1m, TemperatureUnit.Kelvin)).Should().Throw<ArgumentOutOfRangeException>();

        JsonSerializer.Serialize(temperature).Should().Be("294.65");
        JsonSerializer.Deserialize<Temperature>("273.15").To(TemperatureUnit.Celsius).Should().Be(0m);
    }

    [Fact]
    public void Currency_default_is_BRL_and_json_is_the_code()
    {
        default(Currency).Code.Should().Be("BRL");
        Currency.Parse(" usd ", null).Should().Be(Currency.USD);
        Currency.Parse("BRL", null).Should().Be(Currency.BRL);
        Currency.USD.ToString().Should().Be("USD");
        Currency.TryParse("US", null, out _).Should().BeFalse();

        JsonSerializer.Serialize(Currency.BRL).Should().Be("\"BRL\"");
        JsonSerializer.Serialize(Currency.EUR).Should().Be("\"EUR\"");
        JsonSerializer.Deserialize<Currency>("\"eur\"").Should().Be(Currency.EUR);
        JsonSerializer.Deserialize<Currency>("\"BRL\"").Should().Be(default(Currency));
        FluentActions.Invoking(() => JsonSerializer.Deserialize<Currency>("\"EURO\"")).Should().Throw<JsonException>();
        FluentActions.Invoking(() => JsonSerializer.Deserialize<Currency>("12")).Should().Throw<JsonException>();
        JsonSerializer.Serialize(new Dictionary<Currency, int> { [Currency.USD] = 1 }).Should().Be("{\"USD\":1}");
        JsonSerializer.Deserialize<Dictionary<Currency, int>>("{\"usd\":1}")![Currency.USD].Should().Be(1);
    }

    [Fact]
    public void OperationId_keeps_lower_case_hex_text()
    {
        OperationId.TryParseHex("00000000000011AB", out OperationId id).Should().BeTrue();
        id.Value.Should().Be(0x11ABUL);
        id.ToString().Should().Be("00000000000011ab");
        id.ToString("x", Invariant).Should().Be("00000000000011ab");
        default(OperationId).ToString().Should().Be("0000000000000000");
        default(OperationId).IsEmpty.Should().BeTrue();
        OperationId.TryParseHex("0000000000000000", out _).Should().BeFalse();
        Span<char> small = stackalloc char[8];
        id.TryFormat(small, out int written, default, null).Should().BeFalse();
        written.Should().Be(0);
    }

    // After the move: what the marker adds (From, JSON through the core converter, typed log values).

    [Fact]
    public void Moved_types_are_primitive_values_for_storage_readers()
    {
        Read<Length, decimal>(1.5m).Metres.Should().Be(1.5m);
        Read<Mass, decimal>(2.00005m).Grams.Should().Be(2.0001m);   // From rounds as the factories do
        Read<Quantity, decimal>(3m).Value.Should().Be(3m);
        Read<Temperature, decimal>(300m).Kelvin.Should().Be(300m);
        Read<Currency, string>(" usd ").Should().Be(Currency.USD);
        Read<Currency, string>("BRL").Value.Should().Be("BRL");
        default(Currency).Value.Should().Be("BRL");
        Read<OperationId, ulong>(7UL).Value.Should().Be(7UL);
        Read<MacAddress, ulong>(0x001A_2B3C_4D5EUL).ToString().Should().Be("00:1A:2B:3C:4D:5E");
        Read<BundleKind, string>("rules.data").Name.Should().Be("rules.data");

        Temperature.TryFrom(-0.5m, out _).Should().BeFalse();
        FluentActions.Invoking(() => Temperature.From(-1m)).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => Currency.From("EURO")).Should().Throw<ArgumentException>();

        static TSelf Read<TSelf, T>(T stored) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T> => TSelf.From(stored);
    }

    [Fact]
    public void Quantity_json_is_a_number()
    {
        JsonSerializer.Serialize(Quantity.From(3.5m)).Should().Be("3.5");
        JsonSerializer.Deserialize<Quantity>("2.12345").Value.Should().Be(2.1235m);
        JsonSerializer.Serialize(new Dictionary<Quantity, int> { [Quantity.From(2m)] = 1 }).Should().Be("{\"2\":1}");
    }

    [Fact]
    public void OperationId_json_is_its_hex_text_and_the_empty_id_round_trips()
    {
        OperationId id = OperationId.From(0x11ABUL);
        JsonSerializer.Serialize(id).Should().Be("\"00000000000011ab\"");
        JsonSerializer.Deserialize<OperationId>("\"00000000000011AB\"").Should().Be(id);
        JsonSerializer.Deserialize<OperationId>(JsonSerializer.Serialize(default(OperationId))).IsEmpty.Should().BeTrue();
        OperationId.Parse("00000000000011ab").Should().Be(id);
        OperationId.TryParse("11ab", out _).Should().BeFalse();
        FluentActions.Invoking(() => JsonSerializer.Deserialize<OperationId>("4523")).Should().Throw<JsonException>();
    }

    [Fact]
    public void BundleKind_is_its_name()
    {
        var kind = BundleKind.From("licensing.entitlements");
        kind.Name.Should().Be("licensing.entitlements");
        kind.ToString().Should().Be("licensing.entitlements");
        ((string)kind).Should().Be("licensing.entitlements");
        kind.Should().Be(BundleKind.From("licensing.entitlements"));
        kind.Should().NotBe(BundleKind.From("Licensing.Entitlements"));   // ordinal, as the record compared
        default(BundleKind).IsEmpty.Should().BeTrue();
        default(BundleKind).Name.Should().Be("");
        JsonSerializer.Serialize(kind).Should().Be("\"licensing.entitlements\"");
        JsonSerializer.Deserialize<BundleKind>("\"rules.data\"").Name.Should().Be("rules.data");
    }

    [Fact]
    public void Moved_types_log_as_before()
    {
        Span<byte> buffer = stackalloc byte[1024];
        var w = new LogWriter(buffer);
        w.Write<Temperature>(0, Temperature.From(21.5m, TemperatureUnit.Celsius));
        w.Write<OperationId>(1, OperationId.From(0x11ABUL));
        w.Write<Currency>(2, Currency.USD);
        w.Write<BundleKind>(3, BundleKind.From("rules.data"));
        w.Write<Quantity>(4, Quantity.From(2.5m));

        var r = new LogFieldReader(w.Written);
        Next(ref r, 0, LogValueKind.Text).GetText(out _).ToString().Should().Be("21.5°C");
        Next(ref r, 1, LogValueKind.Text).GetText(out _).ToString().Should().Be("00000000000011ab");
        Next(ref r, 2, LogValueKind.Text).GetText(out _).ToString().Should().Be("USD");
        Next(ref r, 3, LogValueKind.Text).GetText(out _).ToString().Should().Be("rules.data");
        Next(ref r, 4, LogValueKind.Raw).GetRaw().As<Quantity>().Should().Be(Quantity.From(2.5m));
    }

    private static LogField Next(ref LogFieldReader reader, ushort field, LogValueKind kind)
    {
        reader.TryRead(out LogField entry).Should().BeTrue();
        entry.Kind.Should().Be(kind);
        entry.Field.Should().Be(field);
        return entry;
    }
}
