using YFex.Filters;
using YFex.Helpers;
using YFex.Time;

namespace YFex.Tests.Filters;

/// <summary>
/// <see cref="ResolvedInstants.Covers"/> and <see cref="ResolvedInstants.AppendTo"/> (filters ⚑FL148): what a generated
/// record's <c>Resolved.Covers</c> and <c>Resolved.AppendTo</c> call for an <see cref="InstantFilter"/> field.
/// </summary>
public class ResolvedInstantsAlgebraTests
{
    private static CalendarContext Place(string id) => new(TimeZoneInfo.FindSystemTimeZoneById(id));

    private static readonly CalendarContext SaoPaulo = Place("America/Sao_Paulo");
    private static readonly CalendarContext Lisbon = Place("Europe/Lisbon");

    // Wednesday 18 November 2026, 10:00 in São Paulo.
    private static readonly DateTimeOffset At = new(2026, 11, 18, 13, 0, 0, TimeSpan.Zero);
    private static readonly CalendarNow Now = new(SaoPaulo, At);

    private static TimeOnly T(int hour) => new(hour, 0);

    private static ResolvedInstants R(InstantFilter filter, CalendarNow? now = null) => filter.Resolve(now ?? Now);

    private static ulong Hash(in ResolvedInstants resolved)
    {
        var hash = StableHash64.Create();
        resolved.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Instant_ranges_cover_as_their_range_sets_do()
    {
        var month = R(Period.ThisMonth);
        var today = R(Period.Today);
        Assert.True(month.Covers(today));
        Assert.False(today.Covers(month));
        Assert.True(month.Covers(month));
    }

    [Fact]
    public void A_window_or_weekday_set_covers_only_its_own_kind_in_the_same_zone()
    {
        var night = R(TimeWindow.Between(T(22), T(6)));
        var lateEvening = R(TimeWindow.Between(T(22), T(23)));
        Assert.True(night.Covers(lateEvening));
        Assert.False(lateEvening.Covers(night));
        Assert.False(night.Covers(R(TimeWindow.Between(T(22), T(23)), new CalendarNow(Lisbon, At))));

        var weekend = R(WeekdaySet.Weekend);
        var sunday = R(WeekdaySet.Of(DayOfWeek.Sunday));
        Assert.True(weekend.Covers(sunday));
        Assert.False(sunday.Covers(weekend));
        Assert.False(weekend.Covers(lateEvening));
        Assert.False(night.Covers(R(Period.Today)));
    }

    [Fact]
    public void Everything_covers_and_nothing_is_covered()
    {
        ResolvedInstants all = R(default);
        var night = R(TimeWindow.Between(T(22), T(6)));
        var nothing = R(TimeWindow.Nothing);
        Assert.True(all.Covers(night));
        Assert.True(night.Covers(nothing));
        Assert.True(R(Period.Today).Covers(nothing));
        Assert.False(night.Covers(all));
    }

    [Fact]
    public void Equal_resolutions_hash_equal_and_the_zone_counts()
    {
        Assert.Equal(Hash(R(Period.Today)), Hash(R(Period.Today)));
        Assert.NotEqual(Hash(R(Period.Today)), Hash(R(Period.ThisMonth)));
        var night = TimeWindow.Between(T(22), T(6));
        Assert.NotEqual(Hash(R(night)), Hash(R(night, new CalendarNow(Lisbon, At))));
        Assert.NotEqual(Hash(R(night)), Hash(R(WeekdaySet.Weekend)));
        // Everything (nothing) hashes the same whatever kind resolved to it.
        Assert.Equal(Hash(R(default)), Hash(R((TimeWindow)default, Now)));
        Assert.Equal(Hash(R(TimeWindow.Nothing)), Hash(R(WeekdaySet.Nothing)));
    }

    [Fact]
    public void Hashes_are_pinned()
    {
        // Persisted in cache keys: a change here is a new hash format version, never a re-pin.
        ulong[] actual =
        [
            Hash(R(default)),
            Hash(R(Period.Today)),
            Hash(R(TimeWindow.Between(T(22), T(6)))),
            Hash(R(WeekdaySet.Weekend)),
        ];
        Assert.Equal([0x5AE3E6998D0F9BB0UL, 0x994F3E7216E6C946UL, 0xEE02C88B560D3E1DUL, 0x20EF1FCB5712F7D8UL], actual);
    }
}
