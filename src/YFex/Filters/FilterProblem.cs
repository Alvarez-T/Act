using System.Text.Json;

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

    /// <summary>A set with more values, or a set of ranges with more bands, than the type or the query accepts.</summary>
    TooManyValues,

    /// <summary>A text filter longer than the type or the query accepts.</summary>
    TextTooLong,

    /// <summary>
    /// A form the filter type cannot hold, such as a <see cref="Primitives.Collections.FilterSpec"/> whose operator is
    /// <c>Contains</c> on a range: a leftover the caller filters in memory or refuses (filters 05 §6.2, ⚑FL88).
    /// </summary>
    NotSupported,
}

/// <summary>
/// A filter's JSON that its reader refuses (filters ⚑FL85, 05 §4): <see cref="Problem"/> says why, and System.Text.Json
/// sets <see cref="JsonException.Path"/> to the property that holds the filter (<c>$.Total</c>, <c>$[1].Total</c>). A
/// converter can only return a valid value or throw, so the boundary that deserializes a request catches this one type and
/// reports <see cref="Problem"/> at <see cref="JsonException.Path"/> as a validation error, never the message.
/// </summary>
/// <example><code>
/// try { search = JsonSerializer.Deserialize&lt;SalesSearch&gt;(json, options); }
/// catch (FilterJsonException e) { return Invalid(e.Path, e.Problem); }   // $.Total, InvertedRange
/// </code></example>
public sealed class FilterJsonException : JsonException
{
    /// <summary>Creates the exception for <paramref name="problem"/>; <paramref name="message"/> is for developers only.</summary>
    public FilterJsonException(FilterProblem problem, string message, Exception? innerException = null)
        : base(message, innerException)
        => Problem = problem;

    /// <summary>Why the filter was refused; <see cref="FilterProblem.Malformed"/> for JSON of the wrong shape.</summary>
    public FilterProblem Problem { get; }
}
