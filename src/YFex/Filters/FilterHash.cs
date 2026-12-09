using YFex.Helpers;

namespace YFex.Filters;

// Every filter's hash starts with the format version and its type tag, so two filter types with the same contents never
// share a hash. Hashes are persisted (cache keys, saved views, export audit): change a value here only with a new
// FormatVersion and a golden test (infrastructure rules, stored formats).
internal static class FilterHash
{
    internal const byte FormatVersion = 1;

    internal static void Begin(ref StableHash64 hash, FilterTypeTag tag)
    {
        hash.Append(FormatVersion);
        hash.Append((byte)tag);
    }
}

// Persisted in hashes: never renumber.
internal enum FilterTypeTag : byte
{
    EmptyMatch = 1,
    ValueRange = 2,
    ValueSet = 3,
    TextMatch = 4,
    WeekdaySet = 5,
    RangeSet = 6,
    Period = 7,
    Aging = 8,
    TimeWindow = 9,
    NoFilter = 10,
    ResolvedInstants = 11,
}
