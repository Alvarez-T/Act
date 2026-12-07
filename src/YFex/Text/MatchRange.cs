namespace YFex.Text;

/// <summary>
/// A run of matched characters in a text: <see cref="Start"/> and <see cref="Length"/> in UTF-16 characters. The one
/// matched-run type of the ecosystem: <see cref="TextMatcher"/> fills it, Search hits carry it, the UI highlights it
/// (filters ⚑FL18).
/// </summary>
public readonly record struct MatchRange(int Start, int Length)
{
    /// <summary>The first character after the run.</summary>
    public int End => Start + Length;
}
