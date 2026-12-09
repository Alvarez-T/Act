using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Filters;
using YFex.Helpers;
using YFex.Primitives.Collections;
using YFex.Time;

namespace YFex.Tests.Filters;

/// <summary>A due date: a fixed range of days, a period counted from today or an aging band (filters 03 §6, before core's DateFilter).</summary>
public readonly partial struct DueDayFilter : IFilterUnion<ValueRange<DateOnly>, Period, Aging>;

/// <summary>
/// Day bands counted from today (filters ⚑FL29, ⚑FL112–FL114, 03 §3): edges and bands, resolution on many todays (month
/// ends, leap days, the ends of <see cref="DateOnly"/>) checked date by date against the age, DST and zones (São Paulo,
/// Lisbon, Adelaide's half hour), <c>ValidUntil</c>, text, UTF-8, JSON and spec round trips, problems, the hash and a union.
/// </summary>
public class AgingTests
{
    private static readonly CalendarContext SaoPaulo = Place("America/Sao_Paulo");
    private static readonly CalendarContext Lisbon = Place("Europe/Lisbon");
    private static readonly CalendarContext Adelaide = Place("Australia/Adelaide");

    // Wednesday.
    private static readonly DateOnly November18 = new(2026, 11, 18);

    private static CalendarContext Place(string id) => new(TimeZoneInfo.FindSystemTimeZoneById(id));

    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    private static CalendarNow At(CalendarContext calendar, DateOnly day, int hour = 12, int minute = 0)
        => new(calendar, calendar.Map(day, new TimeOnly(hour, minute)).Instant);

    private static RangeSet<DateOnly> Days(Aging aging, DateOnly today) => aging.Resolve(At(SaoPaulo, today)).Days;

    // What the rule means, from the age itself: the band holding the age, selected or not.
    private static bool Expected(Aging aging, DateOnly today, DateOnly date)
    {
        var age = aging.Direction == AgingDirection.Past ? today.DayNumber - date.DayNumber : date.DayNumber - today.DayNumber;
        var edges = aging.Edges;
        var band = 0;
        while (band < edges.Length && age > edges[band]) band++;
        return aging.IsSelected(band);
    }

    private static readonly Aging[] Agings =
    [
        Aging.Standard,
        Aging.Standard.Select(0),
        Aging.Standard.Select(1),
        Aging.Standard.Select(4),
        Aging.Standard.Select(2, 3),
        Aging.Standard.Select(0, 2, 4),
        Aging.OlderThan(0),
        Aging.OlderThan(90),
        Aging.Bands(AgingDirection.Past, 7),
        Aging.Bands(AgingDirection.Past, 1, 2, 3).Select(1, 3),
        Aging.Bands(AgingDirection.Future, 0, 7, 30),
        Aging.Bands(AgingDirection.Future, 0, 7, 30).Select(1),
        Aging.Bands(AgingDirection.Future, 0, 7, 30).Select(0, 3),
        Aging.Bands(AgingDirection.Future, 15).Select(1),
    ];

