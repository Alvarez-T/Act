using System.Text;
using System.Text.Json;
using YFex.Filters;
using YFex.Helpers;

namespace YFex.Tests.Filters;

/// <summary>Presence filter, the empties model shared by every filter type (filters ⚑FL4, ⚑FL23, 01 §9, 02 §4).</summary>
public class EmptyMatchTests
{
    private static readonly EmptyMatch[] All = [EmptyMatch.Any, EmptyMatch.Empty, EmptyMatch.NotEmpty, EmptyMatch.Nothing];

    [Fact]
    public void Default_is_no_filter()
    {
        EmptyMatch none = default;
        Assert.True(none.IsUnrestricted);
        Assert.Equal(EmptyMatch.Any, none);
        Assert.Equal(EmptyMatch.Unrestricted, none);
        Assert.True(((IValueObject)none).IsEmpty);
        Assert.Equal("", none.ToString());
    }

    [Theory]
    [InlineData(0, true, true)]
    [InlineData(1, false, true)]
    [InlineData(2, true, false)]
    [InlineData(3, false, false)]
    public void Matches_by_presence(int which, bool present, bool empty)
    {
        var filter = All[which];
        Assert.Equal(present, filter.Matches(hasValue: true));
        Assert.Equal(empty, filter.Matches(hasValue: false));
        Assert.Equal(empty, filter.AcceptsEmpty);
        Assert.Equal(!present && !empty, filter.AllowsNothing);
    }

    [Fact]
    public void Filter_shortcuts_are_the_empty_match_values()
    {
        Assert.Equal(EmptyMatch.Empty, Filter.Empty);
        Assert.Equal(EmptyMatch.NotEmpty, Filter.NotEmpty);
    }

    [Fact]
    public void Algebra_laws_hold_for_every_pair()
    {
        foreach (var a in All)
        {
            Assert.Equal(a, a & a);
            Assert.True((a & !a).AllowsNothing);
            Assert.True((a | !a).IsUnrestricted);
            Assert.Equal(a, !!a);
            Assert.Equal(a, a & EmptyMatch.Unrestricted);
            Assert.True(EmptyMatch.TryIntersect(a, a, out var self) && self == a);
            foreach (var b in All)
            {
                Assert.Equal(a & b, b & a);
                Assert.Equal(a.Covers(b), (a & b) == b);
                Assert.True(EmptyMatch.TryIntersect(a, b, out var both) && both == (a & b));
                foreach (var hasValue in new[] { true, false })
                {
                    Assert.Equal(a.Matches(hasValue) && b.Matches(hasValue), (a & b).Matches(hasValue));
                    Assert.Equal(a.Matches(hasValue) || b.Matches(hasValue), (a | b).Matches(hasValue));
                }
            }
        }
    }

