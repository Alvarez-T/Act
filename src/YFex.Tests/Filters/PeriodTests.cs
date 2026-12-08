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

/// <summary>A date field: a fixed range of days or a period counted from today (filters 03 §6, before core's DateFilter).</summary>
public readonly partial struct SaleDayFilter : IFilterUnion<ValueRange<DateOnly>, Period>;

/// <summary>
/// A period counted from today (filters ⚑FL27, ⚑FL28, ⚑FL108–FL111, 03 §2): presets and their resolution in a place's
/// calendar, DST and zones (São Paulo, Lisbon, Adelaide's and Lord Howe's half hours), week start, fiscal year, to-date
/// alignment, business days, <c>ValidUntil</c>, text, UTF-8, JSON and spec round trips, problems, the hash and a union.
/// </summary>
public class PeriodTests
{
    private static readonly CalendarContext SaoPaulo = Place("America/Sao_Paulo");
    private static readonly CalendarContext Lisbon = Place("Europe/Lisbon");
    private static readonly CalendarContext Adelaide = Place("Australia/Adelaide");
    private static readonly CalendarContext LordHowe = Place("Australia/Lord_Howe");

    // Wednesday.
    private static readonly DateOnly November18 = new(2026, 11, 18);

    private static CalendarContext Place(string id) => new(TimeZoneInfo.FindSystemTimeZoneById(id));

    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    private static CalendarNow At(CalendarContext calendar, DateOnly day, int hour = 12, int minute = 0)
        => new(calendar, calendar.Map(day, new TimeOnly(hour, minute)).Instant);

    private static (DateOnly First, DateOnly Last) Days(Period period, CalendarNow now)
    {
        var days = period.Resolve(now).Days;
        return (days.Low, days.High);
    }

    private static (DateOnly, DateOnly) Days(Period period, DateOnly today, CalendarContext? calendar = null)
        => Days(period, At(calendar ?? SaoPaulo, today));

    [Theory]
    [InlineData("today", "2026-11-18", "2026-11-18")]
    [InlineData("yesterday", "2026-11-17", "2026-11-17")]
    [InlineData("tomorrow", "2026-11-19", "2026-11-19")]
    [InlineData("this-week", "2026-11-16", "2026-11-22")]
    [InlineData("last-week", "2026-11-09", "2026-11-15")]
    [InlineData("next-week", "2026-11-23", "2026-11-29")]
    [InlineData("week-to-date", "2026-11-16", "2026-11-18")]
    [InlineData("this-month", "2026-11-01", "2026-11-30")]
    [InlineData("last-month", "2026-10-01", "2026-10-31")]
    [InlineData("month-to-date", "2026-11-01", "2026-11-18")]
    [InlineData("this-quarter", "2026-10-01", "2026-12-31")]
    [InlineData("last-quarter", "2026-07-01", "2026-09-30")]
    [InlineData("this-year", "2026-01-01", "2026-12-31")]
    [InlineData("last-year", "2025-01-01", "2025-12-31")]
    [InlineData("year-to-date", "2026-01-01", "2026-11-18")]
    [InlineData("this-fiscal-year", "2026-01-01", "2026-12-31")]
    [InlineData("last-7-days", "2026-11-12", "2026-11-18")]
    [InlineData("last-30-days", "2026-10-20", "2026-11-18")]
    [InlineData("next-15-days", "2026-11-18", "2026-12-02")]
    [InlineData("previous-3-months", "2026-08-01", "2026-10-31")]
    [InlineData("last-3-months", "2026-09-01", "2026-11-30")]
    [InlineData("last-3-months-to-date", "2026-09-01", "2026-11-18")]
    [InlineData("next-2-weeks", "2026-11-16", "2026-11-29")]
    [InlineData("previous-2-quarters", "2026-04-01", "2026-09-30")]
    [InlineData("this-month@-2", "2026-09-01", "2026-09-30")]
    [InlineData("month-to-date@-1", "2026-10-01", "2026-10-18")]
    [InlineData("last-30-days@-30", "2026-09-20", "2026-10-19")]
    [InlineData("today@-1y", "2025-11-18", "2025-11-18")]
    [InlineData("this-week@-1y", "2025-11-17", "2025-11-23")]
    public void A_period_resolves_to_its_days_on_Wednesday_18_November_2026(string text, string first, string last)
    {
        var period = Period.Parse(text, CultureInfo.InvariantCulture);

        Assert.Equal((DateOnly.Parse(first, CultureInfo.InvariantCulture), DateOnly.Parse(last, CultureInfo.InvariantCulture)),
            Days(period, November18));
    }

