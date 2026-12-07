using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace YFex.Filters;

// The compact text of a set (filters ⚑FL48, 02 §2): deep links, saved views, logs, the grid's filter row.
//   ""          no filter          12,15,20      in            !12,15     not in
//   |empty      suffix: empty fields pass too;   empty, !empty, nothing: no value listed
// Values use their invariant text (⚑FL82): ISO 8601 for dates and times, the [EnumCode] for enums. Inside a value
// % , | are %-escaped, and so are a leading !, white space at either end and a whole value that reads as a keyword.
public readonly partial struct ValueSet<T>
{
    private const string EmptySuffix = "|empty";
    private const string EmptyText = "empty";
    private const string NotEmptyText = "!empty";
    private const string NothingText = "nothing";

    /// <summary>The compact text (02 §2): <c>12,15</c>, <c>!3</c>, <c>12|empty</c>; <c>""</c> is no filter.</summary>
    /// <exception cref="FilterTermUnavailableException">A value has no text form (⚑FL82).</exception>
    public override string ToString()
    {
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, out var written, default, null)) return new string(buffer[..written]);
        for (var size = 1024; ; size *= 4)
        {
            var array = ArrayPool<char>.Shared.Rent(size);
            try
            {
                if (TryFormat(array, out written, default, null)) return new string(array, 0, written);
            }
            finally
            {
                ArrayPool<char>.Shared.Return(array);
            }
        }
    }

    /// <summary>The compact text; <paramref name="format"/> and <paramref name="formatProvider"/> are ignored (always invariant).</summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    /// <summary>Writes the compact text, invariant whatever <paramref name="provider"/> says.</summary>
    /// <exception cref="FilterTermUnavailableException">A value has no text form (⚑FL82).</exception>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        var sink = new TextSink(destination);
        if (_values is null) sink.Append(IsIn ? AcceptsEmpty ? EmptyText : NothingText : AcceptsEmpty ? "" : NotEmptyText);
        else
        {
            if (!IsIn) sink.Append("!");
            for (var i = 0; i < _values.Length; i++)
            {
                if (i > 0) sink.Append(",");
                sink.AppendValue(_values[i]);
            }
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

    public static ValueSet<T> Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    /// <summary>Reads the compact text.</summary>
    /// <exception cref="FormatException">The text is not a set of <typeparamref name="T"/>, or lists more than <see cref="ValueSet.MaxValues"/>.</exception>
    /// <exception cref="FilterTermUnavailableException"><typeparamref name="T"/> has no text form (⚑FL82).</exception>
    public static ValueSet<T> Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out var result, out var problem)) return result;
        if (!SetValue<T>.HasForm) throw SetValue<T>.Unavailable();
        throw new FormatException($"\"{s}\" is not a set of {typeof(T).Name}: {problem}.");
    }

    public static ValueSet<T> Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
    {
        if (TryParse(utf8Text, provider, out var result)) return result;
        if (!SetValue<T>.HasForm) throw SetValue<T>.Unavailable();
        throw new FormatException($"\"{Encoding.UTF8.GetString(utf8Text)}\" is not a set of {typeof(T).Name}.");
    }

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ValueSet<T> result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), provider, out result, out _);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ValueSet<T> result)
        => TryParse(s, provider, out result, out _);

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out ValueSet<T> result)
    {
        char[]? rented = null;
        var chars = utf8Text.Length <= 256 ? stackalloc char[256] : (rented = ArrayPool<char>.Shared.Rent(utf8Text.Length));
        try
        {
            if (!Encoding.UTF8.TryGetChars(utf8Text, chars, out var count))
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
    /// Reads the compact text, ignoring case of the keywords and white space around values; values use their invariant
    /// text whatever <paramref name="provider"/> says. <paramref name="problem"/> says why it failed:
    /// <see cref="FilterProblem.Malformed"/> (also when <typeparamref name="T"/> has no text form, ⚑FL82) or
    /// <see cref="FilterProblem.TooManyValues"/> above <see cref="ValueSet.MaxValues"/> (01 §10).
    /// </summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ValueSet<T> result, out FilterProblem problem)
    {
        result = default;
        problem = FilterProblem.None;
        s = TrimSpace(s);
        if (s.IsEmpty) return true;
        if (s.Equals(EmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.Empty, out result);
        if (s.Equals(NotEmptyText, StringComparison.OrdinalIgnoreCase)) return Found(Filter.NotEmpty, out result);
        if (s.Equals(NothingText, StringComparison.OrdinalIgnoreCase)) return Found(Nothing, out result);

        var meaning = SetFlags.In | SetFlags.RejectsEmpty;
        if (s.EndsWith(EmptySuffix, StringComparison.OrdinalIgnoreCase))
        {
            s = TrimSpace(s[..^EmptySuffix.Length]);
            meaning &= ~SetFlags.RejectsEmpty;
        }
        if (!s.IsEmpty && s[0] == '!')
        {
            s = s[1..];
            meaning &= ~SetFlags.In;
        }
        problem = FilterProblem.Malformed;
        if (TrimSpace(s).IsEmpty || !SetValue<T>.HasForm) return false;
        var count = s.Count(',') + 1;
        if (count > ValueSet.MaxValues)
        {
            problem = FilterProblem.TooManyValues;
            return false;
        }

        var values = new T[count];
        var index = 0;
        foreach (var range in s.Split(','))
            if (!TryParseValue(s[range], out values[index++])) return false;
        problem = FilterProblem.None;
        result = Build(values, count, meaning);
        return true;
    }

    private static bool Found(ValueSet<T> value, out ValueSet<T> result)
    {
        result = value;
        return true;
    }

    // Only ASCII white space is insignificant: a value may start or end with any other character.
    private static ReadOnlySpan<char> TrimSpace(ReadOnlySpan<char> text) => text.Trim(" \t\r\n");

    private static bool TryParseValue(ReadOnlySpan<char> text, out T value)
    {
        text = TrimSpace(text);
        value = default!;
        if (text.IsEmpty) return false;
        if (text.IndexOf('%') < 0) return SetValue<T>.TryParse(text, out value);
        Span<char> plain = text.Length <= 256 ? stackalloc char[text.Length] : new char[text.Length];
        var length = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '%') plain[length++] = text[i];
            else if (i + 2 < text.Length && byte.TryParse(text.Slice(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            {
                plain[length++] = (char)code;
                i += 2;
            }
            else return false;
        }
        return length > 0 && SetValue<T>.TryParse(plain[..length], out value);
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

        public void AppendValue(T value)
        {
            if (_overflow) return;
            Span<char> buffer = stackalloc char[128];
            if (!SetValue<T>.TryFormat(value, buffer, out var length))
            {
                var array = new char[4096];
                if (!SetValue<T>.TryFormat(value, array, out length))
                {
                    _overflow = true;
                    return;
                }
                buffer = array;
            }
            var text = buffer[..length];
            var keyword = text.Equals(EmptyText, StringComparison.OrdinalIgnoreCase) || text.Equals(NothingText, StringComparison.OrdinalIgnoreCase);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                var edge = i == 0 || i == text.Length - 1;
                if (c is '%' or ',' or '|' || (i == 0 && (c == '!' || keyword)) || (edge && c is ' ' or '\t' or '\r' or '\n'))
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
