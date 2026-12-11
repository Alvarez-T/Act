namespace YFex.Filters;

/// <summary>
/// A value that lowers to a <see cref="FilterTerm"/>, the input of every projection (SQL, expressions, <c>FilterSpec</c>,
/// filters 05 §1): every filter type through <see cref="IFilter{TSelf, TValue}"/>, and the resolved forms that are not
/// filter types themselves (<see cref="ResolvedInstants"/>). A projection takes it as a constrained generic, so a struct
/// filter is never boxed (filters ⚑FL171).
/// </summary>
/// <example><code>
/// SqlCondition total = FilterSql.Condition(q.Total, SaleRow.Columns.Total, dialect, parameters);     // ValueRange&lt;Money&gt;
/// SqlCondition at = FilterSql.Condition(q.At.Resolve(now), SaleRow.Columns.At, dialect, parameters); // ResolvedInstants
/// </code></example>
public interface IFilterTermSource
{
    /// <summary>The untyped twin every projection reads: SQL, expressions, <c>FilterSpec</c> (05 §1).</summary>
    FilterTerm ToTerm();
}
