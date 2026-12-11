using YFex.Helpers;

namespace YFex.Filters;

/// <summary>
/// What an <see cref="InstantFilter"/> means in a place at an instant, and until when that holds (filters ⚑FL119): instant
/// ranges (a fixed range, a period's instants), or a <see cref="TimeWindow"/> or <see cref="WeekdaySet"/> read in the place's
/// zone. A window repeats every day and its UTC time moves with daylight saving, so it cannot become a list of ranges: each
/// instant is read as local time in the zone, then tested. Matches without boxing or allocating.
/// </summary>
/// <example><code>
/// var at = q.At.Resolve(CalendarNow.ForDisplay(store, time));
/// sales.Where(s =&gt; at.Matches(s.At));                       // "this month", "22:00..06:00", "weekend" alike
/// if (time.GetUtcNow() &gt;= at.ValidUntil) at = …;           // today rolled over: resolve again
/// </code></example>
public readonly record struct ResolvedInstants : IFilter<DateTimeOffset>, IFilterTermSource
{
    private const byte InstantsKind = 0;
    private const byte TimeOfDayKind = 1;
    private const byte DayOfWeekKind = 2;

    private readonly RangeSet<DateTimeOffset> _instants;
    private readonly TimeWindow _window;
    private readonly WeekdaySet _days;
    private readonly TimeZoneInfo? _zone;
    private readonly byte _kind;

    private ResolvedInstants(RangeSet<DateTimeOffset> instants, TimeWindow window, WeekdaySet days, TimeZoneInfo? zone,
        byte kind, DateTimeOffset validUntil)
    {
        _instants = instants;
        _window = window;
        _days = days;
        _zone = zone;
        _kind = kind;
        ValidUntil = validUntil;
    }

    internal static ResolvedInstants Ranges(RangeSet<DateTimeOffset> instants, DateTimeOffset validUntil)
        => new(instants, default, default, null, InstantsKind, validUntil);

    internal static ResolvedInstants InZone(TimeWindow window, TimeZoneInfo zone)
        => new(default, window, default, zone, TimeOfDayKind, DateTimeOffset.MaxValue);

    internal static ResolvedInstants InZone(WeekdaySet days, TimeZoneInfo zone)
        => new(default, default, days, zone, DayOfWeekKind, DateTimeOffset.MaxValue);

    /// <summary>
    /// The first instant of tomorrow in the place's zone for a period: until then the filter resolves the same; caches and
    /// live lists resolve again from it. <see cref="DateTimeOffset.MaxValue"/> otherwise: a fixed range, a window or weekdays
    /// mean the same every day.
    /// </summary>
    public DateTimeOffset ValidUntil { get; }

    /// <summary>
    /// Every instant and empty field <paramref name="other"/> lets through, this resolution lets through too (05 §2.3,
    /// ⚑FL148): instant ranges cover as <see cref="RangeSet{T}"/> does, a window or weekday set only one of the same kind in
    /// the same zone. Conservative: <see langword="false"/> when unsure. <see cref="ValidUntil"/> is not compared: past it,
    /// resolve again.
    /// </summary>
    public bool Covers(in ResolvedInstants other)
    {
        if (IsUnrestricted || other.AllowsNothing) return true;
        if (_kind != other._kind) return false;
        return _kind switch
        {
            TimeOfDayKind => SameZone(_zone, other._zone) && _window.Covers(other._window),
            DayOfWeekKind => SameZone(_zone, other._zone) && _days.Covers(other._days),
            _ => _instants.Covers(other._instants),
        };
    }

    /// <summary>
    /// Appends the resolution to a stable hash (05 §2.4, ⚑FL148): the type tag, the kind, the zone's IANA id for a window or
    /// weekday set, then that filter's own hash. A resolution that lets everything (nothing) through hashes as the instant
    /// ranges that do; <see cref="ValidUntil"/> is not hashed, so a cache entry keeps it beside the key.
    /// </summary>
    /// <exception cref="FilterTermUnavailableException">An end has no raw form (⚑FL78).</exception>
    public void AppendTo(ref StableHash64 hash)
    {
        if (IsUnrestricted || AllowsNothing)
        {
            FilterHash.Begin(ref hash, FilterTypeTag.ResolvedInstants);
            hash.Append(InstantsKind);
            (IsUnrestricted ? RangeSet<DateTimeOffset>.Unrestricted : RangeSet<DateTimeOffset>.Nothing).AppendTo(ref hash);
            return;
        }
        FilterHash.Begin(ref hash, FilterTypeTag.ResolvedInstants);
        hash.Append(_kind);
        switch (_kind)
        {
            case TimeOfDayKind:
                hash.Append(IanaId(_zone!));
                _window.AppendTo(ref hash);
                break;
            case DayOfWeekKind:
                hash.Append(IanaId(_zone!));
                _days.AppendTo(ref hash);
                break;
            default:
                _instants.AppendTo(ref hash);
                break;
        }
    }

    private static bool SameZone(TimeZoneInfo? a, TimeZoneInfo? b)
        => ReferenceEquals(a, b) || (a is not null && b is not null && string.Equals(IanaId(a), IanaId(b), StringComparison.Ordinal));

    /// <summary>No filter: every instant and every empty field passes.</summary>
    public bool IsUnrestricted => _kind switch
    {
        TimeOfDayKind => _window.IsUnrestricted,
        DayOfWeekKind => _days.IsUnrestricted,
        _ => _instants.IsUnrestricted,
    };

    /// <summary>No instant and no empty field passes.</summary>
    public bool AllowsNothing => _kind switch
    {
        TimeOfDayKind => _window.AllowsNothing,
        DayOfWeekKind => _days.AllowsNothing,
        _ => _instants.AllowsNothing,
    };

    /// <summary>An empty field passes.</summary>
    public bool AcceptsEmpty => _kind switch
    {
        TimeOfDayKind => _window.AcceptsEmpty,
        DayOfWeekKind => _days.AcceptsEmpty,
        _ => _instants.AcceptsEmpty,
    };

    /// <summary>Whether <paramref name="instant"/> passes, read in the place's zone for a window or weekdays. Never boxes, allocates or throws.</summary>
    public bool Matches(in DateTimeOffset instant) => _kind switch
    {
        TimeOfDayKind => _window.Matches(new TimeOnly((LocalTicks(instant) % TimeSpan.TicksPerDay + TimeSpan.TicksPerDay) % TimeSpan.TicksPerDay)),
        DayOfWeekKind => _days.Matches((DayOfWeek)(int)((LocalDay(instant) % 7 + 8) % 7)),
        _ => _instants.Matches(instant),
    };

    /// <summary>
    /// The untyped twin: the ranges' term, or <see cref="FilterTerm.Local"/> with the zone's IANA id and the window's or
    /// weekdays' own term (⚑FL120); a window or weekday set with no restriction on the time needs no zone and gives
    /// <see cref="FilterTerm.All"/> or <see cref="FilterTerm.Nothing"/>.
    /// </summary>
    public FilterTerm ToTerm()
    {
        switch (_kind)
        {
            case TimeOfDayKind:
                if (!_window.HasWindow) return _window.ToTerm();
                return new FilterTerm.Local(IanaId(_zone!), LocalPart.TimeOfDay, _window.WithoutEmpty().ToTerm(), _window.AcceptsEmpty);
            case DayOfWeekKind:
                if (_days.Count is 0 or 7) return _days.ToTerm();
                return new FilterTerm.Local(IanaId(_zone!), LocalPart.DayOfWeek, (_days & Filter.NotEmpty).ToTerm(), _days.AcceptsEmpty);
            default:
                return _instants.ToTerm();
        }
    }

    // The local clock as ticks from 0001-01-01 00:00 (a Monday). Not DateTimeOffset.ToOffset: near MinValue or MaxValue (an
    // unset field) the local time leaves DateTime's range and it throws, while Matches never throws.
    private long LocalTicks(in DateTimeOffset instant) => instant.UtcTicks + _zone!.GetUtcOffset(instant).Ticks;

    // The local day number, rounded down, so a local time before 0001-01-01 falls on day -1 (a Sunday).
    private long LocalDay(in DateTimeOffset instant)
    {
        var ticks = LocalTicks(instant);
        return ticks >= 0 ? ticks / TimeSpan.TicksPerDay : (ticks + 1) / TimeSpan.TicksPerDay - 1;
    }

    private static string IanaId(TimeZoneInfo zone)
        => zone.HasIanaId ? zone.Id : TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var iana) ? iana : zone.Id;

    /// <summary>
    /// The compact text of what the resolution lets through, for "why isn't this row shown" (06 §5, ⚑FL164): the instant
    /// ranges' compact text (as <see cref="RangeSet{T}"/> writes it), or a window's or weekdays' text and the
    /// zone's IANA id (<c>22:00..06:00 in America/Sao_Paulo</c>). Invariant; display only, never parsed back.
    /// </summary>
    public override string ToString() => _kind switch
    {
        TimeOfDayKind => _window.HasWindow ? _window.ToString() + " in " + IanaId(_zone!) : _window.ToString(),
        DayOfWeekKind => _days.Count is 0 or 7 ? _days.ToString() : _days.ToString() + " in " + IanaId(_zone!),
        _ => _instants.ToString(),
    };
}