    [Fact]
    public void Standard_bands_on_a_Wednesday()
    {
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtLeast(D(2026, 11, 18))), Days(Aging.Standard.Select(0), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.Between(D(2026, 10, 19), D(2026, 11, 17))), Days(Aging.Standard.Select(1), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.Between(D(2026, 9, 19), D(2026, 10, 18))), Days(Aging.Standard.Select(2), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.Between(D(2026, 8, 20), D(2026, 9, 18))), Days(Aging.Standard.Select(3), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 8, 19))), Days(Aging.Standard.Select(4), November18));
    }

    [Fact]
    public void Day_30_is_in_1_to_30_and_over_90_is_before_today_minus_90()
    {
        var oneToThirty = Days(Aging.Standard.Select(1), November18);
        Assert.True(oneToThirty.Matches(November18.AddDays(-30)));
        Assert.False(oneToThirty.Matches(November18.AddDays(-31)));
        Assert.False(oneToThirty.Matches(November18));

        var over90 = Days(Aging.OlderThan(90), November18);
        Assert.False(over90.Matches(November18.AddDays(-90)));
        Assert.True(over90.Matches(November18.AddDays(-91)));
        Assert.Equal(Days(Aging.Standard.Select(4), November18), over90);
    }

    [Fact]
    public void Adjacent_bands_merge_and_every_band_is_every_dated_row()
    {
        Assert.Equal(RangeSet.AnyOf(ValueRange.Between(D(2026, 8, 20), D(2026, 11, 17))), Days(Aging.Standard.Select(1, 2, 3), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 9, 18)), ValueRange.AtLeast(D(2026, 11, 18))),
            Days(Aging.Standard.Select(0, 3, 4), November18));

        var every = Days(Aging.Standard, November18);
        Assert.Equal((RangeSet<DateOnly>)Filter.NotEmpty, every);
        Assert.False(every.AcceptsEmpty);
        Assert.True(Days(Aging.Standard.OrEmpty(), November18).IsUnrestricted);
    }

    [Fact]
    public void Future_bands_count_days_ahead()
    {
        var aging = Aging.Bands(AgingDirection.Future, 0, 7, 30);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(November18)), Days(aging.Select(0), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.Between(D(2026, 11, 19), D(2026, 11, 25))), Days(aging.Select(1), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.Between(D(2026, 11, 26), D(2026, 12, 18))), Days(aging.Select(2), November18));
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtLeast(D(2026, 12, 19))), Days(aging.Select(3), November18));
    }

    [Fact]
    public void Every_aging_matches_its_ages_on_every_day_of_five_years()
    {
        // 2024–2028: two leap days, every month end; each date within 120 days either way checked against its age.
        var calendar = new CalendarContext(TimeZoneInfo.Utc);
        for (var today = D(2024, 1, 1); today <= D(2028, 12, 31); today = today.AddDays(1))
        {
            var now = new CalendarNow(calendar, new DateTimeOffset(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));
            foreach (var aging in Agings)
            {
                var days = aging.Resolve(now).Days;
                for (var offset = -120; offset <= 120; offset++)
                {
                    var date = today.AddDays(offset);
                    if (days.Matches(date) != Expected(aging, today, date))
                        Assert.Fail($"{aging} on {today:yyyy-MM-dd}: {date:yyyy-MM-dd} should {(Expected(aging, today, date) ? "" : "not ")}pass.");
                }
            }
        }
    }

    [Fact]
    public void Bands_partition_the_dates_and_selections_resolve_as_unions()
    {
        var calendar = new CalendarContext(TimeZoneInfo.Utc);
        foreach (var today in (DateOnly[])[D(2024, 2, 29), D(2025, 2, 28), D(2026, 1, 31), D(2026, 3, 31), D(2026, 12, 31)])
        {
            var now = new CalendarNow(calendar, new DateTimeOffset(today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
            foreach (var bands in (Aging[])[Aging.Standard, Aging.Bands(AgingDirection.Future, 0, 7, 30), Aging.Bands(AgingDirection.Past, 1, 2, 3)])
            {
                var single = new RangeSet<DateOnly>[bands.BandCount];
                for (var i = 0; i < bands.BandCount; i++) single[i] = bands.Select(i).Resolve(now).Days;

                // Every date falls in exactly one band.
                for (var offset = -200; offset <= 200; offset++)
                    Assert.Equal(1, single.Count(set => set.Matches(today.AddDays(offset))));

                // Any selection resolves to the union of its bands, and its complement to the rest.
                for (var mask = 1; mask < (1 << bands.BandCount) - 1; mask++)
                {
                    var picked = Enumerable.Range(0, bands.BandCount).Where(i => (mask & (1 << i)) != 0).ToArray();
                    var rest = Enumerable.Range(0, bands.BandCount).Where(i => (mask & (1 << i)) == 0).ToArray();
                    var days = bands.Select(picked).Resolve(now).Days;
                    var others = bands.Select(rest).Resolve(now).Days;
                    Assert.Equal(picked.Select(i => single[i]).Aggregate((a, b) => a | b), days);
                    Assert.True((days & others).Bands.IsEmpty);
                    Assert.Equal((RangeSet<DateOnly>)Filter.NotEmpty, days | others);
                    Assert.Equal(others, (!days).WithoutEmpty());
                }
            }
        }
    }

    [Fact]
    public void Today_is_the_places_date()
    {
        // 22:30 in São Paulo is already the next day in UTC and Lisbon; 14:00 UTC is already the 19th in Adelaide.
        var lateSale = new DateTimeOffset(2026, 11, 18, 1, 30, 0, TimeSpan.Zero);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 8, 18))), Aging.OlderThan(90).Resolve(new CalendarNow(SaoPaulo, lateSale)).Days);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 8, 19))), Aging.OlderThan(90).Resolve(new CalendarNow(Lisbon, lateSale)).Days);
        var afternoon = new DateTimeOffset(2026, 11, 18, 14, 0, 0, TimeSpan.Zero);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 8, 20))), Aging.OlderThan(90).Resolve(new CalendarNow(Adelaide, afternoon)).Days);
    }

    [Fact]
    public void ValidUntil_is_the_next_midnight_in_the_zone()
    {
        var lastSecond = new CalendarNow(SaoPaulo, new DateTimeOffset(2026, 11, 18, 23, 59, 59, TimeSpan.FromHours(-3)));
        var midnight = new DateTimeOffset(2026, 11, 19, 0, 0, 0, TimeSpan.FromHours(-3));

        var before = Aging.OlderThan(30).Resolve(lastSecond);
        var after = Aging.OlderThan(30).Resolve(new CalendarNow(SaoPaulo, midnight));
        Assert.Equal(midnight, before.ValidUntil);
        Assert.Equal(midnight.AddDays(1), after.ValidUntil);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 10, 18))), before.Days);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 10, 19))), after.Days);
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero),
            Aging.Standard.Resolve(new CalendarNow(Lisbon, lastSecond.Now)).ValidUntil);
    }

    [Fact]
    public void ValidUntil_follows_DST_in_Sao_Paulo_Lisbon_and_Adelaide()
    {
        // São Paulo 4 November 2018 has no midnight: the day starts at 01:00.
        Assert.Equal(new DateTimeOffset(2018, 11, 4, 1, 0, 0, TimeSpan.FromHours(-2)),
            Aging.Standard.Resolve(At(SaoPaulo, D(2018, 11, 3), 23, 59)).ValidUntil);
        Assert.Equal(new DateTimeOffset(2018, 11, 5, 0, 0, 0, TimeSpan.FromHours(-2)),
            Aging.Standard.Resolve(At(SaoPaulo, D(2018, 11, 4), 1, 30)).ValidUntil);
        // Lisbon's 25 October 2026 has 25 hours; 29 March 23.
        Assert.Equal(new DateTimeOffset(2026, 10, 25, 0, 0, 0, TimeSpan.FromHours(1)), Aging.Standard.Resolve(At(Lisbon, D(2026, 10, 24))).ValidUntil);
        Assert.Equal(new DateTimeOffset(2026, 10, 26, 0, 0, 0, TimeSpan.Zero), Aging.Standard.Resolve(At(Lisbon, D(2026, 10, 25), 23, 30)).ValidUntil);
        Assert.Equal(new DateTimeOffset(2026, 3, 30, 0, 0, 0, TimeSpan.FromHours(1)), Aging.Standard.Resolve(At(Lisbon, D(2026, 3, 29), 0, 30)).ValidUntil);
        // Adelaide, half an hour off the hour: 4 October 2026 has 23 hours.
        Assert.Equal(new DateTimeOffset(2026, 10, 4, 0, 0, 0, TimeSpan.FromHours(9.5)), Aging.Standard.Resolve(At(Adelaide, D(2026, 10, 3))).ValidUntil);
        Assert.Equal(new DateTimeOffset(2026, 10, 5, 0, 0, 0, TimeSpan.FromHours(10.5)), Aging.Standard.Resolve(At(Adelaide, D(2026, 10, 4))).ValidUntil);
        // The days of the DST day itself are those of any other day.
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2018, 8, 5))), Aging.OlderThan(90).Resolve(At(SaoPaulo, D(2018, 11, 4), 1, 30)).Days);
    }

    [Fact]
    public void No_filter_resolves_to_every_day_without_a_calendar()
    {
        var resolved = Aging.Unrestricted.Resolve(default);

        Assert.True(default(Aging).IsUnrestricted);
        Assert.True(default(Aging).AcceptsEmpty);
        Assert.True(resolved.Days.IsUnrestricted);
        Assert.Equal(DateTimeOffset.MaxValue, resolved.ValidUntil);
        Assert.Throws<ArgumentException>(() => Aging.Standard.Resolve(default));
    }

    [Fact]
    public void Empty_fields_pass_only_when_the_aging_lets_them()
    {
        Assert.False(Days(Aging.OlderThan(90), November18).AcceptsEmpty);
        var orEmpty = Days(Aging.OlderThan(90).OrEmpty(), November18);
        Assert.True(orEmpty.AcceptsEmpty);
        Assert.Equal(Days(Aging.OlderThan(90), November18), orEmpty.WithoutEmpty());
        Assert.Equal(Aging.OlderThan(90), Aging.OlderThan(90).OrEmpty().WithoutEmpty());
        Assert.Equal(default, default(Aging).OrEmpty());
    }

    [Fact]
    public void Bands_beyond_DateOnly_leave_their_end_open_or_pass_nothing()
    {
        var utc = new CalendarContext(TimeZoneInfo.Utc);
        var first = new CalendarNow(utc, new DateTimeOffset(1, 1, 10, 12, 0, 0, TimeSpan.Zero));
        var last = new CalendarNow(utc, new DateTimeOffset(9999, 12, 20, 12, 0, 0, TimeSpan.Zero));

        Assert.True(Aging.OlderThan(90).Resolve(first).Days.Bands.IsEmpty);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(new DateOnly(1, 1, 9))), Aging.Standard.Select(1).Resolve(first).Days);
        Assert.Equal((RangeSet<DateOnly>)Filter.NotEmpty, Aging.Standard.Select(0, 1).Resolve(first).Days);
        var future = Aging.Bands(AgingDirection.Future, 0, 30);
        Assert.True(future.Select(2).Resolve(last).Days.Bands.IsEmpty);
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtLeast(new DateOnly(9999, 12, 21))), future.Select(1).Resolve(last).Days);
    }

    [Fact]
    public void The_rule_reads_back()
    {
        var aging = Aging.Standard.Select(2, 3);
        Assert.Equal(AgingDirection.Past, aging.Direction);
        Assert.Equal([0, 30, 60, 90], aging.Edges.ToArray());
        Assert.Equal(5, aging.BandCount);
        Assert.Equal([false, false, true, true, false], Enumerable.Range(0, 5).Select(aging.IsSelected).ToArray());
        Assert.False(aging.IsSelected(-1));
        Assert.False(aging.IsSelected(5));
        Assert.Equal(0, default(Aging).BandCount);
        Assert.True(default(Aging).Edges.IsEmpty);
        Assert.Equal(aging, aging.Canonical());
        Assert.Equal(AgingDirection.Future, Aging.Bands(AgingDirection.Future, 3).Direction);
    }

    [Fact]
    public void Factories_refuse_bad_edges_and_bands()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.Bands(AgingDirection.Past));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.Bands(AgingDirection.Past, -1, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.Bands(AgingDirection.Past, 36_601));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.Bands(AgingDirection.Past, Enumerable.Range(0, 32).ToArray()));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.Bands((AgingDirection)2, 30));
        Assert.Throws<ArgumentException>(() => Aging.Bands(AgingDirection.Past, 30, 0));
        Assert.Throws<ArgumentException>(() => Aging.Bands(AgingDirection.Past, 30, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.OlderThan(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.OlderThan(36_601));
        Assert.Throws<ArgumentException>(() => Aging.Standard.Select());
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.Standard.Select(5));
        Assert.Throws<ArgumentOutOfRangeException>(() => Aging.Standard.Select(-1));
        Assert.Throws<ArgumentException>(() => default(Aging).Select(0));
        Assert.Equal(32, Aging.Bands(AgingDirection.Past, Enumerable.Range(0, 31).ToArray()).Select(31).BandCount);
        Assert.Equal(36_600, Aging.OlderThan(36_600).Edges[0]);
    }

    [Theory]
    [InlineData(new int[0], new int[0], FilterProblem.Malformed)]
    [InlineData(new[] { -1 }, new int[0], FilterProblem.Malformed)]
    [InlineData(new[] { 0, 0 }, new int[0], FilterProblem.Malformed)]
    [InlineData(new[] { 30, 0 }, new int[0], FilterProblem.Malformed)]
    [InlineData(new[] { 36_601 }, new int[0], FilterProblem.Malformed)]
    [InlineData(new[] { 0, 30 }, new[] { 3 }, FilterProblem.Malformed)]
    [InlineData(new[] { 0, 30 }, new[] { -1 }, FilterProblem.Malformed)]
    public void TryCreate_reports_the_problem(int[] edges, int[] bands, FilterProblem expected)
    {
        Assert.False(Aging.TryCreate(AgingDirection.Past, edges, bands, out var aging, out var problem));
        Assert.Equal(expected, problem);
        Assert.Equal(default, aging);
    }

    [Fact]
    public void TryCreate_builds_with_every_band_when_none_is_listed()
    {
        Assert.False(Aging.TryCreate(AgingDirection.Past, Enumerable.Range(0, 32).ToArray(), [], out _, out var tooMany));
        Assert.Equal(FilterProblem.TooManyValues, tooMany);
        Assert.True(Aging.TryCreate(AgingDirection.Past, [0, 30, 60, 90], [], out var standard, out var none));
        Assert.Equal(FilterProblem.None, none);
        Assert.Equal(Aging.Standard, standard);
        Assert.True(Aging.TryCreate(AgingDirection.Past, [90], [1, 1], out var older, out _));
        Assert.Equal(Aging.OlderThan(90), older);
    }

    public static TheoryData<string, string> Forms => new()
    {
        { "", "null" },
        { "age>90", """{"olderThan":{"days":90}}""" },
        { "age>0", """{"olderThan":{"days":0}}""" },
        { "age>90|empty", """{"olderThan":{"days":90},"empty":true}""" },
        { "aging:0,30,60,90", """{"aging":{"edges":[0,30,60,90]}}""" },
        { "aging:0,30,60,90:2,3", """{"aging":{"edges":[0,30,60,90],"bands":[2,3]}}""" },
        { "aging:0,30,60,90:4", """{"aging":{"edges":[0,30,60,90],"bands":[4]}}""" },
        { "aging:90:0", """{"aging":{"edges":[90],"bands":[0]}}""" },
        { "aging:90", """{"aging":{"edges":[90]}}""" },
        { "aging:0,30,60,90:0|empty", """{"aging":{"edges":[0,30,60,90],"bands":[0]},"empty":true}""" },
        { "aging-future:0,7,30", """{"aging":{"edges":[0,7,30],"direction":"future"}}""" },
        { "aging-future:0,7,30:1", """{"aging":{"edges":[0,7,30],"bands":[1],"direction":"future"}}""" },
        { "aging-future:15:1", """{"aging":{"edges":[15],"bands":[1],"direction":"future"}}""" },
        { "aging-future:0,7,30:0,3|empty", """{"aging":{"edges":[0,7,30],"bands":[0,3],"direction":"future"},"empty":true}""" },
        { "aging:36600", """{"aging":{"edges":[36600]}}""" },
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public void Text_UTF8_JSON_and_spec_round_trip(string text, string json)
    {
        var aging = Aging.Parse(text, CultureInfo.InvariantCulture);

        Assert.Equal(text, aging.ToString());
        Assert.Equal(text, aging.ToString(null, CultureInfo.GetCultureInfo("pt-BR")));
        var utf8 = new byte[512];
        Assert.True(aging.TryFormat(utf8, out var written, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
        Assert.Equal(aging, Aging.Parse(utf8.AsSpan(0, written), null));
        Assert.Equal(json, JsonSerializer.Serialize(aging));
        Assert.Equal(aging, JsonSerializer.Deserialize<Aging>(json));

        var spec = aging.ToFilterSpec("DueDate");
        if (aging.IsUnrestricted) Assert.Null(spec);
        else
        {
            Assert.Equal(FilterOperator.Rule, spec!.Operator);
            Assert.Equal(text, spec.Value);
            Assert.True(Aging.TryFromFilterSpec(spec, out var read, out _));
            Assert.Equal(aging, read);
        }
    }

    [Fact]
    public void The_longest_text_fits()
    {
        var edges = Enumerable.Range(0, Aging.MaxEdges).Select(i => 36_600 - 30 + i).ToArray();
        var aging = Aging.Bands(AgingDirection.Future, edges).Select(Enumerable.Range(0, 31).ToArray()).OrEmpty();
        var text = aging.ToString();

        Assert.True(text.Length < 384, text.Length.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(aging, Aging.Parse(text, null));
        Assert.Equal(aging, JsonSerializer.Deserialize<Aging>(JsonSerializer.Serialize(aging)));
        Assert.False(aging.TryFormat(new char[text.Length - 1], out var written, default, null));
        Assert.Equal(0, written);
    }

    [Theory]
    [InlineData(" AGE>90 ", "age>90")]
    [InlineData("aging:90:1", "age>90")]
    [InlineData("aging: 0 , 30 : 2", "aging:0,30:2")]
    [InlineData("aging:0,30:2,2", "aging:0,30:2")]
    [InlineData("aging:0,30:2,0", "aging:0,30:0,2")]
    [InlineData("aging:0,30:0,1,2", "aging:0,30")]
    [InlineData("Aging-Future:0,7", "aging-future:0,7")]
    [InlineData("age>+90", "age>90")]
    [InlineData("age>90|EMPTY", "age>90|empty")]
    [InlineData("age>90 |empty", "age>90|empty")]
    public void Other_spellings_read_as_the_canonical_aging(string text, string canonical)
        => Assert.Equal(canonical, Aging.Parse(text, CultureInfo.InvariantCulture).ToString());

    [Theory]
    [InlineData("age")]
    [InlineData("age>")]
    [InlineData("age>x")]
    [InlineData("age>-1")]
    [InlineData("age>36601")]
    [InlineData("age>1,2")]
    [InlineData("age>=90")]
    [InlineData("older>90")]
    [InlineData("aging")]
    [InlineData("aging:")]
    [InlineData("aging:,")]
    [InlineData("aging:0,,30")]
    [InlineData("aging:30,0")]
    [InlineData("aging:0,0")]
    [InlineData("aging:0,30:")]
    [InlineData("aging:0,30:3")]
    [InlineData("aging:0,30:-1")]
    [InlineData("aging:0,30:1:2")]
    [InlineData("aging-past:0,30")]
    [InlineData("aging-future:")]
    [InlineData("age>90|empty|empty")]
    [InlineData("aging:0:0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0")]
    public void Unknown_text_is_malformed(string text)
    {
        Assert.False(Aging.TryParse(text, CultureInfo.InvariantCulture, out var result, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
        Assert.Equal(default, result);
        Assert.Throws<FormatException>(() => Aging.Parse(text, CultureInfo.InvariantCulture));
        Assert.False(Aging.TryParse(Encoding.UTF8.GetBytes(text), null, out _));
    }

    [Theory]
    [InlineData(32)]
    [InlineData(40)]
    public void More_than_31_edges_are_too_many(int count)
    {
        var text = "aging:" + string.Join(',', Enumerable.Range(0, count));
        Assert.False(Aging.TryParse(text, null, out _, out var problem));
        Assert.Equal(FilterProblem.TooManyValues, problem);

        var json = """{"DueDate":{"aging":{"edges":[""" + string.Join(',', Enumerable.Range(0, count)) + "]}}}";
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search>(json));
        Assert.Equal(FilterProblem.TooManyValues, e.Problem);
        Assert.Equal("$.DueDate", e.Path);
    }

    public sealed record Search
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public Aging DueDate { get; init; }
    }

    [Theory]
    [InlineData("5")]
    [InlineData("[]")]
    [InlineData("\"age>90\"")]
    [InlineData("{}")]
    [InlineData("""{"empty":true}""")]
    [InlineData("""{"olderThan":90}""")]
    [InlineData("""{"olderThan":{}}""")]
    [InlineData("""{"olderThan":{"weeks":3}}""")]
    [InlineData("""{"olderThan":{"days":1.5}}""")]
    [InlineData("""{"olderThan":{"days":-1}}""")]
    [InlineData("""{"olderThan":{"days":36601}}""")]
    [InlineData("""{"olderThan":{"days":90,"weeks":1}}""")]
    [InlineData("""{"olderThan":{"days":90},"aging":{"edges":[0]}}""")]
    [InlineData("""{"aging":[0,30]}""")]
    [InlineData("""{"aging":{}}""")]
    [InlineData("""{"aging":{"bands":[1]}}""")]
    [InlineData("""{"aging":{"edges":[]}}""")]
    [InlineData("""{"aging":{"edges":[30,0]}}""")]
    [InlineData("""{"aging":{"edges":[0,30],"bands":[]}}""")]
    [InlineData("""{"aging":{"edges":[0,30],"bands":[3]}}""")]
    [InlineData("""{"aging":{"edges":[0,30],"edges":[0]}}""")]
    [InlineData("""{"aging":{"edges":[0,30],"direction":"ahead"}}""")]
    [InlineData("""{"aging":{"edges":[0,30],"direction":1}}""")]
    [InlineData("""{"aging":{"edges":[0,30],"from":"today"}}""")]
    [InlineData("""{"aging":{"edges":["0"]}}""")]
    [InlineData("""{"aging":{"edges":[0]},"empty":"only"}""")]
    [InlineData("""{"aging":{"edges":[0]},"nothing":true}""")]
    [InlineData("""{"aging":{"edges":[0]},"empty":true,"empty":true}""")]
    public void Refused_JSON_is_a_problem_at_the_fields_path(string json)
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search>("{\"DueDate\":" + json + "}"));

        Assert.Equal(FilterProblem.Malformed, e.Problem);
        Assert.Equal("$.DueDate", e.Path);
    }

    [Fact]
    public void JSON_reads_escaped_names_and_a_record_leaves_no_filter_out()
    {
        Assert.Equal(Aging.OlderThan(90), JsonSerializer.Deserialize<Aging>("""{"olderThan":{"days":90}}"""));
        Assert.Equal(Aging.OlderThan(90).OrEmpty(), JsonSerializer.Deserialize<Aging>("""{"empty":true,"olderThan":{"days":90}}"""));
        Assert.Equal(Aging.OlderThan(90), JsonSerializer.Deserialize<Aging>("""{"olderThan":{"days":90},"empty":false}"""));
        Assert.Equal(Aging.Standard.Select(2), JsonSerializer.Deserialize<Aging>("""{"aging":{"direction":"past","bands":[2],"edges":[0,30,60,90]}}"""));
        Assert.Equal("{}", JsonSerializer.Serialize(new Search()));
        Assert.Equal(new Search(), JsonSerializer.Deserialize<Search>("""{"DueDate":null}"""));
        Assert.Equal("""{"DueDate":{"olderThan":{"days":90}}}""", JsonSerializer.Serialize(new Search { DueDate = Aging.OlderThan(90) }));
    }

    [Fact]
    public void Spec_reads_only_a_rule()
    {
        Assert.False(Aging.TryFromFilterSpec(new FilterSpec("DueDate", FilterOperator.LessThan) { Value = "2026-08-20" }, out _, out var less));
        Assert.Equal(FilterProblem.NotSupported, less);
        Assert.False(Aging.TryFromFilterSpec(new FilterSpec("DueDate", FilterOperator.IsEmpty), out _, out var empty));
        Assert.Equal(FilterProblem.NotSupported, empty);
        Assert.False(Aging.TryFromFilterSpec(new FilterSpec("DueDate", FilterOperator.Rule), out _, out var noText));
        Assert.Equal(FilterProblem.Malformed, noText);
        Assert.False(Aging.TryFromFilterSpec(new FilterSpec("DueDate", FilterOperator.Rule) { Value = "aging:0,30:9" }, out _, out var outOfRange));
        Assert.Equal(FilterProblem.Malformed, outOfRange);
        Assert.True(Aging.TryFromFilterSpec(new FilterSpec("DueDate", FilterOperator.Rule) { Value = "" }, out var none, out _));
        Assert.True(none.IsUnrestricted);
        Assert.Throws<ArgumentNullException>(() => Aging.OlderThan(1).ToFilterSpec(null!));
    }

    [Fact]
    public void Hash_is_XXH64_of_version_tag_and_the_rule()
    {
        // Persisted (cache keys, saved views): FilterTypeTag.Aging is 8, never renumbered (FilterHash).
        foreach (var text in Forms.Select(row => (string)row[0]))
        {
            var aging = Aging.Parse(text, null);
            var capture = new ArrayBufferWriter<byte>();
            var hash = StableHash64.Create(0, capture);
            aging.AppendTo(ref hash);
            Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
            Assert.Equal(12 + 4 * aging.Edges.Length, capture.WrittenCount);
            Assert.Equal([1, 8], capture.WrittenSpan[..2].ToArray());
        }
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(
            [1, 8, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 30, 0, 0, 0, 60, 0, 0, 0, 90, 0, 0, 0, 31, 0, 0, 0]), Hash(Aging.Standard));
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 8, 0, 1, 1, 0, 0, 0, 90, 0, 0, 0, 2, 0, 0, 0]), Hash(Aging.OlderThan(90).OrEmpty()));
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 8, 1, 0, 1, 0, 0, 0, 15, 0, 0, 0, 2, 0, 0, 0]),
            Hash(Aging.Bands(AgingDirection.Future, 15).Select(1)));
        Assert.Equal(Hash(Aging.OlderThan(90)), Hash(Aging.Bands(AgingDirection.Past, 90).Select(1)));
        Assert.NotEqual(Hash(Aging.OlderThan(90)), Hash(Aging.Standard.Select(4)));
        Assert.NotEqual(Hash(Aging.OlderThan(90)), Hash(Aging.OlderThan(90).OrEmpty()));
    }

    private static ulong Hash(Aging value)
    {
        var hash = StableHash64.Create();
        value.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Equality_and_hash_code_follow_the_rule()
    {
        Assert.Equal(Aging.Standard, Aging.Standard.Select(0, 1, 2, 3, 4));
        Assert.Equal(Aging.Standard, Aging.Bands(AgingDirection.Past, 0, 30, 60, 90));
        Assert.True(Aging.OlderThan(90) == Aging.Bands(AgingDirection.Past, 90).Select(1));
        Assert.Equal(Aging.OlderThan(90).GetHashCode(), Aging.Bands(AgingDirection.Past, 90).Select(1).GetHashCode());
        // The same days, another rule: compare the resolved days for the meaning.
        Assert.True(Aging.OlderThan(90) != Aging.Standard.Select(4));
        Assert.Equal(Days(Aging.OlderThan(90), November18), Days(Aging.Standard.Select(4), November18));
        Assert.NotEqual(Aging.Bands(AgingDirection.Past, 30), Aging.Bands(AgingDirection.Future, 30));
        Assert.False(Aging.Standard.Equals((object)Aging.OlderThan(90)));
        Assert.NotEqual(default, Aging.Standard);
        Assert.Equal(Forms.Count(), Forms.Select(row => Aging.Parse((string)row[0], null)).Distinct().Count());
    }

    [Fact]
    public void Matching_a_resolved_aging_allocates_nothing()
    {
        var resolved = Aging.Standard.Select(0, 2, 4).OrEmpty().Resolve(At(SaoPaulo, November18));
        var count = 0;
        for (var i = 0; i < 20_000; i++) count += Scan(resolved, i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20_000; i++) count += Scan(resolved, i);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(count > 0);
    }

    private static int Scan(in ResolvedDays resolved, int i)
        => resolved.Days.Matches(new DateOnly(2026, 6, 1).AddDays(i % 240)) ? 1 : 0;

    [Fact]
    public void A_resolved_aging_projects_to_bands()
    {
        var days = Aging.Standard.Select(0, 4).Resolve(At(SaoPaulo, November18)).Days;
        var term = Assert.IsType<FilterTerm.AnyOf>(days.ToTerm());
        Assert.Equal(2, term.Bands.Length);
        Assert.IsType<FilterTerm.Range>(Aging.OlderThan(90).Resolve(At(SaoPaulo, November18)).Days.ToTerm());
    }

    [Theory]
    [InlineData("""{"olderThan":{"days":90}}""", "aging age>90")]
    [InlineData("""{"aging":{"edges":[0,30,60,90],"bands":[2,3]},"empty":true}""", "aging aging:0,30,60,90:2,3|empty")]
    [InlineData("""{"aging":{"edges":[0,7],"direction":"future"}}""", "aging aging-future:0,7")]
    [InlineData("\"today\"", "period today")]
    [InlineData("""{"this":"month"}""", "period this-month")]
    [InlineData("\"2026-08-20\"", "range 2026-08-20")]
    [InlineData("""{"<":"2026-08-20"}""", "range <2026-08-20")]
    [InlineData("null", "none")]
    public void A_union_tells_an_aging_from_a_period_and_a_range_of_days(string json, string expected)
    {
        var read = JsonSerializer.Deserialize<DueDayFilter>(json);

        var got = read switch
        {
            NoFilter => "none",
            Aging aging => "aging " + aging,
            Period period => "period " + period,
            ValueRange<DateOnly> range => "range " + range,
        };
        Assert.Equal(expected, got);
        Assert.Equal(read, JsonSerializer.Deserialize<DueDayFilter>(JsonSerializer.Serialize(read)));
    }

    [Fact]
    public void A_union_resolves_its_aging_case()
    {
        DueDayFilter filter = Aging.OlderThan(90);
        Assert.True(filter.TryGetValue(out Aging aging));
        Assert.Equal(RangeSet.AnyOf(ValueRange.AtMost(D(2026, 8, 19))), aging.Resolve(At(SaoPaulo, November18)).Days);
        Assert.Equal("""{"olderThan":{"days":90}}""", JsonSerializer.Serialize(filter));
    }
}
