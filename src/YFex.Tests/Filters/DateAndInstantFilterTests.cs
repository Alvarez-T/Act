using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Filters;
using YFex.Time;

namespace YFex.Tests.Filters;

/// <summary>
/// Core's date and instant filter unions (filters ⚑FL11, ⚑FL119–FL122, 03 §6): resolution per case, the shift of each case,
/// windows and weekdays read in the place's zone, terms, JSON shapes, the handler line and 0 B matching.
/// </summary>
public class DateAndInstantFilterTests
{
    private static CalendarContext Place(string id) => new(TimeZoneInfo.FindSystemTimeZoneById(id));

    private static readonly CalendarContext SaoPaulo = Place("America/Sao_Paulo");
    private static readonly CalendarContext Lisbon = Place("Europe/Lisbon");
    private static readonly CalendarContext Adelaide = Place("Australia/Adelaide");

    // Wednesday 18 November 2026, 10:00 in São Paulo.
    private static readonly CalendarNow Now = new(SaoPaulo, new DateTimeOffset(2026, 11, 18, 13, 0, 0, TimeSpan.Zero));

    private static DateOnly D(int year, int month, int day) => new(year, month, day);

    private static TimeOnly T(int hour, int minute = 0) => new(hour, minute);

    private static readonly TimeWindow Night = TimeWindow.Between(T(22), T(6));

    [Fact]
    public void Default_is_no_filter_and_resolves_to_every_day_and_instant()
    {
        DateFilter date = default;
        InstantFilter at = default;

        Assert.True(date switch { NoFilter => true, _ => false });
        Assert.True(at switch { NoFilter => true, _ => false });
        var days = date.Resolve(default);
        Assert.True(days.Days.IsUnrestricted);
        Assert.Equal(DateTimeOffset.MaxValue, days.ValidUntil);
        var instants = at.Resolve(default);
        Assert.True(instants.IsUnrestricted);
        Assert.Equal(DateTimeOffset.MaxValue, instants.ValidUntil);
        Assert.Equal(new FilterTerm.All(true), instants.ToTerm());
    }

    [Fact]
    public void A_date_filter_resolves_as_its_case_does()
    {
        var january = ValueRange.Between(D(2026, 1, 1), D(2026, 1, 31));
        var fixedDays = ((DateFilter)january).Resolve(Now);
        Assert.Equal((RangeSet<DateOnly>)january, fixedDays.Days);
        Assert.Equal(DateTimeOffset.MaxValue, fixedDays.ValidUntil);

        var period = Period.ThisMonth.Resolve(Now);
        var month = ((DateFilter)Period.ThisMonth).Resolve(Now);
        Assert.Equal((RangeSet<DateOnly>)period.Days, month.Days);
        Assert.Equal(period.ValidUntil, month.ValidUntil);

        Assert.Equal(Aging.Standard.Select(2, 3).Resolve(Now), ((DateFilter)Aging.Standard.Select(2, 3)).Resolve(Now));
        Assert.Throws<ArgumentException>(() => ((DateFilter)Period.ThisMonth).Resolve(default));
    }

    [Fact]
    public void A_day_converts_to_exactly_that_day()
    {
        DateFilter day = D(2026, 3, 5);

        Assert.True(day.TryGetValue(out ValueRange<DateOnly> range));
        Assert.Equal(ValueRange.Exactly(D(2026, 3, 5)), range);
    }

    public static TheoryData<int, int, int, int, int, int> Shifts() => new()
    {
        // low (month, day), high (month, day) of 2026, periods, expected low day number offset in days
        { 1, 1, 1, 31, -1, -31 },
        { 1, 1, 1, 31, 1, 31 },
        { 2, 1, 2, 28, -1, -28 },
        { 3, 10, 3, 20, -1, -11 },
        { 3, 10, 3, 10, -1, -1 },
        { 3, 10, 3, 20, 3, 33 },
    };

