using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using YFex.Canonical;
using YFex.Diagnostics;

namespace YFex.Hierarchies;

/// <summary>
/// The path of a node as its ancestors' keys and its own, root first, joined by <c>/</c> (hierarchies ⚑HR7, 01 §4, 05 §2):
/// node 203 under 57 under 12 is <c>12/57/203</c>. Each segment is the key's invariant text (a <see cref="long"/> in decimal,
/// a <see cref="Guid"/> as its default text, a strongly typed id through its own formatter). <c>default</c> is <see cref="Root"/>,
/// the empty path above every top-level node.
/// <para>
/// Strict, so one path has exactly one text: at most <see cref="MaxLevels"/> segments and <see cref="MaxLength"/> UTF-8 bytes
/// (SQL Server's index key limit); no leading, trailing or doubled <c>/</c>; each segment parses as a <typeparamref name="TKey"/>
/// and formats back to the same text (<c>012</c> is refused). A key whose text is empty or contains <c>/</c> cannot be a
/// segment. Equality and order are ordinal on the text.
/// </para>
/// <para>Canonical bytes: <c>length (2, little endian, 0 = root) · UTF-8 text</c>. Logged as its text. JSON: the text, null for
/// <see cref="Root"/>. Parents and ancestors share the text of the path they come from, so walking them allocates nothing.</para>
/// </summary>
/// <example><code>
/// var path = HierarchyPath&lt;long&gt;.FromKeys(12, 57, 203);      // "12/57/203"
/// path.Parent;                                                  // 12/57
/// path.Node;                                                    // 203
/// path.IsWithin(HierarchyPath&lt;long&gt;.FromKeys(12));             // true
/// foreach (long key in path.Keys) { … }                         // 12, 57, 203
/// var moved = path.Rebase(from: HierarchyPath&lt;long&gt;.FromKeys(12), to: HierarchyPath&lt;long&gt;.FromKeys(9));   // 9/57/203
/// </code></example>
[JsonConverter(typeof(HierarchyPathJsonConverter<>))]
public readonly record struct HierarchyPath<TKey> : IHierarchyKey<HierarchyPath<TKey>>,
    ISpanFormattable, ISpanParsable<HierarchyPath<TKey>>, ICanonicalValue<HierarchyPath<TKey>>, ILogValue<HierarchyPath<TKey>>
    where TKey : IEquatable<TKey>, ISpanFormattable, ISpanParsable<TKey>
{
    /// <summary>Maximum number of segments.</summary>
    public const int MaxLevels = 32;

    /// <summary>Maximum length of the text in UTF-8 bytes.</summary>
    public const int MaxLength = 900;

    /// <summary>The segment separator.</summary>
    public const char Separator = '/';

    // The path is the first _length characters of _text, so a parent shares its child's string.
    private readonly string? _text;
    private readonly int _length;

    private HierarchyPath(string text, int length)
    {
        _text = text;
        _length = length;
    }

    /// <summary>The empty path above every top-level node (<c>default</c>).</summary>
    public static HierarchyPath<TKey> Root => default;

    static char IHierarchyKey<HierarchyPath<TKey>>.Separator => Separator;

    /// <summary>True for <see cref="Root"/>.</summary>
    public bool IsRoot => _length == 0;

    /// <inheritdoc />
    public ReadOnlySpan<char> PathText => _text.AsSpan(0, _length);

    /// <summary>The number of segments: 0 for <see cref="Root"/>, 1 for a top-level node.</summary>
    public int Depth => HierarchyText.Depth(PathText, Separator);

    /// <summary>The path one level up, sharing this path's text; <see cref="Root"/> for a top-level node and for <see cref="Root"/>.</summary>
    public HierarchyPath<TKey> Parent
    {
        get
        {
            if (_text is null) return default;
            int length = HierarchyText.ParentLength(PathText, Separator);
            return length == 0 ? default : new HierarchyPath<TKey>(_text, length);
        }
    }

    /// <summary>The last segment's key.</summary>
    /// <exception cref="InvalidOperationException">The path is <see cref="Root"/>.</exception>
    public TKey Node
    {
        get
        {
            if (_length == 0) throw new InvalidOperationException("The root path has no node.");
            ReadOnlySpan<char> text = PathText;
            return TKey.Parse(text[(text.LastIndexOf(Separator) + 1)..], CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The keys, root first, parsed from the text as the enumeration goes (no allocation for keys that parse without one).</summary>
    public KeyEnumerator Keys => new(_text, _length);

    /// <inheritdoc />
    public bool IsWithin(in HierarchyPath<TKey> ancestor) => HierarchyText.IsWithin(PathText, ancestor.PathText, Separator);

    /// <inheritdoc />
    public AncestorEnumerator<HierarchyPath<TKey>> SelfAndAncestors() => new(this);

    /// <summary>This path with <paramref name="key"/> added below it.</summary>
    /// <exception cref="ArgumentException">The key's text is empty or contains <c>/</c>, or the path would exceed <see cref="MaxLevels"/> or <see cref="MaxLength"/>.</exception>
    public HierarchyPath<TKey> Child(TKey key)
    {
        char[]? rented = null;
        Span<char> segment = stackalloc char[128];
        try
        {
            int written;
            while (!key.TryFormat(segment, out written, default, CultureInfo.InvariantCulture))
            {
                int size = segment.Length * 2;
                if (rented is not null) ArrayPool<char>.Shared.Return(rented);
                rented = ArrayPool<char>.Shared.Rent(size);
                segment = rented;
            }
            ReadOnlySpan<char> text = segment[..written];
            if (text.IsEmpty || text.Contains(Separator))
                throw new ArgumentException($"A key whose text is empty or contains '{Separator}' cannot be a path segment.", nameof(key));
            string joined = _length == 0 ? text.ToString() : string.Concat(PathText, [Separator], text);
            if (!WithinLimits(joined)) throw new ArgumentException($"The path would exceed {MaxLevels} levels or {MaxLength} UTF-8 bytes.", nameof(key));
            return new HierarchyPath<TKey>(joined, joined.Length);
        }
        finally
        {
            if (rented is not null) ArrayPool<char>.Shared.Return(rented);
        }
    }

    /// <summary>The path of <paramref name="keys"/>, root first; no keys is <see cref="Root"/>.</summary>
    /// <exception cref="ArgumentException">As <see cref="Child"/>.</exception>
    public static HierarchyPath<TKey> FromKeys(params ReadOnlySpan<TKey> keys)
    {
        HierarchyPath<TKey> path = default;
        foreach (TKey key in keys) path = path.Child(key);
        return path;
    }

    /// <summary>
    /// The move rewrite in memory (02 §4.2): this path with the prefix <paramref name="from"/> replaced by <paramref name="to"/>.
    /// Moving node 57 from under 12 to under 9 rebases <c>12/57/203</c> from <c>12</c> to <c>9</c>: <c>9/57/203</c>.
    /// </summary>
    /// <exception cref="ArgumentException">This path is not within <paramref name="from"/>, or the result would exceed the limits.</exception>
    public HierarchyPath<TKey> Rebase(in HierarchyPath<TKey> from, in HierarchyPath<TKey> to)
    {
        if (!IsWithin(from)) throw new ArgumentException("The path is not within the old prefix.", nameof(from));
        ReadOnlySpan<char> rest = PathText[from._length..];
        if (from._length == 0 && !rest.IsEmpty) rest = string.Concat([Separator], rest);
        string text;
        if (to._length == 0) text = rest.IsEmpty ? string.Empty : rest[1..].ToString();
        else text = string.Concat(to.PathText, rest);
        if (text.Length == 0) return default;
        if (!WithinLimits(text)) throw new ArgumentException($"The path would exceed {MaxLevels} levels or {MaxLength} UTF-8 bytes.", nameof(to));
        return new HierarchyPath<TKey>(text, text.Length);
    }

    /// <summary>Ordinal equality of the text.</summary>
    public bool Equals(HierarchyPath<TKey> other) => PathText.SequenceEqual(other.PathText);

    /// <inheritdoc />
    public override int GetHashCode() => string.GetHashCode(PathText, StringComparison.Ordinal);

    /// <summary>The text; empty for <see cref="Root"/>.</summary>
    public override string ToString()
        => _text is null ? string.Empty : _length == _text.Length ? _text : _text[.._length];

    /// <inheritdoc />
    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    /// <summary>Copies the text without allocating; false when the destination is too short.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
    {
        if (!PathText.TryCopyTo(destination))
        {
            charsWritten = 0;
            return false;
        }
        charsWritten = _length;
        return true;
    }

    /// <summary>Parses the text; null or empty → <see cref="Root"/>.</summary>
    /// <exception cref="FormatException">Not a canonical path of <typeparamref name="TKey"/>.</exception>
    public static HierarchyPath<TKey> Parse(string? text, IFormatProvider? provider = null)
        => TryParse(text, out HierarchyPath<TKey> path) ? path : throw new FormatException($"Not a hierarchy path: '{text}'.");

    /// <inheritdoc cref="Parse(string?, IFormatProvider?)" />
    public static HierarchyPath<TKey> Parse(ReadOnlySpan<char> text, IFormatProvider? provider = null)
        => TryParse(text, out HierarchyPath<TKey> path) ? path : throw new FormatException($"Not a hierarchy path: '{text.ToString()}'.");

    /// <summary>Parses the text; null or empty → <see cref="Root"/>. Reuses <paramref name="text"/> when valid.</summary>
    public static bool TryParse(string? text, out HierarchyPath<TKey> path)
    {
        path = default;
        if (string.IsNullOrEmpty(text)) return true;
        if (!IsValid(text)) return false;
        path = new HierarchyPath<TKey>(text, text.Length);
        return true;
    }

    /// <summary>Parses the text; empty → <see cref="Root"/>.</summary>
    public static bool TryParse(ReadOnlySpan<char> text, out HierarchyPath<TKey> path)
    {
        path = default;
        if (text.IsEmpty) return true;
        if (!IsValid(text)) return false;
        string copy = text.ToString();
        path = new HierarchyPath<TKey>(copy, copy.Length);
        return true;
    }

    static bool IParsable<HierarchyPath<TKey>>.TryParse([NotNullWhen(true)] string? text, IFormatProvider? provider, out HierarchyPath<TKey> result)
    {
        result = default;
        return text is not null && TryParse(text, out result);
    }

    static bool ISpanParsable<HierarchyPath<TKey>>.TryParse(ReadOnlySpan<char> text, IFormatProvider? provider, out HierarchyPath<TKey> result)
        => TryParse(text, out result);

    /// <summary>True when <paramref name="text"/> is a non-empty canonical path of <typeparamref name="TKey"/> (see the type's rules).</summary>
    public static bool IsValid(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty || !WithinLimits(text)) return false;
        Span<char> buffer = stackalloc char[128];
        foreach (Range range in text.Split(Separator))
        {
            ReadOnlySpan<char> segment = text[range];
            if (segment.IsEmpty || !IsCanonicalKey(segment, buffer)) return false;
        }
        return true;
    }

    private static bool IsCanonicalKey(ReadOnlySpan<char> segment, Span<char> buffer)
    {
        if (!TKey.TryParse(segment, CultureInfo.InvariantCulture, out TKey? key) || key is null) return false;
        if (key.TryFormat(buffer, out int written, default, CultureInfo.InvariantCulture)) return buffer[..written].SequenceEqual(segment);
        char[] rented = ArrayPool<char>.Shared.Rent(segment.Length * 2 + 64);
        try
        {
            return key.TryFormat(rented, out written, default, CultureInfo.InvariantCulture) && rented.AsSpan(0, written).SequenceEqual(segment);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }

    private static bool WithinLimits(ReadOnlySpan<char> text)
    {
        if (text.Count(Separator) + 1 > MaxLevels) return false;
        int bytes = HierarchyText.Utf8Length(text);
        return bytes >= 0 && bytes <= MaxLength;
    }

    /// <summary>Upper bound of <see cref="TryWriteCanonical"/>'s output: 2 + <see cref="MaxLength"/> bytes.</summary>
    public static int MaxCanonicalLength => 2 + MaxLength;

    /// <summary>Writes <c>length (LE16) · UTF-8 text</c> without allocating; false when the destination is too short.</summary>
    public static bool TryWriteCanonical(in HierarchyPath<TKey> value, Span<byte> destination, out int written)
    {
        ReadOnlySpan<char> text = value.PathText;
        int length = Encoding.UTF8.GetByteCount(text);
        if (destination.Length < 2 + length)
        {
            written = 0;
            return false;
        }
        BinaryPrimitives.WriteUInt16LittleEndian(destination, (ushort)length);
        Encoding.UTF8.GetBytes(text, destination.Slice(2, length));
        written = 2 + length;
        return true;
    }

    /// <summary>Reads canonical bytes from the start of <paramref name="source"/>; false when they are truncated, not UTF-8 or not a canonical path.</summary>
    public static bool TryReadCanonical(ReadOnlySpan<byte> source, out HierarchyPath<TKey> value, out int read)
    {
        value = default;
        read = 0;
        if (source.Length < 2) return false;
        int length = BinaryPrimitives.ReadUInt16LittleEndian(source);
        if (length > MaxLength || source.Length < 2 + length) return false;
        if (length != 0)
        {
            ReadOnlySpan<byte> utf8 = source.Slice(2, length);
            if (!Utf8.IsValid(utf8)) return false;
            string text = Encoding.UTF8.GetString(utf8);
            if (!IsValid(text)) return false;
            value = new HierarchyPath<TKey>(text, text.Length);
        }
        read = 2 + length;
        return true;
    }

    /// <summary>Logs the text.</summary>
    static void ILogValue<HierarchyPath<TKey>>.Write(in HierarchyPath<TKey> value, ref LogWriter writer, ushort field)
        => writer.Write(field, value.PathText);

    /// <summary>The keys of a path, root first, each parsed from its segment when reached.</summary>
    public struct KeyEnumerator
    {
        private readonly string? _text;
        private readonly int _length;
        private int _start;
        private TKey _current;

        internal KeyEnumerator(string? text, int length)
        {
            _text = text;
            _length = length;
            _start = length == 0 ? -1 : 0;
            _current = default!;
        }

        /// <summary>The key at the current step.</summary>
        public readonly TKey Current => _current;

        /// <summary>Parses the next segment; false after the last.</summary>
        public bool MoveNext()
        {
            if (_start < 0) return false;
            ReadOnlySpan<char> rest = _text.AsSpan(_start, _length - _start);
            int end = rest.IndexOf(Separator);
            ReadOnlySpan<char> segment = end < 0 ? rest : rest[..end];
            _current = TKey.Parse(segment, CultureInfo.InvariantCulture);
            _start = end < 0 ? -1 : _start + end + 1;
            return true;
        }

        /// <summary>Lets <c>foreach</c> use the enumerator directly.</summary>
        public readonly KeyEnumerator GetEnumerator() => this;
    }
}

/// <summary>JSON of <see cref="HierarchyPath{TKey}"/>: the text, null for <see cref="HierarchyPath{TKey}.Root"/>.</summary>
public sealed class HierarchyPathJsonConverter<TKey> : JsonConverter<HierarchyPath<TKey>>
    where TKey : IEquatable<TKey>, ISpanFormattable, ISpanParsable<TKey>
{
    /// <inheritdoc />
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override HierarchyPath<TKey> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        if (reader.TokenType != JsonTokenType.String) throw new JsonException("A hierarchy path is a string or null.");
        return HierarchyPath<TKey>.TryParse(reader.GetString(), out HierarchyPath<TKey> path) ? path : throw new JsonException("Not a hierarchy path.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, HierarchyPath<TKey> value, JsonSerializerOptions options)
    {
        if (value.IsRoot) writer.WriteNullValue();
        else writer.WriteStringValue(value.PathText);
    }
}
