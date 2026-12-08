using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Filters;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Tests.Filters;

/// <summary>A quantity filtered by bands, exact picks or one range (filters 02 §5, 03 §6.1).</summary>
public readonly partial struct QuantityFilter : IFilterUnion<ValueRange<int>, RangeSet<int>, ValueSet<int>>;

/// <summary>
/// Sets of ranges (filters ⚑FL20, ⚑FL100, 02 §5): the algebra laws and matching checked by brute force over integer band
/// sets, whose meaning on -2..12 decides them (every end is in 0..9).
/// </summary>
public class RangeSetTests
{
    private static readonly int[] Domain = Enumerable.Range(-2, 15).ToArray();

    private static readonly Sample[] Samples = BuildSamples();

    // A set and what it should let through: one flag per value of Domain, then the empties bit.
    private sealed record Sample(RangeSet<int> Set, bool[] Expected)
    {
        public override string ToString() => Set.ToString();
    }

    private static Sample[] BuildSamples()
    {
        var samples = new List<Sample>
        {
            Of(default, _ => true, true),
            Of(RangeSet<int>.Nothing, _ => false, false),
            Of(Filter.Empty, _ => false, true),
            Of(Filter.NotEmpty, _ => true, false),
            Of(ValueRange.Between(2, 5), v => v is >= 2 and <= 5, false),
            Of(!ValueRange.Between(2, 5), v => v is < 2 or > 5, true),
            Of(RangeSet.AnyOf(ValueRange.AtMost(1), ValueRange.Above(7)), v => v <= 1 || v > 7, false),
            Of(RangeSet.AnyOf(ValueRange.Exactly(3), ValueRange.Exactly(4), ValueRange.Exactly(6)), v => v is 3 or 4 or 6, false),
        };
        var random = new Random(20261208);
        while (samples.Count < 48)
        {
            var count = random.Next(1, 4);
            var ranges = new ValueRange<int>[count];
            for (var i = 0; i < count; i++) ranges[i] = RandomRange(random);
            var set = RangeSet.AnyOf(ranges);
            if (random.Next(3) == 0) set = set.OrEmpty();
            var expected = Domain.Select(v => ranges.Any(r => r.Matches(v))).Append(set.AcceptsEmpty).ToArray();
            if (random.Next(4) == 0)
            {
                set = !set;
                expected = expected.Select(e => !e).ToArray();
            }
            samples.Add(new Sample(set, expected));
        }
        return samples.ToArray();

        static Sample Of(RangeSet<int> set, Func<int, bool> passes, bool acceptsEmpty)
            => new(set, Domain.Select(passes).Append(acceptsEmpty).ToArray());
    }

    private static ValueRange<int> RandomRange(Random random)
    {
        var a = random.Next(0, 10);
        var b = random.Next(a, 10);
        return random.Next(8) switch
        {
            0 => ValueRange.AtLeast(a),
            1 => ValueRange.Above(a),
            2 => ValueRange.AtMost(b),
            3 => ValueRange.Below(b),
            4 => ValueRange.Exactly(a),
            5 => a < b ? ValueRange.From(a).Until(b) : ValueRange.Between(a, b),
            6 => a < b ? ValueRange.Above(a).AtMost(b) : ValueRange.Exactly(b),
            _ => ValueRange.Between(a, b),
        };
    }

    private static bool[] Profile(RangeSet<int> set) => Domain.Select(v => set.Matches(v)).Append(set.AcceptsEmpty).ToArray();

    [Fact]
    public void Every_sample_matches_what_it_was_built_from()
    {
        foreach (var s in Samples) Assert.True(s.Expected.SequenceEqual(Profile(s.Set)), s.ToString());
    }

    [Fact]
    public void Equal_meaning_is_equal_value_and_hash()
    {
        foreach (var a in Samples)
            foreach (var b in Samples)
            {
                var same = a.Expected.SequenceEqual(b.Expected);
                Assert.Equal(same, a.Set == b.Set);
                Assert.Equal(same, Hash(a.Set) == Hash(b.Set));
                if (same) Assert.Equal(a.Set.GetHashCode(), b.Set.GetHashCode());
            }
    }

