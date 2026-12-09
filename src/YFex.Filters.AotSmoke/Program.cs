using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using YFex;
using YFex.Extensions;
using YFex.Filters;
using YFex.Filters.AotSmoke;
using YFex.Helpers;
using YFex.Primitives.Collections;
using YFex.Time;

var failures = new List<string>();

void Check(bool condition, string what)
{
    if (!condition) failures.Add(what);
}

void Run(string what, Action body)
{
    try { body(); }
    catch (Exception e) { failures.Add($"{what}: {e.GetType().Name}: {e.Message}"); }
}

var usd100 = new Money(100m, Currency.USD);

Run("matching", () =>
{
    var total = ValueRange.AtLeast(new Money(100)).Below(new Money(500));
    Check(total.Matches(new Money(150)) && !total.Matches(new Money(500)) && !total.Matches(new Money(150, Currency.USD)), "Money range");
    Check(ValueRange.AtLeast(usd100).InFieldPartition().Matches(new Money(150, Currency.EUR)), "field-currency range");
    Check(ValueRange.From(new DateOnly(2026, 3, 1)).Until(new DateOnly(2026, 4, 1)).Matches(new DateOnly(2026, 3, 31)), "date range");
    Check(ValueSet.In(SmokeStatus.Open, SmokeStatus.Canceled).Matches(SmokeStatus.Canceled) && !ValueSet.In(SmokeStatus.Open).Matches(SmokeStatus.Draft), "enum set");
    Check(ValueSet.In("a", "b").Matches("b") && ValueSet.In(new Money(10), new Money(10, Currency.USD)).Matches(new Money(10, Currency.USD)), "string and Money sets");
    Check(TextMatch.Contains("silva").Matches("JOÃO SILVA") && TextMatch.EqualTo("İstanbul").Matches("istanbul"), "text folds");
    Check(Filter.Empty.Matches(hasValue: false) && !Filter.NotEmpty.Matches(hasValue: false), "empties");
    Check(!ValueRange.AtLeast(10).Matches((int?)null) && ValueRange.AtLeast(10).OrEmpty().Matches((int?)null) && ValueSet.In(3).Matches((int?)3), "Matches(T?)");
    Check((ValueSet.In(1, 2) & ValueSet.NotIn(1)) == ValueSet.In(2) && (ValueRange.Below(5) & ValueRange.Above(9)).AllowsNothing, "operators");
});

// The [EnumCode] read (filters ⚑FL82) runs reflection over the enum's fields: Native AOT must keep them.
Run("enum codes", () =>
{
    var set = ValueSet.In(SmokeStatus.Open, SmokeStatus.Canceled);
    Check(set.ToString() == "Open,C", "enum set text " + set);
    Check(ValueSet<SmokeStatus>.Parse("C,open", CultureInfo.InvariantCulture) == set, "enum set parse by code and name");
    Check(set.ToTerm() is FilterTerm.In { Values: [{ Kind: ValueKind.EnumCode }, { Kind: ValueKind.EnumCode }] }, "enum term raw values");
});

Run("text and UTF-8", () =>
{
    RoundTrip<ValueRange<int>, int>(ValueRange.Above(1).AtMost(9), "(1..9]");
    RoundTrip<ValueRange<decimal>, decimal>(ValueRange.Between(0.5m, 99.95m), "0.5..99.95");
    RoundTrip<ValueRange<Money>, Money>(ValueRange.AtLeast(usd100), "USD 100.00..");
    RoundTrip<ValueRange<Money>, Money>(ValueRange.Exactly(Money.Parse("BRL 5.899", CultureInfo.InvariantCulture)), "BRL 5.899");
    RoundTrip<ValueRange<DateTimeOffset>, DateTimeOffset>(
        ValueRange.From(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.FromHours(-3))).Until(new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.FromHours(-3))),
        "[2026-03-01T00:00:00.0000000-03:00..2026-04-01T00:00:00.0000000-03:00)");
    RoundTrip<ValueSet<string>, string>(ValueSet.In("x,y", "São Paulo"), "São Paulo,x%2Cy");
    RoundTrip<ValueSet<SmokeStatus>, SmokeStatus>(ValueSet.NotIn(SmokeStatus.Canceled).OrEmpty(), "!C|empty");
    RoundTrip<TextMatch, string>(!TextMatch.EndsWith("X", TextFold.Exact), "!*X:exact|empty");
    RoundTrip<TextMatch, string>(TextMatch.EqualTo("İstanbul 🙂"), "=İstanbul 🙂");
    Check(EmptyMatch.Parse("!empty", null) == EmptyMatch.NotEmpty, "EmptyMatch text");
});