    [Theory]
    [MemberData(nameof(Shifts))]
    public void A_range_shifts_by_its_own_length_in_days(int lowMonth, int lowDay, int highMonth, int highDay, int periods, int days)
    {
        var range = ValueRange.Between(D(2026, lowMonth, lowDay), D(2026, highMonth, highDay));

        var shifted = ((DateFilter)range).Shift(periods);

        Assert.True(shifted.TryGetValue(out ValueRange<DateOnly> moved));
        Assert.Equal(ValueRange.Between(range.Low.AddDays(days), range.High.AddDays(days)), moved);
    }

    [Fact]
    public void Shifting_keeps_the_empties_bit_and_reads_excluded_ends_as_days()
    {
        DateFilter january = ValueRange.From(D(2026, 1, 1)).Until(D(2026, 2, 1)).OrEmpty();   // [1 Jan..1 Feb)

        Assert.True(january.Shift(-1).TryGetValue(out ValueRange<DateOnly> december));
        Assert.Equal(ValueRange.Between(D(2025, 12, 1), D(2025, 12, 31)).OrEmpty(), december);
        Assert.Equal(january, january.Shift(0));
    }

    [Fact]
    public void Periods_shift_by_whole_periods_and_the_rest_stays()
    {
        Assert.Equal((DateFilter)Period.ThisMonth.Shift(-1), ((DateFilter)Period.ThisMonth).Shift(-1));
        var february = ((DateFilter)Period.ThisMonth).Shift(-1).Resolve(new CalendarNow(SaoPaulo, new DateTimeOffset(2026, 3, 15, 15, 0, 0, TimeSpan.Zero)));
        Assert.Equal((RangeSet<DateOnly>)ValueRange.Between(D(2026, 2, 1), D(2026, 2, 28)), february.Days);

        DateFilter open = ValueRange.AtLeast(D(2026, 1, 1));
        DateFilter aging = Aging.OlderThan(90);
        Assert.Equal(open, open.Shift(-1));
        Assert.Equal(aging, aging.Shift(-1));
        Assert.Equal(default(DateFilter), default(DateFilter).Shift(-1));
        DateFilter last = ValueRange.Between(DateOnly.MaxValue.AddDays(-1), DateOnly.MaxValue);
        Assert.Throws<ArgumentOutOfRangeException>(() => last.Shift(1));
    }

