using System.Runtime.CompilerServices;
using YFex.Time;

namespace YFex.Filters;

/// <summary>
/// Filters rows in memory by one field (filters 07 FL-P1, 02 §1): the rows whose field the filter passes. An empty field
/// (<see langword="null"/>, <c>""</c> or an empty value object) passes when the filter's empties bit says so; a filter with
/// no restriction returns the rows unchanged.
/// </summary>
/// <example><code>
/// public sealed partial record SalesSearch(ValueRange&lt;Money&gt; Total = default, ValueSet&lt;SaleStatus&gt; Status = default,
///     TextMatch Customer = default);
/// var rows = sales.Where(q.Total, s =&gt; s.Total).Where(q.Status, s =&gt; s.Status).Where(q.Customer, s =&gt; s.Customer.Name);
/// </code></example>
public static class FilterEnumerable
{
    extension<TRow>(IEnumerable<TRow> rows)
    {
        /// <summary>The rows whose <paramref name="field"/> <paramref name="filter"/> passes.</summary>
        /// <exception cref="NotSupportedException">The rows are an <see cref="IQueryable{T}"/>: this would load the whole
        /// source into memory; the query overloads come with the SQL bridge (FL-P3).</exception>
        public IEnumerable<TRow> Where<TFilter, TValue>(TFilter filter, Func<TRow, TValue?> field)
            where TFilter : struct, IFilter<TValue>
        {
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentNullException.ThrowIfNull(field);
            Refuse(rows);
            if (filter.IsUnrestricted) return rows;
            if (filter.AllowsNothing) return [];
            return Filtered(rows, filter, field);

            static IEnumerable<TRow> Filtered(IEnumerable<TRow> rows, TFilter filter, Func<TRow, TValue?> field)
            {
                foreach (var row in rows)
                {
                    var value = field(row);
                    if (FieldValue.IsEmpty(value) ? filter.AcceptsEmpty : filter.Matches(in value!)) yield return row;
                }
            }
        }

        /// <summary>The rows whose nullable <paramref name="field"/> <paramref name="filter"/> passes; no value is an empty field.</summary>
        /// <exception cref="NotSupportedException">The rows are an <see cref="IQueryable{T}"/> (see the other overload).</exception>
        public IEnumerable<TRow> Where<TFilter, TValue>(TFilter filter, Func<TRow, TValue?> field)
            where TFilter : struct, IFilter<TValue>
            where TValue : struct
        {
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentNullException.ThrowIfNull(field);
            Refuse(rows);
            if (filter.IsUnrestricted) return rows;
            if (filter.AllowsNothing) return [];
            return Filtered(rows, filter, field);

            static IEnumerable<TRow> Filtered(IEnumerable<TRow> rows, TFilter filter, Func<TRow, TValue?> field)
            {
                foreach (var row in rows)
                {
                    if (field(row) is not { } value) { if (filter.AcceptsEmpty) yield return row; }
                    else if (FieldValue.IsEmpty(value) ? filter.AcceptsEmpty : filter.Matches(in value)) yield return row;
                }
            }
        }

        /// <summary>
        /// The rows whose date <paramref name="field"/> <paramref name="filter"/> passes, resolved once with
        /// <paramref name="now"/>'s calendar (⚑FL122): "this month" means the place's month at that instant.
        /// </summary>
        /// <exception cref="NotSupportedException">The rows are an <see cref="IQueryable{T}"/> (see the first overload).</exception>
        public IEnumerable<TRow> Where(DateFilter filter, Func<TRow, DateOnly> field, in CalendarNow now)
            => rows.Where(filter.Resolve(now).Days, field);

        /// <inheritdoc cref="Where(IEnumerable{TRow}, DateFilter, Func{TRow, DateOnly}, in CalendarNow)"/>
        public IEnumerable<TRow> Where(DateFilter filter, Func<TRow, DateOnly?> field, in CalendarNow now)
            => rows.Where(filter.Resolve(now).Days, field);

        /// <summary>
        /// The rows whose instant <paramref name="field"/> <paramref name="filter"/> passes, resolved once with
        /// <paramref name="now"/>'s calendar (⚑FL122): a time window or weekdays are read in the place's zone.
        /// </summary>
        /// <exception cref="NotSupportedException">The rows are an <see cref="IQueryable{T}"/> (see the first overload).</exception>
        public IEnumerable<TRow> Where(InstantFilter filter, Func<TRow, DateTimeOffset> field, in CalendarNow now)
            => rows.Where(filter.Resolve(now), field);

        /// <inheritdoc cref="Where(IEnumerable{TRow}, InstantFilter, Func{TRow, DateTimeOffset}, in CalendarNow)"/>
        public IEnumerable<TRow> Where(InstantFilter filter, Func<TRow, DateTimeOffset?> field, in CalendarNow now)
            => rows.Where(filter.Resolve(now), field);
    }

    // A query source filtered here would be read whole: the IQueryable overloads belong to the SQL bridge (FL-P3).
    private static void Refuse<TRow>(IEnumerable<TRow> rows)
    {
        if (rows is IQueryable<TRow>)
            throw new NotSupportedException("Filtering an IQueryable in memory would read the whole source; the query overloads come with FL-P3.");
    }
}

internal static class FieldValue
{
    /// <summary>An empty field (filters 01 §9): <see langword="null"/>, <c>""</c> or <see cref="IValueObject.IsEmpty"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsEmpty<T>(T? value)
        => value is null || (typeof(T) == typeof(string) ? Unsafe.As<T, string>(ref value!).Length == 0 : value is IValueObject { IsEmpty: true });
}
