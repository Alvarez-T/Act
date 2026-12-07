namespace YFex.Filters;

/// <summary>
/// A filter whose values have no <see cref="RawValue"/> form, so it has no <see cref="FilterTerm"/> and no stable hash
/// (filters ⚑FL78): a <c>T</c> without <see cref="IRawValue{TSelf}"/> (<see cref="Money"/> has one with its currency since
/// ⚑FL86), or a value its <c>ToRaw</c> refuses. Matching, intersection, text and JSON still work. A cache catches this one type and skips
/// caching the query; projections let it surface as a developer error.
/// </summary>
public sealed class FilterTermUnavailableException : InvalidOperationException
{
    /// <summary>Creates the exception for values of <paramref name="valueType"/>.</summary>
    public FilterTermUnavailableException(Type valueType, string reason, Exception? innerException = null)
        : base($"A filter over {valueType.Name} has no term or hash: {reason}", innerException)
        => ValueType = valueType;

    /// <summary>The type of the filter's values.</summary>
    public Type ValueType { get; }
}
