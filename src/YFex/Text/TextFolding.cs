using System.Globalization;
using System.Text;
using System.Text.Unicode;

namespace YFex.Text;

/// <summary>
/// Folds text for matching what people type against what is shown: lowercase and no accents, so a pt-BR user typing "sao"
/// or "cancelar" finds "São" or "cancelár". One fold for the whole ecosystem: Search, the UI (grid search, highlighting,
/// suggestion lists), lookups and the <c>TextMatch</c> filter all match the same way (⚑DG71, filters ⚑FL18).
/// </summary>
/// <remarks>
/// Letters that are one letter without a decomposition fold too: <c>ø ł đ ħ ı</c> → <c>o l d h i</c>. Letters that would
/// become two (<c>ß æ œ</c>, ligatures such as <c>ﬁ</c>) stay as they are, so <see cref="FoldKeepingPositions(string)"/>
/// keeps the length. Surrogates are kept as they are (an emoji is not folded and never throws, ⚑LZ71).
/// </remarks>
/// <example><code>
/// TextFolding.Fold("São Paulo")                  // "sao paulo"
/// TextFolding.FoldKeepingPositions("Paraná!")     // "parana!" (same length: index i is character i of the input)
/// </code></example>
public static class TextFolding
{
    /// <summary>
    /// Strips diacritics and lowercases (invariant): NFD, drop non-spacing marks, lowercase, NFC. The result may be
    /// shorter or longer than the input; use <see cref="FoldKeepingPositions(string)"/> when positions matter.
    /// </summary>
    public static string Fold(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty) return string.Empty;
        // Normalize throws on a lone surrogate; such text folds one character at a time instead.
        if (!Utf16.IsValid(value)) return FoldKeepingPositions(value.ToString());

        // Decompose before lowercasing, as FoldChar does: lowercasing first turned 'İ' into a capital 'I', so
        // Fold("İstanbul") and FoldChar('İ') disagreed (filters 09 §2).
        var decomposed = value.ToString().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(FoldBase(c));
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Folds one character at a time, so the result has the input's length and character <c>i</c> of the result comes from
    /// character <c>i</c> of the input (a match found in the folded text is at the same place in the original: highlighting).
    /// Same result as <see cref="Fold"/> for precomposed text; a lone combining mark is kept as it is.
    /// </summary>
    public static string FoldKeepingPositions(string value)
    {
        if (value.Length == 0) return string.Empty;
        return string.Create(value.Length, value, static (span, text) => FoldKeepingPositions(text, span));
    }

    /// <summary>
    /// Folds <paramref name="value"/> one character at a time into <paramref name="destination"/>, writing
    /// <c>value.Length</c> characters; allocates nothing once the characters' tables are built (filters match per row).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is shorter than <paramref name="value"/>.</exception>
    public static void FoldKeepingPositions(ReadOnlySpan<char> value, Span<char> destination)
    {
        if (destination.Length < value.Length)
            throw new ArgumentException("The destination is shorter than the value.", nameof(destination));
        for (var i = 0; i < value.Length; i++)
            destination[i] = FoldChar(value[i]);
    }

    /// <summary>One character lowercased (invariant) without its accent: 'Ã' → 'a', 'Ç' → 'c', 'Ø' → 'o'.</summary>
    public static char FoldChar(char c)
    {
        if (c < 128) return char.ToLowerInvariant(c);
        if (char.IsSurrogate(c)) return c;
        var page = Pages[c >> 8] ?? BuildPage(c >> 8);
        return page[c & 0xFF];
    }

    // One 256-character page per high byte, built on first use: FoldChar would otherwise allocate a string per call.
    // Two threads may build the same page; both build the same content, so the race is harmless.
    private static readonly char[]?[] Pages = new char[]?[256];

    private static char[] BuildPage(int high)
    {
        var page = new char[256];
        for (var low = 0; low < 256; low++)
            page[low] = Compute((char)((high << 8) | low));
        Volatile.Write(ref Pages[high], page);
        return page;
    }

    private static char Compute(char c)
    {
        if (c < 128) return char.ToLowerInvariant(c);
        if (char.IsSurrogate(c)) return c;
        var decomposed = c.ToString().Normalize(NormalizationForm.FormD);
        foreach (var part in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(part) != UnicodeCategory.NonSpacingMark)
                return FoldBase(part);
        return char.ToLowerInvariant(c);
    }

    // Lowercase, then the letters with no decomposition that are still one letter without their stroke or dot.
    private static char FoldBase(char c) => char.ToLowerInvariant(c) switch
    {
        'ø' => 'o',
        'ł' => 'l',
        'đ' => 'd',
        'ħ' => 'h',
        'ı' => 'i',
        var lower => lower,
    };
}