    [Fact]
    public void Presets_are_their_rules()
    {
        Assert.Equal(Period.This(PeriodUnit.Day), Period.Today);
        Assert.Equal(Period.Create(PeriodUnit.Day, -1, 1), Period.Yesterday);
        Assert.Equal(Period.Create(PeriodUnit.Week, -1, 1), Period.LastWeek);
        Assert.Equal(Period.Create(PeriodUnit.Month, -1, 1), Period.LastMonth);
        Assert.Equal(Period.Create(PeriodUnit.Year, -1, 1), Period.LastYear);
        Assert.Equal(Period.Create(PeriodUnit.Month, 0, 1, toDate: true), Period.MonthToDate);
        Assert.Equal(Period.ToDate(PeriodUnit.Year), Period.YearToDate);
        Assert.Equal(Period.Create(PeriodUnit.Day, -29, 30), Period.Last(30, PeriodUnit.Day));
        Assert.Equal(Period.Create(PeriodUnit.Month, -3, 3), Period.Previous(3, PeriodUnit.Month));
        Assert.Equal(Period.Create(PeriodUnit.Day, 0, 15), Period.Next(15, PeriodUnit.Day));
        Assert.Equal(Period.Today, Period.Last(1, PeriodUnit.Day));
        Assert.Equal(Period.ThisMonth, Period.Next(1, PeriodUnit.Month));
        Assert.Equal(Period.Today, Period.ToDate(PeriodUnit.Day));
        Assert.Equal(Period.This(PeriodUnit.BusinessDay), Period.ToDate(PeriodUnit.BusinessDay));
        Assert.Equal(PeriodUnit.Month, Period.ThisMonth.Unit);
        Assert.Equal(-29, Period.Last(30, PeriodUnit.Day).Offset);
        Assert.Equal(30, Period.Last(30, PeriodUnit.Day).Length);
        Assert.True(Period.MonthToDate.IsToDate);
        Assert.False(Period.ThisMonth.AcceptsEmpty);
    }

