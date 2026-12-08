namespace YFex.Filters;

/// <summary>
/// Matching a nullable struct field (filters 05 §3.1, 01 §7): no value, or an empty value object, is an empty field and
/// passes by the filter's empties bit; a present value goes to the filter's own <c>Matches(in T)</c>. Text fields use
/// <see cref="TextMatch"/>'s own <c>Matches(in string?)</c>.
/// </summary>
/// <example><code>
/// ValueRange&lt;Money&gt; total = ValueRange.AtLeast(new Money(100));
/// Money? discount = null;
/// total.Matches(discount);              // false: an empty field, and the range rejects empties
/// total.OrEmpty().Matches(discount);    // true
/// </code></example>
public static class FilterMatching
{
    extension<TFilter, T>(TFilter filter) where TFilter : struct, IFilter<TFilter, T> where T : struct
    {
        /// <summary>Whether the nullable field <paramref name="value"/> passes. Never boxes, allocates or throws.</summary>
        public bool Matches(T? value)
            => value is { } present && !FieldValue.IsEmpty(present) ? filter.Matches(in present) : filter.AcceptsEmpty;
    }
}
