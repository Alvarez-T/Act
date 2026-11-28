using System.Globalization;
using System.Text.Json;

namespace YFex.Tests;

/// <summary>ISO 3166-1 <see cref="Country"/>: codes, parsing, JSON (gallery review 2026-11-28, value-inputs ⚑VI16).</summary>
public class CountryTests
{
    [Fact]
    public void Members_are_the_alpha2_codes_with_the_iso_numbers()
    {
        CountryExtensions.All.Should().HaveCount(249);
        CountryExtensions.All.Select(static c => c.ToString()).Should().BeInAscendingOrder(StringComparer.Ordinal);
        ((int)Country.BR).Should().Be(76);
        Country.BR.Alpha3.Should().Be("BRA");
        Country.US.NumericCode.Should().Be(840);
        Country.AQ.Alpha3.Should().Be("ATA");
        default(Country).IsAssigned.Should().BeFalse();
        default(Country).Alpha2.Should().BeEmpty();
    }

    [Fact]
    public void Codes_agree_with_dotnet_region_data()
    {
        // .NET knows most countries (not every territory); where it does, both codes must match.
        var checkedCount = 0;
        foreach (var country in CountryExtensions.All)
        {
            RegionInfo region;
            try { region = new RegionInfo(country.Alpha2); }
            catch (ArgumentException) { continue; }
            region.TwoLetterISORegionName.Should().Be(country.Alpha2);
            region.ThreeLetterISORegionName.Should().Be(country.Alpha3, country.Alpha2);
            checkedCount++;
        }
        checkedCount.Should().BeGreaterThan(100);
    }

    [Theory]
    [InlineData("BR", Country.BR)]
    [InlineData(" br ", Country.BR)]
    [InlineData("BRA", Country.BR)]
    [InlineData("bra", Country.BR)]
    [InlineData("076", Country.BR)]
    [InlineData("76", Country.BR)]
    [InlineData("PRT", Country.PT)]
    public void A_country_reads_from_either_code_or_its_number(string text, Country expected)
    {
        Country.TryParseCountry(text, out var country).Should().BeTrue();
        country.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("XK")]
    [InlineData("EU")]
    [InlineData("ZZZ")]
    [InlineData("999")]
    [InlineData("Brazil")]
    public void Anything_else_is_not_a_country(string text) => Country.TryParseCountry(text, out _).Should().BeFalse();

    [Fact]
    public void Json_is_the_alpha2_code()
    {
        JsonSerializer.Serialize(Country.BR).Should().Be("\"BR\"");
        JsonSerializer.Deserialize<Country>("\"BRA\"").Should().Be(Country.BR);
        JsonSerializer.Deserialize<Country>("76").Should().Be(Country.BR);
        JsonSerializer.Serialize(new Dictionary<Country, int> { [Country.PT] = 1 }).Should().Be("{\"PT\":1}");
        var act = () => JsonSerializer.Deserialize<Country>("\"XX\"");
        act.Should().Throw<JsonException>();
    }
}
