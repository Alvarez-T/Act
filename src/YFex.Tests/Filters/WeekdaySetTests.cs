using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Filters;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Tests.Filters;

/// <summary>A filter over a weekday or a day picked from a range (filters ⚑FL30, 03 §4).</summary>
public readonly partial struct ShiftDayFilter : IFilterUnion<WeekdaySet, ValueRange<int>>;

/// <summary>Days of the week (filters ⚑FL30, 03 §4; time T-P6): every one of the 256 values, so the laws are exhaustive.</summary>
public class WeekdaySetTests
{
    private static readonly WeekdaySet[] All = Enumerable.Range(0, 256).Select(Value).ToArray();

    // Every value: the seven day bits and the empties bit, built through the public API.
    private static WeekdaySet Value(int bits)
    {
        var days = Enumerable.Range(0, 7).Where(d => (bits & (1 << d)) != 0).Select(d => (DayOfWeek)d).ToArray();
        WeekdaySet set = days.Length == 0 ? WeekdaySet.Nothing : WeekdaySet.Of(days);
        return (bits & 0x80) != 0 ? set | Filter.Empty : set;
    }

    [Fact]
    public void Every_value_is_distinct()
        => Assert.Equal(256, All.Distinct().Count());

    [Fact]
    public void Default_is_no_filter_and_the_identity_of_intersection()
    {
        WeekdaySet none = default;

        Assert.True(none.IsUnrestricted);
        Assert.Equal(WeekdaySet.Unrestricted, none);
        Assert.True(none.AcceptsEmpty);
        Assert.Equal(7, none.Count);
        foreach (var a in All) Assert.Equal(a, a & none);
        Assert.Equal(none, (WeekdaySet)Filter.Empty | Filter.NotEmpty);
    }

    [Fact]
    public void Algebra_laws_hold_for_every_pair()
    {
        foreach (var a in All)
        {
            Assert.Equal(a, a & a);
            Assert.Equal(a, a | a);
            Assert.True((a & !a).AllowsNothing);
            Assert.True((a | !a).IsUnrestricted);
            Assert.Equal(a, !!a);
            foreach (var b in All)
            {
                Assert.Equal(a & b, b & a);
                Assert.Equal(a.Covers(b), (a & b) == b);
                Assert.True(WeekdaySet.TryIntersect(a, b, out var both));
                Assert.Equal(a & b, both);
                foreach (var day in Enum.GetValues<DayOfWeek>())
                {
                    Assert.Equal(a.Matches(day) && b.Matches(day), (a & b).Matches(day));
                    Assert.Equal(a.Matches(day) || b.Matches(day), (a | b).Matches(day));
                }
            }
        }
    }

