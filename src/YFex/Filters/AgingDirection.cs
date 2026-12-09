namespace YFex.Filters;

/// <summary>
/// Which way an <see cref="Aging"/> counts days from today (filters ⚑FL29, 03 §3).
/// </summary>
/// <remarks>Persisted in hashes and named in text and JSON: never renumber.</remarks>
public enum AgingDirection : byte
{
    /// <summary>How long ago: the age of a date is today − the date (overdue receivables, stock age, ticket age).</summary>
    Past,

    /// <summary>How far ahead: the age of a date is the date − today (due in, expiring in).</summary>
    Future,
}