    [Fact]
    public void Operators_match_value_by_value_and_the_laws_hold()
    {
        foreach (var x in Samples)
        {
            var a = x.Set;
            Assert.Equal(a, a & a);
            Assert.Equal(a, a | a);
            Assert.True((a & !a).AllowsNothing, a.ToString());
            Assert.True((a | !a).IsUnrestricted, a.ToString());
            Assert.Equal(a, !!a);
            Assert.Equal(a, a.Canonical());
            Assert.Equal(FilterProblem.None, a.Check());
            Assert.True(Profile(!a).SequenceEqual(x.Expected.Select(e => !e)), a.ToString());
            foreach (var y in Samples)
            {
                var b = y.Set;
                var and = a & b;
                var or = a | b;
                Assert.True(Profile(and).SequenceEqual(x.Expected.Zip(y.Expected, (p, q) => p && q)), $"{a} & {b}");
                Assert.True(Profile(or).SequenceEqual(x.Expected.Zip(y.Expected, (p, q) => p || q)), $"{a} | {b}");
                Assert.Equal(and, b & a);
                Assert.Equal(or, b | a);
                Assert.Equal(!and, !a | !b);
                Assert.Equal(!or, !a & !b);
                Assert.True(RangeSet<int>.TryIntersect(a, b, out var both));
                Assert.Equal(and, both);
                Assert.Equal(a.Covers(b), and == b);
                Assert.Equal(a.Covers(b), y.Expected.Zip(x.Expected).All(p => !p.First || p.Second));
            }
        }
    }

    [Fact]
    public void Intersection_and_union_associate_and_distribute()
    {
        var some = Samples.Take(16).Select(s => s.Set).ToArray();
        foreach (var a in some)
            foreach (var b in some)
                foreach (var c in some)
                {
                    Assert.Equal((a & b) & c, a & (b & c));
                    Assert.Equal((a | b) | c, a | (b | c));
                    Assert.Equal(a & (b | c), (a & b) | (a & c));
                    Assert.Equal(a | (b & c), (a | b) & (a | c));
                }
    }

    [Fact]
    public void Default_is_no_filter_and_the_identity_of_intersection()
    {
        RangeSet<int> none = default;

        Assert.True(none.IsUnrestricted);
        Assert.Equal(RangeSet<int>.Unrestricted, none);
        Assert.Equal(1, none.Bands.Length);
        Assert.False(none.Bands[0].HasLow || none.Bands[0].HasHigh);
        Assert.Equal(0, RangeSet<int>.Nothing.Bands.Length);
        foreach (var s in Samples) Assert.Equal(s.Set, s.Set & none);
    }

    [Fact]
    public void Bands_are_sorted_merged_and_canonical()
    {
        var set = RangeSet.AnyOf(ValueRange.Between(100, 200), ValueRange.Between(0, 10), ValueRange.Between(5, 20), ValueRange.Above(20).AtMost(30));

        Assert.Equal("0..30,100..200", set.ToString());
        Assert.Equal(2, set.Bands.Length);
        Assert.Equal("0..9", RangeSet.AnyOf(ValueRange.Between(0, 5), ValueRange.Between(6, 9)).ToString());   // integer neighbours
        Assert.Equal("6..", ((RangeSet<int>)ValueRange.Above(5)).ToString());
        var every = RangeSet.AnyOf(ValueRange.AtMost(3), ValueRange.AtLeast(4));
        Assert.Equal((RangeSet<int>)Filter.NotEmpty, every);
        Assert.True(every.Bands is [{ HasLow: false, HasHigh: false }]);

        // Not discrete: touching ends merge when one is included, and stay apart when both are excluded.
        Assert.Equal("0..9", RangeSet.AnyOf(ValueRange.From(0.0).Until(5.0), ValueRange.Between(5.0, 9.0)).ToString());
        var apart = RangeSet.AnyOf(ValueRange.From(0.0).Until(5.0), ValueRange.Above(5.0).AtMost(9.0));
        Assert.Equal(2, apart.Bands.Length);
        Assert.False(apart.Matches(5.0));
        Assert.True(apart.Matches(4.999));
        var outside = !(RangeSet<double>)ValueRange.Between(0.0, 9.0);
        Assert.Equal("!0..9|empty", outside.ToString());
        Assert.False(outside.Matches(0.0));
        Assert.True(outside.Matches(-0.1));
        Assert.Equal("5", (!apart & Filter.NotEmpty & ValueRange.Between(0.0, 9.0)).ToString());
    }

