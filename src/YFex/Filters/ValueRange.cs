using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;

namespace YFex.Filters;

/// <summary>
/// A filter over ordered values: two ends, each open, included or excluded, plus whether an empty field passes (filters
/// ⚑FL13, 02 §1). One parameter covers <c>≥</c>, <c>&gt;</c>, <c>≤</c>, <c>&lt;</c>, between, exactly and their mixes.
/// <see langword="default"/> is no filter. Built with <see cref="ValueRange"/>'s factories, which reject empty fields (as
/// SQL does with <c>NULL</c>); <see cref="OrEmpty"/> lets them pass.
/// </summary>
/// <typeparam name="T">
/// The field's type: ordered, with an invariant text (⚑FL77). Ranges over <see cref="string"/> are not offered (⚑FL14).
/// A <see cref="IPartitionedComparable{T}"/> such as <see cref="Money"/> never matches a value of another partition.
/// </typeparam>
/// <example><code>
/// public sealed partial record SalesSearch(ValueRange&lt;Money&gt; Total = default, ValueRange&lt;DateTimeOffset&gt; At = default);
/// new SalesSearch(Total: ValueRange.Above(new Money(100)).AtMost(new Money(500)));   // (100..500]
/// new SalesSearch(At: ValueRange.From(shiftStart).Until(shiftEnd));                  // [start, end)
/// rows.Where(r =&gt; q.Total.Matches(r.Total));
/// </code></example>
[JsonConverter(typeof(ValueRangeJsonConverter<>))]
[UnionCaseJson(
    Keys = [FilterJsonNames.Keys.AtLeast, FilterJsonNames.Keys.Above, FilterJsonNames.Keys.AtMost, FilterJsonNames.Keys.Below,
        FilterJsonNames.Keys.Exactly, FilterJsonNames.Keys.Between, FilterJsonNames.Keys.FieldPartition],
    SharedKeys = [FilterJsonNames.Keys.Empty, FilterJsonNames.Keys.Nothing], Bare = UnionJsonBare.TypeArgument)]
