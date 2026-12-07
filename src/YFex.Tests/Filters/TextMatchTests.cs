using System.Buffers;
using System.Text;
using System.Text.Json;
using YFex.Diagnostics;
using YFex.Filters;
using YFex.Helpers;
using YFex.Text;

namespace YFex.Tests.Filters;

/// <summary>Text filters: contains, starts, ends, equals, words, folded (filters ⚑FL17, ⚑FL18, ⚑FL83, 02 §3, 05 §2).</summary>
public class TextMatchTests
{
    private static readonly char Tilde = (char)0x0303;   // combining tilde: decomposed text
    private static readonly string SaoDecomposed = "Sa" + Tilde + "o Paulo";

    // Candidates of the brute-force laws: accents, decomposed text, İ, ø, ß, emoji, Hangul, markers, empties.
    private static readonly string?[] Corpus =
    [
        null, "", "Silva", "silva", "SILVA", "João da Silva", "Silva, João", "Joao", "João Santos", "São Paulo", SaoDecomposed,
        "sao paulo", "São Paulo SP", "NF-1", "NF-12", "nf-1", "NF", "İstanbul", "istanbul", "Øster", "oster", "Straße",
        "strasse", "a😀b", "한국어", "teste", "Teste 1", "sil", "Silvana", "Paulo Silva", "x", "y", "xy", "y x", "50% off",
        "a_b", "*star", "=eq", "!bang", "a|b", "ab", "ac", "abc", "jo", new string('a', 300) + "Silva",
    ];

    // The sample filters of the algebra laws.
    private static readonly TextMatch[] Samples =
    [
        default, TextMatch.Nothing, Filter.Empty, Filter.NotEmpty,
        TextMatch.Contains("silva"), TextMatch.Contains("sil"), TextMatch.Contains("SILVA", TextFold.Exact),
        TextMatch.Contains("Silva", TextFold.Exact), TextMatch.Contains("silva", TextFold.IgnoreCase), TextMatch.Contains("são"),
        TextMatch.Contains("São", TextFold.IgnoreCase), TextMatch.StartsWith("nf"), TextMatch.StartsWith("NF-1"),
        TextMatch.StartsWith("NF", TextFold.Exact), TextMatch.StartsWith("ab"), TextMatch.StartsWith("ac"),
        TextMatch.EndsWith("silva"), TextMatch.EndsWith("a"), TextMatch.EqualTo("sao paulo"), TextMatch.EqualTo("x"),
        TextMatch.EqualTo("silva"), TextMatch.EqualTo("Silva", TextFold.Exact), TextMatch.Words("joão silva"),
        TextMatch.Words("silva"), TextMatch.Words("jo silva"), TextMatch.Words("x y", TextFold.Exact), !TextMatch.Contains("silva"),
        !TextMatch.Contains("sil"), TextMatch.Parse("!silva", null), TextMatch.Contains("teste").OrEmpty(),
        !TextMatch.EqualTo("x"), !TextMatch.StartsWith("nf"), TextMatch.Parse("!=x", null), TextMatch.Contains("x"),
        TextMatch.Contains("y"), TextMatch.Contains("😀"), TextMatch.Contains("한국"), TextMatch.Contains("oster"),
        TextMatch.Contains("strasse"), TextMatch.Contains("a|b"),
    ];

    [Fact]
    public void Default_is_no_filter()
    {
        TextMatch none = default;
        Assert.True(none.IsUnrestricted);
        Assert.True(none.AcceptsEmpty);
        Assert.False(none.AllowsNothing);
        Assert.False(none.IsNegated);
        Assert.Equal(TextMatchMode.Contains, none.Mode);
        Assert.Equal(TextFold.Folded, none.Fold);
        Assert.Equal("", none.Text);
        Assert.Equal(TextMatch.Unrestricted, none);
        Assert.True(((IValueObject)none).IsEmpty);
        Assert.True(none.Matches("anything"));
        Assert.True(none.Matches((string?)null));
        Assert.Equal("", none.ToString());
        Assert.Equal(FilterProblem.None, none.Check());
    }

    [Fact]
    public void No_text_is_no_filter()
    {
        Assert.True(TextMatch.Contains(null).IsUnrestricted);
        Assert.True(TextMatch.StartsWith("").IsUnrestricted);
        Assert.True(TextMatch.Words("  \t ").IsUnrestricted);
        Assert.True(TextMatch.EqualTo(Tilde.ToString()).IsUnrestricted);   // folds to nothing
        TextMatch fromNull = (string?)null;
        TextMatch fromEmpty = "";
        Assert.True(fromNull.IsUnrestricted && fromEmpty.IsUnrestricted);
        Assert.Throws<ArgumentOutOfRangeException>(() => TextMatch.Create((TextMatchMode)9, "x"));
        Assert.Throws<ArgumentOutOfRangeException>(() => TextMatch.Create(TextMatchMode.Contains, "x", (TextFold)3));
    }

