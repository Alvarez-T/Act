using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using YFex.Diagnostics;
using YFex.Helpers;
using YFex.Text;

namespace YFex.Filters;

/// <summary>How a <see cref="TextMatch"/> compares its text with a field (filters ⚑FL17, 02 §3).</summary>
public enum TextMatchMode : byte
{
    /// <summary>The text occurs anywhere in the field.</summary>
    Contains,

    /// <summary>The field starts with the text.</summary>
    StartsWith,

    /// <summary>The field ends with the text.</summary>
    EndsWith,

    /// <summary>The field is the text.</summary>
    Equals,

    /// <summary>Every word of the text occurs in the field, in any order (<see cref="TextMatcher.Matches"/>).</summary>
    Words,
}

/// <summary>Whether case and accents count when a <see cref="TextMatch"/> compares (filters ⚑FL17, 02 §3).</summary>
public enum TextFold : byte
{
    /// <summary>Case and accents are ignored (<see cref="TextFolding"/>): "sao paulo" finds "São Paulo". The default.</summary>
    Folded,

    /// <summary>Case is ignored (invariant lowercase), accents count: "sao" does not find "São".</summary>
    IgnoreCase,

    /// <summary>Ordinal: case and accents count.</summary>
    Exact,
}

/// <summary>
/// A filter over text fields: contains, starts with, ends with, equals or all words, folded (case and accents ignored) by
/// default, optionally negated, plus whether an empty field passes (filters ⚑FL17, ⚑FL18, 02 §3). <see langword="default"/>
/// is no filter, and so is a <see langword="null"/>, empty or white-space text. A <see cref="string"/> converts to
/// <see cref="Contains"/>, folded. Every factory rejects empty fields; <see cref="OrEmpty"/> lets them pass.
/// </summary>
/// <remarks>
/// The text is trimmed and folded once, when the filter is built; <see cref="Matches(ReadOnlySpan{char})"/> folds the field
/// into a stack buffer and compares ordinally, allocating nothing. <see cref="TextMatchMode.Words"/> is
/// <see cref="TextMatcher.Matches"/>, the rule of the grid's search box, suggestion lists and Search. Two filters are equal
/// when they match the same values (<c>Contains("São")</c> equals <c>Contains("sao")</c>); <see cref="Text"/> keeps what
/// was typed. Intersection is not closed (two different searches): <see cref="TryIntersect"/> says when it is one filter,
/// and there is no <c>&amp;</c> or <c>|</c>; <c>!</c> is the complement.
/// </remarks>
/// <example><code>
/// public sealed partial record SalesSearch(TextMatch CustomerName = default);
/// new SalesSearch(CustomerName: "sao paulo");                        // contains, finds "São Paulo"
/// new SalesSearch(CustomerName: TextMatch.StartsWith("NF", TextFold.Exact));
/// rows.Where(r =&gt; q.CustomerName.Matches(r.CustomerName));        // null and "" pass only with OrEmpty()
/// </code></example>
[JsonConverter(typeof(TextMatchJsonConverter))]
[UnionCaseJson(
    Keys = [FilterJsonNames.Keys.Contains, FilterJsonNames.Keys.StartsWith, FilterJsonNames.Keys.EndsWith, FilterJsonNames.Keys.EqualTo,
        FilterJsonNames.Keys.Words, FilterJsonNames.Keys.Not, FilterJsonNames.Keys.Fold],
    SharedKeys = [FilterJsonNames.Keys.Empty, FilterJsonNames.Keys.Nothing], Bare = UnionJsonBare.String)]
