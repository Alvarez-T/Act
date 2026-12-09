using System.Buffers;
using System.Globalization;
using System.Text;
using YFex.Filters;
using YFex.Helpers;
using YFex.Primitives.Collections;
using YFex.Time;

namespace YFex.Tests.Filters;

/// <summary>
/// Text, hash, canonical form and <c>FilterSpec</c> of core's filter unions and <see cref="NoFilter"/> (filters ⚑FL123–FL126,
/// 03 §6, 05 §2.4), and the strict reading of instants in range text.
/// </summary>
public class FilterUnionTextTests
{
    private static ulong Hash(DateFilter filter)
    {
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return hash.Finish();
    }

    private static ulong Hash(InstantFilter filter)
    {
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return hash.Finish();
    }

    private static ulong CaseHash<T>(T filter, StableHashWriter<T> append)
    {
        var hash = StableHash64.Create();
        append(filter, ref hash);
        return hash.Finish();
    }

    private delegate void StableHashWriter<T>(T filter, ref StableHash64 hash);

    private static readonly TimeWindow Night = TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0));

    [Theory]
    [InlineData("2026-01-05T10:00:00.0000000-03:00..")]
    [InlineData("2026-01-05T10:00:00-03:00..")]
    [InlineData("2026-01-05T10:00-03:00..")]
    [InlineData("2026-01-05T13:00:00Z..")]
    [InlineData("2026-01-05T10:00:00.5+05:30..2026-01-06T00:00Z")]
    public void Instants_read_ISO_8601_with_a_date_a_time_and_an_offset(string text)
    {
        Assert.True(ValueRange<DateTimeOffset>.TryParse(text, CultureInfo.InvariantCulture, out var range, out var problem), problem.ToString());
        Assert.Equal(range, ValueRange<DateTimeOffset>.Parse(range.ToString(), CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("22:00..")]
    [InlineData("2026-01-05..")]
    [InlineData("2026-01-05T10:00:00..")]
    [InlineData("5 Jan 2026 10:00..")]
    [InlineData("Monday, January 5, 2026..")]
    public void Instants_without_a_date_a_time_or_an_offset_are_malformed(string text)
    {
        // The loose parser filled these in with today's date or this machine's offset (⚑FL123).
        Assert.False(ValueRange<DateTimeOffset>.TryParse(text, CultureInfo.InvariantCulture, out _, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
    }

    [Fact]
    public void Date_times_read_ISO_8601_with_a_date_and_a_time_and_keep_the_kind()
    {
        Assert.True(ValueRange<DateTime>.TryParse("2026-01-05T10:00:00Z..", CultureInfo.InvariantCulture, out var utc, out _));
        Assert.Equal(DateTimeKind.Utc, utc.Low.Kind);
        Assert.True(ValueRange<DateTime>.TryParse("2026-01-05T10:00..", CultureInfo.InvariantCulture, out var unspecified, out _));
        Assert.Equal(DateTimeKind.Unspecified, unspecified.Low.Kind);
        Assert.False(ValueRange<DateTime>.TryParse("2026-01-05..", CultureInfo.InvariantCulture, out _, out _));
        Assert.False(ValueRange<DateTime>.TryParse("22:00..", CultureInfo.InvariantCulture, out _, out _));
    }

    [Fact]
    public void NoFilter_hashes_as_version_and_tag_10()
    {
        // Persisted: FilterTypeTag.NoFilter is 10, never renumbered (FilterHash).
        var capture = new ArrayBufferWriter<byte>();
        var hash = StableHash64.Create(0, capture);
        default(NoFilter).AppendTo(ref hash);

        Assert.Equal([1, 10], capture.WrittenSpan.ToArray());
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 10]), Hash(default(DateFilter)));
        Assert.Equal(Hash(default(DateFilter)), Hash(default(InstantFilter)));
    }

    [Fact]
    public void A_union_hashes_as_its_canonical_case()
    {
        Assert.Equal(CaseHash(Period.ThisMonth, (Period p, ref StableHash64 h) => p.AppendTo(ref h)), Hash((DateFilter)Period.ThisMonth));
        Assert.Equal(CaseHash(Night, (TimeWindow w, ref StableHash64 h) => w.AppendTo(ref h)), Hash((InstantFilter)Night));

        DateFilter unrestrictedRange = ValueRange<DateOnly>.Unrestricted;
        DateFilter unrestrictedPeriod = Period.Unrestricted;
        Assert.NotEqual(default, unrestrictedRange);
        Assert.Equal(default, unrestrictedRange.Canonical());
        Assert.Equal(default, unrestrictedPeriod.Canonical());
        Assert.True(unrestrictedRange.IsUnrestricted);
        Assert.Equal(Hash(default(DateFilter)), Hash(unrestrictedRange));
        Assert.Equal(Hash(default(InstantFilter)), Hash((InstantFilter)default(TimeWindow)));
    }

    [Fact]
    public void A_window_or_weekdays_that_only_test_presence_become_the_range()
    {
        InstantFilter emptyWindow = (TimeWindow)Filter.Empty;
        InstantFilter noDays = WeekdaySet.Nothing;
        InstantFilter anyDay = (WeekdaySet)Filter.NotEmpty;

        Assert.Equal((InstantFilter)(ValueRange<DateTimeOffset>)Filter.Empty, emptyWindow.Canonical());
        Assert.Equal((InstantFilter)ValueRange<DateTimeOffset>.Nothing, noDays.Canonical());
        Assert.Equal((InstantFilter)(ValueRange<DateTimeOffset>)Filter.NotEmpty, anyDay.Canonical());
        Assert.Equal(CaseHash((ValueRange<DateTimeOffset>)Filter.Empty, (ValueRange<DateTimeOffset> r, ref StableHash64 h) => r.AppendTo(ref h)), Hash(emptyWindow));
        Assert.Equal("empty", emptyWindow.ToString(null, CultureInfo.InvariantCulture));
        Assert.Equal((InstantFilter)Night, ((InstantFilter)Night).Canonical());
    }

    [Theory]
    [InlineData("", "none")]
    [InlineData("this-month", "period this-month")]
    [InlineData(" today ", "period today")]
    [InlineData("last-30-days@-1", "period previous-30-days")]
    [InlineData("age>90", "aging age>90")]
    [InlineData("aging:0,30,60,90:2,3", "aging aging:0,30,60,90:2,3")]
    [InlineData("2026-01-01..2026-01-31", "range 2026-01-01..2026-01-31")]
    [InlineData("2026-01-05", "range 2026-01-05")]
    [InlineData("EMPTY", "range empty")]
    [InlineData("!empty", "range !empty")]
    [InlineData("nothing", "range nothing")]
    public void A_date_filter_reads_the_text_of_every_case(string text, string expected)
    {
        Assert.True(DateFilter.TryParse(text, CultureInfo.InvariantCulture, out var filter, out var problem), problem.ToString());

        var got = filter switch
        {
            NoFilter => "none",
            ValueRange<DateOnly> range => "range " + range,
            Period period => "period " + period,
            Aging aging => "aging " + aging,
        };
        Assert.Equal(expected, got);
        var written = expected == "none" ? "" : expected[(expected.IndexOf(' ') + 1)..];
        Assert.Equal(written, filter.ToString(null, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("sat,sun", "weekdays sat,sun")]
    [InlineData("mon,fri|empty", "weekdays mon,fri|empty")]
    [InlineData("22:00..06:00", "window 22:00..06:00")]
    [InlineData("08:00..18:00|empty", "window 08:00..18:00|empty")]
    [InlineData("this-month", "period this-month")]
    [InlineData("today", "period today")]
    [InlineData("2026-01-05T10:00:00.0000000-03:00..", "range 2026-01-05T10:00:00.0000000-03:00..")]
    [InlineData("empty", "range empty")]
    [InlineData("nothing", "range nothing")]
    public void An_instant_filter_reads_the_text_of_every_case(string text, string expected)
    {
        Assert.True(InstantFilter.TryParse(text, CultureInfo.InvariantCulture, out var filter, out var problem), problem.ToString());

        var got = filter switch
        {
            NoFilter => "none",
            ValueRange<DateTimeOffset> range => "range " + range,
            Period period => "period " + period,
            TimeWindow window => "window " + window,
            WeekdaySet days => "weekdays " + days,
        };
        Assert.Equal(expected, got);
    }

    [Theory]
    [InlineData("2026-02-01..2026-01-01", FilterProblem.InvertedRange)]
    [InlineData("next-tuesday", FilterProblem.Malformed)]
    [InlineData("age>", FilterProblem.Malformed)]
    public void Text_no_case_reads_reports_the_range_problem(string text, FilterProblem expected)
    {
        Assert.False(DateFilter.TryParse(text, CultureInfo.InvariantCulture, out _, out var problem));
        Assert.Equal(expected, problem);
    }

    [Fact]
    public void Text_no_instant_case_reads_is_malformed()
    {
        Assert.False(InstantFilter.TryParse("22:00..", CultureInfo.InvariantCulture, out _, out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
        Assert.False(InstantFilter.TryParse("sat,someday", CultureInfo.InvariantCulture, out _, out problem));
        Assert.Equal(FilterProblem.Malformed, problem);
    }

    public static TheoryData<DateFilter> DateForms() => new()
    {
        default,
        Period.ThisMonth,
        Period.Last(30, PeriodUnit.Day).Shift(-1).OrEmpty(),
        Aging.Standard.Select(2, 3),
        Aging.OlderThan(90).OrEmpty(),
        ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)),
        ValueRange.AtLeast(new DateOnly(2026, 1, 1)).OrEmpty(),
        (ValueRange<DateOnly>)Filter.Empty,
        ValueRange<DateOnly>.Nothing,
    };

    [Theory]
    [MemberData(nameof(DateForms))]
    public void Every_date_form_round_trips_through_text_utf8_and_FilterSpec(DateFilter filter)
    {
        var text = filter.ToString(null, CultureInfo.InvariantCulture);
        Assert.Equal(filter, DateFilter.Parse(text, CultureInfo.InvariantCulture));

        var utf8 = new byte[512];
        Assert.True(filter.TryFormat(utf8, out var written, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
        Assert.Equal(filter, DateFilter.Parse(utf8.AsSpan(0, written), null));

        var spec = filter.ToFilterSpec("Date");
        if (spec is null) Assert.True(filter.IsUnrestricted);
        else
        {
            Assert.True(DateFilter.TryFromFilterSpec(spec, out var read, out var problem), problem.ToString());
            Assert.Equal(filter, read);
        }
    }

    public static TheoryData<InstantFilter> InstantForms() => new()
    {
        default,
        Night,
        Night.OrEmpty(),
        WeekdaySet.Weekend,
        WeekdaySet.MondayToFriday | Filter.Empty,
        Period.Today,
        Period.Last(7, PeriodUnit.Day),
        ValueRange.AtLeast(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.FromHours(-3))),
        ValueRange.From(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)).Until(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)),
        (ValueRange<DateTimeOffset>)Filter.NotEmpty,
    };

    [Theory]
    [MemberData(nameof(InstantForms))]
    public void Every_instant_form_round_trips_through_text_utf8_and_FilterSpec(InstantFilter filter)
    {
        var text = filter.ToString(null, CultureInfo.InvariantCulture);
        Assert.Equal(filter, InstantFilter.Parse(text, CultureInfo.InvariantCulture));

        var utf8 = new byte[512];
        Assert.True(filter.TryFormat(utf8, out var written, default, null));
        Assert.Equal(filter, InstantFilter.Parse(utf8.AsSpan(0, written), null));

        var spec = filter.ToFilterSpec("At");
        if (spec is null) Assert.True(filter.IsUnrestricted);
        else
        {
            Assert.True(InstantFilter.TryFromFilterSpec(spec, out var read, out var problem), problem.ToString());
            Assert.Equal(filter, read);
        }
    }

    [Fact]
    public void Specs_are_the_cases_and_weekdays_travel_as_a_rule()
    {
        var january = ((DateFilter)ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31))).ToFilterSpec("Date")!;
        Assert.Equal(FilterOperator.Between, january.Operator);
        Assert.Equal(FilterOperator.Rule, ((DateFilter)Period.ThisMonth).ToFilterSpec("Date")!.Operator);

        // WeekdaySet alone writes OneOf day names; inside a union it writes Rule, which reads back (⚑FL126).
        Assert.Equal(FilterOperator.OneOf, WeekdaySet.Weekend.ToFilterSpec("At")!.Operator);
        var weekend = ((InstantFilter)WeekdaySet.Weekend).ToFilterSpec("At")!;
        Assert.Equal(FilterOperator.Rule, weekend.Operator);
        Assert.Equal("sat,sun", weekend.Value);

        Assert.True(DateFilter.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.IsEmpty), out var empty, out _));
        Assert.Equal((DateFilter)(ValueRange<DateOnly>)Filter.Empty, empty);
        Assert.True(DateFilter.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.GreaterOrEqual) { Value = "2026-01-01" }, out var since, out _));
        Assert.Equal((DateFilter)ValueRange.AtLeast(new DateOnly(2026, 1, 1)), since);
        Assert.False(DateFilter.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.Contains) { Value = "x" }, out _, out var problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
    }

    [Fact]
    public void The_unions_are_contextual_filters()
    {
        var now = new CalendarNow(new CalendarContext(TimeZoneInfo.Utc), new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero));

        Assert.Equal(((DateFilter)Period.ThisMonth).Resolve(now), ResolveAny<DateFilter, CalendarNow, ResolvedDays>(Period.ThisMonth, now));
        Assert.True(ResolveAny<InstantFilter, CalendarNow, ResolvedInstants>(default, now).IsUnrestricted);
        Assert.Equal(default(DateFilter), DateFilter.Unrestricted);
        Assert.True(((IValueObject)default(InstantFilter)).IsEmpty);

        static TResolved ResolveAny<TFilter, TContext, TResolved>(in TFilter filter, in TContext context)
            where TFilter : struct, IContextualFilter<TFilter, TContext, TResolved>
            => filter.Resolve(in context);
    }
}