public readonly partial struct ValueRange<T> : IFilter<ValueRange<T>, T>, ILogValue<ValueRange<T>>
    where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
{
    private readonly T _low;
    private readonly T _high;
    private readonly RangeFlags _flags;

    private ValueRange(T low, T high, RangeFlags flags)
    {
        _low = low;
        _high = high;
        _flags = flags;
    }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static ValueRange<T> Unrestricted => default;

    /// <summary>Neither a value nor an empty field passes.</summary>
    public static ValueRange<T> Nothing => new(default!, default!, RangeFlags.NoValues | RangeFlags.RejectsEmpty);

    /// <summary>Whether the range has a low end.</summary>
    public bool HasLow => (_flags & RangeFlags.HasLow) != 0;

    /// <summary>The low end. Read <see cref="HasLow"/> first.</summary>
    /// <exception cref="InvalidOperationException">The range has no low end.</exception>
    public T Low => HasLow ? _low : throw new InvalidOperationException("The range has no low end; read HasLow first.");

    /// <summary>Whether a value equal to the low end passes.</summary>
    public bool LowIncluded => (_flags & (RangeFlags.HasLow | RangeFlags.LowExcluded)) == RangeFlags.HasLow;

    /// <summary>Whether the range has a high end.</summary>
    public bool HasHigh => (_flags & RangeFlags.HasHigh) != 0;

    /// <summary>The high end. Read <see cref="HasHigh"/> first.</summary>
    /// <exception cref="InvalidOperationException">The range has no high end.</exception>
    public T High => HasHigh ? _high : throw new InvalidOperationException("The range has no high end; read HasHigh first.");

    /// <summary>Whether a value equal to the high end passes.</summary>
    public bool HighIncluded => (_flags & (RangeFlags.HasHigh | RangeFlags.HighExcluded)) == RangeFlags.HasHigh;

    /// <summary>
    /// The ends hold the field's partition (money "in the field's currency", ⚑FL79): a value of any partition passes by its
    /// value alone. Set by <see cref="InFieldPartition"/>.
    /// </summary>
    public bool IsInFieldPartition => (_flags & RangeFlags.FieldPartition) != 0;

    /// <summary>No filter: every value and every empty field passes.</summary>
    public bool IsUnrestricted => _flags == 0;

    /// <summary>Neither a value nor an empty field passes.</summary>
    public bool AllowsNothing => (_flags & (RangeFlags.NoValues | RangeFlags.RejectsEmpty)) == (RangeFlags.NoValues | RangeFlags.RejectsEmpty);

    /// <summary>An empty field passes.</summary>
    public bool AcceptsEmpty => (_flags & RangeFlags.RejectsEmpty) == 0;

    bool IValueObject.IsEmpty => IsUnrestricted;

    private bool HasEnds => (_flags & (RangeFlags.HasLow | RangeFlags.HasHigh)) != 0;

    private bool NoValues => (_flags & RangeFlags.NoValues) != 0;

    private static bool IsPartitioned => default(T) is IPartitionedComparable<T>;

    // The end that names the range's partition.
    internal T Anchor => HasLow ? _low : _high;

    // The ends without the HasLow/HasHigh check, for RangeSet<T>, which reads the flags itself.
    internal T LowEnd => _low;

    internal T HighEnd => _high;

    /// <summary>
    /// Whether the present value <paramref name="value"/> passes: at most two comparisons, never boxes, allocates or throws.
    /// A value in another partition than the ends (another currency) does not pass.
    /// </summary>
    public bool Matches(in T value)
    {
        var flags = _flags;
        if ((flags & (RangeFlags.HasLow | RangeFlags.HasHigh | RangeFlags.NoValues)) == 0) return true;
        if ((flags & RangeFlags.NoValues) != 0) return false;
        if (default(T) is IPartitionedComparable<T>) return MatchesPartitioned(in value, flags);
        // Thresholds instead of "equal and excluded" branches (filters 09 §3): the low end fails below 0 (included) or 1
        // (excluded), the high end above 0 (included) or -1 (excluded).
        if ((flags & RangeFlags.HasLow) != 0 && value.CompareTo(_low) < LowThreshold(flags)) return false;
        return (flags & RangeFlags.HasHigh) == 0 || value.CompareTo(_high) <= HighThreshold(flags);
    }

    private bool MatchesPartitioned(in T value, RangeFlags flags)
    {
        if ((flags & RangeFlags.FieldPartition) != 0)
        {
            if ((flags & RangeFlags.HasLow) != 0 && ((IPartitionedComparable<T>)value).CompareIgnoringPartition(in _low) < LowThreshold(flags)) return false;
            return (flags & RangeFlags.HasHigh) == 0 || ((IPartitionedComparable<T>)value).CompareIgnoringPartition(in _high) <= HighThreshold(flags);
        }
        if (!((IPartitionedComparable<T>)Anchor).CanCompare(in value)) return false;
        if ((flags & RangeFlags.HasLow) != 0 && value.CompareTo(_low) < LowThreshold(flags)) return false;
        return (flags & RangeFlags.HasHigh) == 0 || value.CompareTo(_high) <= HighThreshold(flags);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int LowThreshold(RangeFlags flags) => (int)(flags & RangeFlags.LowExcluded) >> 1;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int HighThreshold(RangeFlags flags) => -((int)(flags & RangeFlags.HighExcluded) >> 3);

    /// <summary>
    /// Whether the range lets exactly one value through (both ends included and equal, after <see cref="Canonical"/>), and
    /// which. Says nothing about empty fields.
    /// </summary>
    public bool IsExactly(out T value)
    {
        var c = Canonical();
        if ((c._flags & (RangeFlags.HasLow | RangeFlags.HasHigh | RangeFlags.LowExcluded | RangeFlags.HighExcluded)) ==
            (RangeFlags.HasLow | RangeFlags.HasHigh) && c._low.CompareTo(c._high) == 0)
        {
            value = c._low;
            return true;
        }
        value = default!;
        return false;
    }

    /// <summary>Adds the high end, included: <c>ValueRange.Above(a).AtMost(b)</c> is <c>(a..b]</c>.</summary>
    /// <exception cref="ArgumentException">
    /// The range already has a high end or allows no value, or <paramref name="high"/> is below the low end, equal to an
    /// excluded low end, or in another partition.
    /// </exception>
    public ValueRange<T> AtMost(T high) => WithHigh(high, excluded: false);

    /// <summary>Adds the high end, excluded: <c>ValueRange.AtLeast(a).Below(b)</c> is <c>[a..b)</c>.</summary>
    /// <exception cref="ArgumentException">As <see cref="AtMost"/>.</exception>
    public ValueRange<T> Below(T high) => WithHigh(high, excluded: true);

    private ValueRange<T> WithHigh(T high, bool excluded)
    {
        if (HasHigh || NoValues) throw new ArgumentException("The range already has a high end or allows no value.", nameof(high));
        var problem = ValueRange.Build(HasLow, _low, (_flags & RangeFlags.LowExcluded) != 0, true, high, excluded,
            IsInFieldPartition, (_flags & RangeFlags.RejectsEmpty) != 0, out var range);
        return problem == FilterProblem.None ? range : throw ValueRange.Invalid(problem, nameof(high));
    }

    /// <summary>
    /// Why the range is not valid (01 §10, ⚑FL62). Always <see cref="FilterProblem.None"/>: every way to build a range
    /// (factories, <see cref="ValueRange.TryCreate"/>, text, JSON) refuses inverted, empty and incomparable ends.
    /// </summary>
    public FilterProblem Check() => FilterProblem.None;

    /// <summary>The same range, and empty fields pass too (01 §9).</summary>
    public ValueRange<T> OrEmpty() => new(_low, _high, _flags & ~RangeFlags.RejectsEmpty);

    /// <summary>The same range, and empty fields do not pass.</summary>
    public ValueRange<T> WithoutEmpty() => new(_low, _high, _flags | RangeFlags.RejectsEmpty);

    /// <summary>
    /// The same ends in the field's partition (money "in the field's currency", ⚑FL79, ⚑FL80): a value of any partition
    /// passes by its value alone. No effect when <typeparamref name="T"/> has no partitions or the range has no end.
    /// </summary>
    public ValueRange<T> InFieldPartition()
    {
        if (!IsPartitioned || !HasEnds || IsInFieldPartition) return this;
        // Field-partition ends live in default(T)'s partition, so equality, hash and term see one spelling (⚑FL81).
        return Relabel(default!, RangeFlags.FieldPartition);
    }

    // A field-partition range fixed to anchor's partition, as & does when it meets a fixed range (⚑FL81).
    internal ValueRange<T> InPartitionOf(in T anchor) => Relabel(in anchor, 0);

    // The ends in anchor's partition, unrounded; flags: what replaces the field-partition bit.
    private ValueRange<T> Relabel(in T anchor, RangeFlags partition)
    {
        var low = HasLow ? ((IPartitionedComparable<T>)_low).WithPartitionOf(in anchor) : _low;
        var high = HasHigh ? ((IPartitionedComparable<T>)_high).WithPartitionOf(in anchor) : _high;
        return new(low, high, (_flags & ~RangeFlags.FieldPartition) | partition);
    }

    /// <summary>Both must hold. Always one range: <see cref="Nothing"/> (or empty fields only) when they cannot.</summary>
    public static bool TryIntersect(in ValueRange<T> a, in ValueRange<T> b, out ValueRange<T> result)
    {
        result = a & b;
        return true;
    }

    /// <summary>
    /// Intersection: both must hold. Ends in two partitions allow no value; an end in the field's partition takes the other
    /// range's partition (a user's "≥ 20" meets a BRL guard as "≥ R$ 20").
    /// </summary>
    public static ValueRange<T> operator &(ValueRange<T> a, ValueRange<T> b)
    {
        var rejectsEmpty = (a._flags | b._flags) & RangeFlags.RejectsEmpty;
        if (a.NoValues || b.NoValues) return NoPresent(rejectsEmpty);
        if (!a.HasEnds) return new ValueRange<T>(b._low, b._high, b._flags | rejectsEmpty).Canonical();
        if (!b.HasEnds) return new ValueRange<T>(a._low, a._high, a._flags | rejectsEmpty).Canonical();
        if (IsPartitioned && !Align(ref a, ref b)) return NoPresent(rejectsEmpty);

        var flags = rejectsEmpty | (a._flags & b._flags & RangeFlags.FieldPartition);
        T low = default!, high = default!;
        if (a.HasLow || b.HasLow)
        {
            var aWins = !b.HasLow || (a.HasLow && CompareLow(a, b) >= 0);
            var from = aWins ? a : b;
            low = from._low;
            flags |= RangeFlags.HasLow | (from._flags & RangeFlags.LowExcluded);
            if (a.HasLow && b.HasLow && a._low.CompareTo(b._low) == 0) flags |= (a._flags | b._flags) & RangeFlags.LowExcluded;
        }
        if (a.HasHigh || b.HasHigh)
        {
            var aWins = !b.HasHigh || (a.HasHigh && CompareHigh(a, b) <= 0);
            var from = aWins ? a : b;
            high = from._high;
            flags |= RangeFlags.HasHigh | (from._flags & RangeFlags.HighExcluded);
            if (a.HasHigh && b.HasHigh && a._high.CompareTo(b._high) == 0) flags |= (a._flags | b._flags) & RangeFlags.HighExcluded;
        }
        if ((flags & RangeFlags.HasLow) != 0 && (flags & RangeFlags.HasHigh) != 0)
        {
            var c = low.CompareTo(high);
            if (c > 0 || (c == 0 && (flags & (RangeFlags.LowExcluded | RangeFlags.HighExcluded)) != 0)) return NoPresent(rejectsEmpty);
        }
        return new ValueRange<T>(low, high, flags).Canonical();
    }

    /// <summary>
    /// Union: either range holds, as a <see cref="RangeSet{T}"/> of their bands (01 §5, ⚑FL9); an empty field passes when it
    /// passes either.
    /// </summary>
    /// <exception cref="ArgumentException">The ranges are in two partitions (two currencies, or one fixed and one in the field's, ⚑FL106).</exception>
    public static RangeSet<T> operator |(ValueRange<T> a, ValueRange<T> b) => RangeSet<T>.FromRange(in a) | RangeSet<T>.FromRange(in b);

    /// <summary>
    /// The complement, "outside 10..20", as a <see cref="RangeSet{T}"/> (01 §5, ⚑FL9); the empties bit flips, as every
    /// <c>!</c> does (⚑FL83). A range fixed to one partition stays in it (⚑FL106).
    /// </summary>
    public static RangeSet<T> operator !(ValueRange<T> a) => !RangeSet<T>.FromRange(in a);

    private static int CompareLow(in ValueRange<T> a, in ValueRange<T> b) => a._low.CompareTo(b._low);

    private static int CompareHigh(in ValueRange<T> a, in ValueRange<T> b) => a._high.CompareTo(b._high);

    // Puts both ranges (both with ends) in one partition: a field-partition range takes the other's. False when the
    // ranges are fixed to two partitions.
    private static bool Align(ref ValueRange<T> a, ref ValueRange<T> b)
    {
        bool af = a.IsInFieldPartition, bf = b.IsInFieldPartition;
        if (af && !bf) a = a.Relabel(b.Anchor, 0);
        else if (bf && !af) b = b.Relabel(a.Anchor, 0);
        else if (!af && !bf) return ((IPartitionedComparable<T>)a.Anchor).CanCompare(b.Anchor);
        return true;
    }

    private static ValueRange<T> NoPresent(RangeFlags rejectsEmpty)
        => new(default!, default!, RangeFlags.NoValues | (rejectsEmpty & RangeFlags.RejectsEmpty));

    /// <summary>
    /// Every value and empty field <paramref name="other"/> lets through, this range lets through too. A range fixed to
    /// one partition never covers one in the field's partition.
    /// </summary>
    public bool Covers(in ValueRange<T> other)
    {
        var a = Canonical();
        var b = other.Canonical();
        if (b.AcceptsEmpty && !a.AcceptsEmpty) return false;
        if (b.NoValues) return true;
        if (a.NoValues) return false;
        if (!a.HasEnds) return true;
        if (!b.HasEnds) return false;
        if (IsPartitioned)
        {
            if (b.IsInFieldPartition && !a.IsInFieldPartition) return false;
            if (!Align(ref a, ref b)) return false;
        }
        if (a.HasLow)
        {
            if (!b.HasLow) return false;
            var c = b._low.CompareTo(a._low);
            if (c < 0 || (c == 0 && (a._flags & RangeFlags.LowExcluded) != 0 && (b._flags & RangeFlags.LowExcluded) == 0)) return false;
        }
        if (a.HasHigh)
        {
            if (!b.HasHigh) return false;
            var c = b._high.CompareTo(a._high);
            if (c > 0 || (c == 0 && (a._flags & RangeFlags.HighExcluded) != 0 && (b._flags & RangeFlags.HighExcluded) == 0)) return false;
        }
        return true;
    }

    /// <summary>
    /// One spelling per meaning (05 §2.4): for integers and <see cref="DateOnly"/> an excluded end becomes the included
    /// neighbour (<c>&gt; 5</c> is <c>&gt;= 6</c>); a range no value can fall in becomes "no value" with its empties bit.
    /// </summary>
    public ValueRange<T> Canonical()
    {
        var flags = _flags;
        if ((flags & (RangeFlags.LowExcluded | RangeFlags.HighExcluded)) == 0 || !DiscreteStep.IsDiscrete<T>()) return this;
        T low = _low, high = _high;
        if ((flags & RangeFlags.LowExcluded) != 0)
        {
            if (!DiscreteStep.TryStep(ref low, up: true)) return NoPresent(flags);
            flags &= ~RangeFlags.LowExcluded;
        }
        if ((flags & RangeFlags.HighExcluded) != 0)
        {
            if (!DiscreteStep.TryStep(ref high, up: false)) return NoPresent(flags);
            flags &= ~RangeFlags.HighExcluded;
        }
        if ((flags & RangeFlags.HasLow) != 0 && (flags & RangeFlags.HasHigh) != 0 && low.CompareTo(high) > 0) return NoPresent(flags);
        return new(low, high, flags);
    }

    /// <summary>
    /// Appends the canonical form to a stable hash: format version, type tag, flags, then each end as its
    /// <see cref="RawValue"/> bytes (05 §2.4).
    /// </summary>
    /// <exception cref="FilterTermUnavailableException">An end has no raw form (⚑FL78).</exception>
    public void AppendTo(ref StableHash64 hash)
    {
        var c = Canonical();
        // Resolve the raw ends first, so a filter without a raw form throws before writing anything.
        var low = c.HasLow ? ToRaw(c._low) : default;
        var high = c.HasHigh ? ToRaw(c._high) : default;
        FilterHash.Begin(ref hash, FilterTypeTag.ValueRange);
        hash.Append((byte)c._flags);
        if (c.HasLow) low.AppendTo(ref hash);
        if (c.HasHigh) high.AppendTo(ref hash);
    }

    /// <summary>
    /// The untyped twin: <see cref="FilterTerm.Range"/> with <see cref="RawValue"/> ends, or <see cref="FilterTerm.All"/> /
    /// <see cref="FilterTerm.Nothing"/> when the range has no end.
    /// </summary>
    /// <exception cref="FilterTermUnavailableException">An end has no raw form (⚑FL78).</exception>
    public FilterTerm ToTerm()
    {
        var c = Canonical();
        if (c.NoValues) return c.AcceptsEmpty ? FilterTerm.EmptyOnly : FilterTerm.None;
        if (!c.HasEnds) return c.AcceptsEmpty ? FilterTerm.Unrestricted : FilterTerm.NotEmpty;
        return new FilterTerm.Range(
            c.HasLow ? ToRaw(c._low) : RawValue.None, c.LowIncluded,
            c.HasHigh ? ToRaw(c._high) : RawValue.None, c.HighIncluded,
            c.IsInFieldPartition, c.AcceptsEmpty);
    }

    internal static RawValue ToRaw(T value)
    {
        if (!RawValueConvert.IsSupported<T>())
            throw new FilterTermUnavailableException(typeof(T), $"{typeof(T).Name} does not implement IRawValue<{typeof(T).Name}>.");
        try
        {
            return RawValueConvert.From(value);
        }
        catch (InvalidOperationException e)
        {
            // A value its own ToRaw refuses (⚑FL78).
            throw new FilterTermUnavailableException(typeof(T), e.Message, e);
        }
    }

    /// <summary>A value is the range of exactly that value; empty fields do not pass.</summary>
    public static implicit operator ValueRange<T>(T value) => ValueRange.Exactly(value);

    /// <summary>Inclusive limits (a rule guard) as a range: between, both included (⚑FL15).</summary>
    /// <exception cref="ArgumentException">The limits are inverted or in two partitions.</exception>
    public static implicit operator ValueRange<T>(Limits<T> limits) => ValueRange.Between(limits.Min, limits.Max);

    /// <summary><see cref="Filter.Empty"/>, <see cref="Filter.NotEmpty"/>: the target picks the type (01 §9).</summary>
    public static implicit operator ValueRange<T>(EmptyMatch match) => new(default!, default!,
        (match.AcceptsPresent ? 0 : RangeFlags.NoValues) | (match.AcceptsEmpty ? 0 : RangeFlags.RejectsEmpty));

    /// <summary>The inclusive limits of a range with two included ends.</summary>
    /// <exception cref="InvalidOperationException">An end is open or excluded, or the range lets empty fields through.</exception>
    public static explicit operator Limits<T>(ValueRange<T> range) => range.TryGetLimits(out var limits)
        ? limits
        : throw new InvalidOperationException("Only a range with two included ends that rejects empty fields is a Limits<T>; use TryGetLimits.");

    /// <summary>
    /// The inclusive limits, when the range has two included ends (after <see cref="Canonical"/>), lets no empty field
    /// through and is fixed to one partition.
    /// </summary>
    public bool TryGetLimits(out Limits<T> limits)
    {
        var c = Canonical();
        const RangeFlags Mask = RangeFlags.HasLow | RangeFlags.HasHigh | RangeFlags.LowExcluded | RangeFlags.HighExcluded |
            RangeFlags.RejectsEmpty | RangeFlags.NoValues | RangeFlags.FieldPartition;
        if ((c._flags & Mask) == (RangeFlags.HasLow | RangeFlags.HasHigh | RangeFlags.RejectsEmpty))
        {
            limits = new(c._low, c._high);
            return true;
        }
        limits = default;
        return false;
    }

    public static bool operator ==(ValueRange<T> a, ValueRange<T> b) => a.Equals(b);

    public static bool operator !=(ValueRange<T> a, ValueRange<T> b) => !a.Equals(b);

    /// <summary>The same canonical filter.</summary>
    public bool Equals(ValueRange<T> other)
    {
        var a = Canonical();
        var b = other.Canonical();
        return a._flags == b._flags
            && (!a.HasLow || EqualityComparer<T>.Default.Equals(a._low, b._low))
            && (!a.HasHigh || EqualityComparer<T>.Default.Equals(a._high, b._high));
    }

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is ValueRange<T> other && Equals(other);

    public override int GetHashCode()
    {
        var c = Canonical();
        return HashCode.Combine(c._flags, c.HasLow ? c._low : default, c.HasHigh ? c._high : default);
    }

    /// <summary>Logs the compact text.</summary>
    static void ILogValue<ValueRange<T>>.Write(in ValueRange<T> value, ref LogWriter writer, ushort field)
    {
        Span<char> buffer = stackalloc char[256];
        if (value.TryFormat(buffer, out var written, default, null)) writer.Write(field, buffer[..written]);
        else writer.Write(field, value.ToString());
    }

    internal RangeFlags Flags => _flags;

    internal static ValueRange<T> FromParts(T low, T high, RangeFlags flags) => new(low, high, flags);
}

[Flags]
internal enum RangeFlags : byte
{
    HasLow = 1,
    LowExcluded = 2,       // bit 1: the low threshold is (flags & LowExcluded) >> 1
    HasHigh = 4,
    HighExcluded = 8,      // bit 3: the high threshold is -((flags & HighExcluded) >> 3)
    RejectsEmpty = 16,     // inverted, so default (0) is "no filter"
    NoValues = 32,         // no present value passes; the ends are unset
    FieldPartition = 64,   // ends compare by value alone, in default(T)'s partition (⚑FL80, ⚑FL81)
}

/// <summary>
/// Builds <see cref="ValueRange{T}"/> with the type inferred (filters 02 §1). Every factory rejects empty fields; add
/// <see cref="ValueRange{T}.OrEmpty"/> to let them pass. Developer errors throw <see cref="ArgumentException"/>; values that
/// arrive from people or the wire go through <see cref="TryCreate"/>, which reports a <see cref="FilterProblem"/>.
/// </summary>
/// <example><code>
/// ValueRange.AtLeast(10);                                   // >= 10
/// ValueRange.Above(new Money(100)).AtMost(new Money(500));  // (100..500]
/// ValueRange.Between(day1, day31);                          // both days included
/// ValueRange.From(start).Until(end);                        // [start, end), the instant default
/// </code></example>
public static class ValueRange
{
    private const string TextNotOffered = "Ranges over text are not offered: string order follows the culture while SQL " +
        "follows the collation. Use TextMatch, or a value object with an ordinal CompareTo (filters ⚑FL14).";

    /// <summary>Exactly <paramref name="value"/>.</summary>
    public static ValueRange<T> Exactly<T>(T value) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
        => Create(true, value, false, true, value, false, nameof(value));

    /// <summary><c>&gt;= low</c>.</summary>
    public static ValueRange<T> AtLeast<T>(T low) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
        => Create(true, low, false, false, default!, false, nameof(low));

    /// <summary><c>&gt; low</c>.</summary>
    public static ValueRange<T> Above<T>(T low) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
        => Create(true, low, true, false, default!, false, nameof(low));

    /// <summary><c>&lt;= high</c>.</summary>
    public static ValueRange<T> AtMost<T>(T high) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
        => Create(false, default!, false, true, high, false, nameof(high));

    /// <summary><c>&lt; high</c>.</summary>
    public static ValueRange<T> Below<T>(T high) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
        => Create(false, default!, false, true, high, true, nameof(high));

    /// <summary><c>low..high</c>, both included (days as people say them: "1 to 31 January").</summary>
    /// <exception cref="ArgumentException"><paramref name="low"/> is above <paramref name="high"/> or in another partition.</exception>
    public static ValueRange<T> Between<T>(T low, T high) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
        => Create(true, low, false, true, high, false, nameof(high));

    /// <summary>Starts a range at <paramref name="low"/>, included: <c>.Until(high)</c> or <c>.To(high)</c>.</summary>
    public static RangeStart<T> From<T>(T low) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable => new(low);

    /// <summary>
    /// A range from two ends that arrived from a person or the wire: <see cref="FilterProblem.InvertedRange"/>,
    /// <see cref="FilterProblem.EmptyRange"/> or <see cref="FilterProblem.IncomparableEnds"/> instead of an exception. Two
    /// open ends give <see cref="FilterProblem.Malformed"/>: no filter is <see langword="default"/>.
    /// </summary>
    public static bool TryCreate<T>(RangeEnd<T> low, RangeEnd<T> high, out ValueRange<T> range, out FilterProblem problem)
        where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
    {
        if (low.IsOpen && high.IsOpen)
        {
            range = default;
            problem = FilterProblem.Malformed;
            return false;
        }
        problem = Build(!low.IsOpen, low.Value, !low.IsOpen && !low.IsIncluded, !high.IsOpen, high.Value,
            !high.IsOpen && !high.IsIncluded, field: false, rejectsEmpty: true, out range);
        return problem == FilterProblem.None;
    }

    [Obsolete(TextNotOffered, error: true)]
    public static void Exactly(string value) => throw new NotSupportedException(TextNotOffered);

    [Obsolete(TextNotOffered, error: true)]
    public static void AtLeast(string low) => throw new NotSupportedException(TextNotOffered);

    [Obsolete(TextNotOffered, error: true)]
    public static void Above(string low) => throw new NotSupportedException(TextNotOffered);

    [Obsolete(TextNotOffered, error: true)]
    public static void AtMost(string high) => throw new NotSupportedException(TextNotOffered);

    [Obsolete(TextNotOffered, error: true)]
    public static void Below(string high) => throw new NotSupportedException(TextNotOffered);

    [Obsolete(TextNotOffered, error: true)]
    public static void Between(string low, string high) => throw new NotSupportedException(TextNotOffered);

    [Obsolete(TextNotOffered, error: true)]
    public static void From(string low) => throw new NotSupportedException(TextNotOffered);

    internal static ValueRange<T> Create<T>(bool hasLow, T low, bool lowExcluded, bool hasHigh, T high, bool highExcluded,
        string parameter) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
    {
        var problem = Build(hasLow, low, lowExcluded, hasHigh, high, highExcluded, field: false, rejectsEmpty: true, out var range);
        return problem == FilterProblem.None ? range : throw Invalid(problem, parameter);
    }

    internal static ArgumentException Invalid(FilterProblem problem, string parameter) => new(problem switch
    {
        FilterProblem.InvertedRange => "The low end is above the high end.",
        FilterProblem.EmptyRange => "No value falls between these ends.",
        FilterProblem.IncomparableEnds => "The ends are in two partitions (two currencies) and cannot be compared.",
        _ => problem.ToString(),
    }, parameter);

    // The one place a range with ends is built and checked; every factory, AtMost/Below, TryCreate and the readers use it.
    internal static FilterProblem Build<T>(bool hasLow, T low, bool lowExcluded, bool hasHigh, T high, bool highExcluded,
        bool field, bool rejectsEmpty, out ValueRange<T> range) where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
    {
        range = default;
        var partitioned = default(T) is IPartitionedComparable<T>;
        field &= partitioned;
        if (field)
        {
            // Field-partition ends live in default(T)'s partition (⚑FL81).
            T anchor = default!;
            if (hasLow) low = ((IPartitionedComparable<T>)low).WithPartitionOf(in anchor);
            if (hasHigh) high = ((IPartitionedComparable<T>)high).WithPartitionOf(in anchor);
        }
        if (hasLow && hasHigh)
        {
            if (partitioned && !field && !((IPartitionedComparable<T>)low).CanCompare(in high)) return FilterProblem.IncomparableEnds;
            var c = low.CompareTo(high);
            if (c > 0) return FilterProblem.InvertedRange;
            if (c == 0 && (lowExcluded || highExcluded)) return FilterProblem.EmptyRange;
        }
        var flags = (hasLow ? RangeFlags.HasLow : 0) | (hasLow && lowExcluded ? RangeFlags.LowExcluded : 0)
            | (hasHigh ? RangeFlags.HasHigh : 0) | (hasHigh && highExcluded ? RangeFlags.HighExcluded : 0)
            | (rejectsEmpty ? RangeFlags.RejectsEmpty : 0) | (field && (hasLow || hasHigh) ? RangeFlags.FieldPartition : 0);
        var built = ValueRange<T>.FromParts(hasLow ? low : default!, hasHigh ? high : default!, flags);
        // (5..6) over integers, > int.MaxValue: in order, yet no value falls in.
        if ((hasLow || hasHigh) && (built.Canonical().Flags & RangeFlags.NoValues) != 0) return FilterProblem.EmptyRange;
        range = built;
        return FilterProblem.None;
    }
}

/// <summary>The start of <c>ValueRange.From(low)</c>: finish it with <see cref="Until"/> or <see cref="To"/>.</summary>
public readonly struct RangeStart<T> where T : IComparable<T>, ISpanParsable<T>, ISpanFormattable
{
    private readonly T _low;

    internal RangeStart(T low) => _low = low;

    /// <summary><c>[low, high)</c>: the half-open range of instants (a shift, a validity period).</summary>
    /// <exception cref="ArgumentException"><paramref name="high"/> is not after the low end, or in another partition.</exception>
    public ValueRange<T> Until(T high) => ValueRange.Create(true, _low, false, true, high, true, nameof(high));

    /// <summary><c>[low, high]</c>: both included.</summary>
    /// <exception cref="ArgumentException"><paramref name="high"/> is below the low end, or in another partition.</exception>
    public ValueRange<T> To(T high) => ValueRange.Create(true, _low, false, true, high, false, nameof(high));
}

/// <summary>One end of a range for <see cref="ValueRange.TryCreate"/>: open, included or excluded.</summary>
public readonly struct RangeEnd<T>
{
    private readonly T _value;
    private readonly byte _kind;   // 0 open, 1 included, 2 excluded

    internal RangeEnd(T value, bool included)
    {
        _value = value;
        _kind = included ? (byte)1 : (byte)2;
    }

    /// <summary>No end on this side; equal to <see langword="default"/>.</summary>
    public static RangeEnd<T> Open => default;

    /// <summary>Whether this side has no end.</summary>
    public bool IsOpen => _kind == 0;

    /// <summary>Whether a value equal to the end passes.</summary>
    public bool IsIncluded => _kind == 1;

    /// <summary>The end's value; <see langword="default"/> when <see cref="IsOpen"/>.</summary>
    public T Value => _value;
}

/// <summary>Builds <see cref="RangeEnd{T}"/> with the type inferred.</summary>
public static class RangeEnd
{
    /// <summary>An end a value equal to <paramref name="value"/> passes.</summary>
    public static RangeEnd<T> Included<T>(T value) => new(value, included: true);

    /// <summary>An end a value equal to <paramref name="value"/> does not pass.</summary>
    public static RangeEnd<T> Excluded<T>(T value) => new(value, included: false);
}

// Neighbours of discrete values for the canonical form: the BCL integers and DateOnly (05 §2.4). JIT-time constants per T.
internal static class DiscreteStep
{
    internal static bool IsDiscrete<T>()
        => typeof(T) == typeof(int) || typeof(T) == typeof(long) || typeof(T) == typeof(short) || typeof(T) == typeof(byte)
        || typeof(T) == typeof(DateOnly);

    internal static bool TryStep<T>(ref T value, bool up)
    {
        if (typeof(T) == typeof(int))
        {
            ref var v = ref Unsafe.As<T, int>(ref value);
            if (v == (up ? int.MaxValue : int.MinValue)) return false;
            v += up ? 1 : -1;
            return true;
        }
        if (typeof(T) == typeof(long))
        {
            ref var v = ref Unsafe.As<T, long>(ref value);
            if (v == (up ? long.MaxValue : long.MinValue)) return false;
            v += up ? 1 : -1;
            return true;
        }
        if (typeof(T) == typeof(short))
        {
            ref var v = ref Unsafe.As<T, short>(ref value);
            if (v == (up ? short.MaxValue : short.MinValue)) return false;
            v = (short)(v + (up ? 1 : -1));
            return true;
        }
        if (typeof(T) == typeof(byte))
        {
            ref var v = ref Unsafe.As<T, byte>(ref value);
            if (v == (up ? byte.MaxValue : byte.MinValue)) return false;
            v = (byte)(v + (up ? 1 : -1));
            return true;
        }
        if (typeof(T) == typeof(DateOnly))
        {
            ref var v = ref Unsafe.As<T, DateOnly>(ref value);
            if (v == (up ? DateOnly.MaxValue : DateOnly.MinValue)) return false;
            v = v.AddDays(up ? 1 : -1);
            return true;
        }
        return false;
    }
}
