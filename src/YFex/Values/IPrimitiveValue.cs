using System.Numerics;
using YFex.Diagnostics;
using YFex.Privacy;

namespace YFex;

/// <summary>
/// A struct with exactly one value of type <typeparamref name="T"/> (primitive values ⚑VO2). YFex.Data maps it to the column of
/// <typeparamref name="T"/> (data-schema ⚑DS35); the YFex.Values generator writes its members when the declaration is
/// <c>readonly partial struct X : IPrimitiveValue&lt;X, T&gt;;</c>. The base interfaces sit on the marker, so every generator sees
/// them on the declaration (Logging, Privacy, Filters).
/// <para>Validation and normalization are the type's own: implement <see cref="IsValid"/> and <see cref="Normalize"/>
/// explicitly (a typo does not compile, ⚑VO4). <see cref="From"/> applies <see cref="Normalize"/>, then <see cref="IsValid"/>, and
/// throws <see cref="ArgumentException"/> naming the type, never the value.</para>
/// </summary>
/// <typeparam name="TSelf">The implementing struct.</typeparam>
/// <typeparam name="T">The one value it holds.</typeparam>
/// <example><code>
/// [JsonConverter(typeof(PrimitiveValueJsonConverter&lt;CustomerId, int&gt;))]
/// public readonly partial struct CustomerId : IPrimitiveValue&lt;CustomerId, int&gt;, IComparable&lt;CustomerId&gt;, IValueObject
/// {
///     static bool IPrimitiveValue&lt;CustomerId, int&gt;.IsValid(int value) =&gt; value &gt;= 0;
/// }
///
/// static T Read&lt;TId, T&gt;(T stored) where TId : struct, IPrimitiveValue&lt;TId, T&gt; where T : notnull, IEquatable&lt;T&gt;
///     =&gt; TId.From(stored).Value;
/// </code></example>
public interface IPrimitiveValue<TSelf, T> :
    IEquatable<TSelf>, IEqualityOperators<TSelf, TSelf, bool>,
    ISpanFormattable, ISpanParsable<TSelf>,
    ILogValue<TSelf>
    where TSelf : struct, IPrimitiveValue<TSelf, T>
    where T : notnull, IEquatable<T>
{
    /// <summary>The value. Never null: a string-backed <see langword="default"/> returns <c>""</c>.</summary>
    T Value { get; }

    /// <summary>
    /// Normalizes, checks and wraps <paramref name="value"/>. Storage readers call it.
    /// </summary>
    /// <exception cref="ArgumentException"><see cref="IsValid"/> refuses the normalized value.</exception>
    static abstract TSelf From(T value);

    /// <summary>The type's check, called by <see cref="From"/>, <c>TryFrom</c> and parse after <see cref="Normalize"/>. Default: every value.</summary>
    static virtual bool IsValid(T value) => true;

    /// <summary>The type's normal form (trim, case), applied before <see cref="IsValid"/>. Default: the value as given.</summary>
    static virtual T Normalize(T value) => value;

    /// <summary>
    /// True when the type's text is its identity (<see cref="PrimitiveFormatAttribute"/>, ⚑VO20): <see cref="PrimitiveValueJsonConverter{TSelf, T}"/>
    /// then writes and reads that text as a JSON string instead of a number. The generator writes it; default false.
    /// </summary>
    static virtual bool HasTextFormat => false;

    /// <summary>
    /// Logs the formatted value from a stack buffer; a <see cref="SensitiveAttribute"/> type is written as omitted (⚑VO10).
    /// Generated types write <typeparamref name="T"/> itself; a hand-written <c>Write</c> on the type wins.
    /// </summary>
    static void ILogValue<TSelf>.Write(in TSelf value, ref LogWriter writer, ushort field)
    {
        if (PrimitiveValueTraits<TSelf>.IsSensitive) writer.WriteSensitive(field);
        else writer.WriteSpanFormattable(field, in value);
    }
}

/// <summary>What the marker's defaults read about an implementer once per type.</summary>
internal static class PrimitiveValueTraits<TSelf> where TSelf : struct
{
    /// <summary>The declaration carries <see cref="SensitiveAttribute"/>.</summary>
    public static readonly bool IsSensitive = typeof(TSelf).IsDefined(typeof(SensitiveAttribute), inherit: false);
}
