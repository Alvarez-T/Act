using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using YFex.Extensions;
using YFex.Filters;
using YFex.Helpers;

namespace YFex.Tests.Filters;

/// <summary>
/// The stored formats of the filter value types pinned in files (filters 07 FL-P1, 07 §2): the compact text and its
/// <c>StableHash64</c> in <c>Golden/filters-v1.txt</c>, the JSON in <c>Golden/filters-v1.json</c>. Saved views, deep links,
/// cache keys and export audit keep these bytes, so a mismatch is a bug or a new hash format version, never a re-pin. To
/// write the files after such a decision: set <c>YFEX_UPDATE_GOLDEN=1</c>, run, then review the diff.
/// </summary>
public class FilterGoldenTests
{
    public enum GoldenStatus { Open, [EnumCode("C")] Canceled, Draft }

    private const string Version = "v1";

    private static readonly Money Usd100 = new(100m, Currency.USD);

    // The text column is quoted so edge white space shows; relaxed, so it reads as written (São, >, emoji).
    private static readonly JsonSerializerOptions Quoted = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly GoldenCase[] Cases =
    [
        Presence("empty-match.any", EmptyMatch.Any),
        Presence("empty-match.empty", EmptyMatch.Empty),
        Presence("empty-match.not-empty", EmptyMatch.NotEmpty),
        Presence("empty-match.nothing", EmptyMatch.Nothing),

        Case<ValueRange<int>, int>("range.int.unrestricted", default),
        Case<ValueRange<int>, int>("range.int.exactly", ValueRange.Exactly(5)),
        Case<ValueRange<int>, int>("range.int.at-least", ValueRange.AtLeast(1)),
        Case<ValueRange<int>, int>("range.int.above", ValueRange.Above(1)),
        Case<ValueRange<int>, int>("range.int.at-most", ValueRange.AtMost(9)),
        Case<ValueRange<int>, int>("range.int.below", ValueRange.Below(9)),
        Case<ValueRange<int>, int>("range.int.between", ValueRange.Between(1, 9)),
        Case<ValueRange<int>, int>("range.int.from-until", ValueRange.From(1).Until(9)),
        Case<ValueRange<int>, int>("range.int.above-at-most", ValueRange.Above(1).AtMost(9)),
        Case<ValueRange<int>, int>("range.int.negative", ValueRange.Between(-5, -1)),
        Case<ValueRange<int>, int>("range.int.at-least-or-empty", ValueRange.AtLeast(1).OrEmpty()),
        Case<ValueRange<int>, int>("range.int.exactly-or-empty", ValueRange.Exactly(5).OrEmpty()),
        Case<ValueRange<int>, int>("range.int.empty", Filter.Empty),
        Case<ValueRange<int>, int>("range.int.not-empty", Filter.NotEmpty),
        Case<ValueRange<int>, int>("range.int.nothing", ValueRange<int>.Nothing),
        Case<ValueRange<decimal>, decimal>("range.decimal.between", ValueRange.Between(0.5m, 99.95m)),
        Case<ValueRange<decimal>, decimal>("range.decimal.exactly-scale", ValueRange.Exactly(1.10m)),
        Case<ValueRange<DateOnly>, DateOnly>("range.date.between", ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31))),
        Case<ValueRange<DateOnly>, DateOnly>("range.date.from-until", ValueRange.From(new DateOnly(2026, 3, 1)).Until(new DateOnly(2026, 4, 1))),
        Case<ValueRange<DateTimeOffset>, DateTimeOffset>("range.instant.from-until", ValueRange.From(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.FromHours(-3))).Until(new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.FromHours(-3)))),
        Case<ValueRange<Money>, Money>("range.money.brl-between", ValueRange.Between(new Money(10), new Money(20))),
        Case<ValueRange<Money>, Money>("range.money.brl-exactly-three-places", ValueRange.Exactly(Money.Parse("BRL 5.899", CultureInfo.InvariantCulture))),
        Case<ValueRange<Money>, Money>("range.money.usd-at-least", ValueRange.AtLeast(Usd100)),
        Case<ValueRange<Money>, Money>("range.money.field-at-least", ValueRange.AtLeast(Usd100).InFieldPartition()),
        Case<ValueRange<Money>, Money>("range.money.field-between", ValueRange.Between(new Money(10), new Money(20)).InFieldPartition()),

        Case<ValueSet<int>, int>("set.int.unrestricted", default),
        Case<ValueSet<int>, int>("set.int.in-one", ValueSet.In(1)),
        Case<ValueSet<int>, int>("set.int.in-unsorted", ValueSet.In(3, 2, 1)),
        Case<ValueSet<int>, int>("set.int.not-in", ValueSet.NotIn(7)),
        Case<ValueSet<int>, int>("set.int.in-or-empty", ValueSet.In(1).OrEmpty()),
        Case<ValueSet<int>, int>("set.int.not-in-or-empty", ValueSet.NotIn(7).OrEmpty()),
        Case<ValueSet<int>, int>("set.int.empty", Filter.Empty),
        Case<ValueSet<int>, int>("set.int.not-empty", Filter.NotEmpty),
        Case<ValueSet<int>, int>("set.int.nothing", ValueSet<int>.Nothing),
        Case<ValueSet<string>, string>("set.string.plain", ValueSet.In("b", "a")),
        Case<ValueSet<string>, string>("set.string.escapes", ValueSet.In("x,y", "p|q", "!z", " pad ", "50%", "empty", "São Paulo")),
        Case<ValueSet<GoldenStatus>, GoldenStatus>("set.enum.in-with-code", ValueSet.In(GoldenStatus.Open, GoldenStatus.Canceled)),
        Case<ValueSet<GoldenStatus>, GoldenStatus>("set.enum.not-in", ValueSet.NotIn(GoldenStatus.Canceled)),
        Case<ValueSet<Money>, Money>("set.money.currencies", ValueSet.In(new Money(10), new Money(10, Currency.USD))),
        Case<ValueSet<Guid>, Guid>("set.guid", ValueSet.In(new Guid("0f8fad5b-d9cb-469f-a165-70867728950e"))),

        Case<TextMatch, string>("text.unrestricted", default),
        Case<TextMatch, string>("text.contains", TextMatch.Contains("silva")),
        Case<TextMatch, string>("text.starts-with", TextMatch.StartsWith("NF")),
        Case<TextMatch, string>("text.ends-with", TextMatch.EndsWith("ltda")),
        Case<TextMatch, string>("text.equal-to", TextMatch.EqualTo("São Paulo")),
        Case<TextMatch, string>("text.words", TextMatch.Words("joão silva")),
        Case<TextMatch, string>("text.exact", TextMatch.Contains("x", TextFold.Exact)),
        Case<TextMatch, string>("text.ignore-case", TextMatch.StartsWith("a", TextFold.IgnoreCase)),
        Case<TextMatch, string>("text.not-contains", !TextMatch.Contains("teste")),
        Case<TextMatch, string>("text.not-ends-with-exact", !TextMatch.EndsWith("X", TextFold.Exact)),
        Case<TextMatch, string>("text.contains-or-empty", TextMatch.Contains("silva").OrEmpty()),
        Case<TextMatch, string>("text.escapes", TextMatch.Contains("a*b%c")),
        Case<TextMatch, string>("text.dotted-i-and-emoji", TextMatch.EqualTo("İstanbul 🙂")),
        Case<TextMatch, string>("text.empty", Filter.Empty),
        Case<TextMatch, string>("text.not-empty", Filter.NotEmpty),
        Case<TextMatch, string>("text.nothing", TextMatch.Nothing),

        Case<WeekdaySet, DayOfWeek>("weekdays.unrestricted", default),
        Case<WeekdaySet, DayOfWeek>("weekdays.weekend", WeekdaySet.Weekend),
        Case<WeekdaySet, DayOfWeek>("weekdays.monday-to-friday-or-empty", WeekdaySet.MondayToFriday | Filter.Empty),
        Case<WeekdaySet, DayOfWeek>("weekdays.empty", Filter.Empty),
        Case<WeekdaySet, DayOfWeek>("weekdays.not-empty", Filter.NotEmpty),
        Case<WeekdaySet, DayOfWeek>("weekdays.nothing", WeekdaySet.Nothing),

        Case<RangeSet<int>, int>("range-set.int.unrestricted", default),
        Case<RangeSet<int>, int>("range-set.int.one-band", ValueRange.Between(1, 9)),
        Case<RangeSet<int>, int>("range-set.int.two-bands", RangeSet.AnyOf(ValueRange.Between(100, 200), ValueRange.Between(0, 50))),
        Case<RangeSet<int>, int>("range-set.int.outside", !ValueRange.Between(10, 20)),
        Case<RangeSet<int>, int>("range-set.int.outside-not-empty", (!ValueRange.Between(10, 20)).WithoutEmpty()),
        Case<RangeSet<int>, int>("range-set.int.bands-or-empty", RangeSet.AnyOf(ValueRange.AtMost(0), ValueRange.Exactly(5), ValueRange.Above(9)).OrEmpty()),
        Case<RangeSet<int>, int>("range-set.int.empty", Filter.Empty),
        Case<RangeSet<int>, int>("range-set.int.not-empty", Filter.NotEmpty),
        Case<RangeSet<int>, int>("range-set.int.nothing", RangeSet<int>.Nothing),
        Case<RangeSet<decimal>, decimal>("range-set.decimal.half-open", RangeSet.AnyOf(ValueRange.From(0m).Until(0.5m), ValueRange.Above(99.95m))),
        Case<RangeSet<DateOnly>, DateOnly>("range-set.date.aging-bands", RangeSet.AnyOf(ValueRange.AtMost(new DateOnly(2026, 9, 9)), ValueRange.Between(new DateOnly(2026, 10, 9), new DateOnly(2026, 11, 8)))),
        Case<RangeSet<Money>, Money>("range-set.money.brl-outside", !ValueRange.Between(new Money(10), new Money(20))),
        Case<RangeSet<Money>, Money>("range-set.money.field-bands", RangeSet.AnyOf(ValueRange.AtMost(new Money(10)).InFieldPartition(), ValueRange.Between(new Money(50), new Money(60)).InFieldPartition())),

        PeriodCase("period.unrestricted", default),
        PeriodCase("period.today", Period.Today),
        PeriodCase("period.this-month", Period.ThisMonth),
        PeriodCase("period.last-30-days", Period.Last(30, PeriodUnit.Day)),
        PeriodCase("period.previous-3-months", Period.Previous(3, PeriodUnit.Month)),
        PeriodCase("period.month-to-date-last-month", Period.MonthToDate.Shift(-1)),
        PeriodCase("period.this-week-last-year", Period.ThisWeek.ShiftYears(-1)),
        PeriodCase("period.last-5-business-days-or-empty", Period.Last(5, PeriodUnit.BusinessDay).OrEmpty()),
        PeriodCase("period.this-fiscal-year", Period.This(PeriodUnit.FiscalYear)),

        AgingCase("aging.unrestricted", default),
        AgingCase("aging.standard", Aging.Standard),
        AgingCase("aging.standard-31-to-90", Aging.Standard.Select(2, 3)),
        AgingCase("aging.older-than-90", Aging.OlderThan(90)),
        AgingCase("aging.older-than-90-or-empty", Aging.OlderThan(90).OrEmpty()),
        AgingCase("aging.future-1-to-7", Aging.Bands(AgingDirection.Future, 0, 7, 30).Select(1)),

        Case<TimeWindow, TimeOnly>("time-window.unrestricted", default),
        Case<TimeWindow, TimeOnly>("time-window.night", TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0))),
        Case<TimeWindow, TimeOnly>("time-window.office-hours-or-empty", TimeWindow.Between(new TimeOnly(8, 0), new TimeOnly(18, 0)).OrEmpty()),
        Case<TimeWindow, TimeOnly>("time-window.to-midnight", TimeWindow.Between(new TimeOnly(22, 0), TimeOnly.MinValue)),
        Case<TimeWindow, TimeOnly>("time-window.seconds-and-ticks", TimeWindow.Between(new TimeOnly(8, 0, 30), new TimeOnly(new TimeOnly(17, 59, 59).Ticks + 5_000_000))),
        Case<TimeWindow, TimeOnly>("time-window.not-empty", Filter.NotEmpty),
        Case<TimeWindow, TimeOnly>("time-window.nothing", TimeWindow.Nothing),

        DateCase("date-filter.unrestricted", default),
        DateCase("date-filter.this-month", Period.ThisMonth),
        DateCase("date-filter.january-2026", ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31))),
        DateCase("date-filter.older-than-90", Aging.OlderThan(90)),
        DateCase("date-filter.empty", (ValueRange<DateOnly>)Filter.Empty),
        InstantCase("instant-filter.unrestricted", default),
        InstantCase("instant-filter.night", TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0))),
        InstantCase("instant-filter.weekend", WeekdaySet.Weekend),
        InstantCase("instant-filter.today", Period.Today),
        InstantCase("instant-filter.since", ValueRange.AtLeast(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.FromHours(-3)))),
    ];

    [Fact]
    public void Text_and_hash_equal_the_golden_file()
    {
        var actual = new StringBuilder()
            .Append("# Compact text and StableHash64 of the filter value types (filters FL-P1, hash format ").Append(Version).Append(").\n")
            .Append("# Stored format: a difference is a bug or a new hash format version, never a re-pin (07 §2).\n")
            .Append("# case<TAB>text as a JSON string<TAB>hash\n");
        foreach (var c in Cases)
            actual.Append(c.Name).Append('\t').Append(JsonSerializer.Serialize(c.Text, Quoted)).Append('\t').Append(c.Hash.ToString("x16")).Append('\n');
        Compare("txt", actual.ToString());
    }

    [Fact]
    public void Json_equals_the_golden_file()
    {
        var actual = new StringBuilder().Append("{\n");
        for (var i = 0; i < Cases.Length; i++)
            actual.Append("  ").Append(JsonSerializer.Serialize(Cases[i].Name)).Append(": ").Append(Cases[i].Json)
                .Append(i < Cases.Length - 1 ? ",\n" : "\n");
        actual.Append("}\n");
        Compare("json", actual.ToString());
        using var parsed = JsonDocument.Parse(actual.ToString());
        Assert.Equal(Cases.Length, parsed.RootElement.EnumerateObject().Count());
    }

    [Fact]
    public void Every_golden_case_reads_back_from_its_text_utf8_and_json()
    {
        foreach (var c in Cases) c.ReadsBack();
    }

    // The hash stream starts with the format version: the files are named after it.
    [Fact]
    public void The_hash_format_version_is_the_golden_files_version()
    {
        var capture = new ArrayBufferWriter<byte>();
        var hash = StableHash64.Create(0, capture);
        ValueRange.Exactly(1).AppendTo(ref hash);
        Assert.Equal($"v{capture.WrittenSpan[0]}", Version);
    }

    [Fact]
    public void Case_names_are_unique()
        => Assert.Equal(Cases.Length, Cases.Select(c => c.Name).Distinct(StringComparer.Ordinal).Count());

    private static void Compare(string extension, string actual, [CallerFilePath] string source = "")
    {
        var path = Path.Combine(Path.GetDirectoryName(source)!, "Golden", $"filters-{Version}.{extension}");
        if (Environment.GetEnvironmentVariable("YFEX_UPDATE_GOLDEN") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, actual, new UTF8Encoding(false));
            return;
        }
        Assert.True(File.Exists(path), $"The golden file {path} is missing.");
        var expected = File.ReadAllText(path).ReplaceLineEndings("\n").Split('\n');
        var lines = actual.Split('\n');
        for (var i = 0; i < Math.Max(expected.Length, lines.Length); i++)
        {
            var want = i < expected.Length ? expected[i] : "(no line)";
            var got = i < lines.Length ? lines[i] : "(no line)";
            Assert.True(want == got, $"{Path.GetFileName(path)} line {i + 1} differs:\n  golden: {want}\n  now:    {got}");
        }
    }

    private sealed record GoldenCase(string Name, string Text, string Json, ulong Hash, Action ReadsBack);

    private static GoldenCase Case<TFilter, TValue>(string name, TFilter filter) where TFilter : struct, IFilter<TFilter, TValue>
    {
        var text = filter.ToString(null, CultureInfo.InvariantCulture);
        var json = JsonSerializer.Serialize(filter);
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return new GoldenCase(name, text, json, hash.Finish(), () =>
        {
            Assert.True(TFilter.TryParse(text, CultureInfo.InvariantCulture, out var parsed, out var problem), $"{name}: {text} ({problem})");
            Assert.Equal(filter, parsed);
            var utf8 = new byte[1024];
            Assert.True(filter.TryFormat(utf8, out var written, default, CultureInfo.InvariantCulture), name);
            Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
            Assert.Equal(filter, TFilter.Parse(utf8.AsSpan(0, written), CultureInfo.InvariantCulture));
            Assert.Equal(filter, JsonSerializer.Deserialize<TFilter>(json));
        });
    }

    // A contextual filter: the rule's text, JSON and hash, never resolved values (⚑FL99).
    private static GoldenCase PeriodCase(string name, Period period)
    {
        var text = period.ToString(null, CultureInfo.InvariantCulture);
        var json = JsonSerializer.Serialize(period);
        var hash = StableHash64.Create();
        period.AppendTo(ref hash);
        return new GoldenCase(name, text, json, hash.Finish(), () =>
        {
            Assert.True(Period.TryParse(text, CultureInfo.InvariantCulture, out var parsed, out var problem), $"{name}: {text} ({problem})");
            Assert.Equal(period, parsed);
            var utf8 = new byte[1024];
            Assert.True(period.TryFormat(utf8, out var written, default, CultureInfo.InvariantCulture), name);
            Assert.Equal(period, Period.Parse(utf8.AsSpan(0, written), CultureInfo.InvariantCulture));
            Assert.Equal(period, JsonSerializer.Deserialize<Period>(json));
        });
    }

    // A union's text and JSON are its case's; its hash the canonical case's (⚑FL124, ⚑FL125).
    private static GoldenCase DateCase(string name, DateFilter filter)
    {
        var text = filter.ToString(null, CultureInfo.InvariantCulture);
        var json = JsonSerializer.Serialize(filter);
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return new GoldenCase(name, text, json, hash.Finish(), () =>
        {
            Assert.True(DateFilter.TryParse(text, CultureInfo.InvariantCulture, out var parsed, out var problem), $"{name}: {text} ({problem})");
            Assert.Equal(filter, parsed);
            var utf8 = new byte[1024];
            Assert.True(filter.TryFormat(utf8, out var written, default, CultureInfo.InvariantCulture), name);
            Assert.Equal(filter, DateFilter.Parse(utf8.AsSpan(0, written), CultureInfo.InvariantCulture));
            Assert.Equal(filter, JsonSerializer.Deserialize<DateFilter>(json));
        });
    }

    private static GoldenCase InstantCase(string name, InstantFilter filter)
    {
        var text = filter.ToString(null, CultureInfo.InvariantCulture);
        var json = JsonSerializer.Serialize(filter);
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return new GoldenCase(name, text, json, hash.Finish(), () =>
        {
            Assert.True(InstantFilter.TryParse(text, CultureInfo.InvariantCulture, out var parsed, out var problem), $"{name}: {text} ({problem})");
            Assert.Equal(filter, parsed);
            var utf8 = new byte[1024];
            Assert.True(filter.TryFormat(utf8, out var written, default, CultureInfo.InvariantCulture), name);
            Assert.Equal(filter, InstantFilter.Parse(utf8.AsSpan(0, written), CultureInfo.InvariantCulture));
            Assert.Equal(filter, JsonSerializer.Deserialize<InstantFilter>(json));
        });
    }

    private static GoldenCase AgingCase(string name, Aging aging)
    {
        var text = aging.ToString(null, CultureInfo.InvariantCulture);
        var json = JsonSerializer.Serialize(aging);
        var hash = StableHash64.Create();
        aging.AppendTo(ref hash);
        return new GoldenCase(name, text, json, hash.Finish(), () =>
        {
            Assert.True(Aging.TryParse(text, CultureInfo.InvariantCulture, out var parsed, out var problem), $"{name}: {text} ({problem})");
            Assert.Equal(aging, parsed);
            var utf8 = new byte[1024];
            Assert.True(aging.TryFormat(utf8, out var written, default, CultureInfo.InvariantCulture), name);
            Assert.Equal(aging, Aging.Parse(utf8.AsSpan(0, written), CultureInfo.InvariantCulture));
            Assert.Equal(aging, JsonSerializer.Deserialize<Aging>(json));
        });
    }

    private static GoldenCase Presence(string name, EmptyMatch filter)
    {
        var text = filter.ToString(null, CultureInfo.InvariantCulture);
        var json = JsonSerializer.Serialize(filter);
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return new GoldenCase(name, text, json, hash.Finish(), () =>
        {
            Assert.Equal(filter, EmptyMatch.Parse(text, CultureInfo.InvariantCulture));
            Assert.Equal(filter, JsonSerializer.Deserialize<EmptyMatch>(json));
        });
    }
}
