using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Extensions;
using YFex.Filters;
using YFex.Helpers;

namespace YFex.Tests.Filters;

public enum SetStatus { Open, [EnumCode("C")] Canceled, Draft }

public enum SparseCode : long { Low = 1, High = 1000 }

/// <summary>Sets of discrete values: in / not in (filters ⚑FL16, ⚑FL82, ⚑FL83, 02 §2, 05 §2).</summary>
public class ValueSetTests
{
    private static readonly Money Usd100 = new(100m, Currency.USD);

    private static readonly int[] Evens = [.. Enumerable.Range(0, 19).Select(i => i * 2)];      // 19 values: binary search
    private static readonly int[] Odds = [.. Enumerable.Range(0, 18).Select(i => i * 2 + 1)];   // 18 values

    // Small and large, in and not in, with and without empties: the sample set of the algebra laws.
    private static readonly ValueSet<int>[] Samples =
    [
        default, ValueSet<int>.Nothing, Filter.Empty, Filter.NotEmpty,
        ValueSet.In(1), ValueSet.In(1, 2, 3), ValueSet.In(2, 3, 4, 5), ValueSet.NotIn(3), ValueSet.NotIn(1, 2),
        ValueSet.NotIn(4, 5, 6, 7), ValueSet.In(1, 2, 3).OrEmpty(), ValueSet.NotIn(2).OrEmpty(), ValueSet.In(Evens),
        ValueSet.NotIn(Odds), ValueSet.In([.. Enumerable.Range(10, 19)]),
    ];

    [Fact]
    public void Default_is_no_filter()
    {
        ValueSet<int> none = default;
        Assert.True(none.IsUnrestricted);
        Assert.True(none.AcceptsEmpty);
        Assert.False(none.AllowsNothing);
        Assert.True(none.IsNegated);
        Assert.Empty(none);
        Assert.Equal(ValueSet<int>.Unrestricted, none);
        Assert.True(((IValueObject)none).IsEmpty);
        Assert.True(none.Matches(int.MinValue));
        Assert.Equal("", none.ToString());
        Assert.Equal(FilterProblem.None, none.Check());
    }

    [Fact]
    public void In_and_not_in_match_their_values()
    {
        var some = ValueSet.In(3, 1, 2);
        Assert.False(some.IsNegated);
        Assert.Equal(3, some.Count);
        Assert.True(some.Matches(2));
        Assert.False(some.Matches(4));
        Assert.False(some.AcceptsEmpty);

        var others = ValueSet.NotIn(3);
        Assert.True(others.IsNegated);
        Assert.True(others.Matches(4));
        Assert.False(others.Matches(3));

        var evens = ValueSet.In(Evens);   // above 16 values: binary search
        for (var v = -3; v < 45; v++) Assert.Equal(v >= 0 && v <= 36 && v % 2 == 0, evens.Matches(v));

        var words = ValueSet.In("b", "a", "B");   // ordinal: case counts
        Assert.Equal(new[] { "B", "a", "b" }, words.ToArray());
        Assert.True(words.Matches("B"));
        Assert.False(words.Matches("c"));
    }

    [Fact]
    public void Enums_match_by_mask_or_by_list()
    {
        var status = ValueSet.NotIn(SetStatus.Canceled);
        Assert.True(status.Matches(SetStatus.Open));
        Assert.False(status.Matches(SetStatus.Canceled));
        Assert.True(status.Matches((SetStatus)70));   // an undefined value is not canceled either

        var sparse = ValueSet.In(SparseCode.High, SparseCode.Low);   // 1000 does not fit a 64-bit mask
        Assert.True(sparse.Matches(SparseCode.High));
        Assert.False(sparse.Matches((SparseCode)2));
        Assert.Equal(new[] { SparseCode.Low, SparseCode.High }, sparse.ToArray());

        Assert.Equal(ValueSet.In(SetStatus.Open, SetStatus.Draft), ValueSet.In(SetStatus.Draft, SetStatus.Open, SetStatus.Draft));
        Assert.Equal(ValueSet.In(SetStatus.Open), ValueSet.In(SetStatus.Open, SetStatus.Draft) & ValueSet.NotIn(SetStatus.Draft));
    }

