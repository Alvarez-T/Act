using YFex.Filters;
using YFex.Time;

namespace YFex.Tests.Time;

/// <summary>
/// The calendar of a place (time T-P6, ⚑T18; filters ⚑FL102, ⚑T17): local times in DST gaps and repeats from the zone's
/// real offsets (São Paulo, Lisbon, Lord Howe's 30-minute shift), the place's day (Kolkata, +05:30), week and fiscal year
/// starts, business days around a holiday, and the trusted now of a guarding filter.
/// </summary>
public class CalendarContextTests
{
    private static readonly CalendarContext SaoPaulo = Place("America/Sao_Paulo");
    private static readonly CalendarContext Lisbon = Place("Europe/Lisbon");
    private static readonly CalendarContext LordHowe = Place("Australia/Lord_Howe");
    private static readonly CalendarContext Kolkata = Place("Asia/Kolkata");

    private static CalendarContext Place(string id) => new(TimeZoneInfo.FindSystemTimeZoneById(id));

    private static DateTimeOffset At(int y, int mo, int d, int h, int mi, double offsetHours)
        => new(y, mo, d, h, mi, 0, TimeSpan.FromHours(offsetHours));

    [Fact]
    public void Sao_Paulo_2018_skipped_midnight_and_the_day_starts_at_one()
    {
        var day = new DateOnly(2018, 11, 4);

        var map = SaoPaulo.Map(day, TimeOnly.MinValue);

        map.Kind.Should().Be(LocalTimeKind.Skipped);
        map.Instant.Should().Be(At(2018, 11, 4, 1, 0, -2));
        map.Instant.Offset.Should().Be(TimeSpan.FromHours(-2));
        map.Later.Should().Be(map.Instant);
        SaoPaulo.StartOfDay(day).Should().Be(At(2018, 11, 4, 1, 0, -2));
        var instants = SaoPaulo.DayInstants(day);
        (instants.High - instants.Low).Should().Be(TimeSpan.FromHours(23));
        instants.Matches(At(2018, 11, 4, 1, 0, -2)).Should().BeTrue();
        instants.Matches(At(2018, 11, 5, 0, 0, -2)).Should().BeFalse("the end is excluded");
        SaoPaulo.Map(day, new TimeOnly(0, 30)).Instant.Should().Be(At(2018, 11, 4, 1, 0, -2), "any time in the jump maps to its end");
    }

    [Fact]
    public void Sao_Paulo_2019_repeated_the_last_hour_of_February_16th()
    {
        var map = SaoPaulo.Map(new DateOnly(2019, 2, 16), new TimeOnly(23, 30));

        map.Kind.Should().Be(LocalTimeKind.Repeated);
        map.Instant.Should().Be(At(2019, 2, 16, 23, 30, -2));
        map.Later.Should().Be(At(2019, 2, 16, 23, 30, -3));
        var instants = SaoPaulo.DayInstants(new DateOnly(2019, 2, 16));
        (instants.High - instants.Low).Should().Be(TimeSpan.FromHours(25));
    }

    [Fact]
    public void Lisbon_skips_and_repeats_an_hour_in_2026()
    {
        var spring = Lisbon.Map(new DateOnly(2026, 3, 29), new TimeOnly(1, 30));
        var autumn = Lisbon.Map(new DateOnly(2026, 10, 25), new TimeOnly(1, 30));
        var summer = Lisbon.Map(new DateOnly(2026, 6, 1), new TimeOnly(12, 0));

        spring.Kind.Should().Be(LocalTimeKind.Skipped);
        spring.Instant.Should().Be(At(2026, 3, 29, 2, 0, 1));
        autumn.Kind.Should().Be(LocalTimeKind.Repeated);
        autumn.Instant.Should().Be(At(2026, 10, 25, 1, 30, 1));
        autumn.Later.Should().Be(At(2026, 10, 25, 1, 30, 0));
        summer.Kind.Should().Be(LocalTimeKind.Exact);
        summer.Instant.Offset.Should().Be(TimeSpan.FromHours(1));
        Lisbon.StartOfDay(new DateOnly(2026, 3, 29)).Should().Be(At(2026, 3, 29, 0, 0, 0), "midnight itself exists that day");
    }

