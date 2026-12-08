using YFex.Primitives.Collections;

namespace YFex.Filters;

// FilterSpec of a period (⚑FL45, ⚑FL88, 05 §6.1): the rule travels unresolved as Rule with the compact text.
public readonly partial struct Period
{
    /// <summary>
    /// The rule as a <see cref="FilterSpec"/> of <paramref name="path"/>: <see cref="FilterOperator.Rule"/> with the compact
    /// text (<c>this-month</c>), so a saved view keeps the period; <see langword="null"/> for no filter.
    /// </summary>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return IsUnrestricted ? null : FilterSpecs.Rule(path, this);
    }

    /// <summary>
    /// Reads <see cref="FilterOperator.Rule"/> with a period's text. Any other operator is <see cref="FilterProblem.NotSupported"/>:
    /// a leftover, or a fixed range a union's range case reads (05 §6.2).
    /// </summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out Period result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.Operator != FilterOperator.Rule) return FilterSpecs.NotSupported(out result, out problem);
        return spec.Value is { } text
            ? TryParse(text, null, out result, out problem)
            : FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
    }
}