    [Fact]
    public void Factories_conversions_and_collection_expressions()
    {
        RangeSet<decimal> listed = [ValueRange.Between(0m, 50m), ValueRange.Between(100m, 200m)];
        RangeSet<decimal> cleared = [];
        RangeSet<int> exactly = 5;
        RangeSet<int> empty = Filter.Empty;

        Assert.Equal("0..50,100..200", listed.ToString());
        Assert.True(cleared.IsUnrestricted);
        Assert.True(RangeSet.AnyOf<int>().AllowsNothing);
        Assert.Equal("5", exactly.ToString());
        Assert.Equal("empty", empty.ToString());
        Assert.True(((RangeSet<int>)ValueRange<int>.Nothing).AllowsNothing);
        Assert.Equal("1..2,5..|empty", (ValueRange.Between(1, 2) | ValueRange.AtLeast(5).OrEmpty()).ToString());
        Assert.Equal("!1..2|empty", (!ValueRange.Between(1, 2)).ToString());
        Assert.Equal("!1..2", (!ValueRange.Between(1, 2)).WithoutEmpty().ToString());
        Assert.Equal(ValueRange.Between(1, 9) | ValueRange.Exactly(20), RangeSet.AnyOf(ValueRange.Exactly(20), ValueRange.Between(1, 9)));
        var count = 0;
        foreach (var band in listed) count += band.HasLow ? 1 : 0;
        Assert.Equal(2, count);
        Assert.Equal(FilterProblem.TooManyValues, RangeSet.AnyOf(Enumerable.Range(0, RangeSet.MaxBands + 1).Select(i => ValueRange.Exactly(i * 2)).ToArray()).Check());
    }

    public static TheoryData<string, string> Texts => new()
    {
        { "", "" },
        { "0..50,100..200", "0..50,100..200" },
        { " 100..200 , 0..50 ", "0..50,100..200" },
        { "0..10,5..20", "0..20" },
        { "0..5,6..9", "0..9" },
        { "!10..20", "!10..20" },
        { "..9,21..", "!10..20" },
        { "<10,>20", "!10..20" },
        { "!10..20|empty", "!10..20|empty" },
        { "5", "5" },
        { ">5|empty", "6..|empty" },
        { "!5", "!5" },
        { "..3,5..", "!4" },
        { "0..9,..3", "..9" },
        { "!..3", "4.." },
        { "..3,4..", "!empty" },
        { "empty", "empty" },
        { "!empty", "!empty" },
        { "nothing", "nothing" },
        { "NOTHING", "nothing" },
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public void Text_reads_loosely_and_writes_one_spelling(string text, string written)
    {
        Assert.True(RangeSet<int>.TryParse(text, CultureInfo.InvariantCulture, out var set, out var problem), problem.ToString());
        Assert.Equal(written, set.ToString());
    }

    [Theory]
    [InlineData("1,,2", FilterProblem.Malformed)]
    [InlineData("1,empty", FilterProblem.Malformed)]
    [InlineData("1|empty,2", FilterProblem.Malformed)]
    [InlineData("1,!2", FilterProblem.Malformed)]
    [InlineData("!", FilterProblem.Malformed)]
    [InlineData("|empty", FilterProblem.Malformed)]
    [InlineData("1,x", FilterProblem.Malformed)]
    [InlineData("5..1", FilterProblem.InvertedRange)]
    [InlineData("1,9..2", FilterProblem.InvertedRange)]
    [InlineData("(5..6)", FilterProblem.EmptyRange)]
    public void Wrong_text_reports_its_problem(string text, FilterProblem expected)
    {
        Assert.False(RangeSet<int>.TryParse(text, CultureInfo.InvariantCulture, out _, out var problem));
        Assert.Equal(expected, problem);
    }

    [Fact]
    public void More_bands_than_the_limit_are_refused()
    {
        var text = string.Join(',', Enumerable.Range(0, RangeSet.MaxBands + 1).Select(i => (i * 2).ToString(CultureInfo.InvariantCulture)));
        Assert.False(RangeSet<int>.TryParse(text, null, out _, out var problem));
        Assert.Equal(FilterProblem.TooManyValues, problem);
        Assert.True(RangeSet<int>.TryParse(string.Join(',', Enumerable.Range(0, RangeSet.MaxBands).Select(i => (i * 2).ToString(CultureInfo.InvariantCulture))), null, out var most, out _));
        Assert.Equal(RangeSet.MaxBands, most.Bands.Length);

        var json = "{\"anyOf\":[" + string.Join(',', Enumerable.Range(0, RangeSet.MaxBands + 1).Select(i => i * 2)) + "]}";
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search>("{\"Quantity\":" + json + "}"));
        Assert.Equal(FilterProblem.TooManyValues, e.Problem);
        Assert.Equal("$.Quantity", e.Path);
    }

