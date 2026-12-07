using System.Globalization;
using YFex.Primitives.Collections;

namespace YFex.Filters;

// What every filter type's FilterSpec mapping shares (filters ⚑FL88, 05 §6.1): no filter is no spec, the empties shortcuts are
// IsEmpty / IsNotEmpty, anything without a classic operator travels as Rule with the compact text, and Rule, IsEmpty,
// IsNotEmpty and Expression read the same way for every type.
internal static class FilterSpecs
{
    internal static FilterSpec Rule<TFilter>(string path, in TFilter filter) where TFilter : ISpanFormattable
        => new(path, FilterOperator.Rule) { Value = filter.ToString(null, CultureInfo.InvariantCulture) };

    /// <summary>A filter with no test: null for no filter, <c>IsEmpty</c>, <c>IsNotEmpty</c>, or <c>Rule</c> <c>nothing</c>.</summary>
    internal static FilterSpec? Empties<TFilter>(string path, in TFilter filter, bool isUnrestricted, bool allowsNothing,
        bool acceptsEmpty) where TFilter : ISpanFormattable
    {
        if (isUnrestricted) return null;
        if (allowsNothing) return Rule(path, in filter);
        return new FilterSpec(path, acceptsEmpty ? FilterOperator.IsEmpty : FilterOperator.IsNotEmpty);
    }

    /// <summary>
    /// Reads the operators every type reads alike. False with <paramref name="handled"/> false for the operators the type
    /// maps itself.
    /// </summary>
    internal static bool TryCommon<TSelf, TValue>(FilterSpec spec, out TSelf result, out FilterProblem problem, out bool handled)
        where TSelf : struct, IFilter<TSelf, TValue>
    {
        handled = true;
        switch (spec.Operator)
        {
            case FilterOperator.Rule:
                return spec.Value is { } text
                    ? TSelf.TryParse(text, CultureInfo.InvariantCulture, out result, out problem)
                    : Fail(FilterProblem.Malformed, out result, out problem);
            case FilterOperator.IsEmpty:
                return TSelf.TryParse("empty", CultureInfo.InvariantCulture, out result, out problem);
            case FilterOperator.IsNotEmpty:
                return TSelf.TryParse("!empty", CultureInfo.InvariantCulture, out result, out problem);
            case FilterOperator.Contains or FilterOperator.Equals or FilterOperator.StartsWith or FilterOperator.OneOf
                or FilterOperator.NotEquals or FilterOperator.GreaterThan or FilterOperator.GreaterOrEqual
                or FilterOperator.LessThan or FilterOperator.LessOrEqual or FilterOperator.Between:
                handled = false;
                return Fail(FilterProblem.None, out result, out problem);
            default:
                // Expression: the Expressions filter dialect, never a filter type (05 §6.1); an operator added later alike.
                return NotSupported(out result, out problem);
        }
    }

    internal static bool NotSupported<TSelf>(out TSelf result, out FilterProblem problem) where TSelf : struct
        => Fail(FilterProblem.NotSupported, out result, out problem);

    internal static bool Fail<TSelf>(FilterProblem why, out TSelf result, out FilterProblem problem) where TSelf : struct
    {
        result = default;
        problem = why;
        return false;
    }
}