    [Fact]
    public void Unordered_values_match_through_a_lookup()
    {
        // Money compares only within a currency, so a set of Money is never sorted: two currencies never throw.
        var amounts = Enumerable.Range(1, 20).Select(i => new Money(i)).Append(Usd100).ToArray();
        var set = ValueSet.In(amounts);
        Assert.Equal(21, set.Count);
        Assert.True(set.Matches(new Money(7)));
        Assert.True(set.Matches(Usd100));
        Assert.False(set.Matches(new Money(100)));   // R$ 100 is not US$ 100
        Assert.Equal(set, ValueSet.In([.. amounts.Reverse()]));
        Assert.Equal(set.GetHashCode(), ValueSet.In([.. amounts.Reverse()]).GetHashCode());
        Assert.Equal(ValueSet.In(new Money(1), Usd100), ValueSet.In(Usd100, new Money(1)));
    }

    [Fact]
    public void Empties_follow_the_shared_model()
    {
        ValueSet<int> empty = Filter.Empty;
        ValueSet<int> notEmpty = Filter.NotEmpty;
        Assert.True(empty.AcceptsEmpty);
        Assert.False(empty.Matches(1));
        Assert.False(notEmpty.AcceptsEmpty);
        Assert.True(notEmpty.Matches(1));
        Assert.True(ValueSet<int>.Nothing.AllowsNothing);

        Assert.Equal(ValueSet<int>.Nothing, ValueSet.In<int>());             // no values allows nothing
        Assert.Equal(notEmpty, ValueSet.NotIn<int>());                       // not in nothing: any value
        Assert.True(ValueSet.In(1).OrEmpty().AcceptsEmpty);
        Assert.Equal(ValueSet.In(1), ValueSet.In(1).OrEmpty().WithoutEmpty());
    }

    [Fact]
    public void Developer_errors_throw()
    {
        Assert.Throws<ArgumentException>(() => ValueSet.In("a", ""));        // "" is an empty field, not a value
        Assert.Throws<ArgumentNullException>(() => ValueSet.NotIn("a", null!));
        ValueSet<string> text;
        Assert.Throws<ArgumentException>(() => text = "");
    }

    [Fact]
    public void Values_arrays_and_collection_expressions_convert()
    {
        ValueSet<int> one = 5;
        Assert.Equal(ValueSet.In(5), one);

        ValueSet<int> fromArray = new[] { 2, 1 };
        Assert.Equal(ValueSet.In(1, 2), fromArray);
        ValueSet<int> fromEmptyArray = Array.Empty<int>();
        Assert.Equal(ValueSet<int>.Nothing, fromEmptyArray);                 // a computed list that is empty allows nothing
        ValueSet<int> fromNull = (int[]?)null;
        Assert.True(fromNull.IsUnrestricted);

        ValueSet<int> listed = [3, 4];
        Assert.Equal(ValueSet.In(3, 4), listed);
        ValueSet<int> cleared = [];
        Assert.True(cleared.IsUnrestricted);                                 // a cleared checklist means any
        ValueSet<int>? nullable = [3];
        Assert.Equal(ValueSet.In(3), nullable);

        var ids = new List<int> { 7, 8 };
        Assert.Equal(ValueSet.In(7, 8), ValueSet.In([.. ids]));
    }

