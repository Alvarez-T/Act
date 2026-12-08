namespace YFex.Filters;

/// <summary>
/// The unit a <see cref="Period"/> counts in (filters ⚑FL27, 03 §2). Weeks start on the calendar's
/// <see cref="Time.CalendarContext.WeekStart"/>, fiscal years on its <see cref="Time.CalendarContext.FiscalYearStartMonth"/>,
/// business days follow its work week and holidays (⚑FL103, ⚑FL110). Quarters are calendar quarters (January to March…).
/// </summary>
/// <remarks>Persisted in hashes and named in text and JSON: never renumber.</remarks>
public enum PeriodUnit : byte
{
    /// <summary>A day of the place's calendar.</summary>
    Day,

    /// <summary>A week, from the calendar's week start.</summary>
    Week,

    /// <summary>A calendar month.</summary>
    Month,

    /// <summary>A calendar quarter: January to March, April to June, July to September, October to December.</summary>
    Quarter,

    /// <summary>A calendar year.</summary>
    Year,

    /// <summary>A fiscal year, from the calendar's fiscal year start month.</summary>
    FiscalYear,

    /// <summary>A business day: a day of the work week that is not a holiday (⚑FL110).</summary>
    BusinessDay,
}
