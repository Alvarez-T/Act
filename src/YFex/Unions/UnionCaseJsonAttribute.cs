namespace YFex;

// JSON shapes of union cases (unions ⚑UN19): a case type says which object keys and fixed words it owns and what kind of
// bare value it reads; the union generator writes the union's classifier from them and reports cases that cannot be
// told apart (YFU0008). Names are declared once in a [UnionJsonNames] class and used through its generated symbols.

/// <summary>
/// The JSON shape of a type that is a case of generated unions: the object keys and fixed words it owns, the keys it
/// shares with every case (they decide nothing), and the kind of its bare value. A union whose cases all declare a shape
/// gets a classifier the union generator writes from them: no reflection, and two cases that read the same key, word or
/// bare kind are a compile-time error (YFU0008).
/// </summary>
/// <remarks>
/// Write the names through a <see cref="UnionJsonNamesAttribute"/> class's generated <c>Keys</c> constants, never as
/// literals. A <c>[JsonUnion]</c> on the union or a marker's <see cref="UnionJsonClassifierAttribute"/> wins over shapes.
/// </remarks>
/// <example><code>
/// [UnionCaseJson(Keys = [PeriodJson.Keys.This, PeriodJson.Keys.Last], Words = [PeriodJson.Keys.Today],
///     SharedKeys = [FilterJsonNames.Keys.Empty])]
/// public readonly struct Period { … }
/// </code></example>
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false)]
public sealed class UnionCaseJsonAttribute : Attribute
{
    /// <summary>Object keys only this case reads: the first one found in an object picks this case.</summary>
    public string[] Keys { get; set; } = [];

    /// <summary>Fixed string values only this case reads (<c>"today"</c>): such a string picks this case.</summary>
    public string[] Words { get; set; } = [];

    /// <summary>
    /// Object keys this case reads that other cases read with the same meaning (<c>"empty"</c>, <c>"nothing"</c>): they pick
    /// no case; an object with only these goes to the first case that reads objects.
    /// </summary>
    public string[] SharedKeys { get; set; } = [];

    /// <summary>The kind of the bare value this case reads, if any.</summary>
    public UnionJsonBare Bare { get; set; }
}

/// <summary>The kind of bare JSON value a union case reads (<see cref="UnionCaseJsonAttribute.Bare"/>).</summary>
public enum UnionJsonBare : byte
{
    /// <summary>No bare value: only objects (and words).</summary>
    None,

    /// <summary>A JSON string.</summary>
    String,

    /// <summary>A JSON number.</summary>
    Number,

    /// <summary>A JSON <c>true</c> or <c>false</c>.</summary>
    Boolean,

    /// <summary>A JSON array.</summary>
    Array,

    /// <summary>A JSON object whose keys are not this case's (a value written by its own converter).</summary>
    Object,

    /// <summary>
    /// A value of the case type's one type argument, in that type's JSON kind: <c>ValueRange&lt;DateOnly&gt;</c> reads a bare
    /// string, <c>ValueRange&lt;int&gt;</c> a bare number. A type argument with a converter of its own reads any kind no
    /// other case reads.
    /// </summary>
    TypeArgument,
}

/// <summary>
/// Marks a <c>static partial</c> class that declares JSON names once (unions ⚑UN19, the Localization style of
/// <c>[Messages]</c>). For each <see cref="UnionJsonNameAttribute"/> property the union generator writes the
/// <see cref="System.Text.Json.JsonEncodedText"/>, encoded so that <c>"&gt;="</c> is written as spelled, and a nested
/// <c>Keys</c> class with the names as constants for attribute arguments and <c>switch</c> labels.
/// </summary>
/// <example><code>
/// [UnionJsonNames]
/// internal static partial class PeriodJson
/// {
///     [UnionJsonName("this")]  public static partial JsonEncodedText This { get; }
///     [UnionJsonName("today")] public static partial JsonEncodedText Today { get; }
/// }
///
/// writer.WritePropertyName(PeriodJson.This);
/// switch (key) { case PeriodJson.Keys.This: … }
/// </code></example>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class UnionJsonNamesAttribute : Attribute;

/// <summary>
/// Declares one JSON name on a <c>static partial</c> <see cref="System.Text.Json.JsonEncodedText"/> property of a
/// <see cref="UnionJsonNamesAttribute"/> class. The name is explicit, never derived from the property: it is read and
/// written on the wire, so renaming the property must not change it.
/// </summary>
/// <param name="name">The name as it appears in JSON: <c>"between"</c>, <c>"&gt;="</c>.</param>
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class UnionJsonNameAttribute(string name) : Attribute
{
    /// <summary>The name as it appears in JSON.</summary>
    public string Name { get; } = name;
}