    [Fact]
    public void A_string_converts_to_contains_folded_taken_literally()
    {
        TextMatch name = "  sao paulo ";
        Assert.Equal(TextMatchMode.Contains, name.Mode);
        Assert.Equal(TextFold.Folded, name.Fold);
        Assert.Equal("sao paulo", name.Text);   // trimmed
        Assert.False(name.AcceptsEmpty);
        Assert.True(name.Matches("São Paulo"));

        TextMatch marker = "=silva";              // never parsed: contains "=silva"
        Assert.Equal(TextMatchMode.Contains, marker.Mode);
        Assert.False(marker.Matches("silva"));
        Assert.True(marker.Matches("a=Silva"));
    }

    [Theory]
    [InlineData(TextMatchMode.Contains, "sao paulo", "São Paulo", true)]
    [InlineData(TextMatchMode.Contains, "SAO", "são", true)]
    [InlineData(TextMatchMode.Contains, "são", "SAO PAULO", true)]
    [InlineData(TextMatchMode.Contains, "istanbul", "İstanbul", true)]
    [InlineData(TextMatchMode.Contains, "İST", "istanbul", true)]
    [InlineData(TextMatchMode.Contains, "oster", "Øster", true)]
    [InlineData(TextMatchMode.Contains, "lodz", "Łódź", true)]
    [InlineData(TextMatchMode.Contains, "strasse", "Straße", false)]     // ß stays one letter (02 §3)
    [InlineData(TextMatchMode.Contains, "straße", "STRAßE", true)]
    [InlineData(TextMatchMode.Contains, "finance", "ﬁnance", false)]     // ligatures stay
    [InlineData(TextMatchMode.Contains, "😀", "a😀b", true)]
    [InlineData(TextMatchMode.Contains, "a😀", "xa😀b", true)]
    [InlineData(TextMatchMode.Contains, "한국", "한국어", true)]
    [InlineData(TextMatchMode.Contains, "ᄒ", "한국어", false)]            // a syllable is not its first jamo
    [InlineData(TextMatchMode.Contains, "50%", "50% off", true)]
    [InlineData(TextMatchMode.Contains, "a_b", "axb", false)]           // no wildcards
    [InlineData(TextMatchMode.StartsWith, "nf", "NF-1", true)]
    [InlineData(TextMatchMode.StartsWith, "nf-1", "NF", false)]
    [InlineData(TextMatchMode.StartsWith, "1", "NF-1", false)]
    [InlineData(TextMatchMode.EndsWith, "silva", "João da Silva", true)]
    [InlineData(TextMatchMode.EndsWith, "joao", "João da Silva", false)]
    [InlineData(TextMatchMode.Equals, "sao paulo", "São Paulo", true)]
    [InlineData(TextMatchMode.Equals, "sao paulo", "São Paulo SP", false)]
    [InlineData(TextMatchMode.Equals, "SAO", "são", true)]
    [InlineData(TextMatchMode.Words, "joão silva", "Silva, João", true)]
    [InlineData(TextMatchMode.Words, "joão silva", "João Santos", false)]
    [InlineData(TextMatchMode.Words, "sil jo", "João da Silva", true)]
    [InlineData(TextMatchMode.Words, "nf 12", "NF-12", true)]
    public void Each_mode_matches_folded_text(TextMatchMode mode, string text, string candidate, bool expected)
    {
        var filter = TextMatch.Create(mode, text);
        Assert.Equal(expected, filter.Matches(candidate));
        Assert.Equal(expected, filter.Matches(candidate.AsSpan()));
        Assert.Equal(!expected, (!filter).Matches(candidate));
    }

    [Fact]
    public void Decomposed_text_matches_as_its_precomposed_form()
    {
        Assert.True(TextMatch.Contains("sao").Matches(SaoDecomposed));
        Assert.True(TextMatch.EqualTo("São Paulo").Matches(SaoDecomposed));
        Assert.True(TextMatch.Contains(SaoDecomposed).Matches("são paulo"));
        Assert.Equal(TextMatch.Contains("São Paulo"), TextMatch.Contains(SaoDecomposed));
        Assert.True(TextMatch.Words("sao paulo").Matches(SaoDecomposed));
    }

    [Fact]
    public void Long_fields_fold_into_a_pooled_buffer()
    {
        var text = new string('x', 5000) + "São Paulo";
        Assert.True(TextMatch.EndsWith("sao paulo").Matches(text));
        Assert.True(TextMatch.Words("paulo sao xxx").Matches(text));
        Assert.False(TextMatch.Contains("rio").Matches(text));
        Assert.True(TextMatch.Contains("São", TextFold.Exact).Matches(text));
        Assert.True(TextMatch.Contains("SÃO", TextFold.IgnoreCase).Matches(text));
    }

