namespace YFex.Filters;

/// <summary>
/// Why a filter value that arrived from a person or the wire is not valid (filters ⚑FL62, 01 §10). Core cannot name
/// YFex.Validation's <c>Violation</c>, so filter types report one of these; YFex.Validation maps each to a rule code
/// (<c>filter.range.inverted</c>…) with its message. Developer errors throw from the factories instead.
/// </summary>
public enum FilterProblem : byte
{
    /// <summary>The value is valid.</summary>
    None,

    /// <summary>Text or JSON the filter type cannot read.</summary>
    Malformed,

    /// <summary>A range whose low end is above its high end (<c>10..5</c>).</summary>
    InvertedRange,

    /// <summary>A range no value can fall in although its ends are in order (<c>(5..5)</c>).</summary>
    EmptyRange,

    /// <summary>A range whose ends cannot be compared with each other (two currencies).</summary>
    IncomparableEnds,

    /// <summary>A set with more values than the type or the query accepts.</summary>
    TooManyValues,

    /// <summary>A text filter longer than the type or the query accepts.</summary>
    TextTooLong,
}
