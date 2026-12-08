using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;
using YFex.Time;

namespace YFex.Filters;

// Every PeriodUnit is named in these switches; the constructor refuses any other value.
#pragma warning disable CS8524

/// <summary>
/// A period counted from today, stored as the rule and never as dates (filters ⚑FL27, 03 §2): "this month", "the last 30
/// days", "month to date", "the previous 3 months". A saved view, a deep link or a schedule stays right tomorrow; the server
/// resolves it in the place's calendar (<see cref="Resolve"/>) into a <see cref="ResolvedPeriod"/>, and only that matches.
/// <see langword="default"/> is no filter. Replaces YFex.UI.Public's <c>DatePeriod</c> (⚑DG96).
/// </summary>
/// <remarks>
/// <para>
/// The rule is <see cref="Unit"/>, <see cref="Offset"/> (the first unit, counted from the current one), <see cref="Length"/>
/// (how many units) and <see cref="IsToDate"/> (the last unit is cut at today's place in it). Units are whole and counted
/// from the current one (⚑FL108): <c>Last(3, Month)</c> on 15 November is 1 September to 30 November, <c>Last(30, Day)</c>
/// today and the 29 days before. <see cref="Shift"/> moves by whole periods and <see cref="ShiftYears"/> by years
/// (⚑FL109); business days resolve to the span of the business days counted (⚑FL110).
/// </para>
/// <para>
/// Text (⚑FL28, ⚑FL111): <c>today</c>, <c>yesterday</c>, <c>this-week</c>, <c>last-month</c>, <c>month-to-date</c>,
/// <c>last-30-days</c>, <c>previous-3-months</c>, <c>next-15-days</c>, <c>this-fiscal-year</c>, shifted
/// <c>this-month@-2</c> and <c>last-30-days@-1y</c>, <c>|empty</c> at the end; <c>""</c> is no filter. JSON: <c>"today"</c>,
/// <c>{ "this": "month" }</c>, <c>{ "last": { "days": 30 } }</c>, <c>{ "previous": { "months": 3 } }</c>,
/// <c>{ "toDate": "month" }</c>, with <c>"shift"</c>, <c>"shiftYears"</c> and <c>"empty": true</c> beside them.
/// </para>
/// </remarks>
/// <example><code>
/// var page = await SalesQueries.Search(new() { Date = Period.ThisMonth }).Send(ct);
///
/// // the handler, once per query, in the store's calendar
/// ResolvedPeriod days = q.Date.Resolve(CalendarNow.ForDisplay(store, time));
/// sales = sales.Where(s =&gt; days.Days.Matches(s.Day));
///
/// var previous = Period.Last(30, PeriodUnit.Day).Shift(-1);     // the 30 days before
/// var lastYear = Period.MonthToDate.ShiftYears(-1);              // 1–15 November last year, on 15 November
/// </code></example>
[JsonConverter(typeof(PeriodJsonConverter))]
[UnionCaseJson(
    Keys = [FilterJsonNames.Keys.This, FilterJsonNames.Keys.Last, FilterJsonNames.Keys.Next, FilterJsonNames.Keys.Previous,
        FilterJsonNames.Keys.ToDate, FilterJsonNames.Keys.Shift, FilterJsonNames.Keys.ShiftYears],
    Words = [FilterJsonNames.Keys.Today, FilterJsonNames.Keys.Yesterday, FilterJsonNames.Keys.Tomorrow],
    SharedKeys = [FilterJsonNames.Keys.Empty])]
