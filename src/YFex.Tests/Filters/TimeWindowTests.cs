using System.Buffers;
using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Filters;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Tests.Filters;

/// <summary>A filter over the time of day or the day of the week, as <c>InstantFilter</c> will hold both (filters 03 §4, §6).</summary>
public readonly partial struct ShiftTimeFilter : IFilterUnion<TimeWindow, WeekdaySet>;

/// <summary>
/// A window in the time of day (filters ⚑FL30, ⚑FL115–FL118, 03 §4): every window with ends on a 4-hour grid, plus any
/// time and no time, each with and without empty fields, so the laws are checked on every pair.
/// </summary>
public class TimeWindowTests
{
    private static readonly int[] GridHours = [0, 4, 8, 12, 16, 20];

    private static readonly TimeWindow[] All = Values().ToArray();

    // Half-hour samples tell every grid window apart; bit 63 is an empty field.
    private const int Samples = 48;
    private const ulong EmptyBit = 1UL << 63;
    private const ulong AllTimes = (1UL << Samples) - 1;

    private static IEnumerable<TimeWindow> Values()
    {
        var windows = new List<TimeWindow> { default, Filter.NotEmpty, Filter.Empty, TimeWindow.Nothing };
        foreach (var start in GridHours)
            foreach (var end in GridHours)
                if (start != end)
                {
                    var window = TimeWindow.Between(new TimeOnly(start, 0), new TimeOnly(end, 0));
                    windows.Add(window);
                    windows.Add(window.OrEmpty());
                }
        return windows;
    }

    private static TimeOnly Sample(int i) => new(i / 2, i % 2 * 30);

    private static ulong Meaning(TimeWindow window)
    {
        ulong bits = window.AcceptsEmpty ? EmptyBit : 0;
        for (var i = 0; i < Samples; i++)
            if (window.Matches(Sample(i))) bits |= 1UL << i;
        return bits;
    }

    // What a window means, worked out without the type: [start, end) on the clock, wrapping past midnight.
    private static bool Inside(int startMinutes, int endMinutes, int minutes)
        => startMinutes < endMinutes ? minutes >= startMinutes && minutes < endMinutes
            : minutes >= startMinutes || minutes < endMinutes;

    [Fact]
    public void Every_value_is_distinct_and_equality_is_meaning()
    {
        Assert.Equal(64, All.Length);
        foreach (var a in All)
            foreach (var b in All)
            {
                Assert.Equal(Meaning(a) == Meaning(b), a == b);
                Assert.Equal(a == b, a.Equals(b));
                if (a == b) Assert.Equal(a.GetHashCode(), b.GetHashCode());
            }
    }

    [Fact]
    public void Matching_follows_the_clock_with_the_start_included_and_the_end_excluded()
    {
        for (var start = 0; start < 24 * 60; start += 45)
            for (var end = 0; end < 24 * 60; end += 50)
            {
                if (start == end) continue;
                var window = TimeWindow.Between(new TimeOnly(start / 60, start % 60), new TimeOnly(end / 60, end % 60));
                for (var minute = 0; minute < 24 * 60; minute += 5)
                    Assert.Equal(Inside(start, end, minute), window.Matches(new TimeOnly(minute / 60, minute % 60)));
                Assert.True(window.Matches(window.Start));
                Assert.False(window.Matches(window.End));
                Assert.Equal(end != 0 && end < start, window.WrapsMidnight);
            }
    }

    [Fact]
    public void Default_is_no_filter_and_the_identity_of_intersection()
    {
        Assert.True(default(TimeWindow).IsUnrestricted);
        Assert.Equal(TimeWindow.Unrestricted, default);
        Assert.True(default(TimeWindow).AcceptsEmpty);
        Assert.False(default(TimeWindow).HasWindow);
        Assert.True(TimeWindow.Nothing.AllowsNothing);
        foreach (var a in All)
        {
            Assert.True(TimeWindow.TryIntersect(a, default, out var both));
            Assert.Equal(a, both);
            Assert.True(TimeWindow.TryIntersect(a, TimeWindow.Nothing, out var none));
            Assert.True(none.AllowsNothing);
        }
    }