    [Fact]
    public void Ends_with_list_characters_are_escaped_in_set_text_only()
    {
        var set = RangeSet.AnyOf(ValueRange.Exactly(new Code("a,b")), ValueRange.AtMost(new Code("!z")));

        Assert.Equal("..%21z,a%2Cb", set.ToString());
        Assert.Equal(set, RangeSet<Code>.Parse(set.ToString(), null));
        Assert.Equal("a,b", ValueRange.Exactly(new Code("a,b")).ToString());
        RangeSet<Code> withEmpty = ValueRange.Exactly(new Code("a,b")).OrEmpty();
        var spec = withEmpty.ToFilterSpec("Code")!;
        Assert.Equal(FilterOperator.Rule, spec.Operator);
        Assert.Equal("a%2Cb|empty", spec.Value);
        Assert.True(RangeSet<Code>.TryFromFilterSpec(spec, out var back, out _));
        Assert.Equal(withEmpty, back);
    }

    [Fact]
    public void Every_sample_round_trips_through_text_utf8_json_and_FilterSpec()
    {
        var utf8 = new byte[512];
        foreach (var s in Samples)
        {
            var a = s.Set;
            var text = a.ToString();
            Assert.Equal(a, RangeSet<int>.Parse(text, CultureInfo.InvariantCulture));
            Assert.True(a.TryFormat(utf8, out var written, default, null));
            Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
            Assert.Equal(a, RangeSet<int>.Parse(utf8.AsSpan(0, written), null));
            var json = JsonSerializer.Serialize(a);
            Assert.Equal(a, JsonSerializer.Deserialize<RangeSet<int>>(json));
            var spec = a.ToFilterSpec("Quantity");
            if (spec is null) Assert.True(a.IsUnrestricted);
            else
            {
                Assert.True(RangeSet<int>.TryFromFilterSpec(spec, out var back, out var problem), $"{a}: {problem}");
                Assert.Equal(a, back);
            }
        }
    }

    public static TheoryData<string, string> Json => new()
    {
        { "null", "" },
        { """{"anyOf":[{"between":[0,50]},{">=":100}]}""", "0..50,100.." },
        { """{"not":{"between":[10,20]}}""", "!10..20" },
        { """{"not":{"anyOf":[{"between":[1,2]},{"between":[5,6]}]}}""", "!1..2,5..6" },
        { """{"anyOf":[5],"empty":true}""", "5|empty" },
        { """{"not":5,"empty":true}""", "!5|empty" },
        { """{"empty":"only"}""", "empty" },
        { """{"empty":false}""", "!empty" },
        { """{"nothing":true}""", "nothing" },
    };

    [Theory]
    [MemberData(nameof(Json))]
    public void Json_has_the_shapes_of_05(string json, string text)
    {
        var set = JsonSerializer.Deserialize<RangeSet<int>>(json);

        Assert.Equal(text, set.ToString());
        Assert.Equal(json, JsonSerializer.Serialize(set));
    }

    [Theory]
    [InlineData("""{"anyOf":[]}""", "nothing")]
    [InlineData("""{"anyOf":[],"empty":true}""", "empty")]
    [InlineData("""{">=":3}""", "3..")]
    [InlineData("""{">=":3,"empty":true}""", "3..|empty")]
    [InlineData("7", "7")]
    [InlineData("""{"empty":true,"anyOf":[{"<":0},{">":9}]}""", "!0..9|empty")]
    [InlineData("""{"anyOf":[1]}""", "1")]
    public void Json_reads_loosely(string json, string text)
        => Assert.Equal(text, JsonSerializer.Deserialize<RangeSet<int>>(json).ToString());