public readonly partial struct Period : IContextualFilter<Period, CalendarNow, ResolvedPeriod>, ILogValue<Period>
{
    /// <summary>The most years <see cref="ShiftYears"/> may move a period, either way.</summary>
    public const int MaxYears = 100;

    private const byte ToDateFlag = 1;
    private const byte AcceptsEmptyFlag = 2;

    private readonly int _offset;
    private readonly int _length;       // 0: no filter
    private readonly short _years;      // day, week and business-day units only; month-based units fold years into the offset
    private readonly PeriodUnit _unit;
    private readonly byte _flags;

    // Always canonical: Make normalizes, so equal rules have equal fields.
    private Period(PeriodUnit unit, int offset, int length, short years, byte flags)
    {
        _unit = unit;
        _offset = offset;
        _length = length;
        _years = years;
        _flags = flags;
    }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static Period Unrestricted => default;

    /// <summary>Today.</summary>
    public static Period Today => This(PeriodUnit.Day);

    /// <summary>Yesterday.</summary>
    public static Period Yesterday => Previous(1, PeriodUnit.Day);

    /// <summary>This week, from the calendar's week start.</summary>
    public static Period ThisWeek => This(PeriodUnit.Week);

    /// <summary>The week before this one.</summary>
    public static Period LastWeek => Previous(1, PeriodUnit.Week);

    /// <summary>This month, every day of it.</summary>
    public static Period ThisMonth => This(PeriodUnit.Month);

    /// <summary>The month before this one.</summary>
    public static Period LastMonth => Previous(1, PeriodUnit.Month);

    /// <summary>This calendar quarter.</summary>
    public static Period ThisQuarter => This(PeriodUnit.Quarter);

    /// <summary>This calendar year.</summary>
    public static Period ThisYear => This(PeriodUnit.Year);

    /// <summary>The calendar year before this one.</summary>
    public static Period LastYear => Previous(1, PeriodUnit.Year);

    /// <summary>From the 1st of this month to today.</summary>
    public static Period MonthToDate => ToDate(PeriodUnit.Month);

    /// <summary>From 1 January to today.</summary>
    public static Period YearToDate => ToDate(PeriodUnit.Year);

    /// <summary>The current <paramref name="unit"/>, whole: <c>This(Quarter)</c>, <c>This(FiscalYear)</c>.</summary>
    public static Period This(PeriodUnit unit) => Build(unit, 0, 1);

    /// <summary>The current <paramref name="unit"/> from its start to today: <c>ToDate(Month)</c> is month to date.</summary>
    public static Period ToDate(PeriodUnit unit) => Build(unit, 0, 1, toDate: true);

    /// <summary>
    /// The current unit and the <paramref name="count"/> − 1 before it, whole (⚑FL108): <c>Last(30, Day)</c> is today and the 29
    /// days before, <c>Last(3, Month)</c> this month and the two before.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is below 1 or beyond 100 years of the unit.</exception>
    public static Period Last(int count, PeriodUnit unit) => Build(unit, 1 - (long)count, count);

    /// <summary>
    /// The current unit and the <paramref name="count"/> − 1 after it, whole (⚑FL108): <c>Next(15, Day)</c> is today and the 14
    /// days after.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is below 1 or beyond 100 years of the unit.</exception>
    public static Period Next(int count, PeriodUnit unit) => Build(unit, 0, count);

    /// <summary>
    /// The <paramref name="count"/> complete units before the current one: <c>Previous(3, Month)</c> on 15 November is August
    /// to October.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is below 1 or beyond 100 years of the unit.</exception>
    public static Period Previous(int count, PeriodUnit unit) => Build(unit, -(long)count, count);

    /// <summary>
    /// The rule itself: <paramref name="length"/> units starting <paramref name="offset"/> units from the current one, the last
    /// cut at today's place in it when <paramref name="toDate"/>. <c>Create(Month, -1, 1)</c> is last month.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// An unknown unit, a length below 1, or an offset or length beyond 100 years of the unit (2,500 business days).
    /// </exception>
    public static Period Create(PeriodUnit unit, int offset, int length, bool toDate = false)
        => Build(unit, offset, length, toDate);

    /// <summary>
    /// As <see cref="Create"/>, for values that arrive from people or the wire: false with
    /// <see cref="FilterProblem.Malformed"/> instead of throwing.
    /// </summary>
    public static bool TryCreate(PeriodUnit unit, int offset, int length, bool toDate, out Period period, out FilterProblem problem)
    {
        problem = Make(unit, offset, length, toDate, 0, acceptsEmpty: false, out period);
        return problem == FilterProblem.None;
    }

    private static Period Build(PeriodUnit unit, long offset, long length, bool toDate = false)
        => Make(unit, offset, length, toDate, 0, acceptsEmpty: false, out var period) == FilterProblem.None
            ? period
            : (uint)unit > (uint)PeriodUnit.BusinessDay
                ? throw new ArgumentOutOfRangeException(nameof(unit), unit, "Not a period unit.")
                : throw new ArgumentOutOfRangeException(nameof(length), length,
                    $"A period of {unit} has a length of 1 to {MaxUnits(unit)} and an offset of at most {MaxUnits(unit)} either way.");

    /// <summary>No filter: resolves to ranges every value passes. True for <see langword="default"/>.</summary>
    public bool IsUnrestricted => _length == 0;

    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>The unit the period counts in.</summary>
    public PeriodUnit Unit => _unit;

    /// <summary>The first unit, counted from the current one: 0 this one, −1 the one before, +1 the next.</summary>
    public int Offset => _offset;

    /// <summary>How many units; 0 for no filter.</summary>
    public int Length => _length;

    /// <summary>The last unit is cut at today's place in it: "month to date". Never set for days and business days.</summary>
    public bool IsToDate => (_flags & ToDateFlag) != 0;

    /// <summary>
    /// Years the day the period is counted from is moved (⚑FL109): set by <see cref="ShiftYears"/> on day, week and
    /// business-day periods. Month-based units fold years into <see cref="Offset"/> and keep 0 here.
    /// </summary>
    public int YearOffset => _years;

    /// <summary>An empty field (a date with no value) passes too.</summary>
    public bool AcceptsEmpty => IsUnrestricted || (_flags & AcceptsEmptyFlag) != 0;

    /// <summary>The same period, and empty fields pass too.</summary>
    public Period OrEmpty() => IsUnrestricted ? this : new(_unit, _offset, _length, _years, (byte)(_flags | AcceptsEmptyFlag));

    /// <summary>The same period, and empty fields do not pass.</summary>
    public Period WithoutEmpty() => IsUnrestricted ? this : new(_unit, _offset, _length, _years, (byte)(_flags & ~AcceptsEmptyFlag));

    /// <summary>
    /// The period <paramref name="periods"/> whole periods later (earlier when negative), as a range moves by its own length
    /// (⚑FL109): <c>ThisMonth.Shift(-1)</c> is last month, <c>Last(30, Day).Shift(-1)</c> the 30 days before. A to-date period
    /// stays aligned: month to date on 15 November shifted by −1 is 1–15 October. No filter stays no filter.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The result would reach beyond 100 years of the unit.</exception>
    public Period Shift(int periods)
    {
        if (IsUnrestricted || periods == 0) return this;
        return Moved(_offset + (long)periods * _length, _years, nameof(periods), periods);
    }

    /// <summary>
    /// The same period <paramref name="years"/> years later (earlier when negative): "this month last year",
    /// <c>Today.ShiftYears(-1)</c> the same date last year (29 February becomes 28 February). No filter stays no filter.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The result would reach beyond 100 years of the unit.</exception>
    public Period ShiftYears(int years)
    {
        if (IsUnrestricted || years == 0) return this;
        return Moved(_offset, _years + (long)years, nameof(years), years);
    }

    private Period Moved(long offset, long years, string parameter, int value)
        => Make(_unit, offset, _length, IsToDate, years, AcceptsEmpty, out var moved) == FilterProblem.None
            ? moved
            : throw new ArgumentOutOfRangeException(parameter, value, $"The period would reach beyond {MaxYears} years of {_unit}.");

    /// <summary>Already canonical: equal rules have equal values (05 §2.4).</summary>
    public Period Canonical() => this;

    /// <summary>
    /// The days, the instants and how long they hold, in <paramref name="now"/>'s calendar (03 §2): weeks from its week start,
    /// fiscal years from its start month, days starting at the first instant the place's clock shows them (⚑FL102). No filter
    /// resolves to unrestricted ranges that never expire, with or without a calendar.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="now"/> is <see langword="default"/> (no calendar).</exception>
    public ResolvedPeriod Resolve(in CalendarNow now)
    {
        if (IsUnrestricted) return new ResolvedPeriod(default, default, DateTimeOffset.MaxValue);
        var calendar = now.Calendar ?? throw new ArgumentException("A default CalendarNow has no calendar to resolve in.", nameof(now));
        var today = calendar.Today(now.Now);
        var anchor = _years == 0 ? today : today.AddYears(_years);
        var first = First(calendar, anchor, out var last);
        var days = ValueRange.Between(first, last);
        var instants = ValueRange.From(calendar.StartOfDay(first)).Until(calendar.StartOfDay(last.AddDays(1)));
        if (AcceptsEmpty)
        {
            days = days.OrEmpty();
            instants = instants.OrEmpty();
        }
        return new ResolvedPeriod(days, instants, calendar.StartOfDay(today.AddDays(1)));
    }

    // The first and last days the rule means when the period is counted from `anchor` (today, or today moved by the years).
    private DateOnly First(CalendarContext calendar, DateOnly anchor, out DateOnly last)
    {
        var end = _offset + _length - 1;
        switch (_unit)
        {
            case PeriodUnit.Day:
                last = anchor.AddDays(end);
                return anchor.AddDays(_offset);
            case PeriodUnit.Week:
                var week = calendar.StartOfWeek(anchor);
                last = IsToDate ? anchor.AddDays(7 * end) : week.AddDays(7 * (end + 1) - 1);
                return week.AddDays(7 * _offset);
            case PeriodUnit.BusinessDay:
                return BusinessDays(calendar, anchor, _offset, end, out last);
            case PeriodUnit.Month or PeriodUnit.Quarter or PeriodUnit.Year or PeriodUnit.FiscalYear:
                var months = MonthsPerUnit(_unit);
                var start = StartOfUnit(calendar, anchor);
                // One AddMonths from the anchor: the cut keeps today's day, clamped to the month's last day (31 March → 28 February).
                last = IsToDate ? anchor.AddMonths(months * end) : start.AddMonths(months * (end + 1)).AddDays(-1);
                return start.AddMonths(months * _offset);
        }
        throw new InvalidOperationException($"Unknown period unit {_unit}.");
    }

    private DateOnly StartOfUnit(CalendarContext calendar, DateOnly day) => _unit switch
    {
        PeriodUnit.Month => new DateOnly(day.Year, day.Month, 1),
        PeriodUnit.Quarter => new DateOnly(day.Year, (day.Month - 1) / 3 * 3 + 1, 1),
        PeriodUnit.Year => new DateOnly(day.Year, 1, 1),
        PeriodUnit.FiscalYear => calendar.StartOfFiscalYear(day),
        PeriodUnit.Day or PeriodUnit.Week or PeriodUnit.BusinessDay => day,
    };

    // ⚑FL110: business days counted from `day`, `first` and `last` the positions of the period's first and last (0 = today).
    // On a day that is not a business day, a period that includes today keeps its count: it reaches one business day further
    // back, or forward when it starts today. The span holds the non-business days between.
    private static DateOnly BusinessDays(CalendarContext calendar, DateOnly day, int first, int last, out DateOnly lastDay)
    {
        if (calendar.IsBusinessDay(day) || last < 0 || first > 0)
        {
            lastDay = calendar.AddBusinessDays(day, last);
            return calendar.AddBusinessDays(day, first);
        }
        if (first < 0)
        {
            lastDay = calendar.AddBusinessDays(day, last == 0 ? -1 : last);
            return calendar.AddBusinessDays(day, first - 1);
        }
        lastDay = calendar.AddBusinessDays(day, last + 1);
        return calendar.AddBusinessDays(day, 1);
    }

    private static int MonthsPerUnit(PeriodUnit unit) => unit switch
    {
        PeriodUnit.Month => 1,
        PeriodUnit.Quarter => 3,
        PeriodUnit.Year or PeriodUnit.FiscalYear => 12,
        PeriodUnit.Day or PeriodUnit.Week or PeriodUnit.BusinessDay => 0,
    };

    // A period reaches at most 100 years of its unit either way, so resolving never leaves DateOnly's range.
    internal static int MaxUnits(PeriodUnit unit) => unit switch
    {
        PeriodUnit.Day => 36_600,
        PeriodUnit.Week => 5_220,
        PeriodUnit.Month => 1_200,
        PeriodUnit.Quarter => 400,
        PeriodUnit.Year or PeriodUnit.FiscalYear => MaxYears,
        PeriodUnit.BusinessDay => 2_500,
    };

    // The one place a period is built: checks the limits and normalizes, so equal rules have equal fields.
    internal static FilterProblem Make(PeriodUnit unit, long offset, long length, bool toDate, long years, bool acceptsEmpty,
        out Period period)
    {
        period = default;
        if ((uint)unit > (uint)PeriodUnit.BusinessDay) return FilterProblem.Malformed;
        var months = MonthsPerUnit(unit);
        if (months > 0)
        {
            offset += years * (12 / months);
            years = 0;
        }
        var max = MaxUnits(unit);
        if (length < 1 || length > max || Math.Abs(offset) > max || Math.Abs(years) > MaxYears) return FilterProblem.Malformed;
        if (unit is PeriodUnit.Day or PeriodUnit.BusinessDay) toDate = false;
        var flags = (byte)((toDate ? ToDateFlag : 0) | (acceptsEmpty ? AcceptsEmptyFlag : 0));
        period = new Period(unit, (int)offset, (int)length, (short)years, flags);
        return FilterProblem.None;
    }

    /// <summary>Appends the type and the rule, not its resolved days, to a stable hash (05 §2.4).</summary>
    public void AppendTo(ref StableHash64 hash)
    {
        FilterHash.Begin(ref hash, FilterTypeTag.Period);
        hash.Append((byte)_unit);
        hash.Append(_offset);
        hash.Append(_length);
        hash.Append((int)_years);
        hash.Append(_flags);
    }

    public static bool operator ==(Period a, Period b) => a.Equals(b);

    public static bool operator !=(Period a, Period b) => !a.Equals(b);

    public bool Equals(Period other)
        => _unit == other._unit && _offset == other._offset && _length == other._length && _years == other._years
            && _flags == other._flags;

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Period other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(_unit, _offset, _length, _years, _flags);

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<Period>.Write(in Period value, ref LogWriter writer, ushort field)
    {
        Span<char> buffer = stackalloc char[MaxTextLength];
        value.TryFormat(buffer, out var written, default, null);
        writer.Write(field, buffer[..written]);
    }
}
