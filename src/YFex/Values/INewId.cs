namespace YFex;

/// <summary>
/// An id this app creates itself from the clock (primitive values ⚑VO9). On a Guid-backed primitive value the YFex.Values
/// generator writes <see cref="New"/> as a version 7 Guid of the given clock's UTC now, so ids sort by creation time;
/// another backing type that lists it writes <see cref="New"/> itself (a Snowflake <see cref="long"/>). Codes assigned by
/// someone else (tax tables, GS1) and numbers from a database sequence do not list it.
/// </summary>
/// <example><code>
/// [JsonConverter(typeof(PrimitiveValueJsonConverter&lt;OrderId, Guid&gt;))]
/// public readonly partial struct OrderId : IPrimitiveValue&lt;OrderId, Guid&gt;, INewId&lt;OrderId&gt;;
///
/// OrderId id = OrderId.New(timeProvider);
/// static TId Create&lt;TId&gt;(TimeProvider time) where TId : INewId&lt;TId&gt; =&gt; TId.New(time);
/// </code></example>
public interface INewId<TSelf> where TSelf : INewId<TSelf>
{
    /// <summary>A new id taken at <paramref name="time"/>'s UTC now; <see cref="TimeProvider.System"/> when null.</summary>
    static abstract TSelf New(TimeProvider? time = null);
}
