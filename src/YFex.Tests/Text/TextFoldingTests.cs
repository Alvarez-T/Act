using YFex.Text;

namespace YFex.Tests.Text;

/// <summary>Accent and case folding shared by Search, the UI and the filters (⚑DG71, filters ⚑FL18).</summary>
public class TextFoldingTests
{
    [Theory]
    [InlineData("São Paulo", "sao paulo")]
    [InlineData("CANCELÁR", "cancelar")]
    [InlineData("Ação Çedilha", "acao cedilha")]
    [InlineData("İstanbul", "istanbul")]
    [InlineData("Øster Łódź Đakovo Ħamrun ı", "oster lodz dakovo hamrun i")]
    [InlineData("Straße Æsir Œuvre ﬁnance", "straße æsir œuvre ﬁnance")]
    [InlineData("", "")]
    public void Fold_lowercases_and_drops_accents(string input, string expected) =>
        Assert.Equal(expected, TextFolding.Fold(input));

    /// <summary>The fold a folded database column stores (filters ⚑FL145): marks dropped, so decomposed text folds as precomposed.</summary>
    [Theory]
    [InlineData("São Paulo", "sao paulo")]
    [InlineData("Café", "cafe")]
    [InlineData("ÅNGSTRÖM", "angstrom")]
    public void Fold_for_matching_as_a_string_equals_the_span_fold(string input, string expected)
    {
        Assert.Equal(expected, TextFolding.FoldForMatching(input));
        Span<char> buffer = stackalloc char[input.Length];
        Assert.Equal(expected, buffer[..TextFolding.FoldForMatching(input, buffer)].ToString());
    }

    [Fact]
    public void Fold_for_matching_keeps_null_and_returns_the_same_string_when_nothing_changes()
    {
        Assert.Null(TextFolding.FoldForMatching((string?)null));
        const string folded = "already folded";
        Assert.Same(folded, TextFolding.FoldForMatching(folded));
        Assert.Throws<ArgumentException>(() => TextFolding.FoldForMatching("abc", new char[2]));
    }

    [Fact]
    public void Folding_keeping_positions_keeps_the_length_and_agrees_with_fold_on_precomposed_text()
    {
        const string text = "Paraná, São JOÃO 10, İstanbul, Øster, Straße";
        var folded = TextFolding.FoldKeepingPositions(text);
        Assert.Equal(text.Length, folded.Length);
        Assert.Equal(TextFolding.Fold(text), folded);
        Assert.Equal(text.IndexOf("São", StringComparison.Ordinal), folded.IndexOf("sao", StringComparison.Ordinal));
    }

    [Fact]
    public void Fold_char_agrees_with_fold_on_every_character()
    {
        // A character that decomposes into more than one letter (a Hangul syllable, Bengali U+09CB) stays as it is in
        // FoldChar, as Fold composes it back (filters FL-P1 step 5).
        for (var c = (char)0; c < char.MaxValue; c++)
        {
            if (char.IsSurrogate(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
            var whole = TextFolding.Fold(c.ToString());
            if (whole.Length != 1) continue;   // decomposes into more than one base letter (Fold keeps them all)
            Assert.True(whole[0] == TextFolding.FoldChar(c), $"U+{(int)c:X4}: Fold '{whole}', FoldChar '{TextFolding.FoldChar(c)}'");
        }
    }

    [Theory]
    [InlineData("한국어")]
    [InlineData("대한민국")]
    [InlineData("ো")]
    public void Characters_of_several_letters_fold_whole(string text)
    {
        Assert.Equal(TextFolding.Fold(text), TextFolding.FoldKeepingPositions(text));
        Assert.Equal('한', TextFolding.FoldChar('한'));   // not its first jamo U+1112
    }

    [Fact]
    public void A_lone_combining_mark_stays_in_place()
    {
        var text = "áb";   // "a" + combining acute + "b"
        Assert.Equal(3, TextFolding.FoldKeepingPositions(text).Length);
        Assert.Equal("ab", TextFolding.Fold(text));
    }

    [Fact]
    public void Text_with_emoji_folds_without_throwing_and_keeps_the_surrogates()
    {
        const string text = "Olá 👋 João";
        var folded = TextFolding.FoldKeepingPositions(text);
        Assert.Equal("ola 👋 joao", folded);
        Assert.Equal("ola 👋 joao", TextFolding.Fold(text));
    }

    [Fact]
    public void A_lone_surrogate_folds_without_throwing()
    {
        var text = "Á\uD83Db";   // half of a pair
        Assert.Equal("a\uD83Db", TextFolding.Fold(text));
        Assert.Equal("a\uD83Db", TextFolding.FoldKeepingPositions(text));
    }

    [Fact]
    public void Folding_into_a_buffer_writes_the_same_characters()
    {
        const string text = "Ação São";
        Span<char> buffer = stackalloc char[16];
        TextFolding.FoldKeepingPositions(text, buffer);
        Assert.Equal(TextFolding.FoldKeepingPositions(text), buffer[..text.Length].ToString());
    }

    [Fact]
    public void Folding_into_a_short_buffer_throws()
    {
        var buffer = new char[2];
        Assert.Throws<ArgumentException>(() => TextFolding.FoldKeepingPositions("abc", buffer));
    }

    [Fact]
    public void Folding_into_a_buffer_allocates_nothing()
    {
        const string text = "Paraná, São JOÃO 10, İstanbul";
        var buffer = new char[text.Length];
        for (var i = 0; i < 10_000; i++) TextFolding.FoldKeepingPositions(text, buffer);   // tier-0 JIT allocates
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++) TextFolding.FoldKeepingPositions(text, buffer);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
