using YFex.Primitives.Collections;

namespace YFex.Filters;

// A set as a FilterSpec and back (filters ⚑FL88, 05 §6.1): in is OneOf (with "" for empty fields), not in one value without
// empty fields is NotEquals, anything else travels as Rule with the compact text.
public readonly partial struct ValueSet<T>
{
    /// <inheritdoc cref="IFilter{TSelf, TValue}.ToFilterSpec"/>
    /// <exception cref="FilterTermUnavailableException"><typeparamref name="T"/> has no text form (⚑FL82).</exception>
    public FilterSpec? ToFilterSpec(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (Count == 0) return FilterSpecs.Empties(path, this, IsUnrestricted, AllowsNothing, AcceptsEmpty);
        if (!IsNegated)
        {
            var texts = new string[Count + (AcceptsEmpty ? 1 : 0)];
            var index = 0;
            foreach (var value in this) texts[index++] = ValueText(value);
            if (AcceptsEmpty) texts[index] = "";
            return new FilterSpec(path, FilterOperator.OneOf) { Values = texts };
        }
        if (Count == 1 && !AcceptsEmpty)
        {
            foreach (var value in this) return new FilterSpec(path, FilterOperator.NotEquals) { Value = ValueText(value) };
        }
        return FilterSpecs.Rule(path, this);
    }

    /// <summary>
    /// <inheritdoc cref="IFilter{TSelf, TValue}.TryFromFilterSpec"/> <c>OneOf</c> lists the values (<c>""</c> lets empty
    /// fields through; none allows nothing), <c>Equals</c> and <c>NotEquals</c> one value; values use their invariant text
    /// (⚑FL82); more than <see cref="ValueSet.MaxValues"/> is <see cref="FilterProblem.TooManyValues"/>.
    /// </summary>
    public static bool TryFromFilterSpec(FilterSpec spec, out ValueSet<T> result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (FilterSpecs.TryCommon<ValueSet<T>, T>(spec, out result, out problem, out var handled) || handled) return problem == FilterProblem.None;
        switch (spec.Operator)
        {
            case FilterOperator.Equals or FilterOperator.NotEquals:
                if (spec.Value is null || !TryParseValueText(spec.Value, out var single))
                    return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
                var meaning = (spec.Operator == FilterOperator.Equals ? SetFlags.In : 0) | SetFlags.RejectsEmpty;
                return Found(Build([single], 1, meaning), out result, out problem);
            case FilterOperator.OneOf:
                if (spec.Values.Count > ValueSet.MaxValues + 1) return FilterSpecs.Fail(FilterProblem.TooManyValues, out result, out problem);
                var values = new T[spec.Values.Count];
                var count = 0;
                var acceptsEmpty = false;
                foreach (var text in spec.Values)
                {
                    if (text.AsSpan().Trim(" \t\r\n").IsEmpty) acceptsEmpty = true;
                    else if (!TryParseValueText(text, out values[count++])) return FilterSpecs.Fail(FilterProblem.Malformed, out result, out problem);
                }
                if (count > ValueSet.MaxValues) return FilterSpecs.Fail(FilterProblem.TooManyValues, out result, out problem);
                return Found(Build(values, count, SetFlags.In | (acceptsEmpty ? 0 : SetFlags.RejectsEmpty)), out result, out problem);
            default:
                return FilterSpecs.NotSupported(out result, out problem);
        }
    }

    private static bool Found(ValueSet<T> value, out ValueSet<T> result, out FilterProblem problem)
    {
        result = value;
        problem = FilterProblem.None;
        return true;
    }

    // One value as a FilterSpec value: its invariant text (⚑FL82), not %-escaped.
    private static string ValueText(T value)
    {
        Span<char> buffer = stackalloc char[128];
        if (SetValue<T>.TryFormat(value, buffer, out var written)) return new string(buffer[..written]);
        for (var size = 1024; ; size *= 4)
        {
            var array = new char[size];
            if (SetValue<T>.TryFormat(value, array, out written)) return new string(array, 0, written);
        }
    }

    private static bool TryParseValueText(string text, out T value)
    {
        value = default!;
        var trimmed = text.AsSpan().Trim(" \t\r\n");
        return !trimmed.IsEmpty && SetValue<T>.HasForm && SetValue<T>.TryParse(trimmed, out value);
    }
}
