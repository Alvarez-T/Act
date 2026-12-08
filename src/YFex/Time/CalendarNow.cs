namespace YFex.Time;

/// <summary>
/// A place's calendar and the instant "now" (filters ⚑FL99, ⚑FL26): what a time filter needs to resolve ("this month",
/// "the last 30 days"). The calendar is shared per scope; now comes from the clock at each request.
/// </summary>
/// <remarks>
/// A filter that only shows rows takes <see cref="ForDisplay"/>. One that guards something (a permission "last 30 days
/// only", a cost guard, a retention cut) takes <see cref="TryForGuard"/>, the trusted now of ⚑T17, so a clock set back
/// cannot widen it; it fails closed on a clock it cannot trust. <see langword="default"/> has no calendar and resolves
/// nothing.
/// </remarks>
/// <example><code>
/// var shown = Period.ThisMonth.Resolve(CalendarNow.ForDisplay(store, time));
///
/// if (!CalendarNow.TryForGuard(store, time, TimeSpan.FromMinutes(5), out var trusted))
///     return Denied("no trusted time");
/// var allowed = Period.Last(30, PeriodUnit.Day).Resolve(trusted);
/// </code></example>
public readonly record struct CalendarNow
{
    /// <summary>The calendar of <paramref name="calendar"/> at <paramref name="now"/>.</summary>
    public CalendarNow(CalendarContext calendar, DateTimeOffset now)
    {
        Calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
        Now = now;
    }

    /// <summary>The place's calendar.</summary>
    public CalendarContext Calendar { get; }

    /// <summary>The instant the filter is resolved at.</summary>
    public DateTimeOffset Now { get; }

    /// <summary>The place's date at <see cref="Now"/>.</summary>
    public DateOnly Today => Calendar.Today(Now);

    /// <summary>For a filter that only shows rows: now from <paramref name="time"/>'s <see cref="TimeProvider.GetUtcNow"/>.</summary>
    public static CalendarNow ForDisplay(CalendarContext calendar, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        return new CalendarNow(calendar, time.GetUtcNow());
    }

    /// <summary>
    /// For a filter that guards something (⚑T17): now from <paramref name="time"/>'s trusted clock, false when that instant
    /// is not usable for a security decision within <paramref name="maximumUncertainty"/>
    /// (<see cref="TrustedInstant.IsUsableForSecurity"/>). The plain system clock is never usable: install YFex.Time.
    /// </summary>
    public static bool TryForGuard(CalendarContext calendar, TimeProvider time, TimeSpan maximumUncertainty, out CalendarNow result)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(time);
        var now = time.GetTrustedNow();
        if (!now.IsUsableForSecurity(maximumUncertainty))
        {
            result = default;
            return false;
        }
        result = new CalendarNow(calendar, now.Value);
        return true;
    }
}
