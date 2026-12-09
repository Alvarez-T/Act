using System.Text.Json;
using YFex.Hierarchies;

namespace YFex.Tests.Hierarchies;

public sealed class HierarchyPathTests
{
    [Theory]
    [InlineData("12")]
    [InlineData("12/57/203")]
    [InlineData("0/-1/9223372036854775807")]
    public void Valid_texts_parse_and_round_trip(string text)
    {
        HierarchyPath<long>.TryParse(text, out var path).Should().BeTrue();
        path.ToString().Should().Be(text);
        HierarchyPath<long>.Parse(text.AsSpan()).Should().Be(path);
        HierarchyPath<long>.IsValid(text).Should().BeTrue();
        path.IsRoot.Should().BeFalse();
    }

    [Theory]
    [InlineData("/12")]                  // leading separator
    [InlineData("12/")]                  // trailing separator
    [InlineData("12//57")]
    [InlineData("012")]                  // not the key's own text
    [InlineData("+12")]
    [InlineData(" 12")]
    [InlineData("12/x")]                 // not a key
    [InlineData("9223372036854775808")]  // out of range
    public void Invalid_texts_are_rejected(string text)
    {
        HierarchyPath<long>.TryParse(text, out _).Should().BeFalse();
        FluentActions.Invoking(() => HierarchyPath<long>.Parse(text)).Should().Throw<FormatException>();
    }

    [Fact]
    public void Root_is_default_and_empty()
    {
        HierarchyPath<long> root = default;
        root.Should().Be(HierarchyPath<long>.Root);
        root.IsRoot.Should().BeTrue();
        root.Depth.Should().Be(0);
        root.Parent.Should().Be(root);
        root.ToString().Should().BeEmpty();
        HierarchyPath<long>.Parse((string?)null).Should().Be(root);
        HierarchyPath<long>.Parse("").Should().Be(root);
        HierarchyPath<long>.FromKeys().Should().Be(root);
        FluentActions.Invoking(() => root.Node).Should().Throw<InvalidOperationException>();
        Keys(root).Should().BeEmpty();
    }

    [Fact]
    public void Keys_node_parent_and_depth()
    {
        var path = HierarchyPath<long>.FromKeys(12, 57, 203);
        path.ToString().Should().Be("12/57/203");
        path.Depth.Should().Be(3);
        path.Node.Should().Be(203);
        Keys(path).Should().Equal(12, 57, 203);
        path.Parent.Should().Be(HierarchyPath<long>.Parse("12/57"));
        path.Parent.Node.Should().Be(57);
        path.Parent.Parent.Parent.IsRoot.Should().BeTrue();
        Keys(path.Parent).Should().Equal(12, 57);
        path.Parent.Child(9).ToString().Should().Be("12/57/9");
    }

    [Fact]
    public void Guid_keys_use_their_invariant_text()
    {
        var a = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
        var b = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");
        var path = HierarchyPath<Guid>.FromKeys(a, b);
        path.ToString().Should().Be("0f8fad5b-d9cb-469f-a165-70867728950e/7c9e6679-7425-40de-944b-e07fc1f90ae7");
        HierarchyPath<Guid>.Parse(path.ToString()).Should().Be(path);
        path.Node.Should().Be(b);
        HierarchyPath<Guid>.TryParse("0F8FAD5B-D9CB-469F-A165-70867728950E", out _).Should().BeFalse("upper case is not the key's own text");
    }