    [Theory]
    [InlineData(TextFold.IgnoreCase, "são", "SÃO PAULO", true)]
    [InlineData(TextFold.IgnoreCase, "sao", "São Paulo", false)]       // accents count
    [InlineData(TextFold.IgnoreCase, "SILVA", "silva", true)]
    [InlineData(TextFold.Exact, "Silva", "João da Silva", true)]
    [InlineData(TextFold.Exact, "silva", "João da Silva", false)]
    [InlineData(TextFold.Exact, "Joao", "João", false)]
    public void Folds_decide_whether_case_and_accents_count(TextFold fold, string text, string candidate, bool expected)
    {
        Assert.Equal(expected, TextMatch.Contains(text, fold).Matches(candidate));
        Assert.Equal(fold, TextMatch.Contains(text, fold).Fold);
    }

    [Fact]
    public void Words_is_the_matcher_of_search_and_the_grid()
    {
        var words = TextMatch.Words("joão  silva");
        Assert.Equal("joão  silva", words.Text);
        foreach (var candidate in Corpus)
        {
            if (string.IsNullOrEmpty(candidate)) continue;
            var expected = TextMatcher.Matches(TextMatcher.Tokenize("joão silva"), TextFolding.Fold(candidate));
            Assert.Equal(expected, words.Matches(candidate));
        }
        Assert.True(TextMatch.Words("x y", TextFold.Exact).Matches("y x"));
        Assert.False(TextMatch.Words("X y", TextFold.Exact).Matches("y x"));
    }

    [Fact]
    public void Empty_fields_pass_by_the_empties_bit()
    {
        var silva = TextMatch.Contains("silva");
        Assert.False(silva.AcceptsEmpty);
        Assert.False(silva.Matches((string?)null));
        Assert.False(silva.Matches(""));
        Assert.True(silva.OrEmpty().Matches(""));
        Assert.True(silva.OrEmpty().Matches("Silva"));
        Assert.Equal(silva, silva.OrEmpty().WithoutEmpty());

        TextMatch empty = Filter.Empty;
        Assert.True(empty.Matches((string?)null));
        Assert.False(empty.Matches("x"));
        TextMatch present = Filter.NotEmpty;
        Assert.False(present.Matches(""));
        Assert.True(present.Matches("x"));
        Assert.True(TextMatch.Nothing.AllowsNothing);
        Assert.False(TextMatch.Nothing.Matches("x") || TextMatch.Nothing.Matches(""));
    }

    [Fact]
    public void Not_is_the_complement_with_the_empties_bit()
    {
        var notTeste = !TextMatch.Contains("teste");
        Assert.True(notTeste.IsNegated);
        Assert.True(notTeste.AcceptsEmpty);   // ⚑FL83: what contains rejected passes, empty fields included
        Assert.True(notTeste.Matches(""));
        Assert.True(notTeste.Matches("Silva"));
        Assert.False(notTeste.Matches("Teste 1"));

        var typed = TextMatch.Parse("!teste", null);   // the text and JSON "not": negated, empty fields still rejected
        Assert.True(typed.IsNegated);
        Assert.False(typed.AcceptsEmpty);
        Assert.Equal(notTeste, typed.OrEmpty());

        Assert.Equal(TextMatch.Nothing, !default(TextMatch));
        Assert.Equal((TextMatch)Filter.Empty, !(TextMatch)Filter.NotEmpty);
    }

    [Fact]
    public void Complement_laws_hold_on_every_sample()
    {
        foreach (var a in Samples)
        {
            Assert.Equal(a, !!a);
            foreach (var c in Corpus) Assert.Equal(!a.Matches(c), (!a).Matches(c));
        }
    }

    [Fact]
    public void Equal_filters_match_alike_and_canonical_keeps_the_meaning()
    {
        foreach (var a in Samples)
        {
            var canonical = a.Canonical();
            Assert.Equal(a, canonical);
            Assert.Equal(a.GetHashCode(), canonical.GetHashCode());
            Assert.Equal(canonical, canonical.Canonical());
            foreach (var c in Corpus) Assert.Equal(a.Matches(c), canonical.Matches(c));
            foreach (var b in Samples)
            {
                if (a != b) continue;
                foreach (var c in Corpus) Assert.Equal(a.Matches(c), b.Matches(c));
            }
        }
    }

    [Fact]
    public void Equality_is_by_meaning_and_text_keeps_what_was_typed()
    {
        Assert.Equal(TextMatch.Contains("São"), TextMatch.Contains("sao"));
        Assert.Equal("São", TextMatch.Contains("São").Text);
        Assert.Equal("sao", TextMatch.Contains("São").Canonical().Text);
        Assert.Equal(TextMatch.Contains("silva"), TextMatch.Words("silva"));            // one word is contains
        Assert.Equal(TextMatchMode.Words, TextMatch.Words("silva").Mode);
        Assert.Equal(TextMatchMode.Contains, TextMatch.Words("silva").Canonical().Mode);
        Assert.Equal(TextMatch.Words("silva joao"), TextMatch.Words("João jo SILVA silva"));   // sorted, distinct, "jo" inside "joao"
        Assert.Equal("joao silva", TextMatch.Words("João jo SILVA silva").Canonical().Text);
        Assert.Equal("são", TextMatch.Contains("SÃO", TextFold.IgnoreCase).Canonical().Text);
        Assert.Equal("SÃO", TextMatch.Contains("SÃO", TextFold.Exact).Canonical().Text);

        Assert.NotEqual(TextMatch.Contains("silva"), TextMatch.Contains("silva", TextFold.Exact));
        Assert.NotEqual(TextMatch.Contains("silva"), TextMatch.StartsWith("silva"));
        Assert.NotEqual(TextMatch.Contains("silva"), TextMatch.Contains("silva").OrEmpty());
        Assert.NotEqual(TextMatch.Contains("silva"), TextMatch.Parse("!silva", null));
        Assert.NotEqual(TextMatch.Contains("a b"), TextMatch.Words("a b"));
    }