    [Fact]
    public void An_instant_filter_resolves_ranges_and_periods_to_instants()
    {
        var range = ValueRange.From(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)).Until(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero));
        var fixedRange = ((InstantFilter)range).Resolve(Now);
        Assert.Equal(DateTimeOffset.MaxValue, fixedRange.ValidUntil);
        Assert.Equal(((RangeSet<DateTimeOffset>)range).ToTerm(), fixedRange.ToTerm());

        var period = Period.Today.Resolve(Now);
        var today = ((InstantFilter)Period.Today).Resolve(Now);
        Assert.Equal(period.ValidUntil, today.ValidUntil);
        for (var minutes = -2 * 1440; minutes < 2 * 1440; minutes += 17)
        {
            var instant = Now.Now.AddMinutes(minutes);
            Assert.Equal(period.Instants.Matches(instant), today.Matches(instant));
        }
    }

    [Theory]
    [InlineData("America/Sao_Paulo")]
    [InlineData("Europe/Lisbon")]
    [InlineData("Australia/Adelaide")]
    [InlineData("Australia/Lord_Howe")]
    public void A_window_and_weekdays_are_read_as_local_time_in_the_zone_all_year(string zoneId)
    {
        var place = Place(zoneId);
        var now = new CalendarNow(place, Now.Now);
        var windows = new[] { Night, TimeWindow.Between(T(9, 30), T(18)), TimeWindow.Between(T(1, 30), T(2, 30)).OrEmpty() };
        var weekdays = new[] { WeekdaySet.Weekend, WeekdaySet.MondayToFriday, WeekdaySet.Of(DayOfWeek.Sunday) };

        foreach (var window in windows)
        {
            var resolved = ((InstantFilter)window).Resolve(now);
            Assert.Equal(DateTimeOffset.MaxValue, resolved.ValidUntil);
            Assert.Equal(window.AcceptsEmpty, resolved.AcceptsEmpty);
            for (var instant = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero); instant.Year == 2026; instant = instant.AddMinutes(37))
            {
                var local = TimeZoneInfo.ConvertTime(instant, place.Zone);
                Assert.Equal(window.Matches(TimeOnly.FromDateTime(local.DateTime)), resolved.Matches(instant));
            }
        }
        foreach (var days in weekdays)
        {
            var resolved = ((InstantFilter)days).Resolve(now);
            for (var instant = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero); instant.Year == 2026; instant = instant.AddMinutes(53))
                Assert.Equal(days.Matches(place.DayOf(instant).DayOfWeek), resolved.Matches(instant));
        }
    }

    [Theory]
    [InlineData("America/Sao_Paulo")]
    [InlineData("Australia/Adelaide")]
    public void Matching_the_ends_of_DateTimeOffset_never_throws(string zoneId)
    {
        var now = new CalendarNow(Place(zoneId), Now.Now);
        var window = ((InstantFilter)TimeWindow.Between(T(0), T(23))).Resolve(now);
        var days = ((InstantFilter)WeekdaySet.Of(DayOfWeek.Sunday, DayOfWeek.Monday)).Resolve(now);

        foreach (var instant in new[] { DateTimeOffset.MinValue, DateTimeOffset.MaxValue })
        {
            var local = instant.UtcTicks + now.Calendar.Zone.GetUtcOffset(instant).Ticks;
            var minutes = (local % TimeSpan.TicksPerDay + TimeSpan.TicksPerDay) % TimeSpan.TicksPerDay / TimeSpan.TicksPerMinute;
            Assert.Equal(minutes < 23 * 60, window.Matches(instant));
            // 0001-01-01 is a Monday, the day before it a Sunday, 9999-12-31 a Friday and the day after it a Saturday.
            Assert.Equal(local < 0 || local / TimeSpan.TicksPerDay == 0, days.Matches(instant));
        }
    }

    [Fact]
    public void A_resolution_writes_what_it_lets_through_with_the_zone_of_a_window_or_weekdays()
    {
        var month = ((InstantFilter)Period.ThisMonth).Resolve(Now);
        var night = ((InstantFilter)Night).Resolve(Now);
        var weekend = ((InstantFilter)WeekdaySet.Weekend).Resolve(Now);
        var anyDay = ((InstantFilter)WeekdaySet.Of(DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday)).Resolve(Now);

        // Instant ranges: the RangeSet's own compact text, which reads back as the same instants.
        Assert.True(RangeSet<DateTimeOffset>.TryParse(month.ToString(), null, out var back, out _));
        for (var instant = new DateTimeOffset(2026, 10, 25, 0, 0, 0, TimeSpan.Zero); instant.Month != 1; instant = instant.AddMinutes(397))
            Assert.Equal(month.Matches(instant), back.Matches(instant));
        Assert.Equal(Night.ToString() + " in America/Sao_Paulo", night.ToString());
        Assert.Equal(WeekdaySet.Weekend.ToString() + " in America/Sao_Paulo", weekend.ToString());
        Assert.DoesNotContain(" in ", anyDay.ToString());
        Assert.Equal("", default(ResolvedInstants).ToString());
    }

    [Fact]
    public void Daylight_saving_moves_the_window_in_UTC()
    {
        var lateEvening = TimeWindow.Between(T(22), T(23));
        var lisbon = ((InstantFilter)lateEvening).Resolve(new CalendarNow(Lisbon, Now.Now));

        Assert.True(lisbon.Matches(new DateTimeOffset(2026, 1, 15, 22, 30, 0, TimeSpan.Zero)));    // winter: UTC+0
        Assert.False(lisbon.Matches(new DateTimeOffset(2026, 7, 15, 22, 30, 0, TimeSpan.Zero)));   // summer: 23:30 local
        Assert.True(lisbon.Matches(new DateTimeOffset(2026, 7, 15, 21, 30, 0, TimeSpan.Zero)));

        // Friday 14:00 UTC is Saturday 00:30 in Adelaide (UTC+10:30 in March).
        var weekend = ((InstantFilter)WeekdaySet.Weekend).Resolve(new CalendarNow(Adelaide, Now.Now));
        Assert.True(weekend.Matches(new DateTimeOffset(2026, 3, 13, 14, 0, 0, TimeSpan.Zero)));
        Assert.False(((InstantFilter)WeekdaySet.Weekend).Resolve(new CalendarNow(SaoPaulo, Now.Now))
            .Matches(new DateTimeOffset(2026, 3, 13, 14, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Windows_and_weekdays_with_no_time_left_out_need_no_zone()
    {
        foreach (TimeWindow window in new[] { default, (TimeWindow)Filter.NotEmpty, (TimeWindow)Filter.Empty, TimeWindow.Nothing })
        {
            var resolved = ((InstantFilter)window).Resolve(default);
            Assert.Equal(window.IsUnrestricted, resolved.IsUnrestricted);
            Assert.Equal(window.AllowsNothing, resolved.AllowsNothing);
            Assert.Equal(window.AcceptsEmpty, resolved.AcceptsEmpty);
            Assert.Equal(window.ToTerm(), resolved.ToTerm());
            Assert.Equal(window.Matches(T(12)), resolved.Matches(Now.Now));
        }
        foreach (var days in new[] { WeekdaySet.Nothing, (WeekdaySet)Filter.NotEmpty, (WeekdaySet)Filter.Empty })
            Assert.Equal(days.ToTerm(), ((InstantFilter)days).Resolve(default).ToTerm());
        Assert.Throws<ArgumentException>(() => ((InstantFilter)Night).Resolve(default));
        Assert.Throws<ArgumentException>(() => ((InstantFilter)WeekdaySet.Weekend).Resolve(default));
    }

    [Fact]
    public void Terms_of_a_window_and_weekdays_name_the_zone_by_its_IANA_id()
    {
        var night = ((InstantFilter)Night.OrEmpty()).Resolve(Now).ToTerm();
        Assert.Equal(new FilterTerm.Local("America/Sao_Paulo", LocalPart.TimeOfDay, Night.ToTerm(), true), night);

        var weekend = ((InstantFilter)WeekdaySet.Weekend).Resolve(Now).ToTerm();
        Assert.Equal(new FilterTerm.Local("America/Sao_Paulo", LocalPart.DayOfWeek, WeekdaySet.Weekend.ToTerm(), false), weekend);

        if (TimeZoneInfo.TryConvertIanaIdToWindowsId("America/Sao_Paulo", out var windowsId))
        {
            var byWindowsId = new CalendarNow(new CalendarContext(TimeZoneInfo.FindSystemTimeZoneById(windowsId)), Now.Now);
            var term = Assert.IsType<FilterTerm.Local>(((InstantFilter)Night).Resolve(byWindowsId).ToTerm());
            Assert.Equal("America/Sao_Paulo", term.ZoneId);
        }
    }

    [Fact]
    public void The_handler_line_resolves_once_and_filters_rows()
    {
        var sales = new[]
        {
            new Sale(D(2026, 11, 2), new DateTimeOffset(2026, 11, 18, 1, 30, 0, TimeSpan.Zero)),    // 22:30 on the 17th in São Paulo
            new Sale(D(2026, 10, 30), new DateTimeOffset(2026, 11, 18, 15, 0, 0, TimeSpan.Zero)),   // 12:00
            new Sale(null, null),
        };

        Assert.Equal([sales[0]], sales.Where((DateFilter)Period.ThisMonth, s => s.Date, Now));
        Assert.Equal([sales[0], sales[2]], sales.Where((DateFilter)Period.ThisMonth.OrEmpty(), s => s.MaybeDate, Now));
        Assert.Equal([sales[0]], sales.Where((InstantFilter)Night, s => s.At, Now));
        Assert.Equal([sales[0]], sales.Where((InstantFilter)Night, s => s.MaybeAt, Now));
        Assert.Equal(sales, sales.Where(default(InstantFilter), s => s.MaybeAt, Now));
    }

    private sealed record Sale(DateOnly? MaybeDate, DateTimeOffset? MaybeAt)
    {
        public DateOnly Date => MaybeDate ?? default;

        public DateTimeOffset At => MaybeAt ?? default;
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var resolved = new[]
        {
            ((InstantFilter)Night).Resolve(Now),
            ((InstantFilter)WeekdaySet.Weekend).Resolve(Now),
            ((InstantFilter)Period.ThisMonth).Resolve(Now),
        };
        var count = 0;
        for (var i = 0; i < 20_000; i++) count += Scan(resolved, i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20_000; i++) count += Scan(resolved, i);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(count > 0);
    }

    private static int Scan(ResolvedInstants[] resolved, int i)
    {
        var instant = Now.Now.AddMinutes(i * 7);
        var hits = 0;
        foreach (var filter in resolved) hits += filter.Matches(instant) ? 1 : 0;
        return hits;
    }

    [Theory]
    [InlineData("""{"Date":{"this":"month"}}""", "period this-month")]
    [InlineData("""{"Date":"today"}""", "period today")]
    [InlineData("""{"Date":"2026-01-05"}""", "range 2026-01-05")]
    [InlineData("""{"Date":{">=":"2026-01-01"}}""", "range 2026-01-01..")]
    [InlineData("""{"Date":{"olderThan":{"days":90}}}""", "aging age>90")]
    [InlineData("""{}""", "none")]
    public void A_date_filter_reads_its_case_from_the_JSON_shape(string json, string expected)
    {
        var read = JsonSerializer.Deserialize<DateSearch>(json)!;

        var got = read.Date switch
        {
            NoFilter => "none",
            ValueRange<DateOnly> range => "range " + range,
            Period period => "period " + period,
            Aging aging => "aging " + aging,
        };
        Assert.Equal(expected, got);
        Assert.Equal(read, JsonSerializer.Deserialize<DateSearch>(JsonSerializer.Serialize(read)));
    }

    [Theory]
    [InlineData("""{"At":{"timeOfDay":["22:00","06:00"]}}""", "window 22:00..06:00")]
    [InlineData("""{"At":{"weekdays":["sat","sun"]}}""", "weekdays sat,sun")]
    [InlineData("""{"At":{"last":{"days":7}}}""", "period last-7-days")]
    [InlineData("""{"At":{">=":"2026-01-01T00:00:00+00:00"}}""", "range")]
    [InlineData("""{}""", "none")]
    public void An_instant_filter_reads_its_case_from_the_JSON_shape(string json, string expected)
    {
        var read = JsonSerializer.Deserialize<InstantSearch>(json)!;

        var got = read.At switch
        {
            NoFilter => "none",
            ValueRange<DateTimeOffset> => "range",
            Period period => "period " + period,
            TimeWindow window => "window " + window,
            WeekdaySet days => "weekdays " + days,
        };
        Assert.Equal(expected, got);
        Assert.Equal(read, JsonSerializer.Deserialize<InstantSearch>(JsonSerializer.Serialize(read)));
    }

    public sealed record DateSearch
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public DateFilter Date { get; init; }
    }

    public sealed record InstantSearch
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public InstantFilter At { get; init; }
    }
}