    [Fact]
    public void Algebra_laws_hold_for_every_pair()
    {
        foreach (var a in Samples)
        {
            Assert.Equal(a, a & a);
            Assert.Equal(a, a | a);
            Assert.Equal(a, a & ValueSet<int>.Unrestricted);
            Assert.Equal(a, a | ValueSet<int>.Nothing);
            Assert.True((a & ValueSet<int>.Nothing).AllowsNothing);
            Assert.True((a | ValueSet<int>.Unrestricted).IsUnrestricted);
            Assert.Equal(a, !!a);
            Assert.True((a & !a).AllowsNothing);
            Assert.True((a | !a).IsUnrestricted);
            Assert.Equal(!a.AcceptsEmpty, (!a).AcceptsEmpty);
            Assert.True(a.Covers(a));
            Assert.Equal(a, a.Canonical());
            for (var v = -2; v <= 40; v++) Assert.Equal(!a.Matches(v), (!a).Matches(v));
            foreach (var b in Samples)
            {
                var both = a & b;
                var either = a | b;
                Assert.Equal(both, b & a);
                Assert.Equal(either, b | a);
                Assert.Equal(a.Covers(b), both == b);
                Assert.True(ValueSet<int>.TryIntersect(a, b, out var tried) && tried == both);
                Assert.Equal(!both, !a | !b);   // De Morgan
                Assert.Equal(a.AcceptsEmpty && b.AcceptsEmpty, both.AcceptsEmpty);
                Assert.Equal(a.AcceptsEmpty || b.AcceptsEmpty, either.AcceptsEmpty);
                for (var v = -2; v <= 40; v++)
                {
                    Assert.Equal(a.Matches(v) && b.Matches(v), both.Matches(v));
                    Assert.Equal(a.Matches(v) || b.Matches(v), either.Matches(v));
                }
                foreach (var c in Samples)
                {
                    Assert.Equal((a & b) & c, a & (b & c));
                    Assert.Equal((a | b) | c, a | (b | c));
                    Assert.Equal(a & (b | c), (a & b) | (a & c));
                }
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
            for (var v = -2; v <= 40; v++)
                if (b.Matches(v)) Assert.True(a.Matches(v), $"{a} covers {b} but rejects {v}");
        }
        Assert.False(ValueSet.In(1, 2).Covers(ValueSet.NotIn(3)));   // an in-set never covers a not-in set
    }

    [Fact]
    public void Not_lets_empty_fields_through_while_not_in_does_not()
    {
        var notCanceled = ValueSet.NotIn(SetStatus.Canceled);
        var inverted = !ValueSet.In(SetStatus.Canceled);
        Assert.False(notCanceled.AcceptsEmpty);
        Assert.True(inverted.AcceptsEmpty);
        Assert.Equal(notCanceled.OrEmpty(), inverted);
    }

    public static TheoryData<ValueSet<int>, string> TextShapes => new()
    {
        { default, "" },
        { ValueSet.In(1, 2, 3), "1,2,3" },
        { ValueSet.In(-5), "-5" },
        { ValueSet.NotIn(3), "!3" },
        { ValueSet.NotIn(3, 4), "!3,4" },
        { ValueSet.In(1, 2).OrEmpty(), "1,2|empty" },
        { ValueSet.NotIn(3).OrEmpty(), "!3|empty" },
        { Filter.Empty, "empty" },
        { Filter.NotEmpty, "!empty" },
        { ValueSet<int>.Nothing, "nothing" },
    };

    [Theory]
    [MemberData(nameof(TextShapes))]
    public void Text_round_trips(ValueSet<int> set, string text)
    {
        Assert.Equal(text, set.ToString());
        Assert.Equal(set, ValueSet<int>.Parse(text, null));
        Assert.Equal(set, ValueSet<int>.Parse(Encoding.UTF8.GetBytes(text), null));
        var utf8 = new byte[64];
        Assert.True(set.TryFormat(utf8, out var written, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(utf8, 0, written));
    }

    [Theory]
    [InlineData(" 3 , 1 ,2 ", "1,2,3")]
    [InlineData("3,3", "3")]
    [InlineData("EMPTY", "empty")]
    [InlineData("Nothing", "nothing")]
    [InlineData("1,2|EMPTY", "1,2|empty")]
    [InlineData("! 4", "!4")]
    public void Text_accepts_other_spellings(string text, string canonical)
        => Assert.Equal(canonical, ValueSet<int>.Parse(text, null).ToString());

    [Theory]
    [InlineData("1,,2", FilterProblem.Malformed)]
    [InlineData("x", FilterProblem.Malformed)]
    [InlineData("!", FilterProblem.Malformed)]
    [InlineData("|empty", FilterProblem.Malformed)]
    [InlineData("1,%G1", FilterProblem.Malformed)]
    [InlineData("1..5", FilterProblem.Malformed)]
    public void Text_problems_are_reported(string text, FilterProblem expected)
    {
        Assert.False(ValueSet<int>.TryParse(text, null, out _, out var problem));
        Assert.Equal(expected, problem);
        Assert.Throws<FormatException>(() => ValueSet<int>.Parse(text, null));
    }

    [Fact]
    public void Too_many_values_are_refused_by_readers_and_reported_by_check()
    {
        var limit = string.Join(',', Enumerable.Range(0, ValueSet.MaxValues));
        Assert.True(ValueSet<int>.TryParse(limit, null, out var atLimit, out _));
        Assert.Equal(ValueSet.MaxValues, atLimit.Count);
        Assert.False(ValueSet<int>.TryParse(limit + ",5000", null, out _, out var problem));
        Assert.Equal(FilterProblem.TooManyValues, problem);

        var tooMany = ValueSet.In([.. Enumerable.Range(0, ValueSet.MaxValues + 1)]);   // code may build it
        Assert.Equal(FilterProblem.TooManyValues, tooMany.Check());
        Assert.Equal(FilterProblem.None, atLimit.Check());
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<ValueSet<int>>($"[{limit},5000]"));
    }

    [Theory]
    [InlineData("a,b", "a%2Cb")]
    [InlineData("50%", "50%25")]
    [InlineData("x|y", "x%7Cy")]
    [InlineData("!bang", "%21bang")]
    [InlineData(" pad ", "%20pad%20")]
    [InlineData("empty", "%65mpty")]
    [InlineData("Nothing", "%4Eothing")]
    [InlineData("ação", "ação")]
    public void Text_values_escape_what_the_text_uses(string value, string text)
    {
        var set = ValueSet.In(value);
        Assert.Equal(text, set.ToString());
        Assert.Equal(set, ValueSet<string>.Parse(text, null));
        var negated = ValueSet.NotIn(value, "z").OrEmpty();
        Assert.Equal(negated, ValueSet<string>.Parse(negated.ToString(), null));
    }

    [Fact]
    public void Enums_use_their_code_in_text()
    {
        var set = ValueSet.In(SetStatus.Canceled, SetStatus.Open);
        Assert.Equal("Open,C", set.ToString());
        Assert.Equal(set, ValueSet<SetStatus>.Parse("c, open", null));          // codes and names, any case
        Assert.Equal(set, ValueSet<SetStatus>.Parse("Canceled,Open", null));    // the member name reads too
        Assert.Equal("!70", ValueSet.NotIn((SetStatus)70).ToString());           // undefined: the number
        Assert.Equal(ValueSet.NotIn((SetStatus)70), ValueSet<SetStatus>.Parse("!70", null));
        Assert.False(ValueSet<SetStatus>.TryParse("Closed", null, out _));
        Assert.Equal("Low,High", ValueSet.In(SparseCode.High, SparseCode.Low).ToString());
    }

    [Fact]
    public void Dates_and_raw_value_types_use_invariant_text()
    {
        var days = ValueSet.In(new DateOnly(2026, 12, 7), new DateOnly(2026, 1, 31));
        Assert.Equal("2026-01-31,2026-12-07", days.ToString());
        Assert.Equal(days, ValueSet<DateOnly>.Parse(days.ToString(), null));

        var prices = ValueSet.In(new Money(12.5m), new Money(3));   // IRawValue: the storage's invariant text
        Assert.Equal(prices, ValueSet<Money>.Parse(prices.ToString(), null));
        Assert.DoesNotContain("R$", prices.ToString());

        var ids = ValueSet.In(Guid.Parse("8d3c4f8e-0000-4000-8000-000000000001"));
        Assert.Equal("8d3c4f8e-0000-4000-8000-000000000001", ids.ToString());
        Assert.Equal(ids, ValueSet<Guid>.Parse(ids.ToString(), null));

        var flags = ValueSet.In(true);
        Assert.Equal("true", flags.ToString());
        Assert.Equal(flags, ValueSet<bool>.Parse("TRUE", null));
    }

    public static TheoryData<ValueSet<int>, string> JsonShapes => new()
    {
        { default, "null" },
        { ValueSet.In(2, 1), "[1,2]" },
        { ValueSet.In(1).OrEmpty(), """{"in":[1],"empty":true}""" },
        { ValueSet.NotIn(3), """{"notIn":[3]}""" },
        { ValueSet.NotIn(3).OrEmpty(), """{"notIn":[3],"empty":true}""" },
        { ValueSet<int>.Nothing, """{"nothing":true}""" },
        { Filter.Empty, """{"empty":"only"}""" },
        { Filter.NotEmpty, """{"empty":false}""" },
    };

    public sealed record SalesSearch(ValueSet<int> Store = default, ValueSet<SetStatus> Status = default);

    [Theory]
    [MemberData(nameof(JsonShapes))]
    public void Json_round_trips(ValueSet<int> set, string json)
    {
        Assert.Equal(json, JsonSerializer.Serialize(set));
        Assert.Equal(set, JsonSerializer.Deserialize<ValueSet<int>>(json));
        var record = new SalesSearch(set);
        Assert.Equal(record, JsonSerializer.Deserialize<SalesSearch>(JsonSerializer.Serialize(record)));
    }

    [Theory]
    [InlineData("[]", "")]
    [InlineData("""{"in":[]}""", "nothing")]
    [InlineData("""{"notIn":[]}""", "!empty")]
    [InlineData("""{"in":[],"empty":true}""", "empty")]
    [InlineData("""{"empty":true}""", "")]
    [InlineData("""{"notIn":[2,2,1]}""", "!1,2")]
    public void Json_accepts_other_spellings(string json, string text)
        => Assert.Equal(text, JsonSerializer.Deserialize<ValueSet<int>>(json).ToString());

    [Fact]
    public void Json_values_use_the_value_type_converter_and_enums_their_code()
    {
        // ⚑FL97: an enum value is its code, as in the text, whatever enum converter the app configures.
        var status = ValueSet.NotIn(SetStatus.Canceled);
        Assert.Equal("""{"notIn":["C"]}""", JsonSerializer.Serialize(status));
        var named = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        Assert.Equal("""{"notIn":["C"]}""", JsonSerializer.Serialize(status, named));
        Assert.Equal(status, JsonSerializer.Deserialize<ValueSet<SetStatus>>("""{"notIn":["C"]}"""));
        Assert.Equal(status, JsonSerializer.Deserialize<ValueSet<SetStatus>>("""{"notIn":["Canceled"]}"""));
        Assert.Equal(ValueSet.In(SetStatus.Open, SetStatus.Draft), JsonSerializer.Deserialize<ValueSet<SetStatus>>("""["Open","Draft"]"""));
        var number = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<ValueSet<SetStatus>>("[1]"));
        Assert.Equal(FilterProblem.Malformed, number.Problem);

        var usd = ValueSet.In(Usd100);
        Assert.Equal(usd, JsonSerializer.Deserialize<ValueSet<Money>>(JsonSerializer.Serialize(usd)));
        Assert.Equal(default, JsonSerializer.Deserialize<SalesSearch>("{}")!.Status);
    }

