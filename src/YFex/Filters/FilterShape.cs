using System.Collections.Immutable;

namespace YFex.Filters;

/// <summary>
/// What a filter record filters, without values (filters ⚑FL149, 04 §6): the row type and, per filter parameter, the row
/// member it filters with which filter type. Fixed per record type: <c>YFex.Filters.Generator</c> writes one cached instance
/// as the record's <c>static FilterShape Shape</c>. Read by the query catalog and the AI schema (FL-P5), the self-built form
/// (FL-P8) and the <c>ViewSpec</c> translator.
/// </summary>
/// <example><code>
/// public sealed partial record SalesSearch(ValueRange&lt;Money&gt; Total = default, ValueSet&lt;StoreId&gt; StoreId = default,
///     TextMatch Search = default, int Page = 1) : IQuery&lt;PagedList&lt;SaleRow&gt;&gt;;
///
/// foreach (var field in SalesSearch.Shape.Fields)
///     Console.WriteLine($"{field.Path}: {field.Filter.Name} over {field.Member.Name}");
/// // Total: ValueRange`1 over Money · StoreId: ValueSet`1 over StoreId · Search: TextMatch over String
/// </code></example>
public sealed class FilterShape
{
    /// <summary>Creates the shape of a filter record over <paramref name="row"/>; generated code calls it once per record type.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="row"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="fields"/> is <see langword="default"/>.</exception>
    public FilterShape(Type row, ImmutableArray<FilterShapeField> fields)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (fields.IsDefault) throw new ArgumentException("The fields of a filter shape cannot be a default array.", nameof(fields));
        Row = row;
        Fields = fields;
    }

    /// <summary>The row type the record's parameters filter (its <c>IFilterOf&lt;TRow&gt;</c>).</summary>
    public Type Row { get; }

    /// <summary>One entry per filter parameter, in declaration order, <c>Search</c> included.</summary>
    public ImmutableArray<FilterShapeField> Fields { get; }
}

/// <summary>
/// One filter parameter of a filter record (⚑FL149): the row member it filters, its filter type and that member's type.
/// </summary>
/// <param name="Path">The parameter's name, which is the row member's (<c>Total</c>); <c>Search</c> for quick search.</param>
/// <param name="Filter">The parameter's declared type: <c>ValueRange&lt;Money&gt;</c>, or the rule for a field that needs a
/// context (<c>DateFilter</c>).</param>
/// <param name="Member">The row member's declared type (<c>int?</c> stays nullable); <see cref="string"/> for <c>Search</c>,
/// the text each searched field is read as.</param>
/// <param name="NeedsContext">The filter resolves with a context before it matches (<c>DateFilter</c>, <c>Period</c>, ⚑FL99).</param>
/// <param name="IsSearch">The reserved <c>Search</c> parameter: quick search over the row's searched fields, applied by the
/// source (⚑FL136, ⚑FL156).</param>
public readonly record struct FilterShapeField(FieldPath Path, Type Filter, Type Member, bool NeedsContext, bool IsSearch);