    [Fact]
    public void Intersections_found_are_exact()
    {
        var found = 0;
        foreach (var a in Samples)
        foreach (var b in Samples)
        {
            var ab = TextMatch.TryIntersect(a, b, out var both);
            var ba = TextMatch.TryIntersect(b, a, out var reverse);
            Assert.Equal(ab, ba);
            if (!ab) continue;
            found++;
            foreach (var c in Corpus)
            {
                var expected = a.Matches(c) && b.Matches(c);
                Assert.True(expected == both.Matches(c), $"{a} & {b} = {both} on \"{c}\"");
                Assert.Equal(expected, reverse.Matches(c));
            }
        }
        Assert.True(found > Samples.Length * 8, $"only {found} intersections");
    }

    [Fact]
    public void Intersections_of_text()
    {
        Assert.Equal(TextMatch.Contains("silva"), Intersect(TextMatch.Contains("sil"), TextMatch.Contains("silva")));
        Assert.Equal(TextMatch.Words("joao silva"), Intersect(TextMatch.Contains("silva"), TextMatch.Contains("joão")));
        Assert.Equal(TextMatch.Words("joao silva santos"), Intersect(TextMatch.Words("joão silva"), TextMatch.Contains("santos")));
        Assert.Equal(TextMatch.Nothing, Intersect(TextMatch.StartsWith("ab"), TextMatch.StartsWith("ac")));
        Assert.Equal(TextMatch.Nothing, Intersect(TextMatch.EndsWith("ab"), TextMatch.EndsWith("cb")));
        Assert.Equal(TextMatch.EqualTo("silva"), Intersect(TextMatch.EqualTo("silva"), TextMatch.StartsWith("sil")));
        Assert.Equal(TextMatch.Nothing, Intersect(TextMatch.EqualTo("x"), TextMatch.Contains("y")));
        Assert.Equal(TextMatch.Nothing, Intersect(TextMatch.StartsWith("nf-1"), !TextMatch.StartsWith("nf").WithoutEmpty()));
        Assert.Equal(!TextMatch.Contains("sil"), Intersect(!TextMatch.Contains("sil"), !TextMatch.Contains("silva")));
        Assert.Equal(TextMatch.Contains("silva"), Intersect(TextMatch.Contains("silva").OrEmpty(), TextMatch.Contains("sil")));
        Assert.Equal(TextMatch.Contains("x"), Intersect(default, TextMatch.Contains("x")));
        Assert.Equal((TextMatch)Filter.Empty, Intersect(Filter.Empty, TextMatch.Contains("x").OrEmpty()));

        // Two different searches are kept apart.
        Assert.False(TextMatch.TryIntersect(TextMatch.Contains("x"), TextMatch.StartsWith("y"), out _));
        Assert.False(TextMatch.TryIntersect(TextMatch.Contains("x"), TextMatch.Contains("y", TextFold.Exact), out _));
        Assert.False(TextMatch.TryIntersect(!TextMatch.Contains("x"), !TextMatch.Contains("y"), out _));
        Assert.False(TextMatch.TryIntersect(TextMatch.Contains("a b"), TextMatch.Contains("c"), out _));
    }

    private static TextMatch Intersect(TextMatch a, TextMatch b)
    {
        Assert.True(TextMatch.TryIntersect(a, b, out var result));
        return result;
    }

    [Fact]
    public void Covers_is_sound()
    {
        var covered = 0;
        foreach (var a in Samples)
        {
            Assert.True(a.Covers(a));
            foreach (var b in Samples)
            {
                if (!a.Covers(b)) continue;
                covered++;
                foreach (var c in Corpus)
                    Assert.True(!b.Matches(c) || a.Matches(c), $"{a} covers {b} but rejects \"{c}\"");
                Assert.True(TextMatch.TryIntersect(a, b, out var both));
                Assert.Equal(b, both);
            }
        }
        Assert.True(covered > Samples.Length * 3, $"only {covered} covers");
    }

