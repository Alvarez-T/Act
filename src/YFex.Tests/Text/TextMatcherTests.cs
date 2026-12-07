using YFex.Text;

namespace YFex.Tests.Text;

/// <summary>Token matching, scoring and match ranges shared by Search, the UI and the filters (⚑LB41, filters ⚑FL18).</summary>
public class TextMatcherTests
{
    [Fact]
    public void Tokenize_folds_and_splits_on_white_space() =>
        Assert.Equal(["sao", "paulo"], TextMatcher.Tokenize("  São   PAULO "));

    [Fact]
    public void Every_token_must_match()
    {
        Assert.False(TextMatcher.TryScore(TextMatcher.Tokenize("cust xyz"), "customer.since", out var score));
        Assert.Equal(0, score);
    }

    [Fact]
    public void A_word_start_after_punctuation_beats_inside_a_word()
    {
        var tokens = TextMatcher.Tokenize("si");
        TextMatcher.TryScore(tokens, "customer.since", out var wordStart);
        TextMatcher.TryScore(tokens, "customersince", out var inside);
        Assert.True(wordStart > inside);
    }

    [Fact]
    public void The_best_occurrence_counts_not_the_first()
    {
        var matches = new List<MatchRange>();
        // "in" occurs inside "since" first, then at the start of "invoices".
        Assert.True(TextMatcher.TryScore(["in"], "since invoices", out var score, matches));
        Assert.Equal(TextMatcher.WordStartScore / TextMatcher.WholeScore, score, 6);
        Assert.Equal([new MatchRange(6, 2)], matches);
    }

    [Fact]
    public void Whole_candidate_scores_one() =>
        Assert.True(TextMatcher.TryScore(["total"], "total", out var score) && score == 1);

    [Fact]
    public void Ranges_point_into_the_original_text_sorted_and_merged()
    {
        const string display = "Customer › Since";
        var matches = new List<MatchRange>();
        Assert.True(TextMatcher.TryScore(TextMatcher.Tokenize("si cust custo"), TextFolding.FoldKeepingPositions(display),
            out _, matches));
        Assert.Equal([new MatchRange(0, 5), new MatchRange(11, 2)], matches);
        Assert.Equal("Custo", display[..5]);
        Assert.Equal("Si", display.Substring(11, 2));
    }

    [Fact]
    public void A_miss_leaves_the_given_list_as_it_was()
    {
        var matches = new List<MatchRange> { new(1, 1) };
        Assert.False(TextMatcher.TryScore(["cust", "nope"], "customer", out _, matches));
        Assert.Equal([new MatchRange(1, 1)], matches);
    }

    [Theory]
    [InlineData("joão silva", "Silva, João", true)]
    [InlineData("silva joao", "João da Silva", true)]
    [InlineData("joao souza", "João da Silva", false)]
    [InlineData("   ", "João", false)]
    [InlineData("joao", "", false)]
    public void Matches_answers_as_try_score_does(string query, string candidate, bool expected)
    {
        var tokens = TextMatcher.Tokenize(query);
        var folded = TextFolding.FoldKeepingPositions(candidate);
        Assert.Equal(expected, TextMatcher.Matches(tokens, folded));
        Assert.Equal(TextMatcher.TryScore(tokens, folded, out _), TextMatcher.Matches(tokens, folded));
    }

    [Fact]
    public void Matches_skips_empty_tokens() =>
        Assert.True(TextMatcher.Matches(["", "sil"], "silva"));

    [Fact]
    public void Matches_allocates_nothing()
    {
        string[] tokens = ["joao", "silva"];
        const string candidate = "silva, joao";
        for (var i = 0; i < 10_000; i++) TextMatcher.Matches(tokens, candidate);   // tier-0 JIT allocates
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++) TextMatcher.Matches(tokens, candidate);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
