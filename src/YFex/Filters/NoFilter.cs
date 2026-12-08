using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex.Filters;

/// <summary>
/// "No filter": the default case of every filter union (filters ⚑FL3, ⚑FL11, 01 §5.1). A union field nobody set holds it,
/// and a <c>switch</c> over the union must handle it (CS8509 names the missing arm). Its text is <c>""</c> and its JSON
/// <see langword="null"/>, as for every filter type with no restriction.
/// </summary>
/// <example><code>
/// public readonly partial struct SellerFilter : IFilterUnion&lt;ActorFilter, ValueSet&lt;UserId&gt;&gt;;
///
/// var rows = q.Seller switch
/// {
///     NoFilter =&gt; sales,
///     ActorFilter who =&gt; sales.Where(who.Resolve(actors), s =&gt; s.SellerRef),
///     ValueSet&lt;UserId&gt; people =&gt; sales.Where(people, s =&gt; s.SellerId),
/// };
/// </code></example>
[JsonConverter(typeof(NoFilterJsonConverter))]
public readonly struct NoFilter : IEquatable<NoFilter>, IValueObject
{
    /// <summary>Always true: no filter is the empty value of a filter field.</summary>
    public bool IsEmpty => true;

    /// <summary>Every <see cref="NoFilter"/> is equal.</summary>
    public bool Equals(NoFilter other) => true;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is NoFilter;

    /// <inheritdoc/>
    public override int GetHashCode() => 0;

    /// <summary>The text of no filter: empty.</summary>
    public override string ToString() => "";

    /// <summary>Always true.</summary>
    public static bool operator ==(NoFilter left, NoFilter right) => true;

    /// <summary>Always false.</summary>
    public static bool operator !=(NoFilter left, NoFilter right) => false;
}

/// <summary>
/// JSON of <see cref="NoFilter"/>: <see langword="null"/>, written and read, so a filter union's default round-trips
/// (unions 01 §5: the default case writes <see langword="null"/>).
/// </summary>
public sealed class NoFilterJsonConverter : JsonConverter<NoFilter>
{
    /// <summary>Reads <see langword="null"/>, the only JSON of no filter.</summary>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override NoFilter Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.TokenType == JsonTokenType.Null
            ? default
            : throw FilterJson.Malformed($"No filter is null, not {reader.TokenType}.");

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, NoFilter value, JsonSerializerOptions options) => writer.WriteNullValue();
}
