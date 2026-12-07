using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using YFex.Filters;
using YFex.Helpers;

namespace YFex.Tests.Filters;

/// <summary>Ranges over ordered values (filters ⚑FL13, ⚑FL77–FL81, 02 §1, 05 §2).</summary>
public class ValueRangeTests
{
    private static readonly Money Usd100 = new(100m, Currency.USD);

    // Every end shape over int, plus the empties variants: the sample set of the algebra laws.
    private static readonly ValueRange<int>[] Samples =
    [
        default, ValueRange<int>.Nothing, Filter.Empty, Filter.NotEmpty,
        ValueRange.Exactly(5), ValueRange.AtLeast(3), ValueRange.Above(3), ValueRange.AtMost(7), ValueRange.Below(7),
        ValueRange.Between(3, 7), ValueRange.From(3).Until(7), ValueRange.Above(3).AtMost(7), ValueRange.Above(3).Below(7),
        ValueRange.Between(5, 9), ValueRange.AtLeast(8), ValueRange.Exactly(5).OrEmpty(), ValueRange.AtLeast(3).OrEmpty(),
        ValueRange.Between(0, 2),
    ];

    [Fact]
    public void Default_is_no_filter()
    {
        ValueRange<int> none = default;
        Assert.True(none.IsUnrestricted);
        Assert.True(none.AcceptsEmpty);
        Assert.False(none.AllowsNothing);
        Assert.Equal(ValueRange<int>.Unrestricted, none);
        Assert.True(((IValueObject)none).IsEmpty);
        Assert.True(none.Matches(int.MinValue));
        Assert.Equal("", none.ToString());
    }

    public static TheoryData<string, ValueRange<decimal>, decimal[], decimal[]> EndShapes => new()
    {
        { "exactly", ValueRange.Exactly(5m), [5m], [4.99m, 5.01m] },
        { "at least", ValueRange.AtLeast(5m), [5m, 1000m], [4.99m] },
        { "above", ValueRange.Above(5m), [5.01m], [5m, 4m] },
        { "at most", ValueRange.AtMost(5m), [5m, -1000m], [5.01m] },
        { "below", ValueRange.Below(5m), [4.99m], [5m, 6m] },
        { "between", ValueRange.Between(3m, 5m), [3m, 4m, 5m], [2.99m, 5.01m] },
        { "from until", ValueRange.From(3m).Until(5m), [3m, 4.99m], [2.99m, 5m] },
        { "from to", ValueRange.From(3m).To(5m), [3m, 5m], [2.99m, 5.01m] },
        { "above at most", ValueRange.Above(3m).AtMost(5m), [3.01m, 5m], [3m, 5.01m] },
        { "above below", ValueRange.Above(3m).Below(5m), [3.01m, 4.99m], [3m, 5m] },
    };

    [Theory]
    [MemberData(nameof(EndShapes))]
    public void Every_end_shape_holds_at_its_ends(string shape, ValueRange<decimal> range, decimal[] pass, decimal[] fail)
    {
        foreach (var value in pass) Assert.True(range.Matches(value), $"{shape}: {value} should pass {range}");
        foreach (var value in fail) Assert.False(range.Matches(value), $"{shape}: {value} should not pass {range}");
        Assert.False(range.AcceptsEmpty);
        Assert.True(range.OrEmpty().AcceptsEmpty);
        Assert.Equal(range, range.OrEmpty().WithoutEmpty());
    }

    [Fact]
    public void Ends_are_readable()
    {
        var range = ValueRange.Above(3).AtMost(7);
        Assert.True(range.HasLow && range.HasHigh);
        Assert.Equal(3, range.Low);
        Assert.False(range.LowIncluded);
        Assert.Equal(7, range.High);
        Assert.True(range.HighIncluded);
        Assert.Throws<InvalidOperationException>(() => ValueRange.AtLeast(3).High);
        Assert.True(ValueRange.Between(4, 4).IsExactly(out var only) && only == 4);
        Assert.True(ValueRange.Above(3).AtMost(4).IsExactly(out only) && only == 4);   // canonical: [4..4]
        Assert.False(ValueRange.Between(4, 5).IsExactly(out _));
    }