    public static TheoryData<string, FilterProblem> RefusedJson => new()
    {
        { """{"anyOf":[{"between":[5,1]}]}""", FilterProblem.InvertedRange },
        { """{"anyOf":{}}""", FilterProblem.Malformed },
        { """{"anyOf":[{"empty":true}]}""", FilterProblem.Malformed },
        { """{"anyOf":[{">=":1,"empty":true}]}""", FilterProblem.Malformed },
        { """{"anyOf":[1],"not":2}""", FilterProblem.Malformed },
        { """{"anyOf":[1],"other":1}""", FilterProblem.Malformed },
        { """{"not":{"anyOf":[1],"empty":true}}""", FilterProblem.Malformed },
        { """{"nothing":true,"anyOf":[1]}""", FilterProblem.Malformed },
        { """{"anyOf":["x"]}""", FilterProblem.Malformed },
        { """[1,2]""", FilterProblem.Malformed },
    };

    [Theory]
    [MemberData(nameof(RefusedJson))]
    public void Refused_json_reports_its_problem_and_path(string json, FilterProblem problem)
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search>("{\"Quantity\":" + json + "}"));
        Assert.Equal(problem, e.Problem);
        Assert.Equal("$.Quantity", e.Path);
    }

    [Fact]
    public void Terms_are_any_of_the_bands_ranges()
    {
        var two = RangeSet.AnyOf(ValueRange.Between(0, 5), ValueRange.AtLeast(10)).OrEmpty();
        var term = Assert.IsType<FilterTerm.AnyOf>(two.ToTerm());

        Assert.True(term.AcceptsEmpty);
        Assert.Equal([(FilterTerm.Range)ValueRange.Between(0, 5).ToTerm(), (FilterTerm.Range)ValueRange.AtLeast(10).ToTerm()], term.Bands.ToArray());
        Assert.All(term.Bands, band => Assert.False(band.AcceptsEmpty));
        Assert.Equal(term, two.ToTerm());
        Assert.Equal(term.GetHashCode(), two.ToTerm().GetHashCode());
        Assert.Equal(ValueRange.Between(1, 2).OrEmpty().ToTerm(), ((RangeSet<int>)ValueRange.Between(1, 2).OrEmpty()).ToTerm());
        Assert.Equal(new FilterTerm.All(true), default(RangeSet<int>).ToTerm());
        Assert.Equal(new FilterTerm.All(false), ((RangeSet<int>)Filter.NotEmpty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(true), ((RangeSet<int>)Filter.Empty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(false), RangeSet<int>.Nothing.ToTerm());
        Assert.Throws<FilterTermUnavailableException>(() => ((RangeSet<Code>)ValueRange.AtLeast(new Code("a"))).ToTerm());
    }

    [Fact]
    public void FilterSpec_uses_the_classic_operators_where_one_says_it_all()
    {
        var between = ((RangeSet<int>)ValueRange.Between(1, 9)).ToFilterSpec("Quantity")!;
        Assert.Equal(FilterOperator.Between, between.Operator);
        Assert.Equal(["1", "9"], between.Values);

        var notFive = (!(RangeSet<int>)5).WithoutEmpty().ToFilterSpec("Quantity")!;
        Assert.Equal(FilterOperator.NotEquals, notFive.Operator);
        Assert.Equal("5", notFive.Value);
        Assert.True(RangeSet<int>.TryFromFilterSpec(notFive, out var back, out _));
        Assert.Equal("!5", back.ToString());

        var bands = RangeSet.AnyOf(ValueRange.Between(1, 2), ValueRange.Between(5, 6)).ToFilterSpec("Quantity")!;
        Assert.Equal(FilterOperator.Rule, bands.Operator);
        Assert.Equal("1..2,5..6", bands.Value);
        Assert.Equal(FilterOperator.IsEmpty, ((RangeSet<int>)Filter.Empty).ToFilterSpec("Quantity")!.Operator);
        Assert.Null(default(RangeSet<int>).ToFilterSpec("Quantity"));

        Assert.True(RangeSet<int>.TryFromFilterSpec(new FilterSpec("Quantity", FilterOperator.GreaterOrEqual) { Value = "3" }, out var atLeast, out _));
        Assert.Equal("3..", atLeast.ToString());
        Assert.True(RangeSet<int>.TryFromFilterSpec(new FilterSpec("Quantity", FilterOperator.Rule) { Value = "!1..2" }, out var rule, out _));
        Assert.Equal(!ValueRange.Between(1, 2) & Filter.NotEmpty, rule);
        Assert.False(RangeSet<int>.TryFromFilterSpec(new FilterSpec("Quantity", FilterOperator.Contains) { Value = "1" }, out _, out var problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
        Assert.False(RangeSet<int>.TryFromFilterSpec(new FilterSpec("Quantity", FilterOperator.NotEquals) { Value = "x" }, out _, out problem));
        Assert.Equal(FilterProblem.Malformed, problem);
    }

    [Fact]
    public void Money_keeps_one_partition_per_set()
    {
        var brl10 = new Money(10);
        var brl20 = new Money(20);
        var outside = !ValueRange.Between(brl10, brl20);

        Assert.True(outside.Matches(new Money(5)));
        Assert.False(outside.Matches(new Money(15)));
        Assert.False(outside.Matches(new Money(5, Currency.USD)));   // the complement stays in BRL (⚑FL106)
        Assert.Equal("!BRL 10.00..BRL 20.00|empty", outside.ToString());
        Assert.Equal(outside, RangeSet<Money>.Parse(outside.ToString(), null));
        Assert.Equal(outside, JsonSerializer.Deserialize<RangeSet<Money>>(JsonSerializer.Serialize(outside)));

        var usd = (RangeSet<Money>)ValueRange.AtLeast(new Money(1, Currency.USD));
        var field = RangeSet.AnyOf(ValueRange.AtMost(brl10).InFieldPartition(), ValueRange.AtLeast(new Money(100)).InFieldPartition());
        Assert.True(field.Matches(new Money(5, Currency.USD)));
        Assert.False(field.Matches(new Money(50, Currency.USD)));
        Assert.Equal("!(10.00..100.00)", field.ToString());
        Assert.Equal(field, RangeSet<Money>.Parse(field.ToString(), null));
        Assert.Equal(field, JsonSerializer.Deserialize<RangeSet<Money>>(JsonSerializer.Serialize(field)));

        Assert.Throws<ArgumentException>(() => outside | usd);
        Assert.Throws<ArgumentException>(() => outside | field);
        Assert.Throws<ArgumentException>(() => RangeSet.AnyOf(ValueRange.AtLeast(brl10), ValueRange.AtLeast(new Money(1, Currency.USD))));
        Assert.Equal(0, (outside & usd).Bands.Length);
        Assert.True((outside.WithoutEmpty() & usd).AllowsNothing);
        // A field-currency set meets a fixed one in the fixed currency (⚑FL81).
        Assert.Equal(RangeSet.AnyOf(ValueRange.Between(new Money(1, Currency.USD), new Money(10, Currency.USD)), ValueRange.AtLeast(new Money(100, Currency.USD))),
            field & usd);
        Assert.False(outside.Covers(field));
        Assert.True(field.Covers(field & usd));
        // Every value of the partition has no partition left, so the laws hold.
        Assert.True((outside | !outside).IsUnrestricted);

        Assert.False(RangeSet<Money>.TryParse("BRL 1.00..BRL 2.00,USD 5.00..", null, out _, out var problem));
        Assert.Equal(FilterProblem.IncomparableEnds, problem);
        Assert.False(RangeSet<Money>.TryParse("BRL 1.00..BRL 2.00,5.00..", null, out _, out problem));
        Assert.Equal(FilterProblem.IncomparableEnds, problem);
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<RangeSet<Money>>(
            """{"anyOf":[{">=":{"amount":2,"currency":"USD"}},{"<=":{"amount":1,"currency":"BRL"}}]}"""));
        Assert.Equal(FilterProblem.IncomparableEnds, e.Problem);
    }

    [Fact]
    public void Hash_is_XXH64_of_version_tag_kind_count_and_each_bands_range_bytes()
    {
        // Persisted (cache keys, saved views): FilterTypeTag.RangeSet is 6, never renumbered (FilterHash).
        foreach (var s in Samples)
        {
            var capture = new ArrayBufferWriter<byte>();
            var hash = StableHash64.Create(0, capture);
            s.Set.AppendTo(ref hash);
            Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
            Assert.Equal([1, 6], capture.WrittenSpan[..2].ToArray());
        }
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 6, 1]), Hash(default));
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 6, 0]), Hash(Filter.NotEmpty));
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 6, 3]), Hash(Filter.Empty));
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 6, 2]), Hash(RangeSet<int>.Nothing));

        // Bands: kind 4 (no empty fields), the count, then each band as ValueRange<T> hashes it after its own header.
        var set = RangeSet.AnyOf(ValueRange.Between(1, 2), ValueRange.AtLeast(7));
        var expected = new List<byte> { 1, 6, 4 };
        var count = new ArrayBufferWriter<byte>();
        var counted = StableHash64.Create(0, count);
        counted.Append(2);
        expected.AddRange(count.WrittenSpan.ToArray());
        foreach (var band in set.Bands) expected.AddRange(RangeBytes(band)[2..]);
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(expected.ToArray()), Hash(set));
    }

    private static byte[] RangeBytes(ValueRange<int> range)
    {
        var capture = new ArrayBufferWriter<byte>();
        var hash = StableHash64.Create(0, capture);
        range.AppendTo(ref hash);
        return capture.WrittenSpan.ToArray();
    }

    private static ulong Hash(RangeSet<int> value)
    {
        var hash = StableHash64.Create();
        value.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var ints = RangeSet.AnyOf(ValueRange.Between(0, 50), ValueRange.Between(100, 200), ValueRange.AtLeast(1000), ValueRange.Exactly(70));
        var money = !ValueRange.Between(new Money(10), new Money(20));
        var any = RangeSet.AnyOf(ValueRange.AtMost(new Money(10)).InFieldPartition(), ValueRange.AtLeast(new Money(100)).InFieldPartition());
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

    private static int Scan(RangeSet<int> ints, RangeSet<Money> money, RangeSet<Money> any, Money[] values)
    {
        var hits = 0;
        for (var i = 0; i < 20_000; i++)
        {
            if (ints.Matches(i % 1200)) hits++;
            var value = values[i & 3];
            if (money.Matches(value)) hits++;
            if (any.Matches(value)) hits++;
        }
        return hits;
    }

    [Theory]
    [InlineData("""{"Quantity":{"anyOf":[{"between":[0,5]},10]}}""", "bands 0..5,10")]
    [InlineData("""{"Quantity":{"not":{"between":[1,2]}}}""", "bands !1..2")]
    [InlineData("""{"Quantity":{">=":3}}""", "range 3..")]
    [InlineData("""{"Quantity":4}""", "range 4")]
    [InlineData("""{"Quantity":[1,2]}""", "set 1,2")]
    [InlineData("""{"Quantity":{"notIn":[3]}}""", "set !3")]
    [InlineData("""{}""", "none")]
    public void A_union_tells_bands_from_a_range_and_a_set_by_their_shapes(string json, string expected)
    {
        var read = JsonSerializer.Deserialize<UnionSearch>(json)!;

        var got = read.Quantity switch
        {
            NoFilter => "none",
            ValueRange<int> range => "range " + range,
            RangeSet<int> bands => "bands " + bands,
            ValueSet<int> set => "set " + set,
        };
        Assert.Equal(expected, got);
        Assert.Equal(read, JsonSerializer.Deserialize<UnionSearch>(JsonSerializer.Serialize(read)));
    }

    public sealed record UnionSearch
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public QuantityFilter Quantity { get; init; }
    }

    public sealed record Search
    {
        public RangeSet<int> Quantity { get; init; }
    }

    // A value object with an ordinal order and no raw form: ends with ',' and '!' and no term.
    public readonly record struct Code(string Value) : IComparable<Code>, ISpanParsable<Code>, ISpanFormattable
    {
        public int CompareTo(Code other) => string.CompareOrdinal(Value, other.Value);

        public override string ToString() => Value;

        public string ToString(string? format, IFormatProvider? formatProvider) => Value;

        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        {
            charsWritten = Value.Length;
            return Value.TryCopyTo(destination);
        }

        public static Code Parse(string s, IFormatProvider? provider) => new(s);

        public static bool TryParse(string? s, IFormatProvider? provider, out Code result)
        {
            result = new(s ?? "");
            return s is { Length: > 0 };
        }

        public static Code Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(s.ToString());

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Code result)
        {
            result = new(s.ToString());
            return !s.IsEmpty;
        }
    }
}