    [Fact]
    public void Lord_Howe_shifts_thirty_minutes()
    {
        var spring = LordHowe.Map(new DateOnly(2026, 10, 4), new TimeOnly(2, 15));
        var autumn = LordHowe.Map(new DateOnly(2026, 4, 5), new TimeOnly(1, 45));

        spring.Kind.Should().Be(LocalTimeKind.Skipped);
        spring.Instant.Should().Be(At(2026, 10, 4, 2, 30, 11));
        autumn.Kind.Should().Be(LocalTimeKind.Repeated);
        autumn.Instant.Should().Be(At(2026, 4, 5, 1, 45, 11), "the first time, before the clock moves back");
        autumn.Later.Should().Be(At(2026, 4, 5, 1, 45, 10.5));
        var instants = LordHowe.DayInstants(new DateOnly(2026, 10, 4));
        (instants.High - instants.Low).Should().Be(TimeSpan.FromHours(23.5));
    }

    [Theory]
    [InlineData("2026-12-07T18:29:59Z", "2026-12-07")]
    [InlineData("2026-12-07T18:30:00Z", "2026-12-08")]
    public void Kolkata_turns_the_day_at_18_30_UTC(string now, string today)
        => Kolkata.Today(DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture))
            .Should().Be(DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture));

    [Fact]
    public void A_sale_late_in_Sao_Paulo_is_that_day_there_wherever_it_is_read()
    {
        var sale = At(2026, 3, 10, 23, 30, -3);

        SaoPaulo.DayOf(sale).Should().Be(new DateOnly(2026, 3, 10));
        Lisbon.DayOf(sale).Should().Be(new DateOnly(2026, 3, 11));
    }

    [Theory]
    [InlineData(DayOfWeek.Monday, "2026-12-09", "2026-12-07")]
    [InlineData(DayOfWeek.Sunday, "2026-12-09", "2026-12-06")]
    [InlineData(DayOfWeek.Monday, "2026-12-13", "2026-12-07")]
    [InlineData(DayOfWeek.Sunday, "2026-12-13", "2026-12-13")]
    [InlineData(DayOfWeek.Monday, "2026-12-07", "2026-12-07")]
    public void The_week_starts_on_the_calendar_s_day(DayOfWeek start, string day, string expected)
        => (SaoPaulo with { WeekStart = start }).StartOfWeek(DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture))
            .Should().Be(DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));

    [Fact]
    public void The_fiscal_year_starts_in_April()
    {
        var april = SaoPaulo with { FiscalYearStartMonth = 4 };

        april.StartOfFiscalYear(new DateOnly(2026, 3, 31)).Should().Be(new DateOnly(2025, 4, 1));
        april.StartOfFiscalYear(new DateOnly(2026, 4, 1)).Should().Be(new DateOnly(2026, 4, 1));
        SaoPaulo.StartOfFiscalYear(new DateOnly(2026, 7, 9)).Should().Be(new DateOnly(2026, 1, 1));
    }

    private static readonly CalendarContext WithHoliday = SaoPaulo with { Holidays = new Holidays(new DateOnly(2026, 9, 7)) };

    [Fact]
    public void Business_days_skip_the_weekend_and_a_holiday()
    {
        // September 2026: the 5th and 6th are a weekend, Monday the 7th a holiday.
        WithHoliday.IsBusinessDay(new DateOnly(2026, 9, 4)).Should().BeTrue();
        WithHoliday.IsBusinessDay(new DateOnly(2026, 9, 7)).Should().BeFalse();
        WithHoliday.NextBusinessDay(new DateOnly(2026, 9, 5)).Should().Be(new DateOnly(2026, 9, 8));
        WithHoliday.NextBusinessDay(new DateOnly(2026, 9, 8)).Should().Be(new DateOnly(2026, 9, 8), "a business day is its own next");
        WithHoliday.AddBusinessDays(new DateOnly(2026, 9, 4), 1).Should().Be(new DateOnly(2026, 9, 8));
        WithHoliday.AddBusinessDays(new DateOnly(2026, 9, 8), -1).Should().Be(new DateOnly(2026, 9, 4));
        WithHoliday.AddBusinessDays(new DateOnly(2026, 9, 8), 0).Should().Be(new DateOnly(2026, 9, 8));
        WithHoliday.BusinessDaysBetween(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 15)).Should().Be(9);
        WithHoliday.BusinessDaysBetween(new DateOnly(2026, 9, 15), new DateOnly(2026, 9, 1)).Should().Be(-9);
        WithHoliday.NthBusinessDay(2026, 9, 5).Should().Be(new DateOnly(2026, 9, 8));
        ((Action)(() => WithHoliday.NthBusinessDay(2026, 9, 30))).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void The_work_week_decides_which_days_count()
    {
        var sixDays = SaoPaulo with { WorkWeek = WeekdaySet.MondayToFriday | DayOfWeek.Saturday };
        var none = SaoPaulo with { WorkWeek = WeekdaySet.Nothing };

        sixDays.IsBusinessDay(new DateOnly(2026, 9, 5)).Should().BeTrue();
        SaoPaulo.IsBusinessDay(new DateOnly(2026, 9, 5)).Should().BeFalse();
        ((Action)(() => none.NextBusinessDay(new DateOnly(2026, 9, 5)))).Should().Throw<InvalidOperationException>();
        ((Action)(() => none.AddBusinessDays(new DateOnly(2026, 9, 5), 1))).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Defaults_and_checks()
    {
        SaoPaulo.WeekStart.Should().Be(DayOfWeek.Monday);
        SaoPaulo.FiscalYearStartMonth.Should().Be(1);
        SaoPaulo.WorkWeek.Should().Be(WeekdaySet.MondayToFriday);
        SaoPaulo.Holidays.Should().BeSameAs(IHolidayCalendar.None);
        SaoPaulo.IsFallback.Should().BeFalse();
        ((Action)(() => _ = SaoPaulo with { FiscalYearStartMonth = 13 })).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => _ = SaoPaulo with { WeekStart = (DayOfWeek)7 })).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => _ = SaoPaulo with { Holidays = null! })).Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new CalendarContext(null!))).Should().Throw<ArgumentNullException>();
        (SaoPaulo with { }).Should().Be(SaoPaulo);
    }

    private static readonly DateTimeOffset Noon = At(2026, 12, 8, 12, 0, -3);

    [Fact]
    public void A_display_filter_takes_the_plain_clock()
    {
        var now = CalendarNow.ForDisplay(SaoPaulo, new FixedClock(Noon));

        now.Now.Should().Be(Noon);
        now.Calendar.Should().BeSameAs(SaoPaulo);
        now.Today.Should().Be(new DateOnly(2026, 12, 8));
    }

    [Fact]
    public void A_guarding_filter_refuses_a_clock_it_cannot_trust()
    {
        CalendarNow.TryForGuard(SaoPaulo, new FixedClock(Noon), TimeSpan.FromMinutes(5), out var plain).Should().BeFalse();
        plain.Should().Be(default(CalendarNow));
        CalendarNow.TryForGuard(SaoPaulo, TimeProvider.System, TimeSpan.FromMinutes(5), out _).Should().BeFalse();

        var anchored = new TrustedInstant(Noon, TimeSpan.FromMilliseconds(20), TimeSourceKind.CentralAnchor, TimeSpan.FromMinutes(1), TimeFlags.None);
        CalendarNow.TryForGuard(SaoPaulo, new TrustedClock(anchored), TimeSpan.FromMinutes(5), out var trusted).Should().BeTrue();
        trusted.Now.Should().Be(Noon);

        var vague = anchored with { Uncertainty = TimeSpan.FromHours(1) };
        CalendarNow.TryForGuard(SaoPaulo, new TrustedClock(vague), TimeSpan.FromMinutes(5), out _).Should().BeFalse();
    }

    private sealed class Holidays(params DateOnly[] days) : IHolidayCalendar
    {
        public bool IsHoliday(DateOnly day) => Array.IndexOf(days, day) >= 0;
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    }

    private sealed class TrustedClock(TrustedInstant now) : TimeProvider, ITrustedClock
    {
        public TrustedInstant GetTrustedNow() => now;

        public ValueTask<TrustedInstant> WaitForAnchorAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(now);

        public override DateTimeOffset GetUtcNow() => now.Value;
    }
}