    [Fact]
    public void Algebra_laws_hold_for_every_pair()
    {
        var meanings = All.Select(Meaning).ToHashSet();
        foreach (var a in All)
        {
            Assert.Equal((~Meaning(a)) & (AllTimes | EmptyBit), Meaning(!a));
            Assert.Equal(a, !!a);
            Assert.True(a.Covers(a));
            Assert.True(TimeWindow.TryIntersect(a, !a, out var neither));
            Assert.True(neither.AllowsNothing);
            Assert.Equal(a, a.Canonical());

            foreach (var b in All)
            {
                var both = Meaning(a) & Meaning(b);
                Assert.Equal((Meaning(b) & ~Meaning(a)) == 0, a.Covers(b));
                if (TimeWindow.TryIntersect(a, b, out var ab))
                {
                    Assert.Equal(both, Meaning(ab));
                    Assert.True(TimeWindow.TryIntersect(b, a, out var ba));
                    Assert.Equal(ab, ba);
                }
                else
                {
                    // Only when the times left are two separate windows: no value means them.
                    Assert.DoesNotContain(both, meanings);
                    Assert.False(TimeWindow.TryIntersect(b, a, out _));
                }
            }
        }
    }

    [Fact]
    public void Shifts_tile_the_day_and_a_complement_is_a_window()
    {
        var morning = TimeWindow.Between(new TimeOnly(6, 0), new TimeOnly(14, 0));
        var evening = TimeWindow.Between(new TimeOnly(14, 0), new TimeOnly(22, 0));
        var night = TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0));

        Assert.True(TimeWindow.TryIntersect(morning, evening, out var overlap));
        Assert.Equal(TimeWindow.Nothing, overlap);
        Assert.Equal(TimeWindow.Between(new TimeOnly(6, 0), new TimeOnly(22, 0)), (!night).WithoutEmpty());
        Assert.Equal("06:00..22:00|empty", (!night).ToString());
        Assert.True(night.WrapsMidnight);
        Assert.False(TimeWindow.Between(new TimeOnly(22, 0), TimeOnly.MinValue).WrapsMidnight);
        Assert.True(TimeWindow.TryIntersect(night, TimeWindow.Between(new TimeOnly(4, 0), new TimeOnly(23, 0)), out _) is false);
        Assert.True(TimeWindow.TryIntersect(night, TimeWindow.Between(new TimeOnly(23, 0), new TimeOnly(2, 0)), out var late));
        Assert.Equal("23:00..02:00", late.ToString());
        Assert.True(night.Covers(late));
        Assert.False(late.Covers(night));
    }

    [Fact]
    public void Equal_ends_are_refused()
    {
        Assert.Throws<ArgumentException>(() => TimeWindow.Between(new TimeOnly(8, 0), new TimeOnly(8, 0)));
        Assert.False(TimeWindow.TryParse("08:00..08:00", null, out _, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<TimeWindow>("""{"timeOfDay":["08:00","08:00"]}"""));
        Assert.Equal(FilterProblem.Malformed, e.Problem);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("22:00..06:00", "22:00..06:00")]
    [InlineData(" 6:00 .. 22:00 ", "06:00..22:00")]
    [InlineData("22:00:00..06:00:00", "22:00..06:00")]
    [InlineData("08:00:30..18:00", "08:00:30..18:00")]
    [InlineData("08:00:00.5..18:00", "08:00:00.5..18:00")]
    [InlineData("08:00:00.1234567..18:00", "08:00:00.1234567..18:00")]
    [InlineData("08:00..18:00|EMPTY", "08:00..18:00|empty")]
    [InlineData("22:00..00:00", "22:00..00:00")]
    [InlineData("EMPTY", "empty")]
    [InlineData("!empty", "!empty")]
    [InlineData("Nothing", "nothing")]
    public void Text_reads_loosely_and_writes_one_spelling(string text, string written)
    {
        Assert.True(TimeWindow.TryParse(text, CultureInfo.GetCultureInfo("pt-BR"), out var window, out var problem), problem.ToString());
        Assert.Equal(written, window.ToString());
    }

    [Theory]
    [InlineData("22:00")]
    [InlineData("22:00..")]
    [InlineData("..06:00")]
    [InlineData("25:00..06:00")]
    [InlineData("10 PM..06:00")]
    [InlineData("22:00..06:00|")]
    [InlineData("22:00..06:00..08:00")]
    [InlineData("sat")]
    public void Unknown_text_is_malformed(string text)
    {
        Assert.False(TimeWindow.TryParse(text, null, out _, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
    }

    public static TheoryData<TimeWindow> Forms()
    {
        var forms = new TheoryData<TimeWindow>();
        foreach (var value in All) forms.Add(value);
        forms.Add(TimeWindow.Between(new TimeOnly(8, 0, 30), new TimeOnly(17, 59, 59)));
        forms.Add(TimeWindow.Between(new TimeOnly(new TimeOnly(23, 59, 59).Ticks + 9_999_999), new TimeOnly(0, 0, 0, 1)).OrEmpty());
        return forms;
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void Every_value_round_trips_through_text_utf8_json_and_FilterSpec(TimeWindow window)
    {
        var text = window.ToString();
        Assert.Equal(window, TimeWindow.Parse(text, null));

        var utf8 = new byte[64];
        Assert.True(window.TryFormat(utf8, out var written, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
        Assert.Equal(window, TimeWindow.Parse(utf8.AsSpan(0, written), null));

        Assert.Equal(window, JsonSerializer.Deserialize<TimeWindow>(JsonSerializer.Serialize(window)));

        var spec = window.ToFilterSpec("At");
        if (spec is null)
            Assert.True(window.IsUnrestricted);
        else
        {
            Assert.True(TimeWindow.TryFromFilterSpec(spec, out var read, out var problem), problem.ToString());
            Assert.Equal(window, read);
        }
    }

    [Theory]
    [InlineData("""{"timeOfDay":["22:00","06:00"]}""", "22:00..06:00")]
    [InlineData("""{"timeOfDay":["08:00","18:00:30"],"empty":true}""", "08:00..18:00:30|empty")]
    [InlineData("""{"empty":"only"}""", "empty")]
    [InlineData("""{"empty":false}""", "!empty")]
    [InlineData("""{"nothing":true}""", "nothing")]
    [InlineData("null", "")]
    public void Json_has_the_shapes_of_03_and_05(string json, string text)
    {
        var window = JsonSerializer.Deserialize<TimeWindow>(json);

        Assert.Equal(text, window.ToString());
        Assert.Equal(json, JsonSerializer.Serialize(window));
    }

    [Theory]
    [InlineData("""["22:00","06:00"]""")]
    [InlineData("""{"timeOfDay":["22:00"]}""")]
    [InlineData("""{"timeOfDay":["22:00","06:00","07:00"]}""")]
    [InlineData("""{"timeOfDay":"22:00..06:00"}""")]
    [InlineData("""{"timeOfDay":[2200,600]}""")]
    [InlineData("""{"timeOfDay":["10 PM","06:00"]}""")]
    [InlineData("""{"from":"22:00"}""")]
    [InlineData("""{"timeOfDay":["22:00","06:00"],"timeOfDay":["01:00","02:00"]}""")]
    [InlineData("""{"nothing":true,"timeOfDay":["22:00","06:00"]}""")]
    public void Wrong_json_is_a_filter_problem(string json)
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<TimeWindow>(json));
        Assert.Equal(FilterProblem.Malformed, e.Problem);
    }

    [Fact]
    public void Term_is_a_range_of_TimeOnly_or_the_two_pieces_of_a_wrapping_window()
    {
        TimeOnly H(int hour) => new(hour, 0);

        Assert.Equal(ValueRange.From(H(8)).Until(H(18)).ToTerm(), TimeWindow.Between(H(8), H(18)).ToTerm());
        Assert.Equal(ValueRange.Below(H(6)).ToTerm(), TimeWindow.Between(TimeOnly.MinValue, H(6)).ToTerm());
        Assert.Equal(ValueRange.AtLeast(H(22)).ToTerm(), TimeWindow.Between(H(22), TimeOnly.MinValue).ToTerm());
        Assert.Equal(RangeSet.AnyOf(ValueRange.Below(H(6)), ValueRange.AtLeast(H(22))).ToTerm(),
            TimeWindow.Between(H(22), H(6)).ToTerm());
        Assert.Equal(RangeSet.AnyOf(ValueRange.Below(H(6)), ValueRange.AtLeast(H(22))).OrEmpty().ToTerm(),
            TimeWindow.Between(H(22), H(6)).OrEmpty().ToTerm());
        Assert.Equal(new FilterTerm.All(true), default(TimeWindow).ToTerm());
        Assert.Equal(new FilterTerm.All(false), ((TimeWindow)Filter.NotEmpty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(true), ((TimeWindow)Filter.Empty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(false), TimeWindow.Nothing.ToTerm());
    }

    [Fact]
    public void Spec_is_a_rule_with_the_text()
    {
        var night = TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0));
        var spec = night.ToFilterSpec("At")!;

        Assert.Equal(FilterOperator.Rule, spec.Operator);
        Assert.Equal("22:00..06:00", spec.Value);
        Assert.Null(default(TimeWindow).ToFilterSpec("At"));
        Assert.Equal(FilterOperator.IsEmpty, ((TimeWindow)Filter.Empty).ToFilterSpec("At")!.Operator);
        Assert.Equal(FilterOperator.IsNotEmpty, ((TimeWindow)Filter.NotEmpty).ToFilterSpec("At")!.Operator);
        Assert.Equal("nothing", TimeWindow.Nothing.ToFilterSpec("At")!.Value);
        Assert.False(TimeWindow.TryFromFilterSpec(new FilterSpec("At", FilterOperator.Between) { Values = ["08:00", "18:00"] }, out _, out var problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
        Assert.False(TimeWindow.TryFromFilterSpec(new FilterSpec("At", FilterOperator.Rule) { Value = "08:00" }, out _, out problem));
        Assert.Equal(FilterProblem.Malformed, problem);
    }

    [Fact]
    public void Hash_is_XXH64_of_version_tag_flags_and_the_ends()
    {
        // Persisted (cache keys, saved views): FilterTypeTag.TimeWindow is 9, never renumbered (FilterHash).
        foreach (var value in All)
        {
            var capture = new ArrayBufferWriter<byte>();
            var hash = StableHash64.Create(0, capture);
            value.AppendTo(ref hash);
            Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
            Assert.Equal(value.HasWindow ? 19 : 3, capture.WrittenCount);
            Assert.Equal([1, 9], capture.WrittenSpan[..2].ToArray());
        }

        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 9, 0]), Hash(default));
        var expected = new byte[19];
        expected[0] = 1;
        expected[1] = 9;
        expected[2] = 0b101;    // a window, empty fields rejected
        BinaryPrimitives.WriteInt64LittleEndian(expected.AsSpan(3), new TimeOnly(22, 0).Ticks);
        BinaryPrimitives.WriteInt64LittleEndian(expected.AsSpan(11), new TimeOnly(6, 0).Ticks);
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(expected), Hash(TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0))));
    }

    private static ulong Hash(TimeWindow value)
    {
        var hash = StableHash64.Create();
        value.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var night = TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0));
        var day = TimeWindow.Between(new TimeOnly(8, 0), new TimeOnly(18, 0));
        var count = 0;
        for (var i = 0; i < 20_000; i++) count += Scan(night, day, i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20_000; i++) count += Scan(night, day, i);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(count > 0);
    }

    private static int Scan(TimeWindow night, TimeWindow day, int i)
    {
        var time = new TimeOnly(i % 1440 / 60, i % 60);
        var hits = night.Matches(time) ? 1 : 0;
        hits += day.Matches(time) ? 1 : 0;
        hits += TimeWindow.TryIntersect(night, day, out var both) && both.AllowsNothing ? 1 : 0;
        return hits + (night.Covers(day) ? 1 : 0);
    }

    [Theory]
    [InlineData("""{"At":{"timeOfDay":["22:00","06:00"]}}""", "time 22:00..06:00")]
    [InlineData("""{"At":{"weekdays":["sat","sun"]}}""", "weekdays sat,sun")]
    [InlineData("""{"At":{"timeOfDay":["08:00","18:00"],"empty":true}}""", "time 08:00..18:00|empty")]
    [InlineData("""{"At":{"nothing":true}}""", "time nothing")]
    public void A_union_tells_a_time_window_from_weekdays_by_their_shapes(string json, string expected)
    {
        var read = JsonSerializer.Deserialize<ShiftSearch>(json)!;

        var got = read.At switch
        {
            NoFilter => "none",
            TimeWindow window => "time " + window,
            WeekdaySet days => "weekdays " + days,
        };
        Assert.Equal(expected, got);
        Assert.Equal(read, JsonSerializer.Deserialize<ShiftSearch>(JsonSerializer.Serialize(read)));
    }

    public sealed record ShiftSearch
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public ShiftTimeFilter At { get; init; }
    }
}