    [Fact]
    public void Covers_narrows_what_was_typed()
    {
        Assert.True(TextMatch.Contains("sil").Covers(TextMatch.Contains("silva")));          // 05 §2.3
        Assert.True(TextMatch.StartsWith("NF").Covers(TextMatch.StartsWith("NF-1")));
        Assert.True(TextMatch.Contains("sil").Covers(TextMatch.Words("joão silva")));
        Assert.True(TextMatch.Words("silva jo").Covers(TextMatch.Words("joão silva")));
        Assert.True(TextMatch.Words("silva jo").Covers(TextMatch.EqualTo("joão silva")));
        Assert.True(TextMatch.EndsWith("va").Covers(TextMatch.EqualTo("silva")));
        Assert.True(TextMatch.Contains("silva").Covers(TextMatch.Contains("Silva", TextFold.Exact)));      // looser fold
        Assert.True(TextMatch.Contains("silva", TextFold.IgnoreCase).Covers(TextMatch.Contains("Silva", TextFold.Exact)));
        Assert.True(TextMatch.Contains("sao").Covers(TextMatch.Contains("SÃO", TextFold.IgnoreCase)));
        Assert.True((!TextMatch.Contains("silva")).Covers(!TextMatch.Contains("sil")));
        Assert.True(TextMatch.Parse("!silva", null).Covers(TextMatch.EqualTo("joão")));
        Assert.True(default(TextMatch).Covers(TextMatch.Contains("x").OrEmpty()));

        Assert.False(TextMatch.Contains("Silva", TextFold.Exact).Covers(TextMatch.Contains("silva")));    // stricter fold
        Assert.False(TextMatch.Contains("silva").Covers(TextMatch.Contains("sil")));
        Assert.False(TextMatch.StartsWith("nf").Covers(TextMatch.Contains("nf")));
        Assert.False(TextMatch.Contains("x").Covers(TextMatch.Contains("x").OrEmpty()));
        Assert.False(TextMatch.Contains("x").Covers(!TextMatch.Contains("y")));
    }

    [Fact]
    public void A_looser_fold_of_a_stricter_one_is_the_looser_fold()
    {
        // Covers across folds folds the stricter text again: lowercasing first must not change the fold.
        for (var c = (char)0; c < char.MaxValue; c++)
        {
            if (char.IsSurrogate(c)) continue;
            var lower = char.ToLowerInvariant(c);
            Assert.True(TextFolding.FoldChar(lower) == TextFolding.FoldChar(c), $"U+{(int)c:X4}");
        }
    }

    [Theory]
    [InlineData("silva", "silva")]
    [InlineData("=silva", "=silva")]
    [InlineData("silva*", "silva*")]
    [InlineData("*silva", "*silva")]
    [InlineData("*silva*", "silva")]
    [InlineData("~joão silva", "~joão silva")]
    [InlineData("!silva", "!silva")]
    [InlineData("!=nf*:exact|empty", "!=nf%2A:exact|empty")]
    [InlineData("nf*:exact", "nf*:exact")]
    [InlineData("São:case", "São:case")]
    [InlineData("  SILVA:EXACT|EMPTY ", "SILVA:exact|empty")]
    [InlineData("! ~ a b ", "!~a b")]
    [InlineData("%3Dx", "%3Dx")]
    [InlineData("a%7Cb", "a%7Cb")]
    [InlineData("50%25", "50%25")]
    [InlineData("%65mpty", "%65mpty")]
    [InlineData("=%65mpty", "=%65mpty")]
    [InlineData("10%3Aexact", "10%3Aexact")]
    [InlineData("%2A", "%2A")]
    [InlineData("empty", "empty")]
    [InlineData("!EMPTY", "!empty")]
    [InlineData("nothing", "nothing")]
    [InlineData("", "")]
    public void Text_round_trips(string text, string canonicalText)
    {
        var filter = TextMatch.Parse(text, null);
        Assert.Equal(canonicalText, filter.ToString());
        Assert.Equal(filter, TextMatch.Parse(filter.ToString(), null));
        Assert.Equal(filter.ToString(), TextMatch.Parse(filter.ToString(), null).ToString());
    }

    [Fact]
    public void Text_spells_each_filter()
    {
        Assert.Equal("silva", TextMatch.Contains("silva").ToString());
        Assert.Equal("=silva", TextMatch.EqualTo("silva").ToString());
        Assert.Equal("NF*:exact", TextMatch.StartsWith("NF", TextFold.Exact).ToString());
        Assert.Equal("*silva:case", TextMatch.EndsWith("silva", TextFold.IgnoreCase).ToString());
        Assert.Equal("~joão silva", TextMatch.Words("joão silva").ToString());
        Assert.Equal("!teste|empty", (!TextMatch.Contains("teste")).ToString());
        Assert.Equal("silva|empty", TextMatch.Contains("silva").OrEmpty().ToString());
        Assert.Equal("%3Dsilva", TextMatch.Contains("=silva").ToString());
        Assert.Equal("%7Ea%2A", TextMatch.Contains("~a*").ToString());
        Assert.Equal("%2Aa%2A*", TextMatch.StartsWith("*a*").ToString());
        Assert.Equal("!%21x", (!TextMatch.Contains("!x")).WithoutEmpty().ToString());
        Assert.Equal("%6Eothing", TextMatch.Contains("nothing").ToString());
        Assert.Equal("10%3Acase*", TextMatch.StartsWith("10:case").ToString());
        Assert.Equal("10:30", TextMatch.Contains("10:30").ToString());

        foreach (var filter in Samples)
        {
            Assert.Equal(filter, TextMatch.Parse(filter.ToString(), null));
            Assert.Equal(filter.Text, TextMatch.Parse(filter.ToString(), null).Text);
        }
        var odd = TextMatch.Contains("a|b%c=*:exact");
        Assert.Equal(odd.Text, TextMatch.Parse(odd.ToString(), null).Text);
    }