    [Fact]
    public void Empties_follow_the_shared_model()
    {
        ValueRange<int> empty = Filter.Empty, notEmpty = Filter.NotEmpty;
        Assert.True(empty.AcceptsEmpty);
        Assert.False(empty.Matches(1));
        Assert.False(notEmpty.AcceptsEmpty);
        Assert.True(notEmpty.Matches(1));
        Assert.True(ValueRange<int>.Nothing.AllowsNothing);
        Assert.False(ValueRange<int>.Nothing.Matches(0));
        Assert.Equal(ValueRange<int>.Nothing, (ValueRange<int>)EmptyMatch.Nothing);
        Assert.Equal(default, (ValueRange<int>)EmptyMatch.Any);
    }

    [Fact]
    public void Developer_errors_throw()
    {
        Assert.Throws<ArgumentException>(() => ValueRange.Between(10, 5));
        Assert.Throws<ArgumentException>(() => ValueRange.From(5m).Until(5m));
        Assert.Throws<ArgumentException>(() => ValueRange.Above(int.MaxValue));
        Assert.Throws<ArgumentException>(() => ValueRange.Above(5).Below(6));                   // (5..6) over integers
        Assert.Throws<ArgumentException>(() => ValueRange.AtMost(5).AtMost(7));                 // already has a high end
        Assert.Throws<ArgumentException>(() => ValueRange.AtLeast(8).AtMost(7));
        Assert.Throws<ArgumentException>(() => ValueRange.Between(new Money(1), Usd100));        // two currencies
    }

    [Fact]
    public void TryCreate_reports_problems()
    {
        Assert.True(ValueRange.TryCreate(RangeEnd.Excluded(3), RangeEnd.Included(7), out var range, out var problem));
        Assert.Equal(FilterProblem.None, problem);
        Assert.Equal(ValueRange.Above(3).AtMost(7), range);
        Assert.True(ValueRange.TryCreate(RangeEnd.Included(3), RangeEnd<int>.Open, out range, out _));
        Assert.Equal(ValueRange.AtLeast(3), range);

        Check(RangeEnd.Included(7), RangeEnd.Included(3), FilterProblem.InvertedRange);
        Check(RangeEnd.Excluded(5), RangeEnd.Excluded(5), FilterProblem.EmptyRange);
        Check(RangeEnd.Excluded(5), RangeEnd.Excluded(6), FilterProblem.EmptyRange);
        Check(RangeEnd<int>.Open, RangeEnd<int>.Open, FilterProblem.Malformed);
        Assert.False(ValueRange.TryCreate(RangeEnd.Included(new Money(1)), RangeEnd.Included(Usd100), out _, out problem));
        Assert.Equal(FilterProblem.IncomparableEnds, problem);

        static void Check(RangeEnd<int> low, RangeEnd<int> high, FilterProblem expected)
        {
            Assert.False(ValueRange.TryCreate(low, high, out var range, out var problem));
            Assert.Equal(expected, problem);
            Assert.True(range.IsUnrestricted);
        }
    }

    [Fact]
    public void Algebra_laws_hold_for_every_pair()
    {
        foreach (var a in Samples)
        {
            Assert.Equal(a, a & a);
            Assert.Equal(a, a & ValueRange<int>.Unrestricted);
            Assert.True((a & ValueRange<int>.Nothing).AllowsNothing);
            Assert.True(a.Covers(a));
            foreach (var b in Samples)
            {
                var both = a & b;
                Assert.Equal(both, b & a);
                Assert.Equal(a.Covers(b), both == b);
                Assert.True(ValueRange<int>.TryIntersect(a, b, out var tried) && tried == both);
                Assert.Equal(a.AcceptsEmpty && b.AcceptsEmpty, both.AcceptsEmpty);
                for (var v = -2; v <= 12; v++)
                    Assert.Equal(a.Matches(v) && b.Matches(v), both.Matches(v));
                foreach (var c in Samples) Assert.Equal((a & b) & c, a & (b & c));
            }
        }
    }

