using System.Collections;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;

namespace YFex.Filters;

/// <summary>
/// A filter over discrete values: the field is (in) or is not (not in) one of the listed values, plus whether an empty field
/// passes (filters ⚑FL16, 02 §2). <see langword="default"/> is no filter. Built with <see cref="ValueSet.In"/>,
/// <see cref="ValueSet.NotIn"/>, a value, an array or a collection expression; every way rejects empty fields (as SQL does
/// with <c>NULL</c>), and <see cref="OrEmpty"/> lets them pass.
/// </summary>
/// <typeparam name="T">
/// The field's type: any value with equality. Text, terms and hashes need a raw form (BCL values, enums by their
/// <c>[EnumCode]</c>, <see cref="IRawValue{TSelf}"/> types; ⚑FL82); other types still match, combine and go through JSON.
/// </typeparam>
/// <example><code>
/// public sealed partial record SalesSearch(ValueSet&lt;StoreId&gt; StoreId = default, ValueSet&lt;SaleStatus&gt; Status = default);
/// new SalesSearch(StoreId: [s1, s2], Status: ValueSet.NotIn(SaleStatus.Canceled));   // in {s1, s2}, not canceled
/// rows.Where(r =&gt; q.Status.Matches(r.Status));
/// </code></example>
[JsonConverter(typeof(ValueSetJsonConverter<>))]
[UnionCaseJson(Keys = [FilterJsonNames.Keys.In, FilterJsonNames.Keys.NotIn], SharedKeys = [FilterJsonNames.Keys.Empty, FilterJsonNames.Keys.Nothing], Bare = UnionJsonBare.Array)]
[CollectionBuilder(typeof(ValueSet), nameof(ValueSet.Create))]
public readonly partial struct ValueSet<T> : IFilter<ValueSet<T>, T>, IReadOnlyCollection<T>, ILogValue<ValueSet<T>>
    where T : notnull
{
    // Up to this many values a scan beats a binary search or a hash lookup.
    private const int LinearLimit = 16;

    private static readonly IComparer<T> s_order = typeof(T) == typeof(string)
        ? (IComparer<T>)(object)StringComparer.Ordinal
        : Comparer<T>.Default;

    private readonly T[]? _values;           // distinct; ascending when T is ordered, else as given; null when none
    private readonly FrozenSet<T>? _lookup;  // more than LinearLimit values of an unordered T
    private readonly ulong _mask;            // enum values 0..63, when SetFlags.Mask
    private readonly SetFlags _flags;

    private ValueSet(T[]? values, FrozenSet<T>? lookup, ulong mask, SetFlags flags)
    {
        _values = values;
        _lookup = lookup;
        _mask = mask;
        _flags = flags;
    }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static ValueSet<T> Unrestricted => default;

    /// <summary>Neither a value nor an empty field passes.</summary>
    public static ValueSet<T> Nothing => new(null, null, 0, SetFlags.In | SetFlags.RejectsEmpty);

    /// <summary>
    /// Whether the listed values are the ones that do not pass (not in). True for no filter and
    /// <see cref="Filter.NotEmpty"/>, which list no value.
    /// </summary>
    public bool IsNegated => (_flags & SetFlags.In) == 0;

    /// <summary>How many values are listed: the values that pass, or those that do not when <see cref="IsNegated"/>.</summary>
    public int Count => _values?.Length ?? 0;

    /// <summary>No filter: every value and every empty field passes.</summary>
    public bool IsUnrestricted => Meaning == 0 && _values is null;

    /// <summary>Neither a value nor an empty field passes.</summary>
    public bool AllowsNothing => Meaning == (SetFlags.In | SetFlags.RejectsEmpty) && _values is null;

    /// <summary>An empty field passes.</summary>
    public bool AcceptsEmpty => (_flags & SetFlags.RejectsEmpty) == 0;

    bool IValueObject.IsEmpty => IsUnrestricted;

    private bool IsIn => (_flags & SetFlags.In) != 0;

    private SetFlags Meaning => _flags & (SetFlags.In | SetFlags.RejectsEmpty);

    /// <summary>Whether the present value <paramref name="value"/> passes. Never boxes, allocates or throws.</summary>
    public bool Matches(in T value) => Lists(in value) == ((_flags & SetFlags.In) != 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool Lists(in T value)
    {
        if ((_flags & SetFlags.Mask) != 0)
        {
            var number = EnumBits<T>.ToInt64(value);
            return (ulong)number < 64 && ((_mask >> (int)number) & 1) != 0;
        }
        var values = _values;
        if (values is null) return false;
        if (_lookup is { } lookup) return lookup.Contains(value);
        if (values.Length <= LinearLimit || !SetValue<T>.IsOrdered)
        {
            foreach (var listed in values)
                if (EqualityComparer<T>.Default.Equals(listed, value)) return true;
            return false;
        }
        int low = 0, high = values.Length - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) >> 1);
            var c = SetValue<T>.Compare(values[middle], value);
            if (c == 0) return true;
            if (c < 0) low = middle + 1;
            else high = middle - 1;
        }
        return false;
    }

    /// <summary>
    /// Why the set is not valid (01 §10): <see cref="FilterProblem.TooManyValues"/> above <see cref="ValueSet.MaxValues"/>.
    /// Text and JSON readers refuse such sets; sets built in code are checked here.
    /// </summary>
    public FilterProblem Check() => Count > ValueSet.MaxValues ? FilterProblem.TooManyValues : FilterProblem.None;

    /// <summary>The same set, and empty fields pass too (01 §9).</summary>
    public ValueSet<T> OrEmpty() => new(_values, _lookup, _mask, _flags & ~SetFlags.RejectsEmpty);

    /// <summary>The same set, and empty fields do not pass.</summary>
    public ValueSet<T> WithoutEmpty() => new(_values, _lookup, _mask, _flags | SetFlags.RejectsEmpty);

    /// <summary>Both must hold. Always one set: <see cref="Nothing"/> (or empty fields only) when they cannot.</summary>
    public static bool TryIntersect(in ValueSet<T> a, in ValueSet<T> b, out ValueSet<T> result)
    {
        result = a & b;
        return true;
    }

    /// <summary>
    /// Intersection: in ∩ in is in the common values, in ∩ not in is in the difference, not in ∩ not in is not in the union;
    /// an empty field passes only when it passes both.
    /// </summary>
    public static ValueSet<T> operator &(ValueSet<T> a, ValueSet<T> b)
    {
        var meaning = (a._flags | b._flags) & SetFlags.RejectsEmpty;
        if (a.IsIn && b.IsIn) return Keep(in a, in b, listed: true, meaning | SetFlags.In);
        if (a.IsIn) return Keep(in a, in b, listed: false, meaning | SetFlags.In);
        if (b.IsIn) return Keep(in b, in a, listed: false, meaning | SetFlags.In);
        return Union(in a, in b, meaning);
    }

    /// <summary>
    /// Union: in ∪ in is in both lists, in ∪ not in is not in the difference, not in ∪ not in is not in the common values; an
    /// empty field passes when it passes either.
    /// </summary>
    public static ValueSet<T> operator |(ValueSet<T> a, ValueSet<T> b)
    {
        var meaning = a._flags & b._flags & SetFlags.RejectsEmpty;
        if (a.IsIn && b.IsIn) return Union(in a, in b, meaning | SetFlags.In);
        if (a.IsIn) return Keep(in b, in a, listed: false, meaning);
        if (b.IsIn) return Keep(in a, in b, listed: false, meaning);
        return Keep(in a, in b, listed: true, meaning);
    }

    /// <summary>
    /// The complement (⚑FL83): in and not in swap, and so does the empties bit, so <c>!ValueSet.In(x)</c> lets empty fields
    /// through while <c>ValueSet.NotIn(x)</c> does not.
    /// </summary>
    public static ValueSet<T> operator !(ValueSet<T> a)
        => new(a._values, a._lookup, a._mask, a._flags ^ (SetFlags.In | SetFlags.RejectsEmpty));

    // The values of source that other lists (listed) or does not list (!listed), with meaning.
    private static ValueSet<T> Keep(in ValueSet<T> source, in ValueSet<T> other, bool listed, SetFlags meaning)
    {
        var values = source._values;
        if (values is null) return new(null, null, 0, meaning);
        var kept = new T[values.Length];
        var count = 0;
        foreach (var value in values)
            if (other.Lists(in value) == listed) kept[count++] = value;
        return count == values.Length
            ? new(values, source._lookup, source._mask, (source._flags & SetFlags.Mask) | meaning)
            : Build(kept, count, meaning);
    }

    private static ValueSet<T> Union(in ValueSet<T> a, in ValueSet<T> b, SetFlags meaning)
    {
        if (b._values is null) return new(a._values, a._lookup, a._mask, (a._flags & SetFlags.Mask) | meaning);
        if (a._values is null) return new(b._values, b._lookup, b._mask, (b._flags & SetFlags.Mask) | meaning);
        var all = new T[a._values.Length + b._values.Length];
        a._values.CopyTo(all, 0);
        var count = a._values.Length;
        foreach (var value in b._values)
            if (!a.Lists(in value)) all[count++] = value;
        return Build(all, count, meaning);
    }

    /// <summary>
    /// Every value and empty field <paramref name="other"/> lets through, this set lets through too. Exact: an in-set never
    /// covers a not-in set.
    /// </summary>
    public bool Covers(in ValueSet<T> other)
    {
        if (other.AcceptsEmpty && !AcceptsEmpty) return false;
        if (IsIn) return other.IsIn && ListsAll(in this, in other);
        return other.IsIn ? ListsNone(in this, in other) : ListsAll(in other, in this);
    }

    // Whether set lists every value of values.
    private static bool ListsAll(in ValueSet<T> set, in ValueSet<T> values)
    {
        if (values._values is null) return true;
        foreach (var value in values._values)
            if (!set.Lists(in value)) return false;
        return true;
    }

    private static bool ListsNone(in ValueSet<T> set, in ValueSet<T> values)
    {
        if (values._values is null) return true;
        foreach (var value in values._values)
            if (set.Lists(in value)) return false;
        return true;
    }

    /// <summary>The set itself: values are distinct and in order from the moment it is built (05 §2.4).</summary>
    public ValueSet<T> Canonical() => this;

    /// <summary>
    /// Appends the canonical form to a stable hash: format version, type tag, the in and empties bits, the count, then each
    /// value's <see cref="RawValue"/> bytes in <see cref="RawValue"/> order (05 §2.4).
    /// </summary>
    /// <exception cref="FilterTermUnavailableException">A value has no raw form (⚑FL82).</exception>
    public void AppendTo(ref StableHash64 hash)
    {
        // Resolve the raw values first, so a set without a raw form throws before writing anything.
        var raw = _values is null ? [] : RawValues();
        FilterHash.Begin(ref hash, FilterTypeTag.ValueSet);
        hash.Append((byte)Meaning);
        hash.Append(raw.Length);
        foreach (ref readonly var value in raw.AsSpan()) value.AppendTo(ref hash);
    }

    /// <summary>
    /// The untyped twin: <see cref="FilterTerm.In"/> with <see cref="RawValue"/> values, or <see cref="FilterTerm.All"/> /
    /// <see cref="FilterTerm.Nothing"/> when no value is listed.
    /// </summary>
    /// <exception cref="FilterTermUnavailableException">A value has no raw form (⚑FL82).</exception>
    public FilterTerm ToTerm()
    {
        if (_values is null)
            return IsIn
                ? AcceptsEmpty ? FilterTerm.EmptyOnly : FilterTerm.None
                : AcceptsEmpty ? FilterTerm.Unrestricted : FilterTerm.NotEmpty;
        return new FilterTerm.In(ImmutableCollectionsMarshal.AsImmutableArray(RawValues()), IsNegated, AcceptsEmpty);
    }

    private RawValue[] RawValues()
    {
        var values = _values!;
        var raw = new RawValue[values.Length];
        for (var i = 0; i < raw.Length; i++) raw[i] = SetValue<T>.ToRaw(values[i]);
        Array.Sort(raw, s_rawOrder);
        return raw;
    }

    // RawValue order within one unit; amounts in two units (Money in BRL and USD) have no order, so the unit goes first
    // (none first, ⚑FL86). Values without a unit keep RawValue's order, and so their persisted hashes.
    private static readonly Comparer<RawValue> s_rawOrder = Comparer<RawValue>.Create(static (a, b) =>
    {
        var byUnit = string.CompareOrdinal(a.Unit, b.Unit);
        return byUnit != 0 ? byUnit : a.CompareTo(b);
    });

    /// <summary>A value is the set of exactly that value; empty fields do not pass.</summary>
    /// <exception cref="ArgumentException"><paramref name="value"/> is an empty field (<c>""</c>, an empty value object).</exception>
    public static implicit operator ValueSet<T>(T value) => FromSpan(new ReadOnlySpan<T>(in value), SetFlags.In | SetFlags.RejectsEmpty, nameof(value));

    /// <summary>
    /// In <paramref name="values"/>, as <see cref="ValueSet.In"/>: an empty array allows nothing, so a computed list that
    /// turns out empty never widens a filter. <see langword="null"/> is no filter.
    /// </summary>
    /// <exception cref="ArgumentException">A value is an empty field.</exception>
    public static implicit operator ValueSet<T>(T[]? values)
        => values is null ? default : FromSpan(values, SetFlags.In | SetFlags.RejectsEmpty, nameof(values));

    /// <summary><see cref="Filter.Empty"/>, <see cref="Filter.NotEmpty"/>: the target picks the type (01 §9).</summary>
    public static implicit operator ValueSet<T>(EmptyMatch match) => new(null, null, 0,
        (match.AcceptsPresent ? 0 : SetFlags.In) | (match.AcceptsEmpty ? 0 : SetFlags.RejectsEmpty));

    public static bool operator ==(ValueSet<T> a, ValueSet<T> b) => a.Equals(b);

    public static bool operator !=(ValueSet<T> a, ValueSet<T> b) => !a.Equals(b);

    /// <summary>The same filter: same in/not in, same empties bit, same values in any order.</summary>
    public bool Equals(ValueSet<T> other) => Meaning == other.Meaning && Count == other.Count && ListsAll(in this, in other);

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is ValueSet<T> other && Equals(other);

    public override int GetHashCode()
    {
        // Order-independent, so unordered T hash alike whatever order their values were given in.
        var sum = 0;
        if (_values is not null)
            foreach (var value in _values) sum = unchecked(sum + EqualityComparer<T>.Default.GetHashCode(value));
        return HashCode.Combine(Meaning, Count, sum);
    }

    /// <summary>The listed values, in ascending order when <typeparamref name="T"/> is ordered.</summary>
    public Enumerator GetEnumerator() => new(_values);

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => ((IEnumerable<T>)(_values ?? [])).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

    /// <summary>Enumerates the listed values without allocating.</summary>
    public struct Enumerator
    {
        private readonly T[]? _values;
        private int _index;

        internal Enumerator(T[]? values)
        {
            _values = values;
            _index = -1;
        }

        public readonly T Current => _values![_index];

        public bool MoveNext() => _values is not null && ++_index < _values.Length;
    }

    /// <summary>Logs the compact text; a long set as its first values and how many more.</summary>
    static void ILogValue<ValueSet<T>>.Write(in ValueSet<T> value, ref LogWriter writer, ushort field)
    {
        if (value._values is not null && !SetValue<T>.HasForm)
        {
            writer.Write(field, $"{value.Count} values of {typeof(T).Name}");
            return;
        }
        Span<char> buffer = stackalloc char[256];
        if (value.TryFormat(buffer, out var written, default, null))
        {
            writer.Write(field, buffer[..written]);
            return;
        }
        var text = value.ToString();
        var cut = text.LastIndexOf(',', 240);
        if (cut < 0)
        {
            writer.Write(field, $"{text.AsSpan(0, 240)}…");
            return;
        }
        var shown = text.AsSpan(0, cut).Count(',') + 1;
        writer.Write(field, $"{text.AsSpan(0, cut)}…(+{value.Count - shown})");
    }

    internal static ValueSet<T> FromSpan(ReadOnlySpan<T> values, SetFlags meaning, string parameter)
    {
        var copy = new T[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            var value = values[i];
            if (value is null) throw new ArgumentNullException(parameter, "A set lists values; use OrEmpty() to let empty fields through.");
            if (SetValue<T>.IsEmptyValue(value))
                throw new ArgumentException("An empty field is not a value of a set; use OrEmpty() to let empty fields through.", parameter);
            copy[i] = value;
        }
        return Build(copy, copy.Length, meaning);
    }

    // Takes ownership of values[..count]: removes duplicates, orders them and picks the lookup.
    internal static ValueSet<T> Build(T[] values, int count, SetFlags meaning)
    {
        count = Distinct(values, count);
        if (count == 0) return new(null, null, 0, meaning);
        if (count != values.Length) Array.Resize(ref values, count);
        if (typeof(T).IsEnum && TryMask(values, out var mask)) return new(values, null, mask, meaning | SetFlags.Mask);
        var lookup = !SetValue<T>.IsOrdered && count > LinearLimit ? values.ToFrozenSet() : null;
        return new(values, lookup, 0, meaning);
    }

    private static int Distinct(T[] values, int count)
    {
        if (count < 2) return count;
        if (SetValue<T>.IsOrdered)
        {
            Array.Sort(values, 0, count, s_order);
            var kept = 1;
            for (var i = 1; i < count; i++)
                if (SetValue<T>.Compare(values[i], values[kept - 1]) != 0) values[kept++] = values[i];
            return kept;
        }
        var seen = new HashSet<T>(count);
        var n = 0;
        for (var i = 0; i < count; i++)
            if (seen.Add(values[i])) values[n++] = values[i];
        return n;
    }

    private static bool TryMask(T[] values, out ulong mask)
    {
        mask = 0;
        foreach (var value in values)
        {
            var number = EnumBits<T>.ToInt64(value);
            if ((ulong)number >= 64) return false;
            mask |= 1UL << (int)number;
        }
        return true;
    }

    internal SetFlags Flags => Meaning;

    internal T[]? Values => _values;
}

