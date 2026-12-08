namespace YFex.Time;

/// <summary>What a place's clock did at a local date and time (filters ⚑FL102): it showed it once, skipped it, or showed it twice.</summary>
public enum LocalTimeKind : byte
{
    /// <summary>The clock showed this time once: one instant.</summary>
    Exact,

    /// <summary>
    /// The clock never showed it: it jumped forward over it (São Paulo, 2018-11-04 00:00 → 01:00). The instant given is the
    /// first one after the jump.
    /// </summary>
    Skipped,

    /// <summary>The clock showed it twice: it moved back over it (Lisbon, 2026-10-25 01:30). Two instants.</summary>
    Repeated,
}

/// <summary>
/// The instant (or instants) of a local date and time in a place (filters ⚑FL102), from the zone's real offsets. Each
/// caller keeps its own policy: a filter's day starts at <see cref="Instant"/> even after a jump; a job skips a
/// <see cref="LocalTimeKind.Skipped"/> time and runs a <see cref="LocalTimeKind.Repeated"/> one once, at
/// <see cref="Instant"/>.
/// </summary>
/// <example><code>
/// var map = calendar.Map(new DateOnly(2026, 10, 25), new TimeOnly(1, 30));   // Lisbon
/// // Kind = Repeated, Instant = 01:30 +01:00, Later = 01:30 +00:00
/// </code></example>
public readonly record struct LocalTimeMapping
{
    internal LocalTimeMapping(LocalTimeKind kind, DateTimeOffset instant, DateTimeOffset later)
    {
        Kind = kind;
        Instant = instant;
        Later = later;
    }

    /// <summary>What the clock did.</summary>
    public LocalTimeKind Kind { get; }

    /// <summary>
    /// The instant: the one for <see cref="LocalTimeKind.Exact"/>, the first after the jump for
    /// <see cref="LocalTimeKind.Skipped"/>, the earlier of the two for <see cref="LocalTimeKind.Repeated"/>. Its offset is
    /// the zone's offset at that instant.
    /// </summary>
    public DateTimeOffset Instant { get; }

    /// <summary>The later of the two instants of a <see cref="LocalTimeKind.Repeated"/> time; otherwise <see cref="Instant"/>.</summary>
    public DateTimeOffset Later { get; }
}
