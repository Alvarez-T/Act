using YFex.Primitives.Collections;

namespace YFex.Filters;

// A set of ranges as a FilterSpec and back (filters ⚑FL88, 05 §6.1): one band is its range's classic operator, "anything but
// one value" without empty fields is NotEquals (as ValueSet<T> writes it), anything else travels as Rule with the compact text.
public readonly partial struct RangeSet<T>
{
    /// <inheritdoc cref="IFilter{TSelf, TValue}.ToFilterSpec"/>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var bands = _bands;
        if (bands is null || bands.Length == 0) return FilterSpecs.Empties(path, this, IsUnrestricted, AllowsNothing, AcceptsEmpty);
        if (bands.Length == 1)
        {
            var spec = (AcceptsEmpty ? bands[0].OrEmpty() : bands[0]).ToFilterSpec(path)!;
            // The set's own text, so an end with ',' or '!' reads back as one band.
            return spec.Operator == FilterOperator.Rule ? FilterSpecs.Rule(path, this) : spec;
        }
        if (!AcceptsEmpty && IsComplementForm(bands) && Gaps(bands) is [var only] && only.IsExactly(out _))
            return new FilterSpec(path, FilterOperator.NotEquals) { Value = only.ToFilterSpec(path)!.Value };
        return FilterSpecs.Rule(path, this);
    }

    /// <summary>
    /// <inheritdoc cref="IFilter{TSelf, TValue}.TryFromFilterSpec"/> Reads what <see cref="ValueRange{T}"/> reads (one
    /// band), <c>NotEquals</c> as every value but that one without empty fields, and <c>Rule</c> with this type's text.
    /// </summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out RangeSet<T> result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (FilterSpecs.TryCommon<RangeSet<T>, T>(spec, out result, out problem, out var handled) || handled) return problem == FilterProblem.None;
        if (spec.Operator == FilterOperator.NotEquals)
        {
            if (!ValueRange<T>.TryFromFilterSpec(spec with { Operator = FilterOperator.Equals }, out var exactly, out problem)) return false;
            result = (!FromRange(in exactly)).WithEmpties(rejectsEmpty: true);
            return true;
        }
        if (!ValueRange<T>.TryFromFilterSpec(spec, out var range, out problem)) return false;
        result = FromRange(in range);
        return true;
    }
}
