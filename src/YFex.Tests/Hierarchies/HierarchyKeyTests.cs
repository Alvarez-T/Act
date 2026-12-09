using YFex.Hierarchies;
using YFex.Tenancy;

namespace YFex.Tests.Hierarchies;

public sealed class HierarchyKeyTests
{
    [Theory]
    [MemberData(nameof(HierarchyKeyCases.Within), MemberType = typeof(HierarchyKeyCases))]
    public void Within_is_one_rule_for_every_key(string path, string ancestor, bool expected)
    {
        WithinThroughContract(HierarchyKeyCases.Tenancy(path), HierarchyKeyCases.Tenancy(ancestor)).Should().Be(expected, "TenancyPath");
        WithinThroughContract(HierarchyKeyCases.Path(path), HierarchyKeyCases.Path(ancestor)).Should().Be(expected, "HierarchyPath");
        WithinThroughContract(HierarchyKeyCases.Code(path), HierarchyKeyCases.Code(ancestor)).Should().Be(expected, "AccountCode");
    }

    [Theory]
    [MemberData(nameof(HierarchyKeyCases.Within), MemberType = typeof(HierarchyKeyCases))]
    public void The_range_holds_exactly_the_strict_descendants(string path, string ancestor, bool within)
    {
        bool strict = within && path != ancestor;
        RangeHolds(HierarchyKeyCases.Tenancy(path), HierarchyKeyCases.Tenancy(ancestor)).Should().Be(strict, "TenancyPath");
        RangeHolds(HierarchyKeyCases.Path(path), HierarchyKeyCases.Path(ancestor)).Should().Be(strict, "HierarchyPath");
        RangeHolds(HierarchyKeyCases.Code(path), HierarchyKeyCases.Code(ancestor)).Should().Be(strict, "AccountCode");
    }

    [Fact]
    public void Range_bounds_for_slash_and_dot()
    {
        var slash = HierarchyRange.Descendants(HierarchyPath<long>.FromKeys(12, 57));
        slash.Low.Should().Be("12/57/");
        slash.High.Should().Be("12/570");
        slash.IsAll.Should().BeFalse();
        slash.ToString().Should().Be("[12/57/, 12/570)");

        var dot = HierarchyRange.Descendants(AccountCode.Parse("1.01"));
        dot.Low.Should().Be("1.01.");
        dot.High.Should().Be("1.01/");

        var tenancy = HierarchyRange.Descendants(TenancyPath.Parse("0=acme"));
        tenancy.Low.Should().Be("0=acme/");
        tenancy.High.Should().Be("0=acme0");

        HierarchyRange.Descendants("a-b", '-').High.Should().Be("a-b.");
    }

    [Fact]
    public void The_root_range_is_every_non_empty_path()
    {
        var all = HierarchyRange.Descendants(HierarchyPath<long>.Root);
        all.IsAll.Should().BeTrue();
        all.Low.Should().BeEmpty();
        all.High.Should().BeNull();
        all.Contains("1").Should().BeTrue();
        all.Contains("").Should().BeFalse();
        all.ToString().Should().Be("all");
        FluentActions.Invoking(() => HierarchyRange.Descendants("a", char.MaxValue)).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Range_and_prefix_agree_with_ordinal_order_on_awkward_texts()
    {
        // Characters that sort right around the separator and its successor, and text beyond ASCII.
        string[] paths = ["a", "a/", "a/b", "a/b/c", "a.", "a-b", "a0", "a/0", "a//", "a/é", "a/\U0001F600", "a/￿", "ab", "aé", "b"];
        var range = HierarchyRange.Descendants("a", '/');
        foreach (var path in paths)
        {
            bool byPrefix = path.StartsWith("a/", StringComparison.Ordinal);
            range.Contains(path).Should().Be(byPrefix, path);
            bool byOrdinal = string.CompareOrdinal(path, range.Low) >= 0 && string.CompareOrdinal(path, range.High) < 0;
            byOrdinal.Should().Be(byPrefix, path);
        }
    }

    [Fact]
    public void Self_and_ancestors_walk_nearest_first_and_end_at_the_root()
    {
        Walk(TenancyPath.Parse("0=acme/1=sul/2=loja7")).Should().Equal("0=acme/1=sul/2=loja7", "0=acme/1=sul", "0=acme", "");
        Walk(HierarchyPath<long>.FromKeys(12, 57, 203)).Should().Equal("12/57/203", "12/57", "12", "");
        Walk(AccountCode.Parse("1.01.02")).Should().Equal("1.01.02", "1.01", "1", "");
        Walk(TenancyPath.None).Should().Equal("");
    }

    [Fact]
    public void Tenancy_path_is_a_hierarchy_key()
    {
        var store = TenancyPath.Parse("0=acme/1=sul/2=loja7");
        Root<TenancyPath>().Should().Be(TenancyPath.None);
        SeparatorOf<TenancyPath>().Should().Be('/');
        store.PathText.ToString().Should().Be("0=acme/1=sul/2=loja7");

        // A parent shares its child's text and still equals, hashes and writes like the parsed path.
        var parent = store.Parent;
        var parsed = TenancyPath.Parse("0=acme/1=sul");
        parent.Should().Be(parsed);
        (parent == parsed).Should().BeTrue();
        parent.GetHashCode().Should().Be(parsed.GetHashCode());
        parent.ToString().Should().Be("0=acme/1=sul");
        parent.Depth.Should().Be(2);
        parent.IsWithin(TenancyPath.Parse("0=acme")).Should().BeTrue();
        TenancyPath.Parse("0=acme/1=sul2").IsWithin(parent).Should().BeFalse();

        Span<byte> canonical = stackalloc byte[TenancyPath.MaxCanonicalLength];
        TenancyPath.TryWriteCanonical(parent, canonical, out int written).Should().BeTrue();
        Convert.ToHexString(canonical[..written]).Should().Be("0C00303D61636D652F313D73756C");
        System.Text.Json.JsonSerializer.Serialize(parent).Should().Be("\"0=acme/1=sul\"");
        Span<char> chars = stackalloc char[32];
        parent.TryFormat(chars, out int length).Should().BeTrue();
        chars[..length].ToString().Should().Be("0=acme/1=sul");
        parent.TryFormat(chars[..5], out _).Should().BeFalse();
    }

    private static bool WithinThroughContract<T>(T path, T ancestor) where T : struct, IHierarchyKey<T> => path.IsWithin(ancestor);

    private static bool RangeHolds<T>(T path, T ancestor) where T : struct, IHierarchyKey<T>
        => HierarchyRange.Descendants(ancestor).Contains(path.PathText);

    private static T Root<T>() where T : struct, IHierarchyKey<T> => T.Root;

    private static char SeparatorOf<T>() where T : struct, IHierarchyKey<T> => T.Separator;

    private static List<string> Walk<T>(T key) where T : struct, IHierarchyKey<T>
    {
        var texts = new List<string>();
        foreach (var step in key.SelfAndAncestors()) texts.Add(step.PathText.ToString());
        return texts;
    }
}