// The same hashes as src/YFex.Tests/Filters/Golden/filters-v1.txt: Native AOT computes the stored bytes the JIT does.
Run("golden hashes", () =>
{
    Check(Hash<ValueRange<int>, int>(ValueRange.Above(1)) == 0x8cee22e462ad414d, "range.int.above");
    Check(Hash<ValueRange<Money>, Money>(ValueRange.AtLeast(usd100)) == 0x1772cc0b14e62c58, "range.money.usd-at-least");
    Check(Hash<ValueRange<Money>, Money>(ValueRange.AtLeast(usd100).InFieldPartition()) == 0xd4fafc30d2104ab6, "range.money.field-at-least");
    Check(Hash<ValueRange<DateTimeOffset>, DateTimeOffset>(ValueRange.From(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.FromHours(-3)))
        .Until(new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.FromHours(-3)))) == 0xb8aed15f2a16cac9, "range.instant.from-until");
    Check(Hash<ValueSet<SmokeStatus>, SmokeStatus>(ValueSet.In(SmokeStatus.Open, SmokeStatus.Canceled)) == 0x4d422688da55d467, "set.enum.in-with-code");
    Check(Hash<ValueSet<Money>, Money>(ValueSet.In(new Money(10), new Money(10, Currency.USD))) == 0x687d6d011fe88cd9, "set.money.currencies");
    Check(Hash<ValueSet<string>, string>(ValueSet.In("x,y", "p|q", "!z", " pad ", "50%", "empty", "São Paulo")) == 0xf288ae28e5122d83, "set.string.escapes");
    Check(Hash<TextMatch, string>(TextMatch.EqualTo("İstanbul 🙂")) == 0x791797139aaf26c4, "text.dotted-i-and-emoji");
    var hash = StableHash64.Create();
    EmptyMatch.NotEmpty.AppendTo(ref hash);
    Check(hash.Finish() == 0x8acc9a64905ceba3, "empty-match.not-empty");
});

var options = new JsonSerializerOptions { TypeInfoResolver = SmokeJson.Default };
var info = (JsonTypeInfo<SalesSearch>)options.GetTypeInfo(typeof(SalesSearch));

Run("JSON", () =>
{
    var search = new SalesSearch(
        Total: ValueRange.Between(new Money(10), new Money(20)),
        Price: ValueRange.AtLeast(usd100).InFieldPartition(),
        Exact: ValueRange.Exactly(Money.Parse("BRL 5.899", CultureInfo.InvariantCulture)),
        Day: ValueRange.From(new DateOnly(2026, 3, 1)).Until(new DateOnly(2026, 4, 1)),
        Count: ValueRange.Above(1).OrEmpty(),
        Store: [12, 15],
        Status: ValueSet.NotIn(SmokeStatus.Canceled),
        Tags: ValueSet.In("p|q"),
        Prices: ValueSet.In(new Money(10), new Money(10, Currency.USD)),
        Customer: TextMatch.Contains("silva"),
        Attachment: Filter.Empty);
    const string expected = """{"Total":{"between":[10,20]},"Price":{">=":100,"fieldPartition":true},"Exact":5.899,"Day":{">=":"2026-03-01","<":"2026-04-01"},"Count":{">":1,"empty":true},"Store":[12,15],"Status":{"notIn":["C"]},"Tags":["p|q"],"Prices":[10,{"amount":10,"currency":"USD"}],"Customer":"silva","Attachment":{"empty":"only"}}""";
    var json = JsonSerializer.Serialize(search, info);
    Check(json == expected, "JSON written: " + json);
    Check(JsonSerializer.Deserialize(json, info) == search, "JSON read back");
    var unrestricted = JsonSerializer.Deserialize("""{"Total":null,"Status":null,"Customer":null,"Attachment":null}""", info)!;
    Check(unrestricted.Total.IsUnrestricted && unrestricted.Status.IsUnrestricted && unrestricted.Customer.IsUnrestricted, "JSON null is no filter");
});

