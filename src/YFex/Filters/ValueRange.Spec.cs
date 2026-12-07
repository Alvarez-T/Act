using System.Globalization;
using YFex.Primitives.Collections;

namespace YFex.Filters;

// A range as a FilterSpec and back (filters ⚑FL88, 05 §6.1). Classic operators carry one end, an exact value or two included
// ends, without empty fields; anything else (exclusive pairs, |empty) travels as Rule with the compact text.
public readonly partial struct ValueRange<T>
{
    /// <inheritdoc cref="IFilter{TSelf, TValue}.ToFilterSpec"/>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!HasEnds) return FilterSpecs.Empties(path, this, IsUnrestricted, AllowsNothing, AcceptsEmpty);
        // The text of an end in the field's partition is spelled in FL-P1 step 6b (⚑FL87); until then the compact text keeps it.
        if (AcceptsEmpty || IsInFieldPartition) return FilterSpecs.Rule(path, this);
        if (HasLow && HasHigh)
        {
            if (!LowIncluded || !HighIncluded) return FilterSpecs.Rule(path, this);
            return _low.CompareTo(_high) == 0
                ? new FilterSpec(path, FilterOperator.Equals) { Value = EndText(in _low) }
                : new FilterSpec(path, FilterOperator.Between) { Values = [EndText(in _low), EndText(in _high)] };
        }
        return HasLow
            ? new FilterSpec(path, LowIncluded ? FilterOperator.GreaterOrEqual : FilterOperator.GreaterThan) { Value = EndText(in _low) }
            : new FilterSpec(path, HighIncluded ? FilterOperator.LessOrEqual : FilterOperator.LessThan) { Value = EndText(in _high) };
    }

    /// <summary>
    /// <inheritdoc cref="IFilter{TSelf, TValue}.TryFromFilterSpec"/> Ends use <typeparamref name="T"/>'s invariant text;
    /// an empty end of <c>Between</c> is open, as a grid sends it; <c>OneOf</c> of one value (and <c>""</c> for empty
    /// fields) is that value exactly.
    /// </summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out ValueRange<T> result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (FilterSpecs.TryCommon<ValueRange<T>, T>(spec, out result, out problem, out var handled) || handled) return problem == FilterProblem.None;
        switch (spec.Operator)
        {
            case FilterOperator.Equals:
                return OneEnd(spec.Value, true, false, true, false, out result, out problem);
            case FilterOperator.GreaterOrEqual or FilterOperator.GreaterThan:
                return OneEnd(spec.Value, true, spec.Operator == FilterOperator.GreaterThan, false, false, out result, out problem);
            case FilterOperator.LessOrEqual or FilterOperator.LessThan:
                return OneEnd(spec.Value, false, false, true, spec.Operator == FilterOperator.LessThan, out result, out problem);
            case FilterOperator.Between:
                if (spec.Values.Count != 2) return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
                var lowText = spec.Values[0].AsSpan().Trim();
                var highText = spec.Values[1].AsSpan().Trim();
                T low = default!, high = default!;
                if ((!lowText.IsEmpty && !TryParseValue(lowText, out low)) || (!highText.IsEmpty && !TryParseValue(highText, out high)))
                    return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
                if (lowText.IsEmpty && highText.IsEmpty)
                {
                    result = default;
                    problem = FilterProblem.None;
                    return true;
                }
                return Built(!lowText.IsEmpty, low, false, !highText.IsEmpty, high, false, rejectsEmpty: true, out result, out problem);
            case FilterOperator.OneOf:
                return OneOf(spec.Values, out result, out problem);
            default:
                return FilterSpecs.NotSupported(out result, out problem);
        }
    }

    private static bool OneEnd(string? text, bool low, bool lowExcluded, bool high, bool highExcluded, out ValueRange<T> result,
        out FilterProblem problem)
    {
        if (text is null || !TryParseValue(text.AsSpan().Trim(), out var value)) return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
        return Built(low, value, lowExcluded, high, value, highExcluded, rejectsEmpty: true, out result, out problem);
    }

    private static bool OneOf(IReadOnlyList<string> values, out ValueRange<T> result, out FilterProblem problem)
    {
        var acceptsEmpty = false;
        string? single = null;
        foreach (var text in values)
        {
            if (text.AsSpan().Trim().IsEmpty) acceptsEmpty = true;
            else if (single is null) single = text;
            else if (single != text) return FilterSpecs.NotSupported(out result, out problem);   // several values: a ValueSet's job
        }
        if (single is null)
        {
            result = acceptsEmpty ? Filter.Empty : Nothing;
            problem = FilterProblem.None;
            return true;
        }
        if (!TryParseValue(single.AsSpan().Trim(), out var value)) return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
        return Built(true, value, false, true, value, false, rejectsEmpty: !acceptsEmpty, out result, out problem);
    }

    private static bool Built(bool hasLow, T low, bool lowExcluded, bool hasHigh, T high, bool highExcluded, bool rejectsEmpty,
        out ValueRange<T> result, out FilterProblem problem)
    {
        problem = ValueRange.Build(hasLow, low, lowExcluded, hasHigh, high, highExcluded, field: false, rejectsEmpty, out result);
        return problem == FilterProblem.None;
    }

    // One end as a FilterSpec value: T's invariant text, ISO 8601 for dates and times, not %-escaped.
    private static string EndText(in T value) => value.ToString(IsIsoTime ? "O" : null, CultureInfo.InvariantCulture);
}
