namespace YFex.Hierarchies;

/// <summary>
/// A value that knows its place in a tree from its own text (hierarchies ⚑HR2, 05 §1): a materialized path such as
/// <see cref="YFex.Tenancy.TenancyPath"/> or <see cref="HierarchyPath{TKey}"/>, or an app code that is its own position
/// (<c>1.01.02</c>, <see cref="Separator"/> <c>'.'</c>). Ancestors are prefixes of the text that end at a separator, so
/// "within" is a prefix test in memory and an ordinal range in SQL and key-value scans (<see cref="HierarchyRange"/>).
/// </summary>
/// <example><code>
/// foreach (var scope in store.Path.SelfAndAncestors())          // 0=acme/1=sul/2=loja7 → 0=acme/1=sul → 0=acme → root
///     if (settings.TryGetValue(scope, out var zone)) return zone;
///
/// bool visible = row.Scope.IsWithin(caller.Scope);
/// </code></example>
public interface IHierarchyKey<TSelf> : IEquatable<TSelf> where TSelf : struct, IHierarchyKey<TSelf>
{
    /// <summary>The level separator: <c>'/'</c> for paths, <c>'.'</c> for account-style codes.</summary>
    static abstract char Separator { get; }

    /// <summary>The empty path above every node (<c>default</c>); everything is within it.</summary>
    static abstract TSelf Root { get; }

    /// <summary>The number of levels: 0 for <see cref="Root"/>, 1 for a top-level node.</summary>
    int Depth { get; }

    /// <summary>The key one level up; <see cref="Root"/> for a top-level node and for <see cref="Root"/> itself.</summary>
    TSelf Parent { get; }

    /// <summary>True when this key is <paramref name="ancestor"/> or lies below it. Everything is within <see cref="Root"/>.</summary>
    bool IsWithin(in TSelf ancestor);

    /// <summary>The stored text, compared ordinally; empty for <see cref="Root"/>.</summary>
    ReadOnlySpan<char> PathText { get; }

    /// <summary>This key, then each ancestor up to and including <see cref="Root"/>, nearest first, without allocating.</summary>
    AncestorEnumerator<TSelf> SelfAndAncestors();
}

/// <summary>
/// Walks a key and its ancestors, nearest first, ending with the root (<see cref="IHierarchyKey{TSelf}.SelfAndAncestors"/>).
/// A struct: <c>foreach</c> over it allocates nothing when the key's <see cref="IHierarchyKey{TSelf}.Parent"/> does not.
/// </summary>
public struct AncestorEnumerator<TSelf> where TSelf : struct, IHierarchyKey<TSelf>
{
    private TSelf _next;
    private TSelf _current;
    private bool _hasNext;

    /// <summary>Starts at <paramref name="self"/>.</summary>
    public AncestorEnumerator(TSelf self)
    {
        _next = self;
        _current = default;
        _hasNext = true;
    }

    /// <summary>The key at the current step.</summary>
    public readonly TSelf Current => _current;

    /// <summary>Moves one level up; false after the root.</summary>
    public bool MoveNext()
    {
        if (!_hasNext) return false;
        _current = _next;
        if (_current.PathText.IsEmpty) _hasNext = false;
        else _next = _current.Parent;
        return true;
    }

    /// <summary>Lets <c>foreach</c> use the enumerator directly.</summary>
    public readonly AncestorEnumerator<TSelf> GetEnumerator() => this;
}