[Flags]
internal enum SetFlags : byte
{
    In = 1,             // the listed values pass; clear: they do not (so default lists none and lets all through)
    RejectsEmpty = 2,   // inverted, so default (0) is "no filter"
    Mask = 4,           // storage only: _mask holds the enum values 0..63
}

/// <summary>
/// Builds <see cref="ValueSet{T}"/> with the type inferred (filters 02 §2). Every factory rejects empty fields; add
/// <see cref="ValueSet{T}.OrEmpty"/> to let them pass.
/// </summary>
/// <example><code>
/// ValueSet.In(store1, store2);               // in {store1, store2}
/// ValueSet.NotIn(SaleStatus.Canceled);       // not canceled; a sale with no status does not pass
/// ValueSet.In([.. allowedStoreIds]);         // from a list: an empty list allows nothing
/// ValueSet&lt;StoreId&gt; any = [];               // a cleared checklist: no filter
/// </code></example>
public static class ValueSet
{
    /// <summary>
    /// The most values a set read from text or JSON may list (⚑FL16, rule <c>filter.set.too-large</c>); a query may set its
    /// own limit (06 §7).
    /// </summary>
    public const int MaxValues = 1000;

    /// <summary>In <paramref name="values"/>. No values allows nothing.</summary>
    /// <exception cref="ArgumentException">A value is an empty field (<c>""</c>, an empty value object) or null.</exception>
    public static ValueSet<T> In<T>(params ReadOnlySpan<T> values) where T : notnull
        => ValueSet<T>.FromSpan(values, SetFlags.In | SetFlags.RejectsEmpty, nameof(values));

    /// <summary>Not in <paramref name="values"/>. No values lets every present value through (<see cref="Filter.NotEmpty"/>).</summary>
    /// <exception cref="ArgumentException">A value is an empty field (<c>""</c>, an empty value object) or null.</exception>
    public static ValueSet<T> NotIn<T>(params ReadOnlySpan<T> values) where T : notnull
        => ValueSet<T>.FromSpan(values, SetFlags.RejectsEmpty, nameof(values));

    /// <summary>
    /// What a collection expression builds: <c>[a, b]</c> is <see cref="In{T}"/>, and <c>[]</c> is no filter (a cleared
    /// checklist means any, 01 §5).
    /// </summary>
    /// <exception cref="ArgumentException">A value is an empty field or null.</exception>
    public static ValueSet<T> Create<T>(ReadOnlySpan<T> values) where T : notnull
        => values.IsEmpty ? default : In(values);
}
