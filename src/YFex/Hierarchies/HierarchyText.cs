namespace YFex.Hierarchies;

/// <summary>The text rules every path-shaped key shares: within, depth, parent, UTF-8 length.</summary>
internal static class HierarchyText
{
    /// <summary><paramref name="path"/> equals <paramref name="ancestor"/> or starts with it followed by the separator.</summary>
    public static bool IsWithin(ReadOnlySpan<char> path, ReadOnlySpan<char> ancestor, char separator)
    {
        if (ancestor.IsEmpty) return true;
        if (path.Length == ancestor.Length) return path.SequenceEqual(ancestor);
        return path.Length > ancestor.Length && path[ancestor.Length] == separator && path.StartsWith(ancestor);
    }

    /// <summary>Levels in <paramref name="path"/>: 0 when empty.</summary>
    public static int Depth(ReadOnlySpan<char> path, char separator) => path.IsEmpty ? 0 : path.Count(separator) + 1;

    /// <summary>The length of the parent's text: 0 for a one-level path.</summary>
    public static int ParentLength(ReadOnlySpan<char> path, char separator)
    {
        int last = path.LastIndexOf(separator);
        return last < 0 ? 0 : last;
    }

    /// <summary>UTF-8 bytes of well-formed UTF-16 text; -1 when a surrogate is unpaired.</summary>
    public static int Utf8Length(ReadOnlySpan<char> text)
    {
        int bytes = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c < 0x80) bytes += 1;
            else if (c < 0x800) bytes += 2;
            else if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1])) return -1;
                bytes += 4;
                i++;
            }
            else if (char.IsLowSurrogate(c)) return -1;
            else bytes += 3;
        }
        return bytes;
    }
}