    [Fact]
    public void Covers_means_every_accepted_value_is_accepted()
    {
        foreach (var a in Samples)
        foreach (var b in Samples)
        {
            if (!a.Covers(b)) continue;
            if (b.AcceptsEmpty) Assert.True(a.AcceptsEmpty);
            for (var v = -2; v <= 12; v++)
                if (b.Matches(v)) Assert.True(a.Matches(v), $"{a} covers {b} but rejects {v}");
        }
    }

    [Fact]
    public void Canonical_form_normalizes_discrete_ends()
    {
        Assert.Equal(ValueRange.AtLeast(6), ValueRange.Above(5));
        Assert.Equal(ValueRange.AtMost(4), ValueRange.Below(5));
        Assert.Equal(ValueRange.Between(4, 6), ValueRange.Above(3).Below(7));
        Assert.Equal(ValueRange.AtLeast(new DateOnly(2026, 1, 2)), ValueRange.Above(new DateOnly(2026, 1, 1)));
        Assert.Equal(ValueRange.AtLeast(6).GetHashCode(), ValueRange.Above(5).GetHashCode());
        Assert.NotEqual(ValueRange.AtLeast(5.0001m), ValueRange.Above(5m));                      // continuous: no neighbour
        Assert.Equal(ValueRange.AtLeast(1.0m), ValueRange.AtLeast(1.00m));
        Assert.True((ValueRange.Above(int.MaxValue - 1) & ValueRange.Below(int.MaxValue)).AllowsNothing);
    }

    [Fact]
    public void Money_never_matches_another_currency()
    {
        var brl = ValueRange.AtLeast(new Money(50));
        Assert.True(brl.Matches(new Money(100)));
        Assert.False(brl.Matches(Usd100));                                                       // no throw, no conversion
        Assert.False(ValueRange.Between(new Money(50), new Money(150)).Matches(Usd100));
        Assert.False(ValueRange.AtMost(new Money(500)).Matches(new Money(1, Currency.EUR)));

        var usd = ValueRange.AtLeast(new Money(50, Currency.USD));
        Assert.True((brl & usd).AllowsNothing);
        Assert.False(brl.Covers(usd));
        Assert.False(usd.Covers(brl));
        Assert.True(brl.Covers(ValueRange.AtLeast(new Money(60))));
    }

    [Fact]
    public void A_range_in_the_field_currency_matches_any_currency_by_amount()
    {
        var any = ValueRange.AtLeast(new Money(20, Currency.USD)).InFieldPartition();
        Assert.True(any.IsInFieldPartition);
        Assert.True(any.Matches(new Money(25)));
        Assert.True(any.Matches(new Money(25, Currency.USD)));
        Assert.True(any.Matches(new Money(20, Currency.EUR)));
        Assert.False(any.Matches(new Money(19.99m, Currency.USD)));
        Assert.Equal(ValueRange.AtLeast(new Money(20)).InFieldPartition(), any);                  // one spelling (⚑FL81)

        // A BRL guard narrows it to BRL: "≥ 20" meets "≤ R$ 500" as [R$ 20, R$ 500].
        var guarded = any & ValueRange.AtMost(new Money(500));
        Assert.False(guarded.IsInFieldPartition);
        Assert.Equal(ValueRange.Between(new Money(20), new Money(500)), guarded);
        Assert.Equal(guarded, ValueRange.AtMost(new Money(500)) & any);
        Assert.False(guarded.Matches(new Money(30, Currency.USD)));

        Assert.True(any.Covers(ValueRange.AtLeast(new Money(30, Currency.USD))));
        Assert.False(ValueRange.AtLeast(new Money(10)).Covers(any));
        Assert.True((any & ValueRange.AtMost(new Money(10)).InFieldPartition()).AllowsNothing);
        Assert.Equal(ValueRange.AtLeast(20), ValueRange.AtLeast(20).InFieldPartition());              // no partitions: no effect
        Assert.False(ValueRange.AtLeast(20).InFieldPartition().IsInFieldPartition);
    }