public readonly partial struct TextMatch : IFilter<TextMatch, string>, ILogValue<TextMatch>
{
    /// <summary>
    /// The longest text a filter read from text or JSON may have (rule <c>filter.text.too-long</c>); a query may set its own
    /// limit (06 §7).
    /// </summary>
    public const int MaxLength = 1000;

    // Fields up to this length fold into a stack buffer; longer ones into a pooled array.
    private const int StackLimit = 256;

    private readonly string? _text;      // as typed, trimmed; null when there is no pattern
    private readonly string? _pattern;   // in the fold's form; Words: the words sorted, distinct, joined by one space
    private readonly string[]? _words;   // Words only: the words of _pattern
    private readonly TextFlags _flags;

    private TextMatch(string? text, string? pattern, string[]? words, TextFlags flags)
    {
        _text = text;
        _pattern = pattern;
        _words = words;
        _flags = flags;
    }

    /// <summary>No filter; equal to <see langword="default"/>.</summary>
    public static TextMatch Unrestricted => default;

    /// <summary>Neither a text nor an empty field passes.</summary>
    public static TextMatch Nothing => new(null, null, null, TextFlags.RejectsPresent | TextFlags.RejectsEmpty);

    /// <summary>How the text is compared; <see cref="TextMatchMode.Contains"/> when there is no text.</summary>
    public TextMatchMode Mode => (TextMatchMode)(_flags & TextFlags.ModeMask);

    /// <summary>Whether case and accents count; <see cref="TextFold.Folded"/> when there is no text.</summary>
    public TextFold Fold => (TextFold)((int)(_flags & TextFlags.FoldMask) >> FoldShift);

    /// <summary>Whether the fields that match the text are the ones that do not pass (not contains…).</summary>
    public bool IsNegated => (_flags & TextFlags.Negated) != 0;

    /// <summary>The text as typed, trimmed; <c>""</c> when the filter has none (no filter, empty, not empty, nothing).</summary>
    public string Text => _text ?? "";

    /// <summary>No filter: every text and every empty field passes.</summary>
    public bool IsUnrestricted => _pattern is null && _flags == 0;

    /// <summary>Neither a text nor an empty field passes.</summary>
    public bool AllowsNothing => _pattern is null && _flags == (TextFlags.RejectsPresent | TextFlags.RejectsEmpty);

    /// <summary>An empty field (<see langword="null"/> or <c>""</c>) passes.</summary>
    public bool AcceptsEmpty => (_flags & TextFlags.RejectsEmpty) == 0;

    bool IValueObject.IsEmpty => IsUnrestricted;

    /// <summary>Contains <paramref name="text"/>. No text is no filter.</summary>
    public static TextMatch Contains(string? text, TextFold fold = TextFold.Folded) => Create(TextMatchMode.Contains, text, fold);

    /// <summary>Starts with <paramref name="text"/>. No text is no filter.</summary>
    public static TextMatch StartsWith(string? text, TextFold fold = TextFold.Folded) => Create(TextMatchMode.StartsWith, text, fold);

    /// <summary>Ends with <paramref name="text"/>. No text is no filter.</summary>
    public static TextMatch EndsWith(string? text, TextFold fold = TextFold.Folded) => Create(TextMatchMode.EndsWith, text, fold);

    /// <summary>Is <paramref name="text"/> (folded by default: "sao paulo" equals "São Paulo"). No text is no filter.</summary>
    public static TextMatch EqualTo(string? text, TextFold fold = TextFold.Folded) => Create(TextMatchMode.Equals, text, fold);

    /// <summary>Every word of <paramref name="text"/> occurs, in any order: "joão silva" finds "Silva, João". No text is no filter.</summary>
    public static TextMatch Words(string? text, TextFold fold = TextFold.Folded) => Create(TextMatchMode.Words, text, fold);

    /// <summary>
    /// The filter for a mode picked at run time (an editor). The text is trimmed; <see langword="null"/>, white space, or a
    /// text that folds to nothing (a lone accent) is no filter. Empty fields do not pass.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> or <paramref name="fold"/> is not defined.</exception>
    public static TextMatch Create(TextMatchMode mode, string? text, TextFold fold = TextFold.Folded)
    {
        if ((uint)mode > (uint)TextMatchMode.Words) throw new ArgumentOutOfRangeException(nameof(mode));
        if ((uint)fold > (uint)TextFold.Exact) throw new ArgumentOutOfRangeException(nameof(fold));
        if (text is null) return default;
        var trimmed = text.AsSpan().Trim();
        if (trimmed.IsEmpty) return default;
        var typed = trimmed.Length == text.Length ? text : trimmed.ToString();
        return Build(mode, fold, typed, TextFlags.RejectsEmpty);
    }

    // Folds typed into the pattern; no pattern left is no filter.
    private static TextMatch Build(TextMatchMode mode, TextFold fold, string typed, TextFlags extra)
    {
        var flags = (TextFlags)mode | (TextFlags)((int)fold << FoldShift) | extra;
        if (mode != TextMatchMode.Words)
        {
            var pattern = Transform(typed, fold);
            return pattern.Length == 0 ? default : new(typed, pattern, null, flags);
        }
        var words = CanonicalWords(SplitWords(typed, fold));
        return words.Length == 0 ? default : new(typed, string.Join(' ', words), words, flags);
    }

    /// <summary>
    /// Whether <paramref name="value"/> passes: <see langword="null"/> and <c>""</c> are empty fields and pass when
    /// <see cref="AcceptsEmpty"/>. Never boxes, allocates or throws.
    /// </summary>
    public bool Matches(in string? value) => value is null ? AcceptsEmpty : Matches(value.AsSpan());

    /// <summary>Whether <paramref name="value"/> passes; an empty span is an empty field. Allocates nothing.</summary>
    public bool Matches(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty) return AcceptsEmpty;
        if (_pattern is null) return (_flags & TextFlags.RejectsPresent) == 0;
        var fold = Fold;
        if (fold == TextFold.Exact) return Test(value) != IsNegated;
        if (value.Length <= StackLimit)
        {
            Span<char> buffer = stackalloc char[StackLimit];
            return Test(buffer[..TransformInto(value, buffer, fold)]) != IsNegated;
        }
        var rented = ArrayPool<char>.Shared.Rent(value.Length);
        try
        {
            return Test(rented.AsSpan(0, TransformInto(value, rented, fold))) != IsNegated;
        }
        finally
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }

    // The mode's test on a field already in the fold's form, before negation.
    private bool Test(ReadOnlySpan<char> value)
    {
        var pattern = _pattern.AsSpan();
        return Mode switch
        {
            TextMatchMode.Contains => value.IndexOf(pattern) >= 0,
            TextMatchMode.StartsWith => value.StartsWith(pattern),
            TextMatchMode.EndsWith => value.EndsWith(pattern),
            TextMatchMode.Equals => value.SequenceEqual(pattern),
            TextMatchMode.Words => TextMatcher.Matches(_words!, value),
            _ => false,
        };
    }

    /// <summary>
    /// Why the filter is not valid (01 §10): <see cref="FilterProblem.TextTooLong"/> above <see cref="MaxLength"/>. Text and
    /// JSON readers refuse such filters; filters built in code are checked here.
    /// </summary>
    public FilterProblem Check() => Text.Length > MaxLength ? FilterProblem.TextTooLong : FilterProblem.None;

    /// <summary>The same filter, and empty fields pass too (01 §9).</summary>
    public TextMatch OrEmpty() => new(_text, _pattern, _words, _flags & ~TextFlags.RejectsEmpty);

    /// <summary>The same filter, and empty fields do not pass.</summary>
    public TextMatch WithoutEmpty() => new(_text, _pattern, _words, _flags | TextFlags.RejectsEmpty);

    /// <summary>
    /// The complement (⚑FL83): a text that matched does not pass and the reverse, and the empties bit flips, so
    /// <c>!TextMatch.Contains("teste")</c> lets empty fields through. Negated without flipping the empties bit is the text
    /// <c>!teste</c> and the JSON <c>{ "not": { "contains": "teste" } }</c>.
    /// </summary>
    public static TextMatch operator !(TextMatch a) => a._pattern is null
        ? new(null, null, null, a._flags ^ (TextFlags.RejectsPresent | TextFlags.RejectsEmpty))
        : new(a._text, a._pattern, a._words, a._flags ^ (TextFlags.Negated | TextFlags.RejectsEmpty));

    // Negated, or not, keeping the empties bit: the reading of "!silva" and of "not".
    internal TextMatch WithNegation() => _pattern is null ? this : new(_text, _pattern, _words, _flags ^ TextFlags.Negated);

    /// <summary><see cref="Contains"/>, folded: the grid's bare value (⚑DG106). The text is taken as it is, never parsed.</summary>
    public static implicit operator TextMatch(string? text) => Contains(text);

    /// <summary><see cref="Filter.Empty"/>, <see cref="Filter.NotEmpty"/>: the target picks the type (01 §9).</summary>
    public static implicit operator TextMatch(EmptyMatch match) => new(null, null, null,
        (match.AcceptsPresent ? 0 : TextFlags.RejectsPresent) | (match.AcceptsEmpty ? 0 : TextFlags.RejectsEmpty));

    public static bool operator ==(TextMatch a, TextMatch b) => a.Equals(b);

    public static bool operator !=(TextMatch a, TextMatch b) => !a.Equals(b);

    /// <summary>The same filter: same canonical mode, fold, negation, empties bit and folded text.</summary>
    public bool Equals(TextMatch other) => CanonicalFlags == other.CanonicalFlags && string.Equals(_pattern, other._pattern, StringComparison.Ordinal);

    public override bool Equals([NotNullWhen(true)] object? obj) => obj is TextMatch other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(CanonicalFlags, _pattern is null ? 0 : string.GetHashCode(_pattern, StringComparison.Ordinal));

    // One word is the same filter as contains that word.
    private TextMatchMode CanonicalMode => Mode == TextMatchMode.Words && _words!.Length == 1 ? TextMatchMode.Contains : Mode;

    private TextFlags CanonicalFlags => (_flags & ~TextFlags.ModeMask) | (TextFlags)CanonicalMode;

    /// <summary>
    /// One spelling per meaning (05 §2.4): the text in the fold's form (folded, lowercased or as typed), words sorted and
    /// distinct without a word another one contains, one word as <see cref="TextMatchMode.Contains"/>.
    /// </summary>
    public TextMatch Canonical()
    {
        if (_pattern is null) return this;
        var flags = CanonicalFlags;
        return (TextMatchMode)(flags & TextFlags.ModeMask) == TextMatchMode.Words
            ? new(_pattern, _pattern, _words, flags)
            : new(_pattern, _pattern, null, flags);
    }

    /// <summary>
    /// Appends the canonical form to a stable hash: format version, type tag, one byte of mode, fold, negation and empties,
    /// then the folded text with its length (05 §2.4).
    /// </summary>
    public void AppendTo(ref StableHash64 hash)
    {
        FilterHash.Begin(ref hash, FilterTypeTag.TextMatch);
        hash.Append((byte)CanonicalFlags);
        hash.Append(_pattern);
    }

    /// <summary>
    /// The untyped twin: <see cref="FilterTerm.Text"/> with the text in the fold's form, or <see cref="FilterTerm.All"/> /
    /// <see cref="FilterTerm.Nothing"/> when there is no text.
    /// </summary>
    public FilterTerm ToTerm()
    {
        if (_pattern is null)
            return (_flags & TextFlags.RejectsPresent) != 0
                ? AcceptsEmpty ? FilterTerm.EmptyOnly : FilterTerm.None
                : AcceptsEmpty ? FilterTerm.Unrestricted : FilterTerm.NotEmpty;
        return new FilterTerm.Text(CanonicalMode, Fold, _pattern, IsNegated, AcceptsEmpty);
    }

    /// <summary>
    /// Both must hold. <see langword="true"/> when that is one filter: either is no filter or covers the other; two starts or
    /// two ends that cannot both hold (nothing); equals and another test with the same fold; words and contains with the same
    /// fold (all the words). Otherwise <see langword="false"/>, and the caller keeps both filters (05 §2.2).
    /// </summary>
    public static bool TryIntersect(in TextMatch a, in TextMatch b, out TextMatch result)
    {
        var rejectsEmpty = (a._flags | b._flags) & TextFlags.RejectsEmpty;
        if (CoversPresent(in a, in b)) return Found(b.WithEmpties(rejectsEmpty), out result);
        if (CoversPresent(in b, in a)) return Found(a.WithEmpties(rejectsEmpty), out result);
        var none = new TextMatch(null, null, null, TextFlags.RejectsPresent | rejectsEmpty);
        result = default;
        if (a._pattern is null || b._pattern is null) return false;   // unreachable: covered above

        // A test and a negated one that covers it: nothing present passes.
        if (a.IsNegated != b.IsNegated)
        {
            ref readonly var positive = ref a.IsNegated ? ref b : ref a;
            ref readonly var negative = ref a.IsNegated ? ref a : ref b;
            if (CoversPresent(negative.WithNegation(), in positive)) return Found(none, out result);
        }
        if (a.Fold != b.Fold) return false;

        // Equals x and any test of the same fold: x itself decides.
        if (a.Mode == TextMatchMode.Equals && !a.IsNegated)
            return Found(b.TestPresent(a._pattern!) ? a.WithEmpties(rejectsEmpty) : none, out result);
        if (b.Mode == TextMatchMode.Equals && !b.IsNegated)
            return Found(a.TestPresent(b._pattern!) ? b.WithEmpties(rejectsEmpty) : none, out result);
        if (a.IsNegated || b.IsNegated) return false;

        switch (a.Mode, b.Mode)
        {
            // Neither is a prefix (suffix) of the other, or the cover above had answered.
            case (TextMatchMode.StartsWith, TextMatchMode.StartsWith):
            case (TextMatchMode.EndsWith, TextMatchMode.EndsWith):
                return Found(none, out result);
            case (TextMatchMode.Words or TextMatchMode.Contains, TextMatchMode.Words or TextMatchMode.Contains)
                when a.WordsOrWord() is { } first && b.WordsOrWord() is { } second:
                var words = CanonicalWords([.. first, .. second]);
                var joined = string.Join(' ', words);
                var flags = (TextFlags)TextMatchMode.Words | (a._flags & TextFlags.FoldMask) | rejectsEmpty;
                return Found(new($"{a._text} {b._text}", joined, words, flags), out result);
            default:
                return false;
        }
    }

    /// <summary>
    /// Every text and empty field <paramref name="other"/> lets through, this filter lets through too (05 §2.3): contains
    /// "sil" covers contains "silva"; starts "NF" covers starts "NF-1". Conservative: <see langword="false"/> when unsure.
    /// A fold that ignores more covers one that ignores less (<see cref="TextFold.Folded"/> covers
    /// <see cref="TextFold.Exact"/>), never the reverse.
    /// </summary>
    public bool Covers(in TextMatch other)
    {
        if (other.AcceptsEmpty && !AcceptsEmpty) return false;
        return CoversPresent(in this, in other);
    }

    // Whether every present text b lets through, a lets through too.
    private static bool CoversPresent(in TextMatch a, in TextMatch b)
    {
        var aAll = a._pattern is null && (a._flags & TextFlags.RejectsPresent) == 0;
        var bNone = b._pattern is null && (b._flags & TextFlags.RejectsPresent) != 0;
        if (aAll || bNone) return true;
        if (a._pattern is null || b._pattern is null) return false;   // a none, or b all and a a test
        if (!a.IsNegated && !b.IsNegated) return CoversTest(in a, in b);
        if (a.IsNegated && b.IsNegated) return CoversTest(b.WithNegation(), a.WithNegation());
        if (!a.IsNegated) return false;
        // Not P covers equals y when P rejects y.
        return b.Mode == TextMatchMode.Equals && a.Fold <= b.Fold && !a.Test(Transform(b._pattern!, a.Fold));
    }

    // Both tests, not negated: every text b accepts, a accepts. b's text is brought into a's fold, which folds at least as much.
    private static bool CoversTest(in TextMatch a, in TextMatch b)
    {
        if (a.Fold > b.Fold) return false;
        var fold = a.Fold;
        var same = fold == b.Fold;
        var y = same ? b._pattern! : Transform(b._pattern!, fold);
        var x = a._pattern!;
        switch (a.Mode)
        {
            case TextMatchMode.Contains:
                return b.Mode == TextMatchMode.Words ? AnyWordContains(in b, fold, x) : y.Contains(x, StringComparison.Ordinal);
            case TextMatchMode.StartsWith:
                return b.Mode is TextMatchMode.StartsWith or TextMatchMode.Equals && y.StartsWith(x, StringComparison.Ordinal);
            case TextMatchMode.EndsWith:
                return b.Mode is TextMatchMode.EndsWith or TextMatchMode.Equals && y.EndsWith(x, StringComparison.Ordinal);
            case TextMatchMode.Equals:
                return b.Mode == TextMatchMode.Equals && y == x;
            default:   // Words: each word occurs in every text b accepts
                foreach (var word in a._words!)
                    if (b.Mode == TextMatchMode.Words ? !AnyWordContains(in b, fold, word) : !y.Contains(word, StringComparison.Ordinal))
                        return false;
                return true;
        }
    }

    private static bool AnyWordContains(in TextMatch words, TextFold fold, string text)
    {
        var same = fold == words.Fold;
        foreach (var word in words._words!)
            if ((same ? word : Transform(word, fold)).Contains(text, StringComparison.Ordinal)) return true;
        return false;
    }

    // Whether a present text whose fold is `folded` (same fold as this) passes.
    private bool TestPresent(string folded) => _pattern is null ? (_flags & TextFlags.RejectsPresent) == 0 : Test(folded) != IsNegated;

    // The words of a Words filter, or the one word of a Contains without white space.
    private string[]? WordsOrWord() => Mode switch
    {
        TextMatchMode.Words => _words,
        TextMatchMode.Contains when !HasWhiteSpace(_pattern) => [_pattern!],
        _ => null,
    };

    // The words split on char.IsWhiteSpace, as SplitWords and TextMatcher.Tokenize do.
    private static bool HasWhiteSpace(ReadOnlySpan<char> text)
    {
        foreach (var c in text)
            if (char.IsWhiteSpace(c)) return true;
        return false;
    }

    private TextMatch WithEmpties(TextFlags rejectsEmpty) => new(_text, _pattern, _words, (_flags & ~TextFlags.RejectsEmpty) | rejectsEmpty);

    private static bool Found(TextMatch value, out TextMatch result)
    {
        result = value;
        return true;
    }

    // ── Folds ────────────────────────────────────────────────────────────────

    // The text in the fold's form. Matching and patterns use the same transform, so they always agree.
    internal static string Transform(string text, TextFold fold)
    {
        if (fold == TextFold.Exact || text.Length == 0) return text;
        var buffer = text.Length <= StackLimit ? stackalloc char[StackLimit] : new char[text.Length];
        var length = TransformInto(text, buffer, fold);
        var result = buffer[..length];
        return result.SequenceEqual(text) ? text : result.ToString();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int TransformInto(ReadOnlySpan<char> value, Span<char> destination, TextFold fold)
        => fold == TextFold.Folded ? TextFolding.FoldForMatching(value, destination) : value.ToLowerInvariant(destination);

    private static List<string> SplitWords(string text, TextFold fold)
    {
        var words = new List<string>();
        foreach (var part in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var word = Transform(part, fold);
            if (word.Length > 0) words.Add(word);
        }
        return words;
    }

    // Sorted, distinct, and without a word another one contains (a text with "joao" also has "jo").
    private static string[] CanonicalWords(List<string> words)
    {
        words.Sort(StringComparer.Ordinal);
        var kept = new List<string>(words.Count);
        for (var i = 0; i < words.Count; i++)
        {
            var word = words[i];
            var inside = false;
            for (var j = 0; j < words.Count && !inside; j++)
                inside = j != i && words[j].Length >= word.Length && words[j].Contains(word, StringComparison.Ordinal)
                    && (words[j].Length > word.Length || j < i);   // of two equal words, the first stays
            if (!inside) kept.Add(word);
        }
        return [.. kept];
    }

    /// <summary>Logs the compact text; a long one cut at 240 characters.</summary>
    static void ILogValue<TextMatch>.Write(in TextMatch value, ref LogWriter writer, ushort field)
    {
        Span<char> buffer = stackalloc char[256];
        if (value.TryFormat(buffer, out var written, default, null))
        {
            writer.Write(field, buffer[..written]);
            return;
        }
        writer.Write(field, $"{value.ToString().AsSpan(0, 240)}…");
    }

    internal TextFlags Flags => _flags;

    private const int FoldShift = 3;
}

[Flags]
internal enum TextFlags : byte
{
    ModeMask = 7,          // TextMatchMode
    FoldMask = 3 << 3,     // TextFold
    Negated = 1 << 5,
    RejectsEmpty = 1 << 6, // inverted, so default (0) is "no filter"
    RejectsPresent = 1 << 7, // no pattern: no present text passes (empty only, nothing)
}