Run("refused JSON", () =>
{
    try
    {
        JsonSerializer.Deserialize("""{"Total":{"between":[9,1]}}""", info);
        Check(false, "an inverted range was read");
    }
    catch (FilterJsonException e)
    {
        Check(e.Problem == FilterProblem.InvertedRange && e.Path == "$.Total", $"problem {e.Problem} at {e.Path}");
    }
});

// ⚑FL95: a context that does not list an end type fails with System.Text.Json's own exception, naming the type.
Run("missing end type", () =>
{
    var missing = new JsonSerializerOptions { TypeInfoResolver = MissingJson.Default };
    try
    {
        JsonSerializer.Serialize(new OnlyDecimal(ValueRange.AtLeast(1m)), (JsonTypeInfo<OnlyDecimal>)missing.GetTypeInfo(typeof(OnlyDecimal)));
        Check(false, "a range of decimal was written without decimal's metadata");
    }
    catch (NotSupportedException e)
    {
        Check(e.Message.Contains("System.Decimal", StringComparison.Ordinal), "the exception names the end type: " + e.Message);
    }
});

Run("FilterSpec", () =>
{
    var spec = ValueRange.AtLeast(100m).ToFilterSpec("Total")!;
    Check(spec.Operator == FilterOperator.GreaterOrEqual && spec.Value == "100", "range spec");
    Check(ValueRange<decimal>.TryFromFilterSpec(spec, out var back, out _) && back == ValueRange.AtLeast(100m), "range from spec");
    var statusSpec = ValueSet.In(SmokeStatus.Open, SmokeStatus.Canceled).ToFilterSpec("Status")!;
    Check(ValueSet<SmokeStatus>.TryFromFilterSpec(statusSpec, out var status, out _) && status == ValueSet.In(SmokeStatus.Open, SmokeStatus.Canceled), "set spec");
    Check(TextMatch.TryFromFilterSpec(TextMatch.StartsWith("NF").ToFilterSpec("Doc")!, out var doc, out _) && doc == TextMatch.StartsWith("NF"), "text spec");
});

Run("Where", () =>
{
    Sale[] sales =
    [
        new(new Money(150), SmokeStatus.Open, "Ana Silva", 3),
        new(new Money(50), SmokeStatus.Canceled, null, null),
        new(new Money(300, Currency.USD), SmokeStatus.Draft, "Silvana", 1),
    ];
    var rows = sales.Where(ValueRange.AtLeast(new Money(100)), s => s.Total).Where(ValueSet.NotIn(SmokeStatus.Canceled), s => s.Status)
        .Where(TextMatch.Contains("silva"), s => s.Customer).Where(ValueRange.AtLeast(2).OrEmpty(), s => s.Items).ToArray();
    Check(rows.Length == 1 && rows[0] == sales[0], "rows filtered");
});

// ⚑FL92: an engine that computes in decimal hands a USD amount back as USD.
Run("raw unit", () =>
{
    var price = usd100.ToRaw();
    price.TryGet(out decimal amount);
    var total = RawValueConvert.FromDecimal(amount * 3, price.Type!, price.Unit);
    Check(RawValueConvert.TryGet(in total, out Money back) && back == new Money(300m, Currency.USD), "FromDecimal with the unit");
});

