namespace YFex.Filters;

/// <summary>
/// The untyped twin of a filter, as <see cref="RawValue"/> is of a typed value (filters ⚑FL12, 05 §1): a small closed set
/// of kinds, so every projection (SQL, expressions, <c>FilterSpec</c>, matching over <c>[Readable]</c> rows) is written once
/// per kind instead of once per filter type. Each kind carries the empties bit: whether an empty field passes.
/// </summary>
/// <param name="AcceptsEmpty">An empty field (<see langword="null"/>, <c>""</c> or an empty value object) passes.</param>
/// <example><code>
/// string Sql(FilterTerm term, string column) =&gt; term switch
/// {
///     FilterTerm.All all =&gt; all.AcceptsEmpty ? "" : $"{column} IS NOT NULL",
///     FilterTerm.Nothing none =&gt; none.AcceptsEmpty ? $"{column} IS NULL" : "1 = 0",
/// };
/// </code></example>
public closed record FilterTerm(bool AcceptsEmpty)
{
    /// <summary>Every present value passes: no filter when <see cref="FilterTerm.AcceptsEmpty"/>, "not empty" otherwise.</summary>
    public sealed record All(bool AcceptsEmpty) : FilterTerm(AcceptsEmpty);

    /// <summary>No present value passes: "empty only" when <see cref="FilterTerm.AcceptsEmpty"/>, nothing at all otherwise.</summary>
    public sealed record Nothing(bool AcceptsEmpty) : FilterTerm(AcceptsEmpty);

    // Terms are immutable: the four fixed ones are shared instead of allocated per call.
    internal static readonly All Unrestricted = new(true);
    internal static readonly All NotEmpty = new(false);
    internal static readonly Nothing EmptyOnly = new(true);
    internal static readonly Nothing None = new(false);
}
