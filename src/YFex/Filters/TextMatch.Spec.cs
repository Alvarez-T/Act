using YFex.Primitives.Collections;

namespace YFex.Filters;

// A text filter as a FilterSpec and back (filters ⚑FL88, 05 §6.1): Contains, StartsWith and Equals carry the folded test the
// grid's filter row means (case and accents ignored); negation, other folds, EndsWith, Words and |empty travel as Rule.
public readonly partial struct TextMatch
{
    /// <inheritdoc cref="IFilter{TSelf, TValue}.ToFilterSpec"/>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (_pattern is null) return FilterSpecs.Empties(path, this, IsUnrestricted, AllowsNothing, AcceptsEmpty);
        if (IsNegated || AcceptsEmpty || Fold != TextFold.Folded) return FilterSpecs.Rule(path, this);
        return Mode switch
        {
            TextMatchMode.Contains => new FilterSpec(path, FilterOperator.Contains) { Value = Text },
            TextMatchMode.StartsWith => new FilterSpec(path, FilterOperator.StartsWith) { Value = Text },
            TextMatchMode.Equals => new FilterSpec(path, FilterOperator.Equals) { Value = Text },
            _ => FilterSpecs.Rule(path, this),   // EndsWith, Words: no classic operator
        };
    }

    /// <summary>
    /// <inheritdoc cref="IFilter{TSelf, TValue}.TryFromFilterSpec"/> <c>Contains</c>, <c>StartsWith</c> and <c>Equals</c>
    /// read as the folded test (case and accents ignored); an empty value is no filter; above <see cref="MaxLength"/> is
    /// <see cref="FilterProblem.TextTooLong"/>.
    /// </summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out TextMatch result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (FilterSpecs.TryCommon<TextMatch, string>(spec, out result, out problem, out var handled) || handled) return problem == FilterProblem.None;
        TextMatchMode mode;
        switch (spec.Operator)
        {
            case FilterOperator.Contains: mode = TextMatchMode.Contains; break;
            case FilterOperator.StartsWith: mode = TextMatchMode.StartsWith; break;
            case FilterOperator.Equals: mode = TextMatchMode.Equals; break;
            default: return FilterSpecs.NotSupported(out result, out problem);
        }
        result = Create(mode, spec.Value);
        problem = result.Check();
        if (problem == FilterProblem.None) return true;
        result = default;
        return false;
    }
}