    [Fact]
    public void Named_sets_and_collection_expressions()
    {
        WeekdaySet listed = [DayOfWeek.Saturday, DayOfWeek.Sunday];
        WeekdaySet empty = [];

        Assert.Equal(WeekdaySet.Weekend, listed);
        Assert.True(empty.IsUnrestricted);
        Assert.Equal(WeekdaySet.MondayToFriday, !WeekdaySet.Weekend & Filter.NotEmpty);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Friday], Days(WeekdaySet.Of(DayOfWeek.Friday, DayOfWeek.Monday)));
        Assert.True(WeekdaySet.Of().AllowsNothing);
        Assert.False(WeekdaySet.Weekend.AcceptsEmpty);
        Assert.True(WeekdaySet.Weekend.Contains(DayOfWeek.Sunday));
        Assert.False(WeekdaySet.Weekend.Matches((DayOfWeek)9));
        Assert.Equal(WeekdaySet.Of(DayOfWeek.Monday), (WeekdaySet)DayOfWeek.Monday);
        Assert.Throws<ArgumentOutOfRangeException>(() => WeekdaySet.Of((DayOfWeek)7));
    }

    private static List<DayOfWeek> Days(WeekdaySet set)
    {
        var days = new List<DayOfWeek>();
        foreach (var day in set) days.Add(day);
        return days;
    }

    public static TheoryData<string, string> Texts => new()
    {
        { "", "" },
        { "sat,sun", "sat,sun" },
        { " SUN , sat ", "sat,sun" },
        { "mon,fri|empty", "mon,fri|empty" },
        { "empty", "empty" },
        { "!empty", "!empty" },
        { "nothing", "nothing" },
        { "mon,tue,wed,thu,fri,sat,sun", "!empty" },
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public void Text_reads_loosely_and_writes_one_spelling(string text, string written)
    {
        Assert.True(WeekdaySet.TryParse(text, CultureInfo.InvariantCulture, out var set, out var problem));
        Assert.Equal(FilterProblem.None, problem);
        Assert.Equal(written, set.ToString());
    }

    [Theory]
    [InlineData("sat,funday")]
    [InlineData("sat,,sun")]
    [InlineData("|empty")]
    [InlineData("saturday")]
    public void Unknown_text_is_malformed(string text)
    {
        Assert.False(WeekdaySet.TryParse(text, CultureInfo.InvariantCulture, out _, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
    }

    [Fact]
    public void Every_value_round_trips_through_text_utf8_json_and_FilterSpec()
    {
        var utf8 = new byte[64];
        foreach (var a in All)
        {
            var text = a.ToString();
            Assert.Equal(a, WeekdaySet.Parse(text, CultureInfo.InvariantCulture));
            Assert.True(a.TryFormat(utf8, out var written, default, null));
            Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
            Assert.Equal(a, WeekdaySet.Parse(utf8.AsSpan(0, written), null));
            Assert.Equal(a, JsonSerializer.Deserialize<WeekdaySet>(JsonSerializer.Serialize(a)));
            var spec = a.ToFilterSpec("Day");
            if (spec is null) Assert.True(a.IsUnrestricted);
            else
            {
                Assert.True(WeekdaySet.TryFromFilterSpec(spec, out var back, out var problem), $"{a}: {problem}");
                Assert.Equal(a, back);
            }
        }
    }

    public static TheoryData<string, string> Json => new()
    {
        { "null", "" },
        { """{"weekdays":["sat","sun"]}""", "sat,sun" },
        { """{"weekdays":["mon"],"empty":true}""", "mon|empty" },
        { """{"empty":"only"}""", "empty" },
        { """{"empty":false}""", "!empty" },
        { """{"nothing":true}""", "nothing" },
        { """{"weekdays":[]}""", "nothing" },
    };

    [Theory]
    [MemberData(nameof(Json))]
    public void Json_has_the_shapes_of_03_and_05(string json, string text)
    {
        var set = JsonSerializer.Deserialize<WeekdaySet>(json);

        Assert.Equal(text, set.ToString());
        if (json != """{"weekdays":[]}""") Assert.Equal(json, JsonSerializer.Serialize(set));
    }

    [Theory]
    [InlineData("""["sat"]""")]
    [InlineData("""{"weekdays":["saturday"]}""")]
    [InlineData("""{"days":["sat"]}""")]
    [InlineData("""{"nothing":true,"weekdays":["sat"]}""")]
    public void Wrong_json_is_a_filter_problem(string json)
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<WeekdaySet>(json));
        Assert.Equal(FilterProblem.Malformed, e.Problem);
    }

    [Fact]
    public void Term_and_spec_are_a_set_of_DayOfWeek()
    {
        var weekend = WeekdaySet.Weekend;
        var asSet = ValueSet.In(DayOfWeek.Saturday, DayOfWeek.Sunday);

        Assert.Equal(asSet.ToTerm(), weekend.ToTerm());
        var expected = asSet.ToFilterSpec("Day")!;
        var spec = weekend.ToFilterSpec("Day")!;
        Assert.Equal(expected.Operator, spec.Operator);
        Assert.Equal(expected.Values, spec.Values);
        Assert.Equal(new FilterTerm.All(true), default(WeekdaySet).ToTerm());
        Assert.Null(default(WeekdaySet).ToFilterSpec("Day"));
        Assert.True(WeekdaySet.TryFromFilterSpec(new FilterSpec("Day", FilterOperator.NotEquals) { Value = "Friday" }, out var notFriday, out _));
        Assert.Equal(!WeekdaySet.Of(DayOfWeek.Friday) & Filter.NotEmpty, notFriday);
        Assert.True(WeekdaySet.TryFromFilterSpec(new FilterSpec("Day", FilterOperator.Rule) { Value = "sat,sun" }, out var rule, out _));
        Assert.Equal(weekend, rule);
        Assert.False(WeekdaySet.TryFromFilterSpec(new FilterSpec("Day", FilterOperator.Between), out _, out var problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
    }

    [Fact]
    public void Hash_is_XXH64_of_version_tag_and_the_rejected_bits()
    {
        // Persisted (cache keys, saved views): FilterTypeTag.WeekdaySet is 5, never renumbered (FilterHash).
        for (var bits = 0; bits < 256; bits++)
        {
            var value = All[bits];
            var capture = new ArrayBufferWriter<byte>();
            var hash = StableHash64.Create(0, capture);
            value.AppendTo(ref hash);
            Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
            Assert.Equal(3, capture.WrittenCount);
            Assert.Equal([1, 5], capture.WrittenSpan[..2].ToArray());
        }
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 5, 0]), Hash(default));
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 5, 0b1011_1110]), Hash(WeekdaySet.Weekend));
    }

    private static ulong Hash(WeekdaySet value)
    {
        var hash = StableHash64.Create();
        value.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var set = WeekdaySet.MondayToFriday;
        var count = 0;
        for (var i = 0; i < 20_000; i++) count += Scan(set, i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20_000; i++) count += Scan(set, i);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(count > 0);
    }

    private static int Scan(WeekdaySet set, int i)
    {
        var day = (DayOfWeek)(i % 7);
        var hits = set.Matches(day) ? 1 : 0;
        foreach (var listed in set) hits += (int)listed;
        return hits + ((set & WeekdaySet.Weekend).AllowsNothing ? 1 : 0);
    }

    [Theory]
    [InlineData("""{"Day":{"weekdays":["sat"]}}""", "weekdays sat")]
    [InlineData("""{"Day":{">=":1}}""", "range 1..")]
    [InlineData("""{"Day":3}""", "range 3")]
    [InlineData("""{"Day":{"nothing":true}}""", "weekdays nothing")]
    public void A_union_tells_weekdays_from_a_range_by_their_shapes(string json, string expected)
    {
        var read = JsonSerializer.Deserialize<ShiftSearch>(json)!;

        var got = read.Day switch
        {
            NoFilter => "none",
            WeekdaySet days => "weekdays " + days,
            ValueRange<int> range => "range " + (range.HasLow && range.HasHigh && range.Low == range.High ? range.Low.ToString(CultureInfo.InvariantCulture) : range.ToString()),
        };
        Assert.Equal(expected, got);
        Assert.Equal(read, JsonSerializer.Deserialize<ShiftSearch>(JsonSerializer.Serialize(read)));
    }

    public sealed record ShiftSearch
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public ShiftDayFilter Day { get; init; }
    }
}
