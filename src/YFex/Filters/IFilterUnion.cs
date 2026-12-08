namespace YFex.Filters;

// Markers of filter unions (filters ⚑FL11, ⚑FL101; unions ⚑UN19). YFex.Unions.Generator writes the union, with NoFilter
// as its default case, and its JSON classifier from the cases' [UnionCaseJson] shapes: every filter type declares one,
// and two cases that read the same key, word or bare kind are a compile-time error (YFU0008).

/// <summary>
/// Declares a filter field that accepts several filter kinds, one at a time: a generated non-boxing union whose default is
/// <see cref="NoFilter"/>, so a field nobody set means "no filter" and a <c>switch</c> must handle it (CS8509).
/// </summary>
/// <example><code>
/// /// &lt;summary&gt;Who sold: "me / my team", or chosen people.&lt;/summary&gt;
/// public readonly partial struct SellerFilter : IFilterUnion&lt;ActorFilter, ValueSet&lt;UserId&gt;&gt;;
///
/// new SalesSearch { Seller = ValueSet.In(u1, u2) };
/// // JSON: { "Seller": { "in": [1, 2] } }, { "Seller": "me" }, or no property for no filter
/// </code></example>
public interface IFilterUnion<T1, T2> : IUnionCasesWithDefault<NoFilter, T1, T2>;

/// <inheritdoc cref="IFilterUnion{T1, T2}"/>
public interface IFilterUnion<T1, T2, T3> : IUnionCasesWithDefault<NoFilter, T1, T2, T3>;

/// <inheritdoc cref="IFilterUnion{T1, T2}"/>
public interface IFilterUnion<T1, T2, T3, T4> : IUnionCasesWithDefault<NoFilter, T1, T2, T3, T4>;

/// <inheritdoc cref="IFilterUnion{T1, T2}"/>
public interface IFilterUnion<T1, T2, T3, T4, T5> : IUnionCasesWithDefault<NoFilter, T1, T2, T3, T4, T5>;

/// <inheritdoc cref="IFilterUnion{T1, T2}"/>
public interface IFilterUnion<T1, T2, T3, T4, T5, T6> : IUnionCasesWithDefault<NoFilter, T1, T2, T3, T4, T5, T6>;