    [Fact]
    public void Keys_whose_text_has_a_separator_are_refused()
    {
        FluentActions.Invoking(() => HierarchyPath<Code>.Root.Child(new Code("a/b"))).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => HierarchyPath<Code>.Root.Child(new Code(""))).Should().Throw<ArgumentException>();
        HierarchyPath<Code>.Root.Child(new Code("a-b")).ToString().Should().Be("a-b");
        HierarchyPath<Code>.Root.Child(new Code(new string('x', 300))).Depth.Should().Be(1);   // longer than the stack buffer
    }

    [Fact]
    public void Limits_are_32_levels_and_900_utf8_bytes()
    {
        var keys = Enumerable.Range(1, 32).Select(i => (long)i).ToArray();
        HierarchyPath<long>.FromKeys(keys).Depth.Should().Be(32);
        FluentActions.Invoking(() => HierarchyPath<long>.FromKeys(keys).Child(33)).Should().Throw<ArgumentException>();
        HierarchyPath<long>.IsValid(string.Join('/', Enumerable.Range(1, 33))).Should().BeFalse();

        HierarchyPath<Code>.Root.Child(new Code(new string('a', 900))).ToString().Length.Should().Be(900);
        FluentActions.Invoking(() => HierarchyPath<Code>.Root.Child(new Code(new string('a', 901)))).Should().Throw<ArgumentException>();
        HierarchyPath<Code>.IsValid(new string('é', 450)).Should().BeTrue();            // 900 bytes
        HierarchyPath<Code>.IsValid(new string('é', 451)).Should().BeFalse();
    }

    [Fact]
    public void Rebase_rewrites_the_prefix()
    {
        var path = HierarchyPath<long>.FromKeys(12, 57, 203);
        var from = HierarchyPath<long>.FromKeys(12);
        var to = HierarchyPath<long>.FromKeys(9, 4);
        path.Rebase(from, to).ToString().Should().Be("9/4/57/203");
        path.Rebase(from, HierarchyPath<long>.Root).ToString().Should().Be("57/203");
        path.Rebase(HierarchyPath<long>.Root, to).ToString().Should().Be("9/4/12/57/203");
        path.Rebase(path, to).Should().Be(to);
        FluentActions.Invoking(() => path.Rebase(HierarchyPath<long>.FromKeys(13), to)).Should().Throw<ArgumentException>();
        var deep = HierarchyPath<long>.FromKeys([.. Enumerable.Range(1, 31).Select(i => (long)i)]);
        FluentActions.Invoking(() => path.Rebase(from, deep)).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Parents_equal_and_hash_like_parsed_paths()
    {
        var parent = HierarchyPath<long>.Parse("12/57/203").Parent;
        var parsed = HierarchyPath<long>.Parse("12/57");
        parent.Should().Be(parsed);
        parent.GetHashCode().Should().Be(parsed.GetHashCode());
        new HashSet<HierarchyPath<long>> { parsed }.Contains(parent).Should().BeTrue();
        parent.Should().NotBe(HierarchyPath<long>.Parse("12/5"));
    }

    [Theory]
    [InlineData("", "0000")]
    [InlineData("12", "02003132")]
    [InlineData("12/57", "050031322F3537")]
    public void Canonical_golden_bytes(string text, string hex)
    {
        var path = HierarchyPath<long>.Parse(text);
        Span<byte> buffer = stackalloc byte[HierarchyPath<long>.MaxCanonicalLength];
        HierarchyPath<long>.TryWriteCanonical(path, buffer, out int written).Should().BeTrue();
        Convert.ToHexString(buffer[..written]).Should().Be(hex);
        HierarchyPath<long>.TryReadCanonical(Convert.FromHexString(hex), out var read, out int consumed).Should().BeTrue();
        read.Should().Be(path);
        consumed.Should().Be(written);
        HierarchyPath<long>.TryWriteCanonical(path, buffer[..(written - 1)], out _).Should().BeFalse();
        HierarchyPath<long>.TryReadCanonical(Convert.FromHexString("0200303132"), out _, out _).Should().BeFalse("'01' is not canonical");
    }

    [Fact]
    public void Canonical_bytes_of_a_parent_are_its_own_text()
    {
        var parent = HierarchyPath<long>.Parse("12/57/203").Parent;
        Span<byte> buffer = stackalloc byte[16];
        HierarchyPath<long>.TryWriteCanonical(parent, buffer, out int written).Should().BeTrue();
        Convert.ToHexString(buffer[..written]).Should().Be("050031322F3537");
    }

    [Fact]
    public void Json_is_the_text_and_null_for_the_root()
    {
        var path = HierarchyPath<long>.Parse("12/57/203").Parent;
        JsonSerializer.Serialize(path).Should().Be("\"12/57\"");
        JsonSerializer.Deserialize<HierarchyPath<long>>("\"12/57\"").Should().Be(path);
        JsonSerializer.Serialize(HierarchyPath<long>.Root).Should().Be("null");
        JsonSerializer.Deserialize<HierarchyPath<long>>("null").IsRoot.Should().BeTrue();
        FluentActions.Invoking(() => JsonSerializer.Deserialize<HierarchyPath<long>>("\"12//5\"")).Should().Throw<JsonException>();
        FluentActions.Invoking(() => JsonSerializer.Deserialize<HierarchyPath<long>>("12")).Should().Throw<JsonException>();
    }

    [Fact]
    public void Formats_into_a_span()
    {
        var path = HierarchyPath<long>.Parse("12/57/203").Parent;
        Span<char> chars = stackalloc char[8];
        path.TryFormat(chars, out int written).Should().BeTrue();
        chars[..written].ToString().Should().Be("12/57");
        path.TryFormat(chars[..4], out _).Should().BeFalse();
        $"{path}".Should().Be("12/57");
    }

    private static List<long> Keys(HierarchyPath<long> path)
    {
        var keys = new List<long>();
        foreach (long key in path.Keys) keys.Add(key);
        return keys;
    }

    /// <summary>A string-backed id whose text the test picks.</summary>
    private readonly record struct Code(string Text) : ISpanFormattable, ISpanParsable<Code>
    {
        public string ToString(string? format, IFormatProvider? formatProvider) => Text;

        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        {
            charsWritten = 0;
            if (!Text.AsSpan().TryCopyTo(destination)) return false;
            charsWritten = Text.Length;
            return true;
        }

        public static Code Parse(string s, IFormatProvider? provider) => new(s);

        public static bool TryParse(string? s, IFormatProvider? provider, out Code result)
        {
            result = new Code(s ?? "");
            return s is not null;
        }

        public static Code Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(s.ToString());

        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Code result)
        {
            result = new Code(s.ToString());
            return true;
        }
    }
}