    [Fact]
    public void Field_partition_ends_stay_unrounded()
    {
        // ≤ 100.50 must not become ≤ 101 when it meets a currency without minor units.
        var any = ValueRange.AtMost(new Money(100.50m)).InFieldPartition();
        var jpy = Currency.Parse("JPY");
        var yen = any & ValueRange.AtLeast(new Money(0, jpy));
        Assert.False(yen.IsInFieldPartition);
        Assert.True(yen.Matches(new Money(100, jpy)));
        Assert.False(yen.Matches(new Money(101, jpy)));
        Assert.False(yen.Matches(new Money(100)));
    }

    [Fact]
    public void Limits_convert_both_ways()
    {
        var guard = new Limits<Percentual>(Percentual.Zero, Percentual.FromPercentage(20));
        ValueRange<Percentual> range = guard;
        Assert.Equal(ValueRange.Between(Percentual.Zero, Percentual.FromPercentage(20)), range);
        Assert.Equal(guard, (Limits<Percentual>)range);

        // A rule's guard narrows a user's range through the implicit conversion: no extension operator needed.
        var user = ValueRange.AtLeast(Percentual.FromPercentage(10));
        Assert.Equal(ValueRange.Between(Percentual.FromPercentage(10), Percentual.FromPercentage(20)), user & guard);
        Assert.Equal(user & guard, guard & user);

        Assert.True(ValueRange.Above(3).Below(7).TryGetLimits(out var ints) && ints == new Limits<int>(4, 6));
        Assert.False(ValueRange.AtLeast(3).TryGetLimits(out _));
        Assert.False(ValueRange.From(1m).Until(2m).TryGetLimits(out _));
        Assert.False(ValueRange.Between(1, 2).OrEmpty().TryGetLimits(out _));
        Assert.Throws<InvalidOperationException>(() => (Limits<int>)ValueRange.AtLeast(3));
        Assert.Throws<ArgumentException>(() => (ValueRange<int>)new Limits<int>(5, 1));
    }

    [Fact]
    public void A_validity_period_is_a_half_open_range()
    {
        var from = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var until = from.AddDays(7);
        ValueRange<DateTimeOffset> window = new ValidityPeriod(from, until);
        Assert.Equal(ValueRange.From(from).Until(until), window);
        Assert.True(window.Matches(from));
        Assert.False(window.Matches(until));
        ValueRange<DateTimeOffset> open = ValidityPeriod.Starting(from);
        Assert.Equal(ValueRange.AtLeast(from), open);
        Assert.True(open.Matches(DateTimeOffset.MaxValue));
    }

    [Fact]
    public void A_value_converts_to_exactly_that_value()
    {
        ValueRange<DateOnly> day = new DateOnly(2026, 12, 7);
        Assert.Equal(ValueRange.Exactly(new DateOnly(2026, 12, 7)), day);
        ValueRange<Money> total = new Money(10);
        Assert.True(total.Matches(new Money(10)));
    }

    public static TheoryData<ValueRange<int>, string> IntTexts => new()
    {
        { default, "" },
        { ValueRange.Exactly(5), "5" },
        { ValueRange.AtLeast(5), "5.." },
        { ValueRange.AtMost(5), "..5" },
        { ValueRange.Above(5), ">5" },
        { ValueRange.Below(-5), "<-5" },
        { ValueRange.Between(-3, 5), "-3..5" },
        { ValueRange.From(3).Until(7), "[3..7)" },
        { ValueRange.Above(3).AtMost(7), "(3..7]" },
        { ValueRange.Above(3).Below(9), "(3..9)" },
        { ValueRange.AtLeast(5).OrEmpty(), "5..|empty" },
        { Filter.Empty, "empty" },
        { Filter.NotEmpty, "!empty" },
        { ValueRange<int>.Nothing, "nothing" },
    };