// FL-P2: time filters, the unions and their resolution in a zone. Zone rules come from ICU (InvariantGlobalization false).
var saoPaulo = new CalendarContext(TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"));
var now = new CalendarNow(saoPaulo, new DateTimeOffset(2026, 11, 18, 13, 0, 0, TimeSpan.Zero));   // Wed 18 Nov 2026, 10:00 there
var night = TimeWindow.Between(new TimeOnly(22, 0), new TimeOnly(6, 0));
var since = ValueRange.AtLeast(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.FromHours(-3)));
var twoBands = RangeSet.AnyOf(ValueRange.Between(100, 200), ValueRange.Between(0, 50));

Run("time filters", () =>
{
    var month = Period.ThisMonth.Resolve(now);
    Check(month.Days == ValueRange.Between(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)), "this month in São Paulo");
    Check(month.ValidUntil == new DateTimeOffset(2026, 11, 19, 0, 0, 0, TimeSpan.FromHours(-3)), "ValidUntil at the zone's midnight");
    var overdue = Aging.OlderThan(90).Resolve(now);
    Check(overdue.Days.Matches(new DateOnly(2026, 8, 19)) && !overdue.Days.Matches(new DateOnly(2026, 8, 20)), "aging over 90 days");
    Check(twoBands.Matches(150) && !twoBands.Matches(75), "range set");
    Check(night.Matches(new TimeOnly(23, 0)) && !night.Matches(new TimeOnly(12, 0)) && (!night).Matches(new TimeOnly(12, 0)), "time window");
    Check(WeekdaySet.Weekend.Matches(DayOfWeek.Sunday) && !WeekdaySet.Weekend.Matches(DayOfWeek.Monday), "weekdays");
    DateFilter january = ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31));
    Check(january.Shift(-1) == (DateFilter)ValueRange.Between(new DateOnly(2025, 12, 1), new DateOnly(2025, 12, 31)), "date filter shift");
    Check(((DateFilter)Period.ThisMonth).Resolve(now).Days == (RangeSet<DateOnly>)month.Days, "date filter resolve");
    var at = ((InstantFilter)night).Resolve(now);
    Check(at.Matches(new DateTimeOffset(2026, 11, 18, 1, 30, 0, TimeSpan.Zero)) && !at.Matches(new DateTimeOffset(2026, 11, 18, 15, 0, 0, TimeSpan.Zero)), "window read in the zone");
    Check(at.ToTerm() is FilterTerm.Local { ZoneId: "America/Sao_Paulo", Part: LocalPart.TimeOfDay }, "local term");
    Check(((InstantFilter)WeekdaySet.Weekend).Resolve(now).Matches(new DateTimeOffset(2026, 11, 21, 12, 0, 0, TimeSpan.Zero)), "weekend read in the zone");
    DateOnly[] days = [new DateOnly(2026, 11, 2), new DateOnly(2026, 10, 30)];
    Check(days.Where((DateFilter)Period.ThisMonth, d => d, now).Count() == 1, "Where with a calendar");
    Check(!ValueRange<DateTimeOffset>.TryParse("22:00..", CultureInfo.InvariantCulture, out _, out _), "strict ISO instants");
});

Run("time text and UTF-8", () =>
{
    TextOf(twoBands, "0..50,100..200");
    TextOf(Period.Last(30, PeriodUnit.Day).Shift(-1), "last-30-days@-30");
    TextOf(Aging.Standard.Select(2, 3), "aging:0,30,60,90:2,3");
    TextOf(night.OrEmpty(), "22:00..06:00|empty");
    TextOf(WeekdaySet.Weekend, "sat,sun");
    TextOf<DateFilter>(Aging.OlderThan(90), "age>90");
    TextOf<InstantFilter>(night, "22:00..06:00");
    TextOf<InstantFilter>(since, "2026-01-05T10:00:00.0000000-03:00..");
});

