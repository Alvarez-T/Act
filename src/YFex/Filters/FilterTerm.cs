using System.Collections.Immutable;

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
///     FilterTerm.Range range =&gt; …,
///     FilterTerm.In set =&gt; …,
///     FilterTerm.Text text =&gt; …,
/// };
/// </code></example>
public closed record FilterTerm(bool AcceptsEmpty)
{
    /// <summary>Every present value passes: no filter when <see cref="FilterTerm.AcceptsEmpty"/>, "not empty" otherwise.</summary>
    public sealed record All(bool AcceptsEmpty) : FilterTerm(AcceptsEmpty);

    /// <summary>No present value passes: "empty only" when <see cref="FilterTerm.AcceptsEmpty"/>, nothing at all otherwise.</summary>
    public sealed record Nothing(bool AcceptsEmpty) : FilterTerm(AcceptsEmpty);

    /// <summary>
    /// Present values between two ends, each open (<see cref="RawValue.None"/>), included or excluded: the term of
    /// <c>ValueRange&lt;T&gt;</c>. At least one end is set. <paramref name="AnyPartition"/>: the ends compare by value alone,
    /// so a row in any partition matches by its value (money "in the field's currency": no currency condition in SQL,
    /// ⚑FL80); otherwise the ends' partition is part of the filter.
    /// </summary>
    public sealed record Range(RawValue Low, bool LowIncluded, RawValue High, bool HighIncluded, bool AnyPartition,
        bool AcceptsEmpty) : FilterTerm(AcceptsEmpty)
    {
        /// <summary>Whether the low end is set.</summary>
        public bool HasLow => !Low.IsNone;

        /// <summary>Whether the high end is set.</summary>
        public bool HasHigh => !High.IsNone;
    }

    /// <summary>
    /// Present values that are (or, when <paramref name="Negated"/>, are not) one of <paramref name="Values"/>: the term of
    /// <c>ValueSet&lt;T&gt;</c>. <paramref name="Values"/> is distinct, in <see cref="RawValue"/> order (by <see cref="RawValue.Unit"/> first) and never empty (a set
    /// without values is <see cref="All"/> or <see cref="Nothing"/>). Equal when the values are equal one by one.
    /// </summary>
    public sealed record In(ImmutableArray<RawValue> Values, bool Negated, bool AcceptsEmpty) : FilterTerm(AcceptsEmpty)
    {
        public bool Equals(In? other) => other is not null && Negated == other.Negated && AcceptsEmpty == other.AcceptsEmpty
            && Values.AsSpan().SequenceEqual(other.Values.AsSpan());

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Negated);
            hash.Add(AcceptsEmpty);
            foreach (var value in Values.AsSpan()) hash.Add(value);
            return hash.ToHashCode();
        }
    }

    /// <summary>
    /// Present text that matches (or, when <paramref name="Negated"/>, does not match) <paramref name="Pattern"/> the way
    /// <paramref name="Mode"/> says: the term of <c>TextMatch</c> (02 §3). <paramref name="Pattern"/> is already in
    /// <paramref name="Fold"/>'s form (folded, lowercased or as typed), so a projection compares it with the folded column,
    /// <c>LOWER(column)</c> or the column itself without folding again; it is never empty. For
    /// <see cref="TextMatchMode.Words"/> it holds the words, sorted, distinct and separated by one space.
    /// </summary>
    public sealed record Text(TextMatchMode Mode, TextFold Fold, string Pattern, bool Negated, bool AcceptsEmpty)
        : FilterTerm(AcceptsEmpty);

    /// <summary>
    /// Present values in any of <paramref name="Bands"/>: the term of <c>RangeSet&lt;T&gt;</c> with two or more bands (05 §1,
    /// ⚑FL100). The bands are sorted by their low end, disjoint and never touching, each with <c>AcceptsEmpty</c> false (the
    /// empties bit is this term's), all in one partition or all with <see cref="Range.AnyPartition"/> (⚑FL106). A set of one
    /// band is a <see cref="Range"/>, of none <see cref="Nothing"/>, of every value <see cref="All"/>. Equal when the bands
    /// are equal one by one.
    /// </summary>
    public sealed record AnyOf(ImmutableArray<Range> Bands, bool AcceptsEmpty) : FilterTerm(AcceptsEmpty)
    {
        public bool Equals(AnyOf? other) => other is not null && AcceptsEmpty == other.AcceptsEmpty
            && Bands.AsSpan().SequenceEqual(other.Bands.AsSpan());

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(AcceptsEmpty);
            foreach (var band in Bands.AsSpan()) hash.Add(band);
            return hash.ToHashCode();
        }
    }

    /// <summary>
    /// Instants whose local time of day or day of the week, read in the zone <paramref name="ZoneId"/> (IANA), passes
    /// <paramref name="Term"/> (⚑FL120, 03 §4): an <c>InstantFilter</c> holding a <c>TimeWindow</c> or a <c>WeekdaySet</c>.
    /// <paramref name="Term"/> is that filter's own term (a <see cref="Range"/> or <see cref="AnyOf"/> of <see cref="TimeOnly"/>,
    /// an <see cref="In"/> of <see cref="DayOfWeek"/>) with <c>AcceptsEmpty</c> false: the empties bit is this term's. A
    /// projection without zone conversion (SQLite) reports it as not accepted, a leftover (05 §6).
    /// </summary>
    public sealed record Local(string ZoneId, LocalPart Part, FilterTerm Term, bool AcceptsEmpty) : FilterTerm(AcceptsEmpty);

    // Terms are immutable: the four fixed ones are shared instead of allocated per call.
    internal static readonly All Unrestricted = new(true);
    internal static readonly All NotEmpty = new(false);
    internal static readonly Nothing EmptyOnly = new(true);
    internal static readonly Nothing None = new(false);
}