    [Theory]
    [MemberData(nameof(IntTexts))]
    public void Text_round_trips(ValueRange<int> range, string text)
    {
        Assert.Equal(text, range.ToString());
        Assert.Equal(range, ValueRange<int>.Parse(text, null));

        Span<byte> utf8 = stackalloc byte[64];
        Assert.True(range.TryFormat(utf8, out var written, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(utf8[..written]));
        Assert.Equal(range, ValueRange<int>.Parse(utf8[..written], null));
    }

    [Theory]
    [InlineData(">=5", "5..")]
    [InlineData("<=5", "..5")]
    [InlineData("=5", "5")]
    [InlineData(" 1 .. 5 ", "1..5")]
    [InlineData("[1..5]", "1..5")]
    [InlineData("5|EMPTY", "5|empty")]
    [InlineData("EMPTY", "empty")]
    public void Text_accepts_other_spellings(string text, string canonical)
        => Assert.Equal(ValueRange<int>.Parse(canonical, null), ValueRange<int>.Parse(text, null));

    [Theory]
    [InlineData("5..3", FilterProblem.InvertedRange)]
    [InlineData("(5..5)", FilterProblem.EmptyRange)]
    [InlineData("(5..6)", FilterProblem.EmptyRange)]
    [InlineData("abc", FilterProblem.Malformed)]
    [InlineData("..", FilterProblem.Malformed)]
    [InlineData(">", FilterProblem.Malformed)]
    [InlineData("|empty", FilterProblem.Malformed)]
    [InlineData("1..2..3", FilterProblem.Malformed)]
    public void Text_problems_are_reported(string text, FilterProblem expected)
    {
        Assert.False(ValueRange<int>.TryParse(text, null, out _, out var problem));
        Assert.Equal(expected, problem);
        Assert.Throws<FormatException>(() => ValueRange<int>.Parse(text, null));
    }

    [Fact]
    public void Dates_and_instants_use_iso_8601()
    {
        var days = ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31));
        Assert.Equal("2026-01-01..2026-01-31", days.ToString());
        Assert.Equal(days, ValueRange<DateOnly>.Parse(days.ToString(), CultureInfo.GetCultureInfo("pt-BR")));