// The same hashes as src/YFex.Tests/Filters/Golden/filters-v1.txt.
Run("time golden hashes", () =>
{
    Check(Hash<RangeSet<int>, int>(twoBands) == 0x984018e905a1a911, "range-set.int.two-bands");
    Check(Hash<WeekdaySet, DayOfWeek>(WeekdaySet.Weekend) == 0x3ed5c8b019ab7ff9, "weekdays.weekend");
    Check(Hash<TimeWindow, TimeOnly>(night) == 0xe734008cf2062dc0, "time-window.night");
    Check(RuleHash<Period, CalendarNow, ResolvedPeriod>(Period.ThisMonth) == 0x9eb24e299aacb8a8, "period.this-month");
    Check(RuleHash<Aging, CalendarNow, ResolvedDays>(Aging.OlderThan(90)) == 0xf57c66f04d774251, "aging.older-than-90");
    Check(RuleHash<DateFilter, CalendarNow, ResolvedDays>(ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31))) == 0xf27e6272d4690005, "date-filter.january-2026");
    Check(RuleHash<DateFilter, CalendarNow, ResolvedDays>(default) == 0xd55df40c9d6cb887, "date-filter.unrestricted");
    Check(RuleHash<InstantFilter, CalendarNow, ResolvedInstants>(since) == 0x7bb6bb6ed18f07f4, "instant-filter.since");
});

// Unions read their JSON through core's GeneratedUnions, first in the chain (unions ⚑UN9); the context lists the cases.
var timeOptions = new JsonSerializerOptions { TypeInfoResolver = JsonTypeInfoResolver.Combine(YFex.GeneratedUnions.Default, TimeJson.Default) };
var timeInfo = (JsonTypeInfo<TimeSearch>)timeOptions.GetTypeInfo(typeof(TimeSearch));

Run("time JSON", () =>
{
    var search = new TimeSearch(Date: Period.ThisMonth, Due: Aging.OlderThan(90), At: night, Since: since, Bands: twoBands, Days: WeekdaySet.Weekend);
    const string expected = """{"Date":{"this":"month"},"Due":{"olderThan":{"days":90}},"At":{"timeOfDay":["22:00","06:00"]},"Since":{">=":"2026-01-05T10:00:00-03:00"},"Bands":{"anyOf":[{"between":[0,50]},{"between":[100,200]}]},"Days":{"weekdays":["sat","sun"]},"Unset":null}""";
    var json = JsonSerializer.Serialize(search, timeInfo);
    Check(json == expected, "time JSON written: " + json);
    Check(JsonSerializer.Deserialize(json, timeInfo) == search, "time JSON read back");
    var words = JsonSerializer.Deserialize("""{"Date":"today","At":{"weekdays":["sun"]},"Since":{"this":"week"}}""", timeInfo)!;
    Check(words.Date == (DateFilter)Period.Today && words.At == (InstantFilter)WeekdaySet.Of(DayOfWeek.Sunday) && words.Since == (InstantFilter)Period.ThisWeek,
        "union cases picked from the JSON shape");
});

Run("time FilterSpec", () =>
{
    var weekend = ((InstantFilter)WeekdaySet.Weekend).ToFilterSpec("At")!;
    Check(weekend.Operator == FilterOperator.Rule && InstantFilter.TryFromFilterSpec(weekend, out var back, out _) && back == (InstantFilter)WeekdaySet.Weekend, "union spec");
    Check(DateFilter.TryFromFilterSpec(new FilterSpec("Date", FilterOperator.GreaterOrEqual) { Value = "2026-01-01" }, out var from, out _)
        && from == (DateFilter)ValueRange.AtLeast(new DateOnly(2026, 1, 1)), "classic operator read by the range");
});

if (failures.Count > 0)
{
    foreach (var failure in failures) Console.Error.WriteLine("FAIL " + failure);
    return 1;
}
Console.WriteLine("ok");
return 0;

void RoundTrip<TFilter, TValue>(TFilter filter, string text) where TFilter : struct, IFilter<TFilter, TValue>
{
    var written = filter.ToString(null, CultureInfo.InvariantCulture);
    Check(written == text, $"text {typeof(TFilter).Name}: {written}");
    Check(TFilter.TryParse(written, CultureInfo.InvariantCulture, out var parsed, out var problem) && parsed.Equals(filter), $"parse {written} ({problem})");
    Span<byte> utf8 = stackalloc byte[512];
    Check(filter.TryFormat(utf8, out var length, default, CultureInfo.InvariantCulture) && Encoding.UTF8.GetString(utf8[..length]) == text, "UTF-8 " + text);
    Check(TFilter.Parse(utf8[..length], CultureInfo.InvariantCulture).Equals(filter), "UTF-8 parse " + text);
}

