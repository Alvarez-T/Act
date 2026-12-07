namespace YFex.Text;

/// <summary>
/// Matches folded text against what a person typed, the same way everywhere: Search providers, the UI's suggestion lists,
/// grid search and the <c>TextMatch.Words</c> filter (filters ⚑FL18). Every query token must occur in the candidate; each
/// scores by its best occurrence: the whole candidate (3) &gt; the start of a word (2) &gt; inside a word (1). A word starts
/// at the beginning or after any character that is not a letter or digit, so "si" starts a word in "customer.since". The
/// score is the sum over tokens divided by the best possible, in [0, 1]. Optionally returns where each token matched,
/// merged and in order, for highlighting (⚑LB41).
/// </summary>
/// <remarks>Fold both sides with <see cref="TextFolding"/> first. Fold the candidate with
/// <see cref="TextFolding.FoldKeepingPositions(string)"/> when the ranges must point into the original text.</remarks>
/// <example><code>
/// var tokens = TextMatcher.Tokenize("cust si");                          // ["cust", "si"]
/// var candidate = TextFolding.FoldKeepingPositions("Customer.Since");    // "customer.since"
/// var ranges = new List&lt;MatchRange&gt;();
/// TextMatcher.TryScore(tokens, candidate, out var score, ranges);       // true, score 0.667, ranges [0,4) [9,11)
/// TextMatcher.Matches(tokens, candidate);                                // true: the yes/no half, no score
/// </code></example>
public static class TextMatcher
{
    /// <summary>Score of a token equal to the whole candidate.</summary>
    public const double WholeScore = 3.0;

    /// <summary>Score of a token found at the start of a word.</summary>
    public const double WordStartScore = 2.0;

    /// <summary>Score of a token found inside a word.</summary>
    public const double InsideScore = 1.0;

    /// <summary>Splits <paramref name="query"/> on white space into folded, non-empty tokens.</summary>
    public static string[] Tokenize(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        var parts = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var tokens = new List<string>(parts.Length);
        foreach (var part in parts)
        {
            var folded = TextFolding.Fold(part);
            if (folded.Length > 0) tokens.Add(folded);
        }
        return [.. tokens];
    }

    /// <summary>
    /// Whether every non-empty folded token occurs in <paramref name="candidateFolded"/> (ordinal): the yes/no half of
    /// <see cref="TryScore(IReadOnlyList{string}, string, out double, List{MatchRange}?)"/>, without the score. Allocates
    /// nothing. <c>false</c> when there is no non-empty token or the candidate is empty, as <c>TryScore</c> answers.
    /// </summary>
    public static bool Matches(IReadOnlyList<string> tokens, ReadOnlySpan<char> candidateFolded)
    {
        if (candidateFolded.IsEmpty) return false;
        var counted = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token.Length == 0) continue;
            if (candidateFolded.IndexOf(token.AsSpan(), StringComparison.Ordinal) < 0) return false;
            counted++;
        }
        return counted > 0;
    }

    /// <summary>
    /// Scores <paramref name="candidateFolded"/> against folded <paramref name="tokens"/>. Returns <c>false</c> when a token
    /// is missing (then <paramref name="score"/> is 0 and <paramref name="matches"/> is left as it was).
    /// </summary>
    /// <param name="matches">When given, the matched runs are added after its current items, sorted and merged.</param>
    public static bool TryScore(IReadOnlyList<string> tokens, string candidateFolded, out double score, List<MatchRange>? matches = null)
    {
        score = 0;
        if (tokens.Count == 0 || string.IsNullOrEmpty(candidateFolded)) return false;

        var start = matches?.Count ?? 0;
        var raw = 0.0;
        var counted = 0;
        foreach (var token in tokens)
        {
            if (token.Length == 0) continue;
            var best = BestOccurrence(candidateFolded, token, out var at);
            if (best == 0)
            {
                if (matches is not null) matches.RemoveRange(start, matches.Count - start);
                return false;
            }
            raw += best;
            counted++;
            matches?.Add(new MatchRange(at, token.Length));
        }
        if (counted == 0) return false;

        score = raw / (counted * WholeScore);
        if (matches is not null) Merge(matches, start);
        return true;
    }

    /// <summary>Scores without recording where tokens matched.</summary>
    public static bool TryScore(IReadOnlyList<string> tokens, string candidateFolded, out double score) =>
        TryScore(tokens, candidateFolded, out score, null);

    private static double BestOccurrence(string candidate, string token, out int at)
    {
        at = -1;
        var best = 0.0;
        var index = candidate.IndexOf(token, StringComparison.Ordinal);
        while (index >= 0)
        {
            var quality = candidate.Length == token.Length ? WholeScore
                : index == 0 || !char.IsLetterOrDigit(candidate[index - 1]) ? WordStartScore
                : InsideScore;
            if (quality > best)
            {
                best = quality;
                at = index;
                if (quality >= WordStartScore) break;   // nothing later can beat a word start (whole needs index 0)
            }
            if (index + 1 >= candidate.Length) break;
            index = candidate.IndexOf(token, index + 1, StringComparison.Ordinal);
        }
        return best;
    }

    // Sorts the runs added after `from` and joins the ones that touch or overlap.
    private static void Merge(List<MatchRange> matches, int from)
    {
        var count = matches.Count - from;
        if (count < 2) return;
        matches.Sort(from, count, Comparer<MatchRange>.Create(static (a, b) => a.Start.CompareTo(b.Start)));
        var write = from;
        for (var read = from + 1; read < matches.Count; read++)
        {
            var current = matches[write];
            var next = matches[read];
            if (next.Start <= current.End)
                matches[write] = new MatchRange(current.Start, Math.Max(current.End, next.End) - current.Start);
            else
                matches[++write] = next;
        }
        matches.RemoveRange(write + 1, matches.Count - write - 1);
    }
}