    [Fact]
    public void Empty_and_not_empty_allow_nothing() =>
        Assert.Equal(EmptyMatch.Nothing, Filter.Empty & Filter.NotEmpty);

    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "empty")]
    [InlineData(2, "!empty")]
    [InlineData(3, "nothing")]
    public void Text_round_trips_in_utf16_and_utf8(int which, string text)
    {
        var filter = All[which];
        Assert.Equal(text, filter.ToString());
        Assert.Equal(filter, EmptyMatch.Parse(text, null));

        Span<char> chars = stackalloc char[16];
        Assert.True(filter.TryFormat(chars, out var written, default, null));
        Assert.Equal(text, chars[..written].ToString());

        Span<byte> bytes = stackalloc byte[16];
        Assert.True(filter.TryFormat(bytes, out var byteCount, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(bytes[..byteCount]));
        Assert.Equal(filter, EmptyMatch.Parse(bytes[..byteCount], null));
    }

    [Theory]
    [InlineData("  EMPTY ")]
    [InlineData("Empty")]
    public void Parsing_ignores_case_and_white_space(string text)
    {
        Assert.Equal(EmptyMatch.Empty, EmptyMatch.Parse(text, null));
        Assert.Equal(EmptyMatch.Empty, EmptyMatch.Parse(Encoding.UTF8.GetBytes(text), null));
    }

    [Theory]
    [InlineData("present")]
    [InlineData("!!empty")]
    [InlineData("0")]
    public void Unknown_text_does_not_parse(string text)
    {
        Assert.False(EmptyMatch.TryParse(text, null, out _));
        Assert.False(EmptyMatch.TryParse(Encoding.UTF8.GetBytes(text), null, out _));
        Assert.Throws<FormatException>(() => EmptyMatch.Parse(text, null));
    }

    [Fact]
    public void A_short_destination_does_not_format()
    {
        Span<char> chars = stackalloc char[3];
        Assert.False(EmptyMatch.Nothing.TryFormat(chars, out var written, default, null));
        Assert.Equal(0, written);
    }

    public sealed record InvoiceSearch(EmptyMatch Attachment = default);

    // The shapes every filter type writes for the empties bit (⚑FL89).
    [Theory]
    [InlineData(0, "null")]
    [InlineData(1, """{"empty":"only"}""")]
    [InlineData(2, """{"empty":false}""")]
    [InlineData(3, """{"nothing":true}""")]
    public void Json_round_trips(int which, string json)
    {
        var filter = All[which];
        Assert.Equal(json, JsonSerializer.Serialize(filter));
        Assert.Equal(filter, JsonSerializer.Deserialize<EmptyMatch>(json));

        var record = new InvoiceSearch(filter);
        Assert.Equal(record, JsonSerializer.Deserialize<InvoiceSearch>(JsonSerializer.Serialize(record)));
    }

    [Fact]
    public void A_missing_property_is_no_filter() =>
        Assert.Equal(EmptyMatch.Any, JsonSerializer.Deserialize<InvoiceSearch>("{}")!.Attachment);

    [Theory]
    [InlineData(1, "\"empty\"")]
    [InlineData(2, "\"present\"")]
    [InlineData(3, "\"nothing\"")]
    [InlineData(0, """{"empty":true}""")]
    public void Json_before_FL89_still_reads(int which, string json)
        => Assert.Equal(All[which], JsonSerializer.Deserialize<EmptyMatch>(json));

    [Theory]
    [InlineData("\"absent\"")]
    [InlineData("1")]
    [InlineData("{}")]
    [InlineData("""{"present":true}""")]
    [InlineData("""{"empty":"only","nothing":true}""")]
    public void Unknown_json_is_refused(string json)
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<EmptyMatch>(json));
        Assert.Equal(FilterProblem.Malformed, e.Problem);
    }

    [Fact]
    public void Terms_carry_the_empties_bit()
    {
        Assert.Equal(new FilterTerm.All(true), EmptyMatch.Any.ToTerm());
        Assert.Equal(new FilterTerm.Nothing(true), EmptyMatch.Empty.ToTerm());
        Assert.Equal(new FilterTerm.All(false), EmptyMatch.NotEmpty.ToTerm());
        Assert.Equal(new FilterTerm.Nothing(false), EmptyMatch.Nothing.ToTerm());
        Assert.Same(EmptyMatch.Empty.ToTerm(), EmptyMatch.Empty.ToTerm());
    }

    [Fact]
    public void Hashes_differ_per_value_and_are_stable()
    {
        var hashes = new ulong[4];
        for (var i = 0; i < 4; i++)
        {
            var hash = StableHash64.Create();
            All[i].AppendTo(ref hash);
            hashes[i] = hash.Finish();
        }
        Assert.Equal(4, hashes.Distinct().Count());
        // Golden values: a change here changes persisted cache keys and saved-view hashes (FilterHash.FormatVersion).
        Assert.Equal([GoldenAny, GoldenEmpty, GoldenNotEmpty, GoldenNothing], hashes);
        // The input is the format version, the type tag and what is rejected, one byte each (XXH64, seed 0).
        for (byte rejects = 0; rejects < 4; rejects++)
            Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64([1, 1, rejects]), hashes[rejects]);
    }

    private const ulong GoldenAny = 1576206301845575905;
    private const ulong GoldenEmpty = 4863286068423391986;
    private const ulong GoldenNotEmpty = 10001538629192444835;
    private const ulong GoldenNothing = 10584293679068590919;

    [Fact]
    public void Canonical_is_itself()
    {
        foreach (var a in All) Assert.Equal(a, a.Canonical());
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var filter = Filter.NotEmpty;
        var count = 0;
        for (var i = 0; i < 10_000; i++) if (filter.Matches((i & 1) == 0)) count++;   // tier-0 JIT allocates
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++) if (filter.Matches((i & 1) == 0)) count++;
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(count > 0);
    }

    [Fact]
    public void A_switch_over_terms_names_every_kind()
    {
        // Compiles only while FilterTerm has exactly these kinds (CS8509 is an error in core, not here; the switch
        // documents the closed set for projections).
        static string Kind(FilterTerm term) => term switch
        {
            FilterTerm.All => "all",
            FilterTerm.Nothing => "nothing",
            FilterTerm.Range => "range",
            FilterTerm.In => "in",
            FilterTerm.Text => "text",
            FilterTerm.AnyOf => "any of",
            FilterTerm.Local => "local",
        };
        Assert.Equal("all", Kind(EmptyMatch.Any.ToTerm()));
        Assert.Equal("nothing", Kind(EmptyMatch.Nothing.ToTerm()));
    }
}