static ulong Hash<TFilter, TValue>(TFilter filter) where TFilter : struct, IFilter<TFilter, TValue>
{
    var hash = StableHash64.Create();
    filter.AppendTo(ref hash);
    return hash.Finish();
}

static ulong RuleHash<TFilter, TContext, TResolved>(TFilter filter) where TFilter : struct, IContextualFilter<TFilter, TContext, TResolved>
{
    var hash = StableHash64.Create();
    filter.AppendTo(ref hash);
    return hash.Finish();
}

void TextOf<T>(T filter, string text) where T : ISpanFormattable, ISpanParsable<T>, IUtf8SpanFormattable, IUtf8SpanParsable<T>, IEquatable<T>
{
    var written = filter.ToString(null, CultureInfo.InvariantCulture);
    Check(written == text, $"text {typeof(T).Name}: {written}");
    Check(T.TryParse(written, CultureInfo.InvariantCulture, out var parsed) && parsed.Equals(filter), $"parse {written}");
    Span<byte> utf8 = stackalloc byte[512];
    Check(filter.TryFormat(utf8, out var length, default, CultureInfo.InvariantCulture)
        && T.Parse(utf8[..length], CultureInfo.InvariantCulture).Equals(filter), "UTF-8 " + text);
}

namespace YFex.Filters.AotSmoke
{
    // The same members as the golden tests' GoldenStatus, so the hashes agree.
    public enum SmokeStatus { Open, [EnumCode("C")] Canceled, Draft }

    public sealed record Sale(Money Total, SmokeStatus Status, string? Customer, int? Items);

    public sealed record SalesSearch(
        ValueRange<Money> Total = default,
        ValueRange<Money> Price = default,
        ValueRange<Money> Exact = default,
        ValueRange<DateOnly> Day = default,
        ValueRange<int> Count = default,
        ValueSet<int> Store = default,
        ValueSet<SmokeStatus> Status = default,
        ValueSet<string> Tags = default,
        ValueSet<Money> Prices = default,
        TextMatch Customer = default,
        EmptyMatch Attachment = default);

    public sealed record OnlyDecimal(ValueRange<decimal> Value);

    // End and value types listed by hand (09 §1); enums need no line, their set values are codes (⚑FL97).
    [JsonSerializable(typeof(SalesSearch))]
    [JsonSerializable(typeof(Money))]
    [JsonSerializable(typeof(DateOnly))]
    [JsonSerializable(typeof(int))]
    [JsonSerializable(typeof(string))]
    internal sealed partial class SmokeJson : JsonSerializerContext;

    [JsonSerializable(typeof(OnlyDecimal))]
    internal sealed partial class MissingJson : JsonSerializerContext;

    public sealed record TimeSearch(
        DateFilter Date = default,
        DateFilter Due = default,
        InstantFilter At = default,
        InstantFilter Since = default,
        RangeSet<int> Bands = default,
        WeekdaySet Days = default,
        DateFilter Unset = default);

    // The unions' case types and their end types, listed by hand (unions ⚑UN9, filters 09 §1).
    [JsonSerializable(typeof(TimeSearch))]
    [JsonSerializable(typeof(NoFilter))]
    [JsonSerializable(typeof(ValueRange<DateOnly>))]
    [JsonSerializable(typeof(ValueRange<DateTimeOffset>))]
    [JsonSerializable(typeof(Period))]
    [JsonSerializable(typeof(Aging))]
    [JsonSerializable(typeof(TimeWindow))]
    [JsonSerializable(typeof(WeekdaySet))]
    [JsonSerializable(typeof(DateOnly))]
    [JsonSerializable(typeof(DateTimeOffset))]
    [JsonSerializable(typeof(int))]
    internal sealed partial class TimeJson : JsonSerializerContext;
}
