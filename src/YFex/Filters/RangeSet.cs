using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;

namespace YFex.Filters;

/// <summary>
/// A filter over ordered values made of several bands: a normalized list of disjoint ranges (sorted, merged) plus whether an
/// empty field passes (filters ⚑FL20, 02 §5). <c>&amp;</c>, <c>|</c> and <c>!</c> are closed: "0 to 50 or 100 to 200",
/// "outside 10..20", an aging band. <see langword="default"/> is no filter.
/// </summary>
/// <typeparam name="T">
/// The field's type, as for <see cref="ValueRange{T}"/> (⚑FL77). A <see cref="IPartitionedComparable{T}"/> such as
/// <see cref="Money"/> keeps one partition per set (⚑FL106): every band in one currency, or all in the field's; values of
/// another currency never pass, and <c>!</c> stays in the set's currency.
/// </typeparam>
/// <remarks>
/// Text: <c>0..50,100..200</c>, each band in <see cref="ValueRange{T}"/>'s text; <c>!10..20</c> (outside); <c>|empty</c>
/// once at the end; <c>""</c>, <c>empty</c>, <c>!empty</c>, <c>nothing</c>. JSON: <c>{ "anyOf": [ { "between": [0, 50] },
/// { "&gt;=": 100 } ] }</c>, <c>{ "not": { "between": [10, 20] } }</c>, <c>"empty": true</c> beside them, the empties
/// shortcuts of every filter. Unsorted and overlapping bands are normalized; an inverted band is refused (⚑FL107).
/// </remarks>
/// <example><code>
/// new ProductSearch(Price: [ValueRange.Between(0m, 50m), ValueRange.Between(100m, 200m)]);   // two bands
/// new ProductSearch(Price: !ValueRange.Between(10m, 20m));                                    // outside 10..20, or empty
/// rows.Where(r =&gt; q.Price.Matches(r.Price));
/// </code></example>
[JsonConverter(typeof(RangeSetJsonConverter<>))]
[UnionCaseJson(Keys = [FilterJsonNames.Keys.AnyOf, FilterJsonNames.Keys.Not], SharedKeys = [FilterJsonNames.Keys.Empty, FilterJsonNames.Keys.Nothing])]
[CollectionBuilder(typeof(RangeSet), nameof(RangeSet.Create))]
public readonly partial struct RangeSet<T> : IFilter<RangeSet<T>, T>, ILogValue<RangeSet<T>>
    where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
{
    // null: every present value passes; empty: none does; else the canonical bands, sorted by their low end, disjoint and not
    // touching, each with an end and rejecting empty fields (the set's own bit says whether they pass), all in one partition.
    private readonly ValueRange<T>[]? _bands;
    private readonly bool _rejectsEmpty;

    private static readonly ValueRange<T>[] s_noValue = [];
    private static readonly ValueRange<T>[] s_everyValue = [ValueRange<T>.FromParts(default!, default!, RangeFlags.RejectsEmpty)];

    private RangeSet(ValueRange<T>[]? bands, bool rejectsEmpty)
    {
        _bands = bands;
        _rejectsEmpty = rejectsEmpty;
    }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static RangeSet<T> Unrestricted => default;

    /// <summary>Neither a value nor an empty field passes.</summary>
    public static RangeSet<T> Nothing => new(s_noValue, rejectsEmpty: true);

    /// <summary>No filter: every value and every empty field passes.</summary>
    public bool IsUnrestricted => _bands is null && !_rejectsEmpty;

    /// <summary>Neither a value nor an empty field passes.</summary>
    public bool AllowsNothing => _bands is { Length: 0 } && _rejectsEmpty;

    /// <summary>An empty field passes.</summary>
    public bool AcceptsEmpty => !_rejectsEmpty;

    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>
    /// The bands, sorted by their low end, disjoint and not touching; each rejects empty fields (<see cref="AcceptsEmpty"/>
    /// is the set's). A value passes when it falls in one of them: no band means no value passes, and every value is one
    /// band with no end.
    /// </summary>
    public ReadOnlySpan<ValueRange<T>> Bands => _bands ?? s_everyValue;

    /// <summary>Enumerates <see cref="Bands"/> without allocating.</summary>
    public ReadOnlySpan<ValueRange<T>>.Enumerator GetEnumerator() => Bands.GetEnumerator();

    private static bool IsPartitioned => default(T) is IPartitionedComparable<T>;

    /// <summary>
    /// Whether the present value <paramref name="value"/> passes: a binary search over the bands, never boxes, allocates or
    /// throws. A value in another partition than the bands (another currency) does not pass.
    /// </summary>
    public bool Matches(in T value)
    {
        var bands = _bands;
        if (bands is null) return true;
        if (bands.Length == 0) return false;
        var field = false;
        if (default(T) is IPartitionedComparable<T>)
        {
            field = bands[0].IsInFieldPartition;
            if (!field && !((IPartitionedComparable<T>)bands[0].Anchor).CanCompare(in value)) return false;
        }
        // The last band whose low end is at or below the value: disjoint bands leave it the only one that can hold it.
        int low = 0, high = bands.Length - 1, found = -1;
        while (low <= high)
        {
            var middle = (low + high) >>> 1;
            ref readonly var band = ref bands[middle];
            if (!band.HasLow || CompareValue(in value, band.LowEnd, field) >= 0)
            {
                found = middle;
                low = middle + 1;
            }
            else high = middle - 1;
        }
        return found >= 0 && bands[found].Matches(in value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CompareValue(in T value, in T end, bool field)
        => default(T) is IPartitionedComparable<T> && field
            ? ((IPartitionedComparable<T>)value).CompareIgnoringPartition(in end)
            : value.CompareTo(end);

    /// <summary>
    /// Why the set is not valid (01 §10): <see cref="FilterProblem.TooManyValues"/> above <see cref="RangeSet.MaxBands"/>
    /// bands. Text, JSON and <see cref="FilterSpec"/> readers refuse such a set; code may build one.
    /// </summary>
    public FilterProblem Check() => _bands is { Length: > RangeSet.MaxBands } ? FilterProblem.TooManyValues : FilterProblem.None;

    /// <summary>The same bands, and empty fields pass too (01 §9).</summary>
    public RangeSet<T> OrEmpty() => new(_bands, rejectsEmpty: false);

    /// <summary>The same bands, and empty fields do not pass.</summary>
    public RangeSet<T> WithoutEmpty() => new(_bands, rejectsEmpty: true);

    /// <summary>Both must hold. Always one set (the algebra is closed).</summary>
    public static bool TryIntersect(in RangeSet<T> a, in RangeSet<T> b, out RangeSet<T> result)
    {
        result = a & b;
        return true;
    }

    /// <summary>
    /// Every value and empty field <paramref name="other"/> lets through, this set lets through too: exact,
    /// <c>a.Covers(b)</c> is <c>(a &amp; b) == b</c>. A set fixed to one partition never covers one in the field's.
    /// </summary>
    public bool Covers(in RangeSet<T> other) => (this & other).Equals(other);

    /// <summary>Already canonical: every way to build a set normalizes it.</summary>
    public RangeSet<T> Canonical() => this;

    /// <summary>
    /// Intersection: both must hold; an empty field passes only when it passes both. Two fixed partitions allow no value; a
    /// set in the field's partition takes the other's (⚑FL81, ⚑FL106).
    /// </summary>
    public static RangeSet<T> operator &(RangeSet<T> a, RangeSet<T> b)
    {
        var rejectsEmpty = a._rejectsEmpty || b._rejectsEmpty;
        var x = a._bands;
        var y = b._bands;
        if (x is null) return new(y, rejectsEmpty);
        if (y is null) return new(x, rejectsEmpty);
        if (x.Length == 0 || y.Length == 0) return new(s_noValue, rejectsEmpty);
        if (IsPartitioned)
        {
            bool xField = x[0].IsInFieldPartition, yField = y[0].IsInFieldPartition;
            if (xField && !yField) x = InPartitionOf(x, y[0].Anchor);
            else if (yField && !xField) y = InPartitionOf(y, x[0].Anchor);
            else if (!xField && !SamePartition(in x[0], in y[0])) return new(s_noValue, rejectsEmpty);
        }
        var kept = new ValueRange<T>[x.Length + y.Length];
        int i = 0, j = 0, count = 0;
        while (i < x.Length && j < y.Length)
        {
            var both = x[i] & y[j];
            if ((both.Flags & RangeFlags.NoValues) == 0) kept[count++] = both;
            // Advance the band that ends first; pieces of disjoint, non-touching bands never touch, so no merge is needed.
            var c = CompareHigh(in x[i], in y[j]);
            if (c <= 0) i++;
            if (c >= 0) j++;
        }
        return new(count == 0 ? s_noValue : kept[..count], rejectsEmpty);
    }

    /// <summary>Union: either holds; an empty field passes when it passes either.</summary>
    /// <exception cref="ArgumentException">The sets are in two partitions: two currencies, or one fixed and one in the field's (⚑FL106).</exception>
    public static RangeSet<T> operator |(RangeSet<T> a, RangeSet<T> b)
    {
        var problem = Union(in a, in b, out var result);
        return problem == FilterProblem.None ? result : throw ValueRange.Invalid(problem, nameof(b));
    }

    /// <summary>
    /// The complement: the values between and around the bands, and the empties bit flips (⚑FL83). A set fixed to one
    /// partition stays in it (⚑FL106).
    /// </summary>
    public static RangeSet<T> operator !(RangeSet<T> a)
    {
        var rejectsEmpty = !a._rejectsEmpty;
        if (a._bands is null) return new(s_noValue, rejectsEmpty);
        if (a._bands.Length == 0) return new(null, rejectsEmpty);
        var gaps = Gaps(a._bands);
        return new(gaps.Length == 0 ? s_noValue : gaps, rejectsEmpty);
    }

    /// <summary>A range is a set of one band (or none, or every value), with its empties bit.</summary>
    public static implicit operator RangeSet<T>(ValueRange<T> range) => FromRange(in range);

    /// <summary>A value is the set of exactly that value; empty fields do not pass.</summary>
    public static implicit operator RangeSet<T>(T value) => FromRange(ValueRange.Exactly(value));

    /// <summary><see cref="Filter.Empty"/>, <see cref="Filter.NotEmpty"/>: the target picks the type (01 §9).</summary>
    public static implicit operator RangeSet<T>(EmptyMatch match)
        => new(match.AcceptsPresent ? null : s_noValue, rejectsEmpty: !match.AcceptsEmpty);

    public static bool operator ==(RangeSet<T> a, RangeSet<T> b) => a.Equals(b);

    public static bool operator !=(RangeSet<T> a, RangeSet<T> b) => !a.Equals(b);

    /// <summary>The same bands and empties bit.</summary>
    public bool Equals(RangeSet<T> other)
    {
        if (_rejectsEmpty != other._rejectsEmpty) return false;
        var a = _bands;
        var b = other._bands;
        if (a is null || b is null) return a is null && b is null;
        if (a.Length != b.Length) return false;
        for (var i = 0; i < a.Length; i++)
            if (!a[i].Equals(b[i])) return false;
        return true;
    }

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is RangeSet<T> other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(_rejectsEmpty);
        hash.Add(_bands?.Length ?? -1);
        if (_bands is not null)
            foreach (var band in _bands) hash.Add(band);
        return hash.ToHashCode();
    }

    /// <summary>
    /// Appends the set to a stable hash: format version, type tag, a kind byte (empties bit; every value, no value or
    /// bands), the band count, then each band's flags and its ends as <see cref="RawValue"/> bytes (05 §2.4).
    /// </summary>
    /// <exception cref="FilterTermUnavailableException">An end has no raw form (⚑FL78).</exception>
    public void AppendTo(ref StableHash64 hash)
    {
        var bands = _bands;
        // Resolve the raw ends first, so a set without a raw form throws before writing anything.
        RawValue[]? raw = null;
        if (bands is { Length: > 0 })
        {
            raw = new RawValue[bands.Length * 2];
            for (var i = 0; i < bands.Length; i++)
            {
                if (bands[i].HasLow) raw[2 * i] = ValueRange<T>.ToRaw(bands[i].LowEnd);
                if (bands[i].HasHigh) raw[2 * i + 1] = ValueRange<T>.ToRaw(bands[i].HighEnd);
            }
        }
        FilterHash.Begin(ref hash, FilterTypeTag.RangeSet);
        hash.Append((byte)((_rejectsEmpty ? 0 : 1) | (bands is null ? 0 : bands.Length == 0 ? 2 : 4)));
        if (bands is null || raw is null) return;
        hash.Append(bands.Length);
        for (var i = 0; i < bands.Length; i++)
        {
            hash.Append((byte)bands[i].Flags);
            if (bands[i].HasLow) raw[2 * i].AppendTo(ref hash);
            if (bands[i].HasHigh) raw[2 * i + 1].AppendTo(ref hash);
        }
    }

    /// <summary>
    /// The untyped twin: <see cref="FilterTerm.AnyOf"/> of the bands' <see cref="FilterTerm.Range"/> terms; one band is
    /// its <see cref="FilterTerm.Range"/>, no band <see cref="FilterTerm.Nothing"/>, every value <see cref="FilterTerm.All"/>.
    /// </summary>
    /// <exception cref="FilterTermUnavailableException">An end has no raw form (⚑FL78).</exception>
    public FilterTerm ToTerm()
    {
        var bands = _bands;
        if (bands is null) return AcceptsEmpty ? FilterTerm.Unrestricted : FilterTerm.NotEmpty;
        if (bands.Length == 0) return AcceptsEmpty ? FilterTerm.EmptyOnly : FilterTerm.None;
        if (bands.Length == 1) return (AcceptsEmpty ? bands[0].OrEmpty() : bands[0]).ToTerm();
        var terms = ImmutableArray.CreateBuilder<FilterTerm.Range>(bands.Length);
        foreach (var band in bands) terms.Add((FilterTerm.Range)band.ToTerm());
        return new FilterTerm.AnyOf(terms.MoveToImmutable(), AcceptsEmpty);
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<RangeSet<T>>.Write(in RangeSet<T> value, ref LogWriter writer, ushort field)
    {
        Span<char> buffer = stackalloc char[256];
        if (value.TryFormat(buffer, out var written, default, null)) writer.Write(field, buffer[..written]);
        else writer.Write(field, value.ToString());
    }

    internal ValueRange<T>[]? BandArray => _bands;

    internal RangeSet<T> WithEmpties(bool rejectsEmpty) => new(_bands, rejectsEmpty);

    internal static RangeSet<T> FromRange(in ValueRange<T> range)
    {
        var rejectsEmpty = !range.AcceptsEmpty;
        if ((range.Flags & RangeFlags.NoValues) != 0) return new(s_noValue, rejectsEmpty);
        if (!range.HasLow && !range.HasHigh) return new(null, rejectsEmpty);
        return new([range.WithoutEmpty().Canonical()], rejectsEmpty);
    }

    /// <summary>
    /// The union of <paramref name="ranges"/>: every way to build a set from several ranges (factories, text, JSON) comes
    /// here. <see cref="FilterProblem.IncomparableEnds"/> when they are in two partitions (⚑FL106).
    /// </summary>
    internal static FilterProblem FromRanges(ReadOnlySpan<ValueRange<T>> ranges, out RangeSet<T> result)
    {
        var acceptsEmpty = false;
        var every = false;
        var bands = new ValueRange<T>[ranges.Length];
        var count = 0;
        foreach (var range in ranges)
        {
            acceptsEmpty |= range.AcceptsEmpty;
            if ((range.Flags & RangeFlags.NoValues) != 0) continue;
            if (!range.HasLow && !range.HasHigh) every = true;
            else
            {
                var band = range.WithoutEmpty().Canonical();
                if ((band.Flags & RangeFlags.NoValues) == 0) bands[count++] = band;
            }
        }
        if (every)
        {
            result = new(null, !acceptsEmpty);
            return FilterProblem.None;
        }
        return Normalize(bands, count, !acceptsEmpty, out result);
    }

    internal static FilterProblem Union(in RangeSet<T> a, in RangeSet<T> b, out RangeSet<T> result)
    {
        var rejectsEmpty = a._rejectsEmpty && b._rejectsEmpty;
        var x = a._bands;
        var y = b._bands;
        result = default;
        if (x is null || y is null) result = new(null, rejectsEmpty);
        else if (x.Length == 0) result = new(y, rejectsEmpty);
        else if (y.Length == 0) result = new(x, rejectsEmpty);
        else
        {
            var bands = new ValueRange<T>[x.Length + y.Length];
            x.CopyTo(bands, 0);
            y.CopyTo(bands, x.Length);
            return Normalize(bands, bands.Length, rejectsEmpty, out result);
        }
        return FilterProblem.None;
    }

    // Sorts and merges count canonical bands (each with an end, rejecting empty fields) in place; the one place the band
    // invariant is made.
    private static FilterProblem Normalize(ValueRange<T>[] bands, int count, bool rejectsEmpty, out RangeSet<T> result)
    {
        result = default;
        if (count == 0)
        {
            result = new(s_noValue, rejectsEmpty);
            return FilterProblem.None;
        }
        var span = bands.AsSpan(0, count);
        if (IsPartitioned)
        {
            var field = span[0].IsInFieldPartition;
            for (var i = 1; i < span.Length; i++)
                if (span[i].IsInFieldPartition != field || (!field && !SamePartition(in span[0], in span[i])))
                    return FilterProblem.IncomparableEnds;
        }
        span.Sort(static (a, b) => CompareLow(in a, in b));
        var kept = 0;
        var current = span[0];
        for (var i = 1; i < span.Length; i++)
        {
            if (Joins(in current, in span[i])) current = Hull(in current, in span[i]);
            else
            {
                span[kept++] = current;
                current = span[i];
            }
        }
        span[kept++] = current;
        if (kept == 1 && !current.HasLow && !current.HasHigh) result = new(null, rejectsEmpty);
        else result = new(span[..kept].ToArray(), rejectsEmpty);
        return FilterProblem.None;
    }

    // Open low first; at an equal low end the included one first.
    private static int CompareLow(in ValueRange<T> a, in ValueRange<T> b)
    {
        if (!a.HasLow) return b.HasLow ? -1 : 0;
        if (!b.HasLow) return 1;
        var c = a.LowEnd.CompareTo(b.LowEnd);
        return c != 0 ? c : a.LowIncluded == b.LowIncluded ? 0 : a.LowIncluded ? -1 : 1;
    }

    // An open high end is the highest.
    private static int CompareHigh(in ValueRange<T> a, in ValueRange<T> b)
    {
        if (!a.HasHigh) return b.HasHigh ? 1 : 0;
        if (!b.HasHigh) return -1;
        return a.HighEnd.CompareTo(b.HighEnd);
    }

    // Whether next (sorted after current) overlaps or touches current: 0..5 and (5..9 join, so do 0..5 and 6..9 over integers.
    private static bool Joins(in ValueRange<T> current, in ValueRange<T> next)
    {
        if (!current.HasHigh || !next.HasLow) return true;
        var c = current.HighEnd.CompareTo(next.LowEnd);
        if (c > 0) return true;
        if (c == 0) return current.HighIncluded || next.LowIncluded;
        if (!current.HighIncluded || !next.LowIncluded || !DiscreteStep.IsDiscrete<T>()) return false;
        var after = current.HighEnd;
        return DiscreteStep.TryStep(ref after, up: true) && after.CompareTo(next.LowEnd) == 0;
    }

    // current's low end, the higher of the two high ends.
    private static ValueRange<T> Hull(in ValueRange<T> current, in ValueRange<T> next)
    {
        var flags = current.Flags & (RangeFlags.HasLow | RangeFlags.LowExcluded | RangeFlags.RejectsEmpty | RangeFlags.FieldPartition);
        T high = default!;
        if (current.HasHigh && next.HasHigh)
        {
            var c = current.HighEnd.CompareTo(next.HighEnd);
            var from = c >= 0 ? current : next;
            high = from.HighEnd;
            flags |= RangeFlags.HasHigh;
            if (!from.HighIncluded && !(c == 0 && (current.HighIncluded || next.HighIncluded))) flags |= RangeFlags.HighExcluded;
        }
        return ValueRange<T>.FromParts(current.LowEnd, high, flags);
    }

    // The values around and between bands (non-empty, sorted, not touching): the complement's bands, in the same partition.
    internal static ValueRange<T>[] Gaps(ValueRange<T>[] bands)
    {
        var keep = bands[0].Flags & (RangeFlags.RejectsEmpty | RangeFlags.FieldPartition);
        var gaps = new ValueRange<T>[bands.Length + 1];
        var count = 0;
        var first = bands[0];
        if (first.HasLow)
            Add(ValueRange<T>.FromParts(default!, first.LowEnd, keep | RangeFlags.HasHigh | (first.LowIncluded ? RangeFlags.HighExcluded : 0)));
        for (var i = 0; i + 1 < bands.Length; i++)
        {
            var flags = keep | RangeFlags.HasLow | RangeFlags.HasHigh
                | (bands[i].HighIncluded ? RangeFlags.LowExcluded : 0) | (bands[i + 1].LowIncluded ? RangeFlags.HighExcluded : 0);
            Add(ValueRange<T>.FromParts(bands[i].HighEnd, bands[i + 1].LowEnd, flags));
        }
        var last = bands[^1];
        if (last.HasHigh)
            Add(ValueRange<T>.FromParts(last.HighEnd, default!, keep | RangeFlags.HasLow | (last.HighIncluded ? RangeFlags.LowExcluded : 0)));
        return count == gaps.Length ? gaps : gaps[..count];

        void Add(ValueRange<T> gap)
        {
            var c = gap.Canonical();
            if ((c.Flags & RangeFlags.NoValues) == 0) gaps[count++] = c;
        }
    }

    // Text and JSON write a set as "!" and its complement when that drops a band: it starts and ends open.
    internal static bool IsComplementForm(ValueRange<T>[] bands) => bands.Length >= 2 && !bands[0].HasLow && !bands[^1].HasHigh;

    private static bool SamePartition(in ValueRange<T> a, in ValueRange<T> b)
        => ((IPartitionedComparable<T>)a.Anchor).CanCompare(b.Anchor);

    private static ValueRange<T>[] InPartitionOf(ValueRange<T>[] bands, T anchor)
    {
        var relabeled = new ValueRange<T>[bands.Length];
        for (var i = 0; i < bands.Length; i++) relabeled[i] = bands[i].InPartitionOf(in anchor);
        return relabeled;
    }
}

/// <summary>
/// Builds <see cref="RangeSet{T}"/> with the type inferred (filters 02 §5). Developer errors throw
/// <see cref="ArgumentException"/>; sets that arrive from people or the wire go through <c>TryParse</c>, JSON or
/// <c>TryFromFilterSpec</c>, which report a <see cref="FilterProblem"/>.
/// </summary>
/// <example><code>
/// RangeSet.AnyOf(ValueRange.Below(0), ValueRange.Above(100));    // outside 0..100, empty fields rejected
/// RangeSet.AnyOf([.. bandsFromSettings]);                         // an empty list allows nothing
/// RangeSet&lt;int&gt; any = [];                                          // a cleared band editor: no filter
/// </code></example>
public static class RangeSet
{
    /// <summary>
    /// The most bands a set read from text, JSON or a <see cref="Primitives.Collections.FilterSpec"/> may have (as
    /// <see cref="ValueSet.MaxValues"/> for values); <see cref="RangeSet{T}.Check"/> reports more.
    /// </summary>
    public const int MaxBands = 100;

    /// <summary>
    /// Any of <paramref name="bands"/>: unsorted and overlapping bands are normalized; an empty field passes when it passes
    /// one of them. No band allows nothing.
    /// </summary>
    /// <exception cref="ArgumentException">The bands are in two partitions (two currencies, or fixed and the field's, ⚑FL106).</exception>
    public static RangeSet<T> AnyOf<T>(params ReadOnlySpan<ValueRange<T>> bands) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
    {
        var problem = RangeSet<T>.FromRanges(bands, out var set);
        return problem == FilterProblem.None ? set : throw ValueRange.Invalid(problem, nameof(bands));
    }

    /// <summary>
    /// What a collection expression builds: <c>[a, b]</c> is <see cref="AnyOf{T}"/>, and <c>[]</c> is no filter (a cleared
    /// band editor means any, as for <see cref="ValueSet{T}"/>).
    /// </summary>
    /// <exception cref="ArgumentException">As <see cref="AnyOf{T}"/>.</exception>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static RangeSet<T> Create<T>(ReadOnlySpan<ValueRange<T>> bands) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
        => bands.IsEmpty ? default : AnyOf(bands);
}