    // YFex.UI's DatePeriod, as YDataGrid computes it today with a Monday week (⚑DG96): every member is a Period, on every day.
    [Fact]
    public void Every_DatePeriod_member_resolves_as_the_grid_computes_it()
    {
        for (var today = D(2026, 1, 1); today <= D(2028, 12, 31); today = today.AddDays(1))
        {
            var weekStart = today.AddDays(-(((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7));
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var quarterStart = new DateOnly(today.Year, (today.Month - 1) / 3 * 3 + 1, 1);
            var now = At(SaoPaulo, today);
            Assert.Equal((today, today), Days(Period.Today, now));
            Assert.Equal((today.AddDays(-1), today.AddDays(-1)), Days(Period.Yesterday, now));
            Assert.Equal((weekStart, weekStart.AddDays(6)), Days(Period.ThisWeek, now));
            Assert.Equal((weekStart.AddDays(-7), weekStart.AddDays(-1)), Days(Period.LastWeek, now));
            Assert.Equal((today.AddDays(-6), today), Days(Period.Last(7, PeriodUnit.Day), now));
            Assert.Equal((monthStart, monthStart.AddMonths(1).AddDays(-1)), Days(Period.ThisMonth, now));
            Assert.Equal((monthStart.AddMonths(-1), monthStart.AddDays(-1)), Days(Period.LastMonth, now));
            Assert.Equal((today.AddDays(-29), today), Days(Period.Last(30, PeriodUnit.Day), now));
            Assert.Equal((quarterStart, quarterStart.AddMonths(3).AddDays(-1)), Days(Period.ThisQuarter, now));
            Assert.Equal((new DateOnly(today.Year, 1, 1), new DateOnly(today.Year, 12, 31)), Days(Period.ThisYear, now));
            Assert.Equal((new DateOnly(today.Year - 1, 1, 1), new DateOnly(today.Year - 1, 12, 31)), Days(Period.LastYear, now));
        }
    }

    [Fact]
    public void Whole_periods_tile_the_calendar_when_shifted()
    {
        Period[] periods =
        [
            Period.Today, Period.ThisWeek, Period.ThisMonth, Period.ThisQuarter, Period.ThisYear, Period.This(PeriodUnit.FiscalYear),
            Period.Last(30, PeriodUnit.Day), Period.Previous(3, PeriodUnit.Month), Period.Next(2, PeriodUnit.Week),
            Period.Last(2, PeriodUnit.FiscalYear),
        ];
        var calendar = SaoPaulo with { FiscalYearStartMonth = 4, WeekStart = DayOfWeek.Sunday };
        for (var today = D(2027, 12, 20); today <= D(2028, 3, 10); today = today.AddDays(1))
        {
            var now = At(calendar, today);
            foreach (var period in periods)
            {
                var (first, last) = Days(period, now);
                Assert.True(first <= last, $"{period} on {today}");
                Assert.Equal(last.AddDays(1), Days(period.Shift(1), now).First);
                Assert.Equal(first.AddDays(-1), Days(period.Shift(-1), now).Last);
                Assert.Equal(period, period.Shift(-3).Shift(3));
            }
        }
    }

    [Fact]
    public void Week_starts_on_the_calendars_day()
    {
        var monday = SaoPaulo;
        var sunday = SaoPaulo with { WeekStart = DayOfWeek.Sunday };
        var wednesday = November18;
        var sundayDate = D(2026, 11, 22);

        Assert.Equal((D(2026, 11, 16), D(2026, 11, 22)), Days(Period.ThisWeek, wednesday, monday));
        Assert.Equal((D(2026, 11, 15), D(2026, 11, 21)), Days(Period.ThisWeek, wednesday, sunday));
        Assert.Equal((D(2026, 11, 16), D(2026, 11, 22)), Days(Period.ThisWeek, sundayDate, monday));
        Assert.Equal((D(2026, 11, 22), D(2026, 11, 28)), Days(Period.ThisWeek, sundayDate, sunday));
        Assert.Equal((D(2026, 11, 15), D(2026, 11, 21)), Days(Period.LastWeek, sundayDate, sunday));
        Assert.Equal((D(2026, 11, 22), D(2026, 11, 22)), Days(Period.ToDate(PeriodUnit.Week), sundayDate, sunday));
    }

    [Fact]
    public void Fiscal_year_starting_in_April()
    {
        var april = SaoPaulo with { FiscalYearStartMonth = 4 };
        var fiscal = Period.This(PeriodUnit.FiscalYear);

        Assert.Equal((D(2026, 4, 1), D(2027, 3, 31)), Days(fiscal, November18, april));
        Assert.Equal((D(2026, 4, 1), D(2027, 3, 31)), Days(fiscal, D(2027, 2, 10), april));
        Assert.Equal((D(2026, 4, 1), D(2027, 3, 31)), Days(fiscal, D(2026, 4, 1), april));
        Assert.Equal((D(2025, 4, 1), D(2026, 3, 31)), Days(fiscal, D(2026, 3, 31), april));
        Assert.Equal((D(2025, 4, 1), D(2026, 3, 31)), Days(Period.Previous(1, PeriodUnit.FiscalYear), November18, april));
        Assert.Equal((D(2026, 4, 1), November18), Days(Period.ToDate(PeriodUnit.FiscalYear), November18, april));
        Assert.Equal((D(2025, 4, 1), D(2025, 11, 18)), Days(Period.ToDate(PeriodUnit.FiscalYear).ShiftYears(-1), November18, april));
        Assert.Equal((D(2026, 10, 1), D(2026, 12, 31)), Days(Period.ThisQuarter, November18, april));
    }

    [Fact]
    public void To_date_periods_stay_aligned_when_shifted()
    {
        Assert.Equal((D(2026, 10, 1), D(2026, 10, 15)), Days(Period.MonthToDate.Shift(-1), D(2026, 11, 15)));
        Assert.Equal((D(2026, 2, 1), D(2026, 2, 28)), Days(Period.MonthToDate.Shift(-1), D(2026, 3, 31)));
        Assert.Equal((D(2028, 2, 1), D(2028, 2, 29)), Days(Period.MonthToDate.Shift(-1), D(2028, 3, 31)));
        Assert.Equal((D(2025, 11, 1), D(2025, 11, 15)), Days(Period.MonthToDate.ShiftYears(-1), D(2026, 11, 15)));
        Assert.Equal((D(2027, 1, 1), D(2027, 2, 28)), Days(Period.YearToDate.ShiftYears(-1), D(2028, 2, 29)));
        Assert.Equal((D(2026, 7, 1), D(2026, 8, 18)), Days(Period.ToDate(PeriodUnit.Quarter).Shift(-1), November18));

        var threeMonthsToDate = Period.Create(PeriodUnit.Month, -2, 3, toDate: true);
        Assert.Equal((D(2026, 9, 1), D(2026, 11, 15)), Days(threeMonthsToDate, D(2026, 11, 15)));
        Assert.Equal((D(2026, 6, 1), D(2026, 8, 15)), Days(threeMonthsToDate.Shift(-1), D(2026, 11, 15)));
        Assert.Equal((D(2026, 11, 16), November18), Days(Period.ToDate(PeriodUnit.Week), November18));
    }

    [Fact]
    public void Shift_moves_by_whole_periods_and_ShiftYears_by_years()
    {
        Assert.Equal(Period.LastMonth, Period.ThisMonth.Shift(-1));
        Assert.Equal(Period.Create(PeriodUnit.Day, -59, 30), Period.Last(30, PeriodUnit.Day).Shift(-1));
        Assert.Equal(Period.Create(PeriodUnit.Month, -6, 3), Period.Previous(3, PeriodUnit.Month).Shift(-1));
        Assert.Equal(Period.Create(PeriodUnit.Month, -12, 1), Period.ThisMonth.ShiftYears(-1));
        Assert.Equal(Period.Create(PeriodUnit.Quarter, -4, 1), Period.ThisQuarter.ShiftYears(-1));
        Assert.Equal(Period.LastYear, Period.ThisYear.ShiftYears(-1));
        Assert.Equal(0, Period.ThisMonth.ShiftYears(-1).YearOffset);
        Assert.Equal(-1, Period.Today.ShiftYears(-1).YearOffset);
        Assert.Equal(Period.Today, Period.Today.ShiftYears(-1).ShiftYears(1));
        Assert.Equal(Period.ThisMonth, Period.ThisMonth.Shift(0));
        Assert.Equal(Period.Unrestricted, Period.Unrestricted.Shift(-1).ShiftYears(-1));
        Assert.Equal(Period.ThisMonth.OrEmpty().Shift(-1), Period.LastMonth.OrEmpty());

        Assert.Equal((D(2027, 2, 28), D(2027, 2, 28)), Days(Period.Today.ShiftYears(-1), D(2028, 2, 29)));
        Assert.Equal((D(2025, 10, 20), D(2025, 11, 18)), Days(Period.Last(30, PeriodUnit.Day).ShiftYears(-1), November18));

        Assert.Throws<ArgumentOutOfRangeException>(() => Period.ThisMonth.Shift(1_201));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Today.ShiftYears(-101));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.ThisMonth.ShiftYears(-101));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Last(30, PeriodUnit.Day).Shift(int.MinValue));
    }

    private sealed class Holidays(params DateOnly[] days) : IHolidayCalendar
    {
        private readonly HashSet<DateOnly> _days = [.. days];

        public bool IsHoliday(DateOnly day) => _days.Contains(day);
    }

    [Fact]
    public void Business_days_count_business_days_and_keep_their_count_on_a_day_off()
    {
        var saturday = D(2026, 11, 21);
        var days = (int count) => Period.Last(count, PeriodUnit.BusinessDay);

        Assert.Equal((D(2026, 11, 12), November18), Days(days(5), November18));
        Assert.Equal((D(2026, 11, 16), D(2026, 11, 20)), Days(days(5), saturday));
        Assert.Equal((D(2026, 11, 23), D(2026, 11, 27)), Days(Period.Next(5, PeriodUnit.BusinessDay), saturday));
        Assert.Equal((D(2026, 11, 20), D(2026, 11, 20)), Days(Period.Previous(1, PeriodUnit.BusinessDay), saturday));
        Assert.Equal((D(2026, 11, 23), D(2026, 11, 23)), Days(Period.This(PeriodUnit.BusinessDay), saturday));
        Assert.Equal((D(2026, 11, 18), D(2026, 11, 24)), Days(Period.Create(PeriodUnit.BusinessDay, -2, 5), saturday));
        Assert.Equal((D(2026, 11, 12), D(2026, 11, 17)), Days(Period.Previous(4, PeriodUnit.BusinessDay), November18));

        var friday20Off = SaoPaulo with { Holidays = new Holidays(D(2026, 11, 20)) };
        Assert.Equal((D(2026, 11, 13), D(2026, 11, 19)), Days(days(5), saturday, friday20Off));
        Assert.Equal((D(2026, 11, 19), D(2026, 11, 23)), Days(days(2), D(2026, 11, 23), friday20Off));
    }

    [Fact]
    public void Days_are_the_places_days_and_instants_follow_its_clock()
    {
        // 22:30 in São Paulo is already the next day in UTC and Lisbon: the period is the store's.
        var lateSale = new CalendarNow(SaoPaulo, new DateTimeOffset(2026, 11, 18, 1, 30, 0, TimeSpan.Zero));
        Assert.Equal((D(2026, 11, 17), D(2026, 11, 17)), Days(Period.Today, lateSale));
        Assert.Equal((D(2026, 11, 18), D(2026, 11, 18)), Days(Period.Today, new CalendarNow(Lisbon, lateSale.Now)));

        var today = Period.Today.Resolve(At(SaoPaulo, November18));
        Assert.Equal(new DateTimeOffset(2026, 11, 18, 0, 0, 0, TimeSpan.FromHours(-3)), today.Instants.Low);
        Assert.Equal(new DateTimeOffset(2026, 11, 19, 0, 0, 0, TimeSpan.FromHours(-3)), today.Instants.High);
        Assert.True(today.Instants.LowIncluded);
        Assert.False(today.Instants.HighIncluded);
    }

    [Fact]
    public void Sao_Paulo_2018_day_without_midnight_starts_at_one()
    {
        var day = D(2018, 11, 4);
        var resolved = Period.Today.Resolve(At(SaoPaulo, day));

        Assert.Equal(new DateTimeOffset(2018, 11, 4, 1, 0, 0, TimeSpan.FromHours(-2)), resolved.Instants.Low);
        Assert.Equal(new DateTimeOffset(2018, 11, 5, 0, 0, 0, TimeSpan.FromHours(-2)), resolved.Instants.High);
        Assert.Equal(TimeSpan.FromHours(23), resolved.Instants.High - resolved.Instants.Low);
        Assert.Equal(resolved.Instants.High, resolved.ValidUntil);

        var dayBefore = Period.Today.Resolve(At(SaoPaulo, D(2018, 11, 3), 23, 59));
        Assert.Equal(new DateTimeOffset(2018, 11, 4, 1, 0, 0, TimeSpan.FromHours(-2)), dayBefore.ValidUntil);
        Assert.Equal(TimeSpan.FromHours(24), dayBefore.Instants.High - dayBefore.Instants.Low);
    }

    [Fact]
    public void Lisbon_month_with_the_autumn_hour_has_one_hour_more()
    {
        var october = Period.ThisMonth.Resolve(At(Lisbon, D(2026, 10, 25)));
        var day = Period.Today.Resolve(At(Lisbon, D(2026, 10, 25)));

        Assert.Equal(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.FromHours(1)), october.Instants.Low);
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), october.Instants.High);
        Assert.Equal(TimeSpan.FromHours(31 * 24 + 1), october.Instants.High - october.Instants.Low);
        Assert.Equal(TimeSpan.FromHours(25), day.Instants.High - day.Instants.Low);
        var spring = Period.Today.Resolve(At(Lisbon, D(2026, 3, 29))).Instants;
        Assert.Equal(TimeSpan.FromHours(23), spring.High - spring.Low);
    }

    [Fact]
    public void Half_hour_zones_Adelaide_and_Lord_Howe()
    {
        var adelaide = Period.ThisMonth.Resolve(At(Adelaide, D(2026, 10, 15)));
        Assert.Equal(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.FromHours(9.5)), adelaide.Instants.Low);
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.FromHours(10.5)), adelaide.Instants.High);
        var adelaideSpring = Period.Today.Resolve(At(Adelaide, D(2026, 10, 4)));
        Assert.Equal(TimeSpan.FromHours(23), adelaideSpring.Instants.High - adelaideSpring.Instants.Low);
        Assert.Equal(new DateTimeOffset(2026, 10, 5, 0, 0, 0, TimeSpan.FromHours(10.5)), adelaideSpring.ValidUntil);

        var lordHoweSpring = Period.Today.Resolve(At(LordHowe, D(2026, 10, 4)));
        var lordHoweAutumn = Period.Today.Resolve(At(LordHowe, D(2026, 4, 5)));
        Assert.Equal(TimeSpan.FromHours(23.5), lordHoweSpring.Instants.High - lordHoweSpring.Instants.Low);
        Assert.Equal(TimeSpan.FromHours(24.5), lordHoweAutumn.Instants.High - lordHoweAutumn.Instants.Low);
        Assert.Equal(new DateTimeOffset(2026, 10, 5, 0, 0, 0, TimeSpan.FromHours(11)), lordHoweSpring.ValidUntil);
    }

    [Fact]
    public void ValidUntil_is_the_next_midnight_in_the_zone()
    {
        var lastSecond = new CalendarNow(SaoPaulo, new DateTimeOffset(2026, 11, 18, 23, 59, 59, TimeSpan.FromHours(-3)));
        var midnight = new DateTimeOffset(2026, 11, 19, 0, 0, 0, TimeSpan.FromHours(-3));

        var before = Period.Last(30, PeriodUnit.Day).Resolve(lastSecond);
        var after = Period.Last(30, PeriodUnit.Day).Resolve(new CalendarNow(SaoPaulo, midnight));

        Assert.Equal(midnight, before.ValidUntil);
        Assert.Equal(November18, before.Days.High);
        Assert.Equal(D(2026, 11, 19), after.Days.High);
        Assert.Equal(midnight.AddDays(1), after.ValidUntil);
        Assert.Equal(midnight, Period.ThisMonth.Resolve(lastSecond).ValidUntil);
        // 02:59:59 UTC on the 19th: Lisbon is already on its 19th, so its period holds until its 20th.
        Assert.Equal(new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero),
            Period.ThisMonth.Resolve(new CalendarNow(Lisbon, lastSecond.Now)).ValidUntil);
    }

    [Fact]
    public void No_filter_resolves_to_unrestricted_ranges_without_a_calendar()
    {
        var resolved = Period.Unrestricted.Resolve(default);

        Assert.True(default(Period).IsUnrestricted);
        Assert.True(default(Period).AcceptsEmpty);
        Assert.True(resolved.Days.IsUnrestricted);
        Assert.True(resolved.Instants.IsUnrestricted);
        Assert.Equal(DateTimeOffset.MaxValue, resolved.ValidUntil);
        Assert.Throws<ArgumentException>(() => Period.Today.Resolve(default));
    }

    [Fact]
    public void Empties_carry_into_both_resolved_ranges()
    {
        var resolved = Period.ThisMonth.OrEmpty().Resolve(At(SaoPaulo, November18));

        Assert.True(resolved.Days.AcceptsEmpty);
        Assert.True(resolved.Instants.AcceptsEmpty);
        Assert.False(Period.ThisMonth.Resolve(At(SaoPaulo, November18)).Days.AcceptsEmpty);
        Assert.Equal(Period.ThisMonth, Period.ThisMonth.OrEmpty().WithoutEmpty());
    }

    [Fact]
    public void Resolves_through_the_contextual_filter_contract()
    {
        static TResolved ResolveAny<TFilter, TContext, TResolved>(in TFilter filter, in TContext context)
            where TFilter : struct, IContextualFilter<TFilter, TContext, TResolved>
            => filter.Resolve(in context);

        var now = At(SaoPaulo, November18);

        Assert.Equal(Period.ThisMonth.Resolve(now), ResolveAny<Period, CalendarNow, ResolvedPeriod>(Period.ThisMonth, now));
        Assert.Equal(Period.ThisMonth, Period.ThisMonth.Canonical());
    }

    [Fact]
    public void Factories_refuse_what_no_period_means()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Last(0, PeriodUnit.Day));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Next(-1, PeriodUnit.Week));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Previous(101, PeriodUnit.Year));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Last(2_501, PeriodUnit.BusinessDay));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.This((PeriodUnit)7));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Create(PeriodUnit.Month, 1_201, 1));
        Assert.False(Period.TryCreate(PeriodUnit.Day, 0, 0, false, out _, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
        Assert.True(Period.TryCreate(PeriodUnit.Day, -36_600, 36_600, false, out var longest, out _));
        Assert.Equal((November18.AddDays(-36_600), D(2026, 11, 17)), Days(longest, November18));
    }

    public static TheoryData<string, string> Forms => new()
    {
        { "", "null" },
        { "today", "\"today\"" },
        { "yesterday", "\"yesterday\"" },
        { "tomorrow", "\"tomorrow\"" },
        { "this-week", """{"this":"week"}""" },
        { "last-week", """{"last":"week"}""" },
        { "next-week", """{"next":"week"}""" },
        { "this-month", """{"this":"month"}""" },
        { "last-month", """{"last":"month"}""" },
        { "month-to-date", """{"toDate":"month"}""" },
        { "year-to-date", """{"toDate":"year"}""" },
        { "this-quarter", """{"this":"quarter"}""" },
        { "this-fiscal-year", """{"this":"fiscalYear"}""" },
        { "fiscal-year-to-date", """{"toDate":"fiscalYear"}""" },
        { "this-business-day", """{"this":"businessDay"}""" },
        { "last-30-days", """{"last":{"days":30}}""" },
        { "next-15-days", """{"next":{"days":15}}""" },
        { "previous-3-months", """{"previous":{"months":3}}""" },
        { "next-3-quarters", """{"next":{"quarters":3}}""" },
        { "previous-2-business-days", """{"previous":{"businessDays":2}}""" },
        { "last-5-business-days", """{"last":{"businessDays":5}}""" },
        { "last-2-fiscal-years", """{"last":{"fiscalYears":2}}""" },
        { "last-3-months-to-date", """{"toDate":{"months":3}}""" },
        { "last-3-months@-4", """{"last":{"months":3},"shift":-4}""" },
        { "this-month@-2", """{"this":"month","shift":-2}""" },
        { "this-month@-12", """{"this":"month","shift":-12}""" },
        { "month-to-date@-1", """{"toDate":"month","shift":-1}""" },
        { "last-30-days@-30", """{"last":{"days":30},"shift":-30}""" },
        { "today@3", """{"this":"day","shift":3}""" },
        { "today@-1y", """{"this":"day","shiftYears":-1}""" },
        { "this-week@-1y", """{"this":"week","shiftYears":-1}""" },
        { "yesterday|empty", """{"last":"day","empty":true}""" },
        { "this-month|empty", """{"this":"month","empty":true}""" },
        { "last-30-days@-30@-1y|empty", """{"last":{"days":30},"shift":-30,"shiftYears":-1,"empty":true}""" },
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public void Text_UTF8_JSON_and_spec_round_trip(string text, string json)
    {
        Assert.True(Period.TryParse(text, CultureInfo.InvariantCulture, out var period, out var problem), $"{text}: {problem}");
        Assert.Equal(text, period.ToString());
        Assert.Equal(text, period.ToString(null, CultureInfo.InvariantCulture));

        var utf8 = new byte[96];
        Assert.True(period.TryFormat(utf8, out var written, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
        Assert.Equal(period, Period.Parse(utf8.AsSpan(0, written), null));

        Assert.Equal(json, JsonSerializer.Serialize(period));
        Assert.Equal(period, JsonSerializer.Deserialize<Period>(json));

        var spec = period.ToFilterSpec("Date");
        if (period.IsUnrestricted) Assert.Null(spec);
        else
        {
            Assert.Equal(FilterOperator.Rule, spec!.Operator);
            Assert.Equal(text, spec.Value);
            Assert.True(Period.TryFromFilterSpec(spec, out var read, out _));
            Assert.Equal(period, read);
        }
    }

    [Theory]
    [InlineData(" THIS-MONTH ", "this-month")]
    [InlineData("last-1-days", "today")]
    [InlineData("last-1-month", "this-month")]
    [InlineData("next-1-days", "today")]
    [InlineData("previous-1-days", "yesterday")]
    [InlineData("previous-month", "last-month")]
    [InlineData("this-month-to-date", "month-to-date")]
    [InlineData("today-to-date", "today")]
    [InlineData("business-day-to-date", "this-business-day")]
    [InlineData("this-month@-1y", "this-month@-12")]
    [InlineData("this-quarter@-1y", "this-quarter@-4")]
    [InlineData("this-year@-1y", "last-year")]
    [InlineData("this-month@-1", "last-month")]
    [InlineData("this-month@0", "this-month")]
    [InlineData("today@+1", "tomorrow")]
    [InlineData("today@-1Y@2", "today@2@-1y")]
    [InlineData("last-30-day", "last-30-days")]
    [InlineData("previous-3-months@3", "next-3-months")]
    [InlineData("Last-7-Days|EMPTY", "last-7-days|empty")]
    public void Other_spellings_read_as_the_canonical_period(string text, string canonical)
        => Assert.Equal(canonical, Period.Parse(text, CultureInfo.InvariantCulture).ToString());

    [Theory]
    [InlineData("month")]
    [InlineData("fortnight")]
    [InlineData("this-3-months")]
    [InlineData("last-0-days")]
    [InlineData("last--3-days")]
    [InlineData("last-3")]
    [InlineData("last-3-moons")]
    [InlineData("last-month@")]
    [InlineData("last-month@x")]
    [InlineData("this-month@1@2")]
    [InlineData("today@-1y@-2y")]
    [InlineData("last-36601-days")]
    [InlineData("today@-101y")]
    [InlineData("this-month@-1201")]
    [InlineData("this-month|empty|empty")]
    public void Unknown_text_is_malformed(string text)
    {
        Assert.False(Period.TryParse(text, CultureInfo.InvariantCulture, out var result, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
        Assert.Equal(default, result);
        Assert.Throws<FormatException>(() => Period.Parse(text, CultureInfo.InvariantCulture));
        Assert.False(Period.TryParse(Encoding.UTF8.GetBytes(text), null, out _));
    }

    public sealed record Search
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public Period Date { get; init; }
    }

    [Theory]
    [InlineData("5")]
    [InlineData("[]")]
    [InlineData("\"someday\"")]
    [InlineData("\"Today\"")]
    [InlineData("{}")]
    [InlineData("""{"shift":1}""")]
    [InlineData("""{"this":{"months":3}}""")]
    [InlineData("""{"this":"month","last":"week"}""")]
    [InlineData("""{"this":"moon"}""")]
    [InlineData("""{"last":{"days":0}}""")]
    [InlineData("""{"last":{"days":1.5}}""")]
    [InlineData("""{"last":{"days":3,"weeks":1}}""")]
    [InlineData("""{"last":{"day":3}}""")]
    [InlineData("""{"last":{"days":40000}}""")]
    [InlineData("""{"this":"month","shift":1,"shift":2}""")]
    [InlineData("""{"this":"month","shiftYears":-101}""")]
    [InlineData("""{"this":"month","empty":"only"}""")]
    [InlineData("""{"this":"month","nothing":true}""")]
    public void Refused_JSON_is_a_problem_at_the_fields_path(string json)
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search>("{\"Date\":" + json + "}"));

        Assert.Equal(FilterProblem.Malformed, e.Problem);
        Assert.Equal("$.Date", e.Path);
    }

    [Fact]
    public void JSON_reads_escaped_names_and_a_record_leaves_no_filter_out()
    {
        Assert.Equal(Period.ThisMonth, JsonSerializer.Deserialize<Period>("""{"\u0074his":"month"}"""));
        Assert.Equal(Period.Today, JsonSerializer.Deserialize<Period>("\"\\u0074oday\""));
        Assert.Equal(Period.ThisMonth.OrEmpty(), JsonSerializer.Deserialize<Period>("""{"empty":true,"this":"month"}"""));
        Assert.Equal(Period.ThisMonth, JsonSerializer.Deserialize<Period>("""{"this":"month","empty":false}"""));
        Assert.Equal("{}", JsonSerializer.Serialize(new Search()));
        Assert.Equal(new Search(), JsonSerializer.Deserialize<Search>("""{"Date":null}"""));
        Assert.Equal("""{"Date":{"this":"month"}}""", JsonSerializer.Serialize(new Search { Date = Period.ThisMonth }));
    }

    [Fact]
    public void Spec_reads_only_a_rule()
    {
        Assert.False(Period.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.Between) { Values = ["2026-01-01", "2026-01-31"] }, out _, out var between));
        Assert.Equal(FilterProblem.NotSupported, between);
        Assert.False(Period.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.IsEmpty), out _, out var empty));
        Assert.Equal(FilterProblem.NotSupported, empty);
        Assert.False(Period.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.Rule), out _, out var noText));
        Assert.Equal(FilterProblem.Malformed, noText);
        Assert.False(Period.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.Rule) { Value = "next-tuesday" }, out _, out var unknown));
        Assert.Equal(FilterProblem.Malformed, unknown);
        Assert.True(Period.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.Rule) { Value = "" }, out var none, out _));
        Assert.True(none.IsUnrestricted);
    }

    [Fact]
    public void Hash_is_XXH64_of_version_tag_and_the_rule()
    {
        // Persisted (cache keys, saved views): FilterTypeTag.Period is 7, never renumbered (FilterHash).
        foreach (var (text, _) in Forms.Select(row => ((string)row[0], (string)row[1])))
        {
            var period = Period.Parse(text, null);
            var capture = new ArrayBufferWriter<byte>();
            var hash = StableHash64.Create(0, capture);
            period.AppendTo(ref hash);
            Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
            Assert.Equal(16, capture.WrittenCount);
            Assert.Equal([1, 7], capture.WrittenSpan[..2].ToArray());
        }
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 7, 2, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0]), Hash(Period.ThisMonth));
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 7, 0, 227, 255, 255, 255, 30, 0, 0, 0, 255, 255, 255, 255, 2]),
            Hash(Period.Last(30, PeriodUnit.Day).ShiftYears(-1).OrEmpty()));
        Assert.Equal(Hash(Period.Create(PeriodUnit.Month, -12, 1)), Hash(Period.ThisMonth.ShiftYears(-1)));
        Assert.Equal(Hash(Period.Today), Hash(Period.ToDate(PeriodUnit.Day)));
        Assert.NotEqual(Hash(Period.ThisMonth), Hash(Period.MonthToDate));
        Assert.NotEqual(Hash(Period.ThisMonth), Hash(Period.ThisMonth.OrEmpty()));
    }

    private static ulong Hash(Period value)
    {
        var hash = StableHash64.Create();
        value.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Equality_and_hash_code_follow_the_rule()
    {
        Assert.Equal(Period.ThisMonth.ShiftYears(-1), Period.Create(PeriodUnit.Month, -12, 1));
        Assert.True(Period.Today == Period.Last(1, PeriodUnit.Day));
        Assert.True(Period.Today != Period.Yesterday);
        Assert.Equal(Period.Today.GetHashCode(), Period.Last(1, PeriodUnit.Day).GetHashCode());
        Assert.False(Period.Today.Equals((object)Period.Yesterday));
        Assert.Equal(Forms.Count(), Forms.Select(row => Period.Parse((string)row[0], null)).Distinct().Count());
    }

    [Fact]
    public void Matching_a_resolved_period_allocates_nothing()
    {
        var resolved = Period.Last(30, PeriodUnit.Day).Resolve(At(SaoPaulo, November18));
        var count = 0;
        for (var i = 0; i < 20_000; i++) count += Scan(resolved, i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20_000; i++) count += Scan(resolved, i);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(count > 0);
    }

    private static int Scan(in ResolvedPeriod resolved, int i)
    {
        var day = new DateOnly(2026, 9, 1).AddDays(i % 120);
        var instant = new DateTimeOffset(2026, 9, 1, 0, 0, 0, TimeSpan.Zero).AddHours(i % 2_880);
        return (resolved.Days.Matches(day) ? 1 : 0) + (resolved.Instants.Matches(instant) ? 1 : 0);
    }

    [Theory]
    [InlineData("\"today\"", "period today")]
    [InlineData("""{"this":"month"}""", "period this-month")]
    [InlineData("""{"last":{"days":30},"empty":true}""", "period last-30-days|empty")]
    [InlineData("\"2026-11-18\"", "range 2026-11-18")]
    [InlineData("""{">=":"2026-01-01"}""", "range 2026-01-01..")]
    [InlineData("null", "none")]
    public void A_union_tells_a_period_from_a_range_of_days(string json, string expected)
    {
        var read = JsonSerializer.Deserialize<SaleDayFilter>(json);

        var got = read switch
        {
            NoFilter => "none",
            Period period => "period " + period,
            ValueRange<DateOnly> range => "range " + range,
        };
        Assert.Equal(expected, got);
        Assert.Equal(read, JsonSerializer.Deserialize<SaleDayFilter>(JsonSerializer.Serialize(read)));
    }
}
