namespace YFex.Filters;

/// <summary>What a <see cref="FilterTerm.Local"/> reads from an instant in its zone (⚑FL120).</summary>
public enum LocalPart : byte
{
    /// <summary>The local time of day, a <see cref="TimeOnly"/>: a <see cref="TimeWindow"/>.</summary>
    TimeOfDay,

    /// <summary>The local day of the week, a <see cref="System.DayOfWeek"/>: a <see cref="WeekdaySet"/>.</summary>
    DayOfWeek,
}
