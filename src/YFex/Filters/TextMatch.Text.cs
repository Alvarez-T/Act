using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Unicode;

namespace YFex.Filters;

// The compact text of a text filter (filters ⚑FL48, 02 §3): deep links, saved views, logs, the grid's filter row.
//   ""        no filter          silva     contains          =silva    equals          silva*   starts with
//   *silva    ends with          ~a b      all words         *silva*   contains (read only)
//   !…        negated (empty fields still rejected)          :exact :case   suffix: the fold (case = ignore case)
//   |empty    suffix: empty fields pass too;                 empty, !empty, nothing: no text
// Inside the text % and | are %-escaped, and so are a leading = ~ ! *, a trailing *, the colon of a trailing :exact or
// :case, and the first letter of a text that reads as a keyword. Written in that order: !=nf*:exact|empty.
public readonly partial struct TextMatch
{
    private const string EmptySuffix = "|empty";
    private const string EmptyText = "empty";
    private const string NotEmptyText = "!empty";
    private const string NothingText = "nothing";
    private const string ExactSuffix = ":exact";
    private const string CaseSuffix = ":case";

    /// <summary>The compact text (02 §3): <c>silva</c>, <c>=silva</c>, <c>nf*:exact</c>, <c>!~a b|empty</c>; <c>""</c> is no filter.</summary>
    public override string ToString()
    {
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, out var written, default, null)) return new string(buffer[..written]);
        // At most three characters per typed character, plus the markers.
        var array = new char[Text.Length * 3 + 32];
        TryFormat(array, out written, default, null);
        return new string(array, 0, written);
    }

    /// <summary>The compact text; <paramref name="format"/> and <paramref name="formatProvider"/> are ignored.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    /// <summary>Writes the compact text.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        var sink = new TextSink(destination);
        if (_pattern is null)
        {
            var rejectsPresent = (_flags & TextFlags.RejectsPresent) != 0;
            sink.Append(rejectsPresent ? AcceptsEmpty ? EmptyText : NothingText : AcceptsEmpty ? "" : NotEmptyText);
        }
        else
        {
            if (IsNegated) sink.Append("!");
            var mode = Mode;
            sink.Append(mode switch
            {
                TextMatchMode.Equals => "=",
                TextMatchMode.EndsWith => "*",
                TextMatchMode.Words => "~",
                _ => "",
            });
            sink.AppendText(_text!);
            if (mode == TextMatchMode.StartsWith) sink.Append("*");
            sink.Append(Fold switch
            {
                TextFold.Exact => ExactSuffix,
                TextFold.IgnoreCase => CaseSuffix,
                _ => "",
            });
            if (AcceptsEmpty) sink.Append(EmptySuffix);
        }
        charsWritten = sink.Written;
        return sink.Fits;
    }

    /// <summary>Writes the compact text as UTF-8.</summary>
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, out var written, format, provider))
            return Encoding.UTF8.TryGetBytes(buffer[..written], utf8Destination, out bytesWritten);
        return Encoding.UTF8.TryGetBytes(ToString(), utf8Destination, out bytesWritten);
    }

    public static TextMatch Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    /// <summary>Reads the compact text.</summary>
    /// <exception cref="FormatException">The text is not a text filter, or is longer than <see cref="MaxLength"/>.</exception>
    public static TextMatch Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result, out var problem)
            ? result
            : throw new FormatException($"\"{s}\" is not a text filter: {problem}.");

    public static TextMatch Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result)
            ? result
            : throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a text filter.");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out TextMatch result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result, out _);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TextMatch result)
        => TryParse(s, provider, out result, out _);

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out TextMatch result)
    {
        char[]? rented = null;
        var chars = utf8Text.Length <= 256 ? stackalloc char[256] : (rented = ArrayPool<char>.Shared.Rent(utf8Text.Length));
        try
        {
            // Invalid UTF-8 is refused, not replaced: U+FFFD would become part of the text.
            if (Utf8.ToUtf16(utf8Text, chars, out _, out var count, replaceInvalidSequences: false) != OperationStatus.Done)
            {
                result = default;
                return false;
            }
            return TryParse(chars[..count], provider, out result, out _);
        }
        finally
        {
            if (rented is not null) ArrayPool<char>.Shared.Return(rented);
        }
    }

    /// <summary>
    /// Reads the compact text, ignoring the case of keywords and suffixes and white space around the text.
    /// <paramref name="problem"/> says why it failed: <see cref="FilterProblem.Malformed"/> (a bad escape, no text after a
    /// marker, a text that folds to nothing) or <see cref="FilterProblem.TextTooLong"/> above <see cref="MaxLength"/> (01 §10).
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TextMatch result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = s.Trim();
        if (s.IsEmpty) return true;
        if (s.Equals(EmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.Empty, out result);
        if (s.Equals(NotEmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.NotEmpty, out result);
        if (s.Equals(NothingText, StringComparison.OrdinalIgnoreCase)) return Found(Nothing, out result);

        var acceptsEmpty = false;
        if (s.EndsWith(EmptySuffix, StringComparison.OrdinalIgnoreCase))
        {
            s = s[..^EmptySuffix.Length].TrimEnd();
            acceptsEmpty = true;
        }
        var fold = TextFold.Folded;
        if (s.EndsWith(ExactSuffix, StringComparison.OrdinalIgnoreCase))
        {
            s = s[..^ExactSuffix.Length];
            fold = TextFold.Exact;
        }
        else if (s.EndsWith(CaseSuffix, StringComparison.OrdinalIgnoreCase))
        {
            s = s[..^CaseSuffix.Length];
            fold = TextFold.IgnoreCase;
        }
        var negated = !s.IsEmpty && s[0] == '!';
        if (negated) s = s[1..];
        s = s.Trim();

        var mode = TextMatchMode.Contains;
        if (s.Length > 0)
        {
            switch (s[0])
            {
                case '=': mode = TextMatchMode.Equals; s = s[1..]; break;
                case '~': mode = TextMatchMode.Words; s = s[1..]; break;
                case '*' when s.Length > 1 && s[^1] == '*': s = s[1..^1]; break;
                case '*': mode = TextMatchMode.EndsWith; s = s[1..]; break;
                default:
                    if (s[^1] == '*')
                    {
                        mode = TextMatchMode.StartsWith;
                        s = s[..^1];
                    }
                    break;
            }
        }

        problem = FilterProblem.Malformed;
        if (!TryUnescape(s.Trim(), out var text)) return false;
        if (text.Length > MaxLength)
        {
            problem = FilterProblem.TextTooLong;
            return false;
        }
        var built = Create(mode, text, fold);
        if (built._pattern is null) return false;   // no text, or one that folds to nothing
        if (negated) built = built.WithNegation();
        if (acceptsEmpty) built = built.OrEmpty();
        problem = FilterProblem.None;
        return Found(built, out result);
    }

    private static bool TryUnescape(ReadOnlySpan<char> text, out string result)
    {
        result = "";
        if (text.IndexOf('%') < 0)
        {
            result = text.ToString();
            return true;
        }
        var plain = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '%') plain.Append(text[i]);
            else if (i + 2 < text.Length && byte.TryParse(text.Slice(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            {
                plain.Append((char)code);
                i += 2;
            }
            else return false;
        }
        result = plain.ToString();
        return true;
    }

    private ref struct TextSink(Span<char> destination)
    {
        private readonly Span<char> _destination = destination;
        private int _written;
        private bool _overflow;

        public readonly int Written => _overflow ? 0 : _written;

        public readonly bool Fits => !_overflow;

        public void Append(scoped ReadOnlySpan<char> text)
        {
            if (_overflow) return;
            if (text.TryCopyTo(_destination[_written..])) _written += text.Length;
            else _overflow = true;
        }

        // The typed text, escaped so that no character of it reads as a marker, a suffix or a keyword.
        public void AppendText(string text)
        {
            var keyword = text.Equals(EmptyText, StringComparison.OrdinalIgnoreCase) || text.Equals(NothingText, StringComparison.OrdinalIgnoreCase);
            var suffixColon = text.EndsWith(ExactSuffix, StringComparison.OrdinalIgnoreCase) ? text.Length - ExactSuffix.Length
                : text.EndsWith(CaseSuffix, StringComparison.OrdinalIgnoreCase) ? text.Length - CaseSuffix.Length
                : -1;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                var escape = c is '%' or '|'
                    || (i == 0 && (keyword || c is '=' or '~' or '!' or '*'))
                    || (i == text.Length - 1 && c == '*')
                    || i == suffixColon;
                if (escape)
                {
                    Span<char> escaped = ['%', HexDigit(c >> 4), HexDigit(c & 0xF)];
                    Append(escaped);
                }
                else Append(new ReadOnlySpan<char>(in c));
            }
        }

        private static char HexDigit(int value) => (char)(value < 10 ? '0' + value : 'A' + value - 10);
    }
}