    [Theory]
    [InlineData("""{"in":[1],"notIn":[2]}""")]
    [InlineData("""{"in":1}""")]
    [InlineData("""{"nothing":true,"in":[1]}""")]
    [InlineData("""{"empty":false,"in":[1]}""")]
    [InlineData("""{"oneOf":[1]}""")]
    [InlineData("""{}""")]
    [InlineData("1")]
    [InlineData("[null]")]
    public void Invalid_json_is_refused(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<ValueSet<int>>(json));

    [Fact]
    public void Empty_text_values_are_refused_in_json()
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<ValueSet<string>>("""["a",""]"""));
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<ValueSet<string>>("""["a",null]"""));
    }

    [Fact]
    public void Terms_carry_raw_values()
    {
        Assert.Equal(new FilterTerm.All(true), default(ValueSet<int>).ToTerm());
        Assert.Equal(new FilterTerm.All(false), ((ValueSet<int>)Filter.NotEmpty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(true), ((ValueSet<int>)Filter.Empty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(false), ValueSet<int>.Nothing.ToTerm());

        var term = Assert.IsType<FilterTerm.In>(ValueSet.In(3, 1).ToTerm());
        Assert.Equal(new[] { RawValue.From(1), RawValue.From(3) }, term.Values.ToArray());
        Assert.False(term.Negated);
        Assert.False(term.AcceptsEmpty);
        Assert.Equal(term, ValueSet.In(1, 3).ToTerm());                        // equal values one by one
        Assert.Equal(term.GetHashCode(), ValueSet.In(1, 3).ToTerm().GetHashCode());
        Assert.NotEqual<FilterTerm>(term, ValueSet.In(1, 3).OrEmpty().ToTerm());

        var status = Assert.IsType<FilterTerm.In>(ValueSet.NotIn(SetStatus.Canceled).OrEmpty().ToTerm());
        Assert.True(status.Negated && status.AcceptsEmpty);
        Assert.Equal(ValueKind.EnumCode, status.Values[0].Kind);
        Assert.Equal(RawValue.FromEnum(SetStatus.Canceled), status.Values[0]);
        Assert.Equal("C", status.Values[0].ToString());

        var money = Assert.IsType<FilterTerm.In>(ValueSet.In(new Money(5), new Money(2)).ToTerm());
        Assert.Equal(new[] { RawValue.From(new Money(2)), RawValue.From(new Money(5)) }, money.Values.ToArray());
    }

    [Fact]
    public void Values_without_a_raw_form_have_no_text_term_or_hash()
    {
        var spans = ValueSet.In(TimeSpan.FromHours(1), TimeSpan.FromHours(2));
        Assert.True(spans.Matches(TimeSpan.FromHours(2)));                     // matching still works
        Assert.Equal(spans, spans & ValueSet.NotIn(TimeSpan.Zero));             // and combining
        Assert.Equal(spans, JsonSerializer.Deserialize<ValueSet<TimeSpan>>(JsonSerializer.Serialize(spans)));
        Assert.Throws<FilterTermUnavailableException>(() => spans.ToTerm());
        Assert.Throws<FilterTermUnavailableException>(() => spans.ToString());
        Assert.Throws<FilterTermUnavailableException>(() =>
        {
            var hash = StableHash64.Create();
            spans.AppendTo(ref hash);
        });
        Assert.False(ValueSet<TimeSpan>.TryParse("01:00:00", null, out _));
        Assert.Throws<FilterTermUnavailableException>(() => ValueSet<TimeSpan>.Parse("01:00:00", null));
        Assert.Equal(new FilterTerm.All(true), default(ValueSet<TimeSpan>).ToTerm());   // no value listed: nothing to convert

        Assert.Equal(new FilterTerm.In([Usd100.ToRaw()], false, false), ValueSet.In(Usd100).ToTerm());   // Money's currency (⚑FL86)
    }

    [Fact]
    public void Option_sets_become_value_sets()
    {
        Assert.Equal(ValueSet.In(1, 2, 3, 4, 5, 6), OptionSet.Range(1, 6).ToValueSet<int>());
        Assert.Equal(ValueSet.In(100L, 200L), OptionSet.Of([100L, 200L]).ToValueSet<long>());
        Assert.Equal(ValueSet.In(SetStatus.Canceled), OptionSet.OfEnum([SetStatus.Canceled]).ToValueSet<SetStatus>());
        Assert.Equal(ValueSet.In(SetStatus.Draft), OptionSet.Of([2L]).ToValueSet<SetStatus>());   // bits hold enum numbers
        Assert.True(OptionSet.Unrestricted.ToValueSet<int>().IsUnrestricted);
        Assert.Equal(ValueSet<int>.Nothing, OptionSet.Nothing.ToValueSet<int>());
        Assert.Equal(ValueSet<int>.Nothing, OptionSet.Of([RawValue.From("x")]).ToValueSet<int>());   // not an int: left out

        // A rule's options narrow what the user picked.
        var picked = ValueSet.In(SetStatus.Open, SetStatus.Canceled);
        var allowed = OptionSet.OfEnum([SetStatus.Open, SetStatus.Draft]).ToValueSet<SetStatus>();
        Assert.Equal(ValueSet.In(SetStatus.Open), picked & allowed);
    }

    [Fact]
    public void Hashes_are_canonical_and_stable()
    {
        Assert.Equal(Hash(ValueSet.In(1, 2)), Hash(ValueSet.In(2, 1, 2)));
        Assert.Equal(Hash(ValueSet.In(new Money(1), new Money(2))), Hash(ValueSet.In(new Money(2), new Money(1))));
        Assert.NotEqual(Hash(ValueSet.In(1, 2)), Hash(ValueSet.NotIn(1, 2)));
        Assert.NotEqual(Hash(ValueSet.In(1, 2)), Hash(ValueSet.In(1, 2).OrEmpty()));
        Assert.NotEqual(Hash(ValueSet.In(1)), Hash<ValueSet<long>, long>(ValueSet.In(1L)));
        Assert.NotEqual(Hash(default(ValueSet<int>)), Hash<ValueRange<int>, int>(default));
        Assert.NotEqual(Hash(ValueSet.In(5)), Hash<ValueRange<int>, int>(ValueRange.Exactly(5)));

        // Golden values: a change here changes persisted cache keys and saved-view hashes (FilterHash.FormatVersion).
        Assert.Equal(GoldenUnrestricted, Hash(default(ValueSet<int>)));
        Assert.Equal(GoldenIn123, Hash(ValueSet.In(3, 2, 1)));
        Assert.Equal(GoldenNotCanceledOrEmpty, Hash<ValueSet<SetStatus>, SetStatus>(ValueSet.NotIn(SetStatus.Canceled).OrEmpty()));
        Assert.Equal(GoldenWords, Hash<ValueSet<string>, string>(ValueSet.In("b", "a")));

        // The stream starts with the format version, the ValueSet tag, the in and empties bits, then the count.
        var capture = new ArrayBufferWriter<byte>();
        var hash = StableHash64.Create(0, capture);
        ValueSet.In(3, 2, 1).AppendTo(ref hash);
        Assert.Equal(new byte[] { 1, 3, 1 | 2, 3, 0, 0, 0 }, capture.WrittenSpan[..7].ToArray());
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
    }

    private const ulong GoldenUnrestricted = 5325612620354781436;
    private const ulong GoldenIn123 = 3309352387311931127;
    private const ulong GoldenNotCanceledOrEmpty = 14392826201020754647;
    private const ulong GoldenWords = 17252220686373307078;

    private static ulong Hash(ValueSet<int> filter) => Hash<ValueSet<int>, int>(filter);

    private static ulong Hash(ValueSet<Money> filter) => Hash<ValueSet<Money>, Money>(filter);

    private static ulong Hash<TFilter, TValue>(TFilter filter) where TFilter : struct, IFilter<TFilter, TValue>
    {
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var small = ValueSet.In(1, 5, 9);
        var large = ValueSet.NotIn(Evens);
        var words = ValueSet.In("a", "b", "c");
        var status = ValueSet.NotIn(SetStatus.Canceled);
        var sparse = ValueSet.In(SparseCode.High);
        var money = ValueSet.In([.. Enumerable.Range(1, 20).Select(i => new Money(i))]);
        var amounts = new[] { new Money(5), new Money(50), Usd100 };
        string[] texts = ["a", "x"];
        // Tier-0 code may allocate where the optimized code the JIT installs a little later does not (09 §3).
        long allocated = -1;
        var count = 0;
        for (var round = 0; round < 30 && allocated != 0; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 20_000; i++)
            {
                if (small.Matches(i & 15)) count++;
                if (large.Matches(i & 63)) count++;
                if (words.Matches(texts[i & 1])) count++;
                if (status.Matches((SetStatus)(i % 3))) count++;
                if (sparse.Matches((SparseCode)(i & 1023))) count++;
                if (money.Matches(amounts[i % 3])) count++;
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (allocated != 0) Thread.Sleep(100);
        }
        Assert.Equal(0, allocated);
        Assert.True(count > 0);
    }
}