        var start = new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.FromHours(-3));
        var shift = ValueRange.From(start).Until(start.AddHours(8));
        Assert.Equal("[2026-03-01T08:00:00.0000000-03:00..2026-03-01T16:00:00.0000000-03:00)", shift.ToString());
        Assert.Equal(shift, ValueRange<DateTimeOffset>.Parse(shift.ToString(), null));
        Assert.Equal(shift, ValueRange<DateTimeOffset>.Parse("2026-03-01T08:00:00-03:00/2026-03-01T16:00:00-03:00", null));
        Assert.Equal(ValueRange.AtLeast(start), ValueRange<DateTimeOffset>.Parse("2026-03-01T08:00:00-03:00/..", null));

        var utc = new DateTime(2026, 3, 1, 11, 0, 0, DateTimeKind.Utc);
        var parsed = ValueRange<DateTime>.Parse(ValueRange.AtLeast(utc).ToString(), null);
        Assert.Equal(DateTimeKind.Utc, parsed.Low.Kind);
        Assert.Equal(utc, parsed.Low);

        var time = ValueRange.Between(new TimeOnly(8, 30, 15), new TimeOnly(18, 0));
        Assert.Equal(time, ValueRange<TimeOnly>.Parse(time.ToString(), null));
    }

    [Fact]
    public void Money_text_round_trips_with_escaped_ends()
    {
        var range = ValueRange.Between(new Money(-5.5m), new Money(1234.5m));
        var text = range.ToString();
        Assert.DoesNotContain("(", text);                                     // negative money's parentheses are escaped
        Assert.Equal(range, ValueRange<Money>.Parse(text, null));
        Assert.Equal(ValueRange.AtLeast(new Money(100)), ValueRange<Money>.Parse("100..", null));
    }

    public static TheoryData<ValueRange<decimal>, string> JsonShapes => new()
    {
        { default, "null" },
        { ValueRange.Exactly(100m), "100" },
        { ValueRange.AtLeast(100m), """{">=":100}""" },
        { ValueRange.AtLeast(100m).Below(500m), """{">=":100,"<":500}""" },
        { ValueRange.Above(100m).AtMost(500m), """{">":100,"<=":500}""" },
        { ValueRange.Between(100m, 500m), """{"between":[100,500]}""" },
        { ValueRange.AtLeast(100m).OrEmpty(), """{">=":100,"empty":true}""" },
        { ValueRange.Exactly(100m).OrEmpty(), """{"==":100,"empty":true}""" },
        { Filter.Empty, """{"empty":"only"}""" },
        { Filter.NotEmpty, """{"empty":false}""" },
        { ValueRange<decimal>.Nothing, """{"nothing":true}""" },
    };

    private static readonly JsonSerializerOptions Relaxed = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public sealed record SalesSearch(ValueRange<decimal> Total = default, ValueRange<Money> Amount = default);

    [Theory]
    [MemberData(nameof(JsonShapes))]
    public void Json_round_trips(ValueRange<decimal> range, string json)
    {
        Assert.Equal(json, JsonSerializer.Serialize(range, Relaxed));
        Assert.Equal(range, JsonSerializer.Deserialize<ValueRange<decimal>>(json));
        Assert.Equal(range, JsonSerializer.Deserialize<ValueRange<decimal>>(JsonSerializer.Serialize(range)));   // escaped keys read too
        var record = new SalesSearch(range);
        Assert.Equal(record, JsonSerializer.Deserialize<SalesSearch>(JsonSerializer.Serialize(record)));
    }

    [Fact]
    public void Json_ends_use_the_end_type_converter()
    {
        var usd = ValueRange.AtLeast(Usd100);
        var json = JsonSerializer.Serialize(usd, Relaxed);
        Assert.StartsWith("""{">=":{"amount":100""", json);
        Assert.EndsWith(""","currency":"USD"}}""", json);
        Assert.Equal(usd, JsonSerializer.Deserialize<ValueRange<Money>>(json));
        Assert.Equal(default, JsonSerializer.Deserialize<SalesSearch>("{}")!.Amount);
    }

    [Theory]
    [InlineData("""{"between":[5,1]}""")]
    [InlineData("""{">=":1,">":2}""")]
    [InlineData("""{"from":1}""")]
    [InlineData("""{}""")]
    [InlineData("""{"nothing":true,">=":1}""")]
    [InlineData("\"x\"")]
    public void Invalid_json_is_refused(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<ValueRange<decimal>>(json));

    [Fact]
    public void Terms_carry_raw_ends()
    {
        Assert.Equal(new FilterTerm.All(true), default(ValueRange<int>).ToTerm());
        Assert.Equal(new FilterTerm.All(false), ((ValueRange<int>)Filter.NotEmpty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(true), ((ValueRange<int>)Filter.Empty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(false), ValueRange<int>.Nothing.ToTerm());
        Assert.Equal(new FilterTerm.Range(RawValue.From(6), true, RawValue.None, false, false, false), ValueRange.Above(5).ToTerm());
        Assert.Equal(new FilterTerm.Range(RawValue.From(1m), true, RawValue.From(2m), false, false, true),
            ValueRange.From(1m).Until(2m).OrEmpty().ToTerm());

        var any = (FilterTerm.Range)ValueRange.AtLeast(Usd100).InFieldPartition().ToTerm();
        Assert.True(any.AnyPartition);
        Assert.Equal(RawValue.From(new Money(100)), any.Low);

        var instant = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        var term = (FilterTerm.Range)ValueRange.AtLeast(instant).ToTerm();
        Assert.Equal(RawValue.From(instant.UtcDateTime), term.Low);
        Assert.Equal(instant, RawValueConvert.To<DateTimeOffset>(term.Low));
    }

    [Fact]
    public void Values_without_a_raw_form_have_no_term_or_hash()
    {
        var usd = ValueRange.AtLeast(Usd100);
        var e = Assert.Throws<FilterTermUnavailableException>(() => usd.ToTerm());
        Assert.Equal(typeof(Money), e.ValueType);
        Assert.IsAssignableFrom<InvalidOperationException>(e);
        Assert.Throws<FilterTermUnavailableException>(() =>
        {
            var hash = StableHash64.Create();
            usd.AppendTo(ref hash);
        });
        Assert.Throws<FilterTermUnavailableException>(() => ValueRange.AtLeast(TimeSpan.FromHours(1)).ToTerm());
        Assert.True(usd.Matches(new Money(200, Currency.USD)));                                      // matching still works
    }

    [Fact]
    public void Hashes_are_canonical_and_stable()
    {
        Assert.Equal(Hash(ValueRange.AtLeast(6)), Hash(ValueRange.Above(5)));
        Assert.NotEqual(Hash(ValueRange.AtLeast(6)), Hash(ValueRange.AtLeast(6L)));
        Assert.NotEqual(Hash(ValueRange.AtLeast(6)), Hash(ValueRange.AtLeast(6).OrEmpty()));
        Assert.NotEqual(Hash(default(ValueRange<int>)), Hash(default(EmptyMatch)));

        // Golden values: a change here changes persisted cache keys and saved-view hashes (FilterHash.FormatVersion).
        Assert.Equal(GoldenUnrestricted, Hash(default(ValueRange<int>)));
        Assert.Equal(GoldenAtLeast6, Hash(ValueRange.Above(5)));
        Assert.Equal(GoldenMoneyBetween, Hash(ValueRange.Between(new Money(10), new Money(20))));
        Assert.Equal(GoldenFieldMoney, Hash(ValueRange.AtLeast(Usd100).InFieldPartition()));

        // The stream starts with the format version, the ValueRange tag and the flags byte.
        var capture = new ArrayBufferWriter<byte>();
        var hash = StableHash64.Create(0, capture);
        ValueRange.Above(5).AppendTo(ref hash);
        Assert.Equal(new byte[] { 1, 2, 1 | 16 }, capture.WrittenSpan[..3].ToArray());
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
    }

    private const ulong GoldenUnrestricted = 13717365310096970777;
    private const ulong GoldenAtLeast6 = 9311324857606278715;
    private const ulong GoldenMoneyBetween = 5991124234662810196;
    private const ulong GoldenFieldMoney = 15346855966831299254;

    private static ulong Hash(ValueRange<int> filter) => Hash<ValueRange<int>, int>(filter);

    private static ulong Hash(ValueRange<long> filter) => Hash<ValueRange<long>, long>(filter);

    private static ulong Hash(ValueRange<Money> filter) => Hash<ValueRange<Money>, Money>(filter);

    private static ulong Hash(EmptyMatch filter)
    {
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return hash.Finish();
    }

    private static ulong Hash<TFilter, TValue>(TFilter filter) where TFilter : struct, IFilter<TFilter, TValue>
    {
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var ints = ValueRange.Above(10).AtMost(500);
        var money = ValueRange.AtLeast(new Money(10)).Below(new Money(500));
        var any = money.InFieldPartition();
        var values = new[] { new Money(5), new Money(50), new Money(50, Currency.USD), new Money(700) };
        // Tier-0 code boxes the partition casts; the optimized code the JIT installs a little later does not (09 §3).
        long allocated = -1;
        var count = 0;
        for (var round = 0; round < 30 && allocated != 0; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            count += Scan(ints, money, any, values);
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (allocated != 0) Thread.Sleep(100);
        }
        Assert.Equal(0, allocated);
        Assert.True(count > 0);
    }

    private static int Scan(ValueRange<int> ints, ValueRange<Money> money, ValueRange<Money> any, Money[] values)
    {
        var hits = 0;
        for (var i = 0; i < 20_000; i++)
        {
            if (ints.Matches(i)) hits++;
            var value = values[i & 3];
            if (money.Matches(value)) hits++;
            if (any.Matches(value)) hits++;
        }
        return hits;
    }
}