    [Fact]
    public void Utf8_round_trips()
    {
        foreach (var filter in Samples)
        {
            var bytes = new byte[512];
            Assert.True(filter.TryFormat(bytes, out var written, default, null));
            Assert.Equal(Encoding.UTF8.GetBytes(filter.ToString()), bytes[..written]);
            Assert.Equal(filter, TextMatch.Parse(bytes.AsSpan(0, written), null));
        }
        Assert.Equal(TextMatch.Words("joão silva"), TextMatch.Parse("~joão silva"u8, null));
        Assert.False(TextMatch.TryParse([0xFF, 0xFE], null, out _));
        Assert.False(TextMatch.Contains("silva").TryFormat(new byte[3], out _, default, null));
        Assert.False(TextMatch.Contains("silva").TryFormat(new char[3], out _, default, null));

        var longText = new string('é', 900);   // 900 characters, 1 800 bytes: above the stack buffers
        var longFilter = TextMatch.Contains(longText);
        var utf8 = Encoding.UTF8.GetBytes(longFilter.ToString());
        Assert.Equal(longFilter, TextMatch.Parse(utf8, null));
    }

    [Theory]
    [InlineData("=", FilterProblem.Malformed)]
    [InlineData("*", FilterProblem.Malformed)]
    [InlineData("**", FilterProblem.Malformed)]
    [InlineData("!", FilterProblem.Malformed)]
    [InlineData("~   ", FilterProblem.Malformed)]
    [InlineData("|empty", FilterProblem.Malformed)]
    [InlineData(":exact", FilterProblem.Malformed)]
    [InlineData("a%2", FilterProblem.Malformed)]
    [InlineData("a%ZZ", FilterProblem.Malformed)]
    public void Bad_text_is_reported(string text, FilterProblem expected)
    {
        Assert.False(TextMatch.TryParse(text, null, out var result, out var problem));
        Assert.Equal(expected, problem);
        Assert.True(result.IsUnrestricted);
        Assert.Throws<FormatException>(() => TextMatch.Parse(text, null));
    }

    [Fact]
    public void Long_texts_are_reported()
    {
        var limit = new string('a', TextMatch.MaxLength);
        Assert.True(TextMatch.TryParse(limit, null, out _, out _));
        Assert.False(TextMatch.TryParse(limit + "a", null, out _, out var problem));
        Assert.Equal(FilterProblem.TextTooLong, problem);
        Assert.Equal(FilterProblem.TextTooLong, TextMatch.Contains(limit + "a").Check());   // built in code: Check reports
        Assert.Equal(FilterProblem.None, TextMatch.Contains(limit).Check());
        Assert.False(TextMatch.TryParse(Tilde.ToString(), null, out _, out problem));       // folds to nothing
        Assert.Equal(FilterProblem.Malformed, problem);
        Assert.False(TextMatch.TryParse((string?)null, null, out _));
    }

    public sealed record CustomerSearch(TextMatch Name = default, TextMatch Code = default);

    [Fact]
    public void Json_round_trips()
    {
        foreach (var filter in Samples)
        {
            var json = JsonSerializer.Serialize(filter);
            var back = JsonSerializer.Deserialize<TextMatch>(json);
            Assert.Equal(filter, back);
            Assert.Equal(filter.Text, back.Text);
            var record = new CustomerSearch(filter, TextMatch.StartsWith("NF"));
            Assert.Equal(record, JsonSerializer.Deserialize<CustomerSearch>(JsonSerializer.Serialize(record)));
        }
    }

    [Theory]
    [InlineData("null", "")]
    [InlineData("\"\"", "")]
    [InlineData("\"  \"", "")]
    [InlineData("\"silva\"", "silva")]
    [InlineData("""{"contains":"silva"}""", "silva")]
    [InlineData("""{"startsWith":"NF"}""", "NF*")]
    [InlineData("""{"endsWith":"silva","fold":"ignoreCase"}""", "*silva:case")]
    [InlineData("""{"equals":"x","fold":"exact"}""", "=x:exact")]
    [InlineData("""{"fold":"folded","words":"joão silva"}""", "~joão silva")]
    [InlineData("""{"not":{"contains":"teste"}}""", "!teste")]
    [InlineData("""{"not":{"fold":"exact","equals":"X"},"empty":true}""", "!=X:exact|empty")]
    [InlineData("""{"contains":"silva","empty":true}""", "silva|empty")]
    [InlineData("""{"empty":"only"}""", "empty")]
    [InlineData("""{"empty":false}""", "!empty")]
    [InlineData("""{"nothing":true}""", "nothing")]
    [InlineData("""{"empty":true}""", "")]
    public void Json_reads_every_shape(string json, string text)
        => Assert.Equal(TextMatch.Parse(text, null), JsonSerializer.Deserialize<TextMatch>(json));

