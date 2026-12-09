namespace YFex.Hierarchies;

/// <summary>
/// The strict descendants of a path as one ordinal half-open range of texts, <c>[path + sep, path + (sep + 1))</c>
/// (hierarchies ⚑HR8, 01 §5): for <c>/</c> that is <c>[12/57/, 12/570)</c>, for <c>.</c> <c>[1.01., 1.01/)</c>. The one
/// place that builds descendant bounds: SQL binds <see cref="Low"/> and <see cref="High"/> as parameters (never literals),
/// key-value stores scan between them, memory compares with <see cref="string.CompareOrdinal(string, string)"/>.
/// No escaping is needed: <c>%</c> and <c>_</c> mean nothing in a range.
/// </summary>
/// <remarks>
/// The descendants of the root are every non-empty path: <see cref="IsAll"/> is true, <see cref="Low"/> is empty and
/// <see cref="High"/> is null. Stored rows never have the root's empty path, so in SQL that range is no condition at all.
/// </remarks>
/// <example><code>
/// var range = HierarchyRange.Descendants(category.Path);            // 12/57 → [12/57/, 12/570)
/// // WHERE path &gt;= @lo AND path &lt; @hi
/// command.Parameters.Add(new("lo", DbType.AnsiString) { Value = range.Low });
/// command.Parameters.Add(new("hi", DbType.AnsiString) { Value = range.High });
/// </code></example>
public readonly record struct HierarchyRange
{
    private HierarchyRange(string low, string? high)
    {
        Low = low;
        High = high;
    }

    /// <summary>The inclusive lower bound: the path followed by its separator (empty for the root).</summary>
    public string Low { get; }

    /// <summary>The exclusive upper bound: the path followed by the character after its separator; null for the root.</summary>
    public string? High { get; }

    /// <summary>True for the root's descendants: every non-empty path, no bound.</summary>
    public bool IsAll => High is null;

    /// <summary>The strict descendants of <paramref name="node"/>.</summary>
    public static HierarchyRange Descendants<T>(in T node) where T : struct, IHierarchyKey<T>
        => Descendants(node.PathText, T.Separator);

    /// <summary>The strict descendants of the path text <paramref name="path"/> whose levels are separated by <paramref name="separator"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="separator"/> is <c>U+FFFF</c>, which has no next character.</exception>
    public static HierarchyRange Descendants(ReadOnlySpan<char> path, char separator)
    {
        if (separator == char.MaxValue) throw new ArgumentException("The separator needs a next character.", nameof(separator));
        if (path.IsEmpty) return new HierarchyRange(string.Empty, null);
        return new HierarchyRange(
            string.Concat(path, new ReadOnlySpan<char>(in separator)),
            string.Concat(path, [(char)(separator + 1)]));
    }

    /// <summary>True when <paramref name="path"/> lies in the range, by ordinal comparison.</summary>
    public bool Contains(ReadOnlySpan<char> path)
        => High is null
            ? !path.IsEmpty
            : path.SequenceCompareTo(Low) >= 0 && path.SequenceCompareTo(High) < 0;

    /// <summary><c>[low, high)</c>, or <c>all</c> for the root.</summary>
    public override string ToString() => High is null ? "all" : $"[{Low}, {High})";
}
