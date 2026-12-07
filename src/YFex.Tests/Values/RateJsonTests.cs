using System.Text.Json;

namespace YFex.Tests.Values;

/// <summary>
/// <see cref="Rate"/> as a generated union (unions UN-P2): JSON is the active case, untagged, and reads back through its
/// own classifier. Before UN-P2 every case failed to read as "ambiguous".
/// </summary>
public sealed class RateJsonTests
{
    public static TheoryData<Rate> Rates =>
    [
        Rate.Percent(Percentual.FromPercentage(5)),
        Rate.Fixed(new Money(7m)),
        default,
    ];

    [Theory]
    [MemberData(nameof(Rates))]
    public void Round_trips_with_default_options(Rate rate)
    {
        var json = JsonSerializer.Serialize(rate, JsonSerializerOptions.Default);

        JsonSerializer.Deserialize<Rate>(json, JsonSerializerOptions.Default).Should().Be(rate);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Round_trips_with_camel_case_names(Rate rate)
    {
        var json = JsonSerializer.Serialize(rate, JsonSerializerOptions.Web);

        JsonSerializer.Deserialize<Rate>(json, JsonSerializerOptions.Web).Should().Be(rate);
    }

    [Fact]
    public void Writes_the_active_case_untagged()
    {
        JsonSerializer.Serialize(default(Rate)).Should().Be("null");
        JsonSerializer.Serialize(Rate.Fixed(new Money(7m))).Should().StartWith("""{"Amount":""");
        JsonSerializer.Serialize(Rate.Percent(Percentual.FromPercentage(5))).Should().StartWith("""{"Percent":""");
    }

    [Theory]
    [InlineData("5")]
    [InlineData("""{"Other":1}""")]
    public void Rejects_JSON_that_is_no_rate(string json)
    {
        var read = () => JsonSerializer.Deserialize<Rate>(json);

        read.Should().Throw<JsonException>();
    }
}