    [Fact]
    public void Json_writes_the_shortest_shape()
    {
        Assert.Equal("null", JsonSerializer.Serialize(default(TextMatch)));
        Assert.Equal("\"silva\"", JsonSerializer.Serialize(TextMatch.Contains("silva")));
        Assert.Equal("""{"startsWith":"NF","fold":"exact"}""", JsonSerializer.Serialize(TextMatch.StartsWith("NF", TextFold.Exact)));
        using (var words = JsonDocument.Parse(JsonSerializer.Serialize(TextMatch.Words("joão silva"))))
            Assert.Equal("joão silva", words.RootElement.GetProperty("words").GetString());
        Assert.Equal("""{"not":{"contains":"teste"},"empty":true}""", JsonSerializer.Serialize(!TextMatch.Contains("teste")));
        Assert.Equal("""{"equals":"x","empty":true}""", JsonSerializer.Serialize(TextMatch.EqualTo("x").OrEmpty()));
        Assert.Equal("""{"nothing":true}""", JsonSerializer.Serialize(TextMatch.Nothing));
        Assert.Equal("""{"empty":"only"}""", JsonSerializer.Serialize((TextMatch)Filter.Empty));
        Assert.Equal("""{"empty":false}""", JsonSerializer.Serialize((TextMatch)Filter.NotEmpty));
        Assert.Equal(default, JsonSerializer.Deserialize<CustomerSearch>("{}")!.Name);
        Assert.Equal(default, JsonSerializer.Deserialize<CustomerSearch>("""{"Name":null}""")!.Name);
    }

    [Theory]
    [InlineData("""{"contains":"a","startsWith":"b"}""")]
    [InlineData("""{"contains":"a","not":{"contains":"b"}}""")]
    [InlineData("""{"contains":1}""")]
    [InlineData("""{"contains":""}""")]
    [InlineData("""{"not":{"contains":"  "}}""")]
    [InlineData("""{"not":{}}""")]
    [InlineData("""{"not":{"contains":"a","empty":true}}""")]
    [InlineData("""{"not":"a"}""")]
    [InlineData("""{"fold":"exact"}""")]
    [InlineData("""{"contains":"a","fold":"loose"}""")]
    [InlineData("""{"nothing":true,"contains":"a"}""")]
    [InlineData("""{"empty":"only","fold":"exact"}""")]
    [InlineData("""{"like":"a%"}""")]
    [InlineData("""{}""")]
    [InlineData("1")]
    [InlineData("[\"a\"]")]
    public void Invalid_json_is_refused(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<TextMatch>(json));

