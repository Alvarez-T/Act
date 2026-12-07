namespace YFex;

/// <summary>
/// A value ordered only within a partition: <see cref="Money"/> compares amounts of one currency and throws for two.
/// Filters test <see cref="CanCompare"/> before <see cref="IComparable{T}.CompareTo"/>, so a row in another partition never
/// matches and never throws (filters ⚑FL6, ⚑FL80, ⚑FL81). No self constraint, so generic code with any <c>T</c> can test
/// it with <c>default(T) is IPartitionedComparable&lt;T&gt;</c>, constant for a value-type <c>T</c> (filters 09 §3).
/// </summary>
/// <typeparam name="T">The value type itself.</typeparam>
/// <example><code>
/// if (default(T) is IPartitionedComparable&lt;T&gt; &amp;&amp; !((IPartitionedComparable&lt;T&gt;)low).CanCompare(in value)) return false;
/// </code></example>
public interface IPartitionedComparable<T>
{
    /// <summary>Whether this value and <paramref name="other"/> are in the same partition (the same currency).</summary>
    bool CanCompare(in T other);

    /// <summary>Compares the values alone, as if both were in one partition (the amounts of two currencies).</summary>
    int CompareIgnoringPartition(in T other);

    /// <summary>
    /// The same value in <paramref name="other"/>'s partition, unrounded (the amount labelled with <paramref name="other"/>'s
    /// currency): a filter end "in the field's currency" meets a fixed one. Never a conversion.
    /// </summary>
    T WithPartitionOf(in T other);
}
