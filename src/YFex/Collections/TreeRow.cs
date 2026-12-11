using System.ComponentModel;
using System.Runtime.CompilerServices;
using YFex.Hierarchies;

namespace YFex.Primitives.Collections;

/// <summary>What a visible row of an <see cref="IObservableTree"/> is: a node, or the row that loads more of a level.</summary>
public enum TreeRowKind
{
    /// <summary>A node of the tree, with its row.</summary>
    Node,

    /// <summary>"⋯ 212 more": loads the level's next page when shown or clicked.</summary>
    LoadMore,

    /// <summary>"⋯ earlier": above a level that was opened at a node (reveal), loads the page before it (⚑HR63).</summary>
    LoadEarlier,
}

/// <summary>
/// A visible row of an <see cref="IObservableTree"/> seen without its key and row types, as a tree grid or tree view draws it:
/// indent, expander, count, and the "load more" rows (hierarchies 04 §4).
/// </summary>
public interface ITreeRow : INotifyPropertyChanged
{
    TreeRowKind Kind { get; }

    /// <summary>The app's row; null for <see cref="TreeRowKind.LoadMore"/> and <see cref="TreeRowKind.LoadEarlier"/> rows.</summary>
    object? Row { get; }

    /// <summary>0 for a top-level row: the indent.</summary>
    int Depth { get; }

    /// <summary>The node's children, −1 when the source does not know; 0 for the load rows.</summary>
    int ChildCount { get; }

    /// <summary>True when the row shows an expander.</summary>
    bool IsExpandable { get; }

    bool IsExpanded { get; }

    /// <summary>A request for this row's children (or, for a load row, its page) is running.</summary>
    bool IsLoading { get; }

    /// <summary>For a <see cref="TreeRowKind.LoadMore"/> row: the rows not loaded yet, when the source counted them.</summary>
    int? Remaining { get; }
}

/// <summary>
/// A visible row of an <see cref="ObservableTree{TKey, TRow}"/>. One object per loaded key: a reload or a live change refreshes
/// <see cref="Row"/> and <see cref="Node"/> in place, so a grid that keeps its selection by object keeps it (⚑HR61).
/// </summary>
public sealed class TreeRow<TKey, TRow> : ITreeRow where TKey : struct, IEquatable<TKey>
{
    private TRow? _row;
    private TreeNodeInfo<TKey> _node;
    private bool _isExpandable;
    private bool _isExpanded;
    private bool _isLoading;
    private int? _remaining;

    internal TreeRow(TreeItem<TKey, TRow> item)
    {
        Kind = TreeRowKind.Node;
        Key = item.Node.Key;
        _row = item.Row;
        _node = item.Node;
        _isExpandable = item.Node.IsExpandable;
    }

    internal TreeRow(TreeRowKind kind, TKey? parent, int depth)
    {
        Kind = kind;
        LevelParent = parent;
        _node = new TreeNodeInfo<TKey>(default, parent, depth, 0);
    }

    public TreeRowKind Kind { get; }

    /// <summary>The node's key; default for a load row.</summary>
    public TKey Key { get; }

    /// <summary>The app's row; default for a load row.</summary>
    public TRow? Row { get => _row; internal set => Set(ref _row, value); }

    /// <summary>Where the node sits: parent, depth, child count.</summary>
    public TreeNodeInfo<TKey> Node
    {
        get => _node;
        internal set
        {
            var depthChanged = value.Depth != _node.Depth;
            var countChanged = value.ChildCount != _node.ChildCount;
            _node = value;
            OnPropertyChanged();
            if (depthChanged) OnPropertyChanged(nameof(Depth));
            if (countChanged) OnPropertyChanged(nameof(ChildCount));
        }
    }

    /// <summary>The parent of the level a load row belongs to (null: the top level); the node's parent for a node.</summary>
    public TKey? Parent => Kind == TreeRowKind.Node ? _node.Parent : LevelParent;

    internal TKey? LevelParent { get; }

    public int Depth => _node.Depth;

    public int ChildCount => _node.ChildCount;

    public bool IsExpandable { get => _isExpandable; internal set => Set(ref _isExpandable, value); }

    public bool IsExpanded { get => _isExpanded; internal set => Set(ref _isExpanded, value); }

    public bool IsLoading { get => _isLoading; internal set => Set(ref _isLoading, value); }

    public int? Remaining { get => _remaining; internal set => Set(ref _remaining, value); }

    object? ITreeRow.Row => _row;

    public event PropertyChangedEventHandler? PropertyChanged;

    public override string ToString() => Kind == TreeRowKind.Node ? $"{Key} (depth {Depth})" : $"{Kind} under {LevelParent?.ToString() ?? "top"}";

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