    [Fact]
    public void Long_json_texts_are_refused()
    {
        var text = new string('a', TextMatch.MaxLength + 1);
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<TextMatch>(JsonSerializer.Serialize(text)));
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<TextMatch>($$"""{"words":"{{text}}"}"""));
    }

    [Fact]
    public void Terms_carry_the_folded_text()
    {
        Assert.Equal(new FilterTerm.All(true), default(TextMatch).ToTerm());
        Assert.Equal(new FilterTerm.All(false), ((TextMatch)Filter.NotEmpty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(true), ((TextMatch)Filter.Empty).ToTerm());
        Assert.Equal(new FilterTerm.Nothing(false), TextMatch.Nothing.ToTerm());

        Assert.Equal(new FilterTerm.Text(TextMatchMode.Contains, TextFold.Folded, "sao paulo", false, false),
            TextMatch.Contains("São Paulo").ToTerm());
        Assert.Equal(new FilterTerm.Text(TextMatchMode.Words, TextFold.Folded, "joao silva", false, false),
            TextMatch.Words("Silva  João jo").ToTerm());
        Assert.Equal(new FilterTerm.Text(TextMatchMode.Contains, TextFold.Folded, "silva", false, false),
            TextMatch.Words("silva").ToTerm());                                                  // one word is contains
        Assert.Equal(new FilterTerm.Text(TextMatchMode.StartsWith, TextFold.IgnoreCase, "são", true, true),
            (!TextMatch.StartsWith("SÃO", TextFold.IgnoreCase)).ToTerm());
        Assert.Equal(new FilterTerm.Text(TextMatchMode.Equals, TextFold.Exact, "50%_x", false, true),
            TextMatch.EqualTo("50%_x", TextFold.Exact).OrEmpty().ToTerm());                     // escaping is the bridge's job
        Assert.Equal(TextMatch.Contains("São").ToTerm(), TextMatch.Contains("sao").ToTerm());
    }

    [Fact]
    public void Hashes_are_canonical_and_stable()
    {
        Assert.Equal(Hash(TextMatch.Contains("São")), Hash(TextMatch.Contains("sao")));
        Assert.Equal(Hash(TextMatch.Words("silva joão")), Hash(TextMatch.Words("João SILVA jo")));
        Assert.Equal(Hash(TextMatch.Words("silva")), Hash(TextMatch.Contains("silva")));
        Assert.NotEqual(Hash(TextMatch.Contains("silva")), Hash(TextMatch.Contains("silva").OrEmpty()));
        Assert.NotEqual(Hash(TextMatch.Contains("silva")), Hash(TextMatch.Parse("!silva", null)));
        Assert.NotEqual(Hash(TextMatch.Contains("silva")), Hash(TextMatch.Contains("silva", TextFold.Exact)));
        Assert.NotEqual(Hash(TextMatch.Contains("silva")), Hash(TextMatch.EqualTo("silva")));
        Assert.NotEqual(Hash(default), Hash<ValueSet<string>, string>(default));
        Assert.NotEqual(Hash(TextMatch.Nothing), Hash<ValueSet<string>, string>(ValueSet<string>.Nothing));

        // Golden values: a change here changes persisted cache keys and saved-view hashes (FilterHash.FormatVersion).
        Assert.Equal(GoldenUnrestricted, Hash(default));
        Assert.Equal(GoldenContainsSilva, Hash(TextMatch.Contains("Silva")));
        Assert.Equal(GoldenNotStartsExactOrEmpty, Hash(!TextMatch.StartsWith("NF", TextFold.Exact)));
        Assert.Equal(GoldenWords, Hash(TextMatch.Words("João Silva")));

        // The stream: format version, the TextMatch tag, the flags (mode, fold, negated, empties), then the folded text
        // with its length.
        var capture = new ArrayBufferWriter<byte>();
        var hash = StableHash64.Create(0, capture);
        TextMatch.Contains("Silva").AppendTo(ref hash);
        byte[] expected = [1, 4, 64, 5, 0, 0, 0, .. Encoding.Unicode.GetBytes("silva")];
        Assert.Equal(expected, capture.WrittenSpan.ToArray());
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());

        capture = new ArrayBufferWriter<byte>();
        hash = StableHash64.Create(0, capture);
        default(TextMatch).AppendTo(ref hash);
        Assert.Equal(new byte[] { 1, 4, 0, 0xFF, 0xFF, 0xFF, 0xFF }, capture.WrittenSpan.ToArray());   // no text: length -1
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
    }

    private const ulong GoldenUnrestricted = 10544143300806478116;
    private const ulong GoldenContainsSilva = 13058797036407074328;
    private const ulong GoldenNotStartsExactOrEmpty = 7108222364358119468;
    private const ulong GoldenWords = 10782640507740709126;

    private static ulong Hash(TextMatch filter) => Hash<TextMatch, string>(filter);

    private static ulong Hash<TFilter, TValue>(TFilter filter) where TFilter : struct, IFilter<TFilter, TValue>
    {
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Logs_write_the_compact_text()
    {
        Assert.Equal("!~joão silva|empty", Logged(!TextMatch.Words("joão silva")));
        var cut = Logged(TextMatch.Contains(new string('x', 600)));
        Assert.Equal(241, cut.Length);
        Assert.EndsWith("…", cut);
    }

    private static string Logged<T>(in T value) where T : ILogValue<T>
    {
        var buffer = new byte[4096];
        var writer = new LogWriter(buffer);
        T.Write(in value, ref writer, 0);
        var reader = new LogFieldReader(writer.Written);
        Assert.True(reader.TryRead(out LogField entry));
        Assert.Equal(LogValueKind.Text, entry.Kind);
        return entry.GetText(out _).ToString();
    }

    [Fact]
    public void Matching_allocates_nothing()
    {
        var contains = TextMatch.Contains("são");
        var starts = TextMatch.StartsWith("NF", TextFold.Exact);
        var ends = TextMatch.EndsWith("SILVA", TextFold.IgnoreCase);
        var equals = !TextMatch.EqualTo("x");
        var words = TextMatch.Words("joão silva");
        string[] texts = ["São Paulo", "NF-1", "João da Silva", SaoDecomposed, "a😀b", new string('a', 300) + "Silva", ""];
        // Tier-0 code may allocate where the optimized code the JIT installs a little later does not (09 §3).
        long allocated = -1;
        var count = 0;
        for (var round = 0; round < 30 && allocated != 0; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 20_000; i++)
            {
                var text = texts[i % texts.Length];
                if (contains.Matches(text)) count++;
                if (starts.Matches(text)) count++;
                if (ends.Matches(text)) count++;
                if (equals.Matches(text.AsSpan())) count++;
                if (words.Matches(text)) count++;
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (allocated != 0) Thread.Sleep(100);
        }
        Assert.Equal(0, allocated);
        Assert.True(count > 0);
    }
}
