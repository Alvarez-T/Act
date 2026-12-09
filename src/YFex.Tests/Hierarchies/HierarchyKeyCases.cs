using System.Globalization;
using YFex.Hierarchies;
using YFex.Tenancy;

namespace YFex.Tests.Hierarchies;

/// <summary>
/// One table of "within" cases run against every hierarchy key (hierarchies ⚑HR29: one rule): paths are written as their
/// segments, and each key type spells them its own way (<c>0=12/1=57</c>, <c>12/57</c>, <c>12.57</c>).
/// </summary>
public static class HierarchyKeyCases
{
    public static TheoryData<string, string, bool> Within => new()
    {
        { "12/57/203", "12/57/203", true },     // self
        { "12/57/203", "12/57", true },         // parent
        { "12/57/203", "12", true },            // ancestor
        { "12/57/203", "", true },              // everything is within the root
        { "", "", true },
        { "", "12", false },                    // the root is within nothing else
        { "12", "12/57", false },               // an ancestor is not within its descendant
        { "12/570", "12/57", false },           // prefix of the text, not of the segments
        { "12/57", "12/5", false },
        { "125", "12", false },
        { "12/57", "13", false },
        { "13/57", "12/57", false },            // same last segment, other branch
        { "12/57/203", "57", false },           // a segment, not a prefix
        { "1/2/3/4/5/6/7/8", "1/2/3/4", true },
    };

    public static TenancyPath Tenancy(string segments)
    {
        if (segments.Length == 0) return TenancyPath.None;
        var parts = segments.Split('/');
        return TenancyPath.Parse(string.Join('/', parts.Select((value, rank) => $"{rank}={value}")));
    }

    public static HierarchyPath<long> Path(string segments) => HierarchyPath<long>.Parse(segments);

    public static AccountCode Code(string segments) => AccountCode.Parse(segments.Replace('/', '.'));
}

/// <summary>An app code that is its own position (<c>1.01.02</c>), as 01 §4 describes: the kind of key an app writes.</summary>
public readonly record struct AccountCode : IHierarchyKey<AccountCode>
{
    private readonly string? _text;
    private readonly int _length;

    private AccountCode(string text, int length)
    {
        _text = text;
        _length = length;
    }

    public static char Separator => '.';

    public static AccountCode Root => default;

    public ReadOnlySpan<char> PathText => _text.AsSpan(0, _length);

    public int Depth => PathText.IsEmpty ? 0 : PathText.Count('.') + 1;

    public AccountCode Parent
    {
        get
        {
            int last = PathText.LastIndexOf('.');
            return last <= 0 || _text is null ? default : new AccountCode(_text, last);
        }
    }

    public bool IsWithin(in AccountCode ancestor)
    {
        var path = PathText;
        var prefix = ancestor.PathText;
        if (prefix.IsEmpty) return true;
        return path.StartsWith(prefix) && (path.Length == prefix.Length || path[prefix.Length] == '.');
    }

    public AncestorEnumerator<AccountCode> SelfAndAncestors() => new(this);

    public bool Equals(AccountCode other) => PathText.SequenceEqual(other.PathText);

    public override int GetHashCode() => string.GetHashCode(PathText, StringComparison.Ordinal);

    public override string ToString() => PathText.ToString();

    public static AccountCode Parse(string text)
    {
        if (text.Length == 0) return default;
        foreach (var part in text.Split('.'))
            if (part.Length == 0 || !part.All(char.IsAsciiDigit)) throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"Not a code: {text}"));
        return new AccountCode(text, text.Length);
    }
}
