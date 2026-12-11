using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using YFex.Hierarchies;

namespace YFex.Primitives.Collections;

/// <summary>
/// A tree loaded on demand, seen as the flat list of its visible rows without its key and row types, so a tree grid or tree view
/// can drive it (hierarchies 04 §4, ⚑HR24): expand and collapse rows, load the next or the earlier page of a level, change the
/// search, reload, retry. <see cref="ObservableTree{TKey, TRow}"/> is the implementation.
/// </summary>
public interface IObservableTree : IList, INotifyCollectionChanged, INotifyPropertyChanged
{
    /// <summary>The app's row type, known before any row is loaded (a grid builds its columns from it).</summary>
    Type RowType { get; }

    /// <summary>Rows per request and level.</summary>
    int PageSize { get; }

    /// <summary>True once the top level has arrived.</summary>
    bool HasLoaded { get; }

    /// <summary>A request is running.</summary>
    bool IsLoading { get; }

    /// <summary>Why the last request failed, or null. <see cref="RetryAsync"/> repeats it.</summary>
    Exception? Error { get; }

    /// <summary>Search and filters every request carries.</summary>
    ViewSpec View { get; }

    /// <summary>The rows are a search's matches shown with their ancestors, not the tree's levels.</summary>
    bool IsSearching { get; }

    /// <summary>Loads the top level (again: from scratch).</summary>
    Task LoadAsync();

    /// <summary>Expands a collapsed row, collapses an expanded one.</summary>
    Task ToggleAsync(ITreeRow row);

    /// <summary>Shows the row's children, loading their first page when they are not loaded yet.</summary>
    Task ExpandAsync(ITreeRow row);

    /// <summary>Hides the row's children (kept loaded); cancels their request when it still runs.</summary>
    void Collapse(ITreeRow row);

    /// <summary>Loads the page a <see cref="TreeRowKind.LoadMore"/> or <see cref="TreeRowKind.LoadEarlier"/> row stands for.</summary>
    Task LoadMoreAsync(ITreeRow loadRow);

    /// <summary>New search or filters: a search shows matches in context, filters apply per level; the earlier expansion comes back when cleared.</summary>
    Task SetViewAsync(ViewSpec view);

    /// <summary>The data changed elsewhere: every loaded level is read again; rows, expansion and selection are kept by key.</summary>
    Task ReloadAsync();

    /// <summary>Repeats the request that failed.</summary>
    Task RetryAsync();

    /// <summary>True when the row's key is selected.</summary>
    bool IsSelected(ITreeRow row);

    /// <summary>
    /// The selection shown is now <paramref name="rows"/>: their keys become selected, the loaded rows not among them are no longer
    /// selected, and selected keys that are not loaded stay selected (⚑HR61).
    /// </summary>
    void SelectRows(IEnumerable<ITreeRow> rows);
}

/// <summary>
/// The visible rows of a tree loaded a level at a time from an <see cref="ITreeSource{TKey, TRow}"/> (hierarchies 04 §2–§6, ⚑HR24):
/// expanding a row inserts its children's first page after it as one change, collapsing removes them as one change and keeps them
/// loaded; a long level ends in a "⋯ 212 more" row and a level opened at a node (reveal) starts with a "⋯ earlier" row. Expansion
/// and selection are kept by key, one <see cref="TreeRow{TKey, TRow}"/> object per loaded key, so a reload or a live change keeps
/// them (⚑HR61). Connected to a change stream (it is an <see cref="ITreeChangeSink{TKey}"/>), it applies each change to the loaded
/// part only and never reloads the whole tree.
/// </summary>
/// <remarks>
/// <para>Use it on the thread that created it (the UI thread): changes delivered from another thread are posted to the
/// <see cref="SynchronizationContext"/> it was created on. Requests follow 04 §2: never for a row without children, one at a time
/// per level, a collapse cancels the level's pending request, expanding to a level is one request, restoring a saved expansion is
/// one request per expanded row, parents first, at most four at a time.</para>
/// <para>A view with search text shows the matches with their ancestors (<see cref="ITreeSource{TKey, TRow}.SearchAsync"/>);
/// filters alone apply per level. Built from a children delegate only, it cannot reveal, search in context or refresh a changed
/// row: search then filters per level, and live changes only adjust counts.</para>
/// </remarks>
/// <example><code>
/// public ObservableTree&lt;AccountId, AccountRow&gt; Accounts =&gt; field ??= new(accountsSource, pageSize: 200);
///
/// &lt;y:YTreeDataGrid ItemsSource="{Binding Accounts}" /&gt;
///
/// await Accounts.RevealAsync(account);                  // deep link: opens the chain, each level at the next ancestor
/// table.Changes = Accounts;                             // live: moves and inserts show without a reload
/// </code></example>
public class ObservableTree<TKey, TRow> : IObservableTree, IReadOnlyList<TreeRow<TKey, TRow>>, ITreeChangeSink<TKey>
    where TKey : struct, IEquatable<TKey>
{
    private const int RestoreConcurrency = 4;

    private readonly ITreeSource<TKey, TRow> _source;
    private readonly bool _answersPaths;
    private readonly SynchronizationContext? _context;
    private readonly List<TreeRow<TKey, TRow>> _visible = [];
    private readonly Dictionary<ParentKey, Level> _levels = [];
    private readonly Dictionary<TKey, TreeRow<TKey, TRow>> _rows = [];
    private readonly HashSet<TKey> _expanded = [];
    private readonly HashSet<TKey> _selected = [];
    private readonly SemaphoreSlim _changes = new(1, 1);

    private Search? _search;
    private ViewSpec _view;
    private Func<Task>? _retry;
    private Exception? _error;
    private int _running;
    private bool _hasLoaded;
    private int _rebuilding;

    /// <param name="source">Pages, paths and search of the tree.</param>
    /// <param name="pageSize">Rows per request and level.</param>
    /// <param name="view">Initial search and filters; <see cref="ViewSpec.Default"/> when null.</param>
    public ObservableTree(ITreeSource<TKey, TRow> source, int pageSize = 100, ViewSpec? view = null)
        : this(source, answersPaths: true, pageSize, view)
    {
    }

    /// <summary>A tree that loads children only, through <paramref name="children"/> (a Cqrs query, 07 §2): no reveal, no search in context.</summary>
    public ObservableTree(Func<TreeRequest<TKey>, CancellationToken, ValueTask<TreePage<TKey, TRow>>> children, int pageSize = 100, ViewSpec? view = null)
        : this(new ChildrenOnly(children ?? throw new ArgumentNullException(nameof(children))), answersPaths: false, pageSize, view)
    {
    }

    private ObservableTree(ITreeSource<TKey, TRow> source, bool answersPaths, int pageSize, ViewSpec? view)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _source = source;
        _answersPaths = answersPaths;
        PageSize = pageSize;
        _view = view ?? ViewSpec.Default;
        _context = SynchronizationContext.Current;
    }

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public event PropertyChangedEventHandler? PropertyChanged;

    public Type RowType => typeof(TRow);

    public int PageSize { get; }

    public int Count => _visible.Count;

    public TreeRow<TKey, TRow> this[int index] => _visible[index];

    public bool HasLoaded { get => _hasLoaded; private set => Set(ref _hasLoaded, value); }

    public bool IsLoading => _running > 0;

    public Exception? Error { get => _error; private set => Set(ref _error, value); }

    public ViewSpec View { get => _view; private set => Set(ref _view, value); }

    public bool IsSearching => _search is not null;

    /// <summary>True when the source answers paths and search: <see cref="RevealAsync"/> works and changed rows are read again.</summary>
    public bool CanReveal => _answersPaths;

    /// <summary>The expanded rows' keys, loaded or not: save them to restore the tree with <see cref="RestoreExpansionAsync"/>.</summary>
    public IReadOnlyCollection<TKey> ExpandedKeys => _expanded;

    /// <summary>The selected keys, loaded or not (⚑HR61).</summary>
    public IReadOnlyCollection<TKey> SelectedKeys => _selected;

    /// <summary>Where <paramref name="row"/> shows, or −1.</summary>
    public int IndexOf(TreeRow<TKey, TRow> row) => _visible.IndexOf(row);

    /// <summary>The loaded row of <paramref name="key"/>, or null.</summary>
    public TreeRow<TKey, TRow>? Find(TKey key) => _rows.GetValueOrDefault(key);

    /// <summary>Selects <paramref name="keys"/> (replacing the selection).</summary>
    public void Select(IEnumerable<TKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        _selected.Clear();
        _selected.UnionWith(keys);
        OnPropertyChanged(nameof(SelectedKeys));
    }

    public bool IsSelected(ITreeRow row) => row is TreeRow<TKey, TRow> { Kind: TreeRowKind.Node } node && _selected.Contains(node.Key);

    public void SelectRows(IEnumerable<ITreeRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _selected.RemoveWhere(_rows.ContainsKey);
        foreach (var row in rows)
            if (row is TreeRow<TKey, TRow> { Kind: TreeRowKind.Node } node) _selected.Add(node.Key);
        OnPropertyChanged(nameof(SelectedKeys));
    }

    // --- Loading ---

    public async Task LoadAsync()
    {
        var root = LevelOf(null, 0);
        CancelAll();
        var page = await Fetch(root, ct => _source.ChildrenAsync(new TreeRequest<TKey>(null, Tree(_view), PageSize), ct), null, LoadAsync);
        if (page is null) return;
        _levels.Clear();
        _levels[ParentKey.Top] = root;
        Batch(() => Fill(root, page, Placement.Replace));
        HasLoaded = true;
        Rebuild();
    }

    public Task ToggleAsync(ITreeRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (!row.IsExpanded) return ExpandAsync(row);
        Collapse(row);
        return Task.CompletedTask;
    }

    public async Task ExpandAsync(ITreeRow row)
    {
        if (row is not TreeRow<TKey, TRow> { Kind: TreeRowKind.Node } node || node.IsExpanded || !node.IsExpandable) return;
        if (_search is { } search)
        {
            search.Collapsed.Remove(node.Key);
            node.IsExpanded = true;
            var at = _visible.IndexOf(node);
            if (at >= 0) Insert(at + 1, search.Below(node));
            return;
        }

        _expanded.Add(node.Key);
        node.IsExpanded = true;
        var level = LevelOf(node.Key, node.Depth + 1);
        if (!level.Loaded)
        {
            await LoadFirstAsync(level, node);
            if (!level.Loaded)
            {
                node.IsExpanded = false;                // failed or cancelled: RetryAsync expands it again
                _expanded.Remove(node.Key);
                return;
            }
            if (!node.IsExpanded) return;
        }
        var index = _visible.IndexOf(node);
        if (index < 0 || (index + 1 < _visible.Count && _visible[index + 1].Depth > node.Depth)) return;   // hidden, or already shown
        var segment = new List<TreeRow<TKey, TRow>>();
        AppendSegment(segment, level);
        Insert(index + 1, segment);
    }

    public void Collapse(ITreeRow row)
    {
        if (row is not TreeRow<TKey, TRow> { Kind: TreeRowKind.Node } node || !node.IsExpanded) return;
        node.IsExpanded = false;
        if (_search is { } search) search.Collapsed.Add(node.Key);
        else
        {
            _expanded.Remove(node.Key);
            if (_levels.TryGetValue(ParentKey.Of(node.Key), out var level) && !level.Loaded) level.Pending?.Cancel();
        }
        var index = _visible.IndexOf(node);
        if (index >= 0) Remove(index + 1, Extent(index));
    }

    public async Task LoadMoreAsync(ITreeRow loadRow)
    {
        if (loadRow is not TreeRow<TKey, TRow> { Kind: TreeRowKind.LoadMore or TreeRowKind.LoadEarlier } load || load.IsLoading) return;
        if (_search is { } search)
        {
            await SearchMoreAsync(search, load);
            return;
        }
        if (!_levels.TryGetValue(ParentKey.Of(load.LevelParent), out var level)) return;

        var earlier = load.Kind == TreeRowKind.LoadEarlier;
        var request = earlier
            ? new TreeRequest<TKey>(level.Parent, Tree(_view), PageSize, Before: level.Previous)
            : new TreeRequest<TKey>(level.Parent, Tree(_view), PageSize, level.Next);
        if (earlier ? level.Previous is null : level.Next is null) return;
        var page = await Fetch(level, ct => _source.ChildrenAsync(request, ct), load, () => LoadMoreAsync(load));
        if (page is null || !ReferenceEquals(earlier ? level.Earlier : level.More, load)) return;

        var added = Fill(level, page, earlier ? Placement.Prepend : Placement.Append);
        var segment = new List<TreeRow<TKey, TRow>>();
        foreach (var row in added) AppendRow(segment, row);
        var at = _visible.IndexOf(load);
        if (at >= 0) Insert(earlier ? at + 1 : at, segment);
        SyncLoadRows(level);
    }

    /// <summary>Expands the top level to <paramref name="depth"/> levels in one request (04 §2 rule 3); deeper parents cut at the page size end in "more" rows.</summary>
    public async Task ExpandToLevelAsync(int depth)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);
        if (_search is not null) return;
        var root = LevelOf(null, 0);
        var page = await Fetch(root, ct => _source.ChildrenAsync(new TreeRequest<TKey>(null, Tree(_view), PageSize, MaxDepth: depth), ct), null,
            () => ExpandToLevelAsync(depth));
        if (page is null) return;
        Batch(() => Fill(root, page, Placement.Replace));
        HasLoaded = true;
        Rebuild();
    }

    /// <summary>
    /// Expands the rows of <paramref name="keys"/> (a saved <see cref="ExpandedKeys"/>): one request per expanded row whose children
    /// are not loaded, parents first, at most four at a time; keys under rows that are not expanded wait until those are.
    /// </summary>
    public async Task RestoreExpansionAsync(IEnumerable<TKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        _expanded.UnionWith(keys);
        if (_search is not null) return;
        if (!HasLoaded) await LoadAsync();
        var tried = new HashSet<TKey>();
        while (true)
        {
            var batch = new List<TreeRow<TKey, TRow>>(RestoreConcurrency);
            foreach (var row in _visible)
                if (row.Kind == TreeRowKind.Node && !row.IsExpanded && row.IsExpandable && _expanded.Contains(row.Key) && tried.Add(row.Key))
                {
                    batch.Add(row);
                    if (batch.Count == RestoreConcurrency) break;
                }
            if (batch.Count == 0) return;
            var expands = new Task[batch.Count];
            for (var i = 0; i < batch.Count; i++) expands[i] = ExpandAsync(batch[i]);
            await Task.WhenAll(expands);
        }
    }

    /// <summary>
    /// Opens the tree at <paramref name="key"/> (deep link, "go to"): the chain from the top, each level not showing the next
    /// ancestor read as one page starting at it (⚑HR59), every ancestor expanded; returns the node's row, or null when unknown.
    /// </summary>
    /// <exception cref="NotSupportedException">The tree was built from a children delegate only.</exception>
    public async Task<TreeRow<TKey, TRow>?> RevealAsync(TKey key)
    {
        if (!_answersPaths) throw new NotSupportedException("This tree was built from a children delegate: give it an ITreeSource to reveal rows.");
        if (_search is not null) await SetViewAsync(Tree(_view));
        var chain = await Fetch(null, ct => _source.PathToAsync(key, ct), null, () => RevealAsync(key));
        if (chain is null || chain.Count == 0) return null;

        TKey? parent = null;
        for (var i = 0; i < chain.Count; i++)
        {
            var target = chain[i].Node.Key;
            var level = LevelOf(parent, chain[i].Node.Depth);
            if (!level.Loaded || !level.Rows.Exists(row => row.Key.Equals(target)))
            {
                var page = await Fetch(level, ct => _source.ChildrenAsync(new TreeRequest<TKey>(parent, Tree(_view), PageSize, StartAt: target), ct),
                    null, () => RevealAsync(key));
                if (page is null) return null;
                Batch(() => Fill(level, page, Placement.Replace));
            }
            if (parent is null) HasLoaded = true;
            if (i < chain.Count - 1 && _rows.TryGetValue(target, out var ancestor))
            {
                _expanded.Add(target);
                ancestor.IsExpandable = true;
                ancestor.IsExpanded = true;
            }
            parent = target;
        }
        Rebuild();
        return _rows.GetValueOrDefault(key);
    }

    public async Task SetViewAsync(ViewSpec view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var filtersChanged = !SameFilters(Tree(view), Tree(_view));
        View = view;
        if (view.Search is not null && _answersPaths)
        {
            await StartSearchAsync(view);
            return;
        }

        if (_search is not null)
        {
            EndSearch();
            OnPropertyChanged(nameof(IsSearching));
        }
        if (!HasLoaded) return;
        if (filtersChanged || !_answersPaths) await ReloadAsync();
        else Rebuild();
    }

    public async Task ReloadAsync()
    {
        if (_search is not null)
        {
            await StartSearchAsync(_view);
            return;
        }
        if (!HasLoaded)
        {
            await LoadAsync();
            return;
        }

        // Parents first: a level whose parent row is gone after its parent's reload is dropped.
        var queue = new Queue<Level>();
        queue.Enqueue(_levels[ParentKey.Top]);
        var kept = new HashSet<ParentKey> { ParentKey.Top };
        while (queue.TryDequeue(out var level))
        {
            if (level.Loaded)
            {
                var limit = Math.Max(PageSize, level.Rows.Count);
                var request = level.FromFirst || level.Rows.Count == 0
                    ? new TreeRequest<TKey>(level.Parent, Tree(_view), limit)
                    : new TreeRequest<TKey>(level.Parent, Tree(_view), limit, StartAt: level.Rows[0].Key);
                var page = await Fetch(level, ct => _source.ChildrenAsync(request, ct), null, ReloadAsync);
                if (page is null) return;
                Batch(() => Fill(level, page, Placement.Replace));
            }
            foreach (var row in level.Rows)
                if (_levels.TryGetValue(ParentKey.Of(row.Key), out var child) && child.Loaded && kept.Add(ParentKey.Of(row.Key)))
                    queue.Enqueue(child);
        }
        foreach (var key in _levels.Keys.ToList())
            if (!kept.Contains(key)) _levels.Remove(key);
        ForgetUnlisted();
        Rebuild();
    }

    public Task RetryAsync() => _retry?.Invoke() ?? Task.CompletedTask;

    // --- Live changes (04 §6) ---

    /// <summary>Applies a committed change to the loaded rows, on the thread that created the tree.</summary>
    public ValueTask ApplyAsync(TreeChange<TKey> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (_context is null || SynchronizationContext.Current == _context) return new(ApplyNowAsync(change));
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _context.Post(_ =>
        {
            ApplyNowAsync(change).ContinueWith(task =>
            {
                if (task.Exception is { } failed) done.TrySetException(failed.InnerExceptions);
                else done.TrySetResult();
            }, TaskScheduler.Default);
        }, null);
        return new(done.Task.WaitAsync(cancellationToken));
    }

    private async Task ApplyNowAsync(TreeChange<TKey> change)
    {
        await _changes.WaitAsync();
        try
        {
            switch (change)
            {
                case TreeChange<TKey>.Updated:
                    await RefreshAsync(change.Node);
                    break;
                case TreeChange<TKey>.Added added when _search is null:
                    CountChild(added.Parent, +1);
                    await PlaceAsync(added.Node, added.Parent, added.Position, moving: null);
                    break;
                case TreeChange<TKey>.Removed removed when _search is null:
                    CountChild(removed.Parent, -1);
                    if (_rows.TryGetValue(removed.Node, out var gone)) Detach(gone, forget: true);
                    else Uncount(removed.Parent);
                    break;
                case TreeChange<TKey>.Moved moved when _search is null:
                    var row = _rows.GetValueOrDefault(moved.Node);
                    if (!Nullable.Equals(moved.OldParent, moved.NewParent))
                    {
                        CountChild(moved.OldParent, -1);
                        CountChild(moved.NewParent, +1);
                    }
                    if (row is not null) Detach(row, forget: false);
                    else Uncount(moved.OldParent);
                    if (!await PlaceAsync(moved.Node, moved.NewParent, moved.NewPosition, row) && row is not null) Forget(row);
                    break;
            }
        }
        finally
        {
            _changes.Release();
        }
    }

    /// <summary>Reads a changed row again and redraws it where it shows.</summary>
    private async Task RefreshAsync(TKey key)
    {
        if (!_answersPaths || !_rows.TryGetValue(key, out var row)) return;
        var chain = await _source.PathToAsync(key, CancellationToken.None);
        if (chain.Count == 0) return;
        Update(row, chain[^1]);
        var index = _visible.IndexOf(row);
        if (index >= 0) Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, row, row, index));
    }

    /// <summary>
    /// Puts a new or moved node into its parent's loaded level when its place is known: at <paramref name="position"/> of a level
    /// loaded from its first child, or at the end of a level loaded to its last (−1); otherwise only the count changes.
    /// </summary>
    private async Task<bool> PlaceAsync(TKey key, TKey? parent, int position, TreeRow<TKey, TRow>? moving)
    {
        if (!_levels.TryGetValue(ParentKey.Of(parent), out var level) || !level.Loaded) return false;
        if (level.Total is { } total) level.Total = total + 1;
        var place = position >= 0 && level.FromFirst && (position < level.Rows.Count || level.Next is null) ? Math.Min(position, level.Rows.Count)
            : position < 0 && level.Next is null ? level.Rows.Count
            : -1;
        if (place < 0 || !_answersPaths)
        {
            SyncLoadRows(level);
            return false;
        }

        var chain = await _source.PathToAsync(key, CancellationToken.None);
        if (chain.Count == 0) return false;
        var item = chain[^1];
        TreeRow<TKey, TRow> row;
        if (moving is not null)
        {
            row = moving;
            Shift(row, item.Node.Depth - row.Depth);
            Update(row, item);
        }
        else row = Upsert(item);

        var shown = Shows(level);
        var at = shown ? VisibleIndexAt(level, place) : -1;
        level.Rows.Insert(Math.Min(place, level.Rows.Count), row);
        if (at >= 0)
        {
            var segment = new List<TreeRow<TKey, TRow>>();
            AppendRow(segment, row);
            Insert(at, segment);
        }
        SyncLoadRows(level);
        return true;
    }

    /// <summary>Takes a row out of its level and the visible rows; <paramref name="forget"/> also drops its loaded subtree.</summary>
    private void Detach(TreeRow<TKey, TRow> row, bool forget)
    {
        var index = _visible.IndexOf(row);
        if (index >= 0) Remove(index, 1 + Extent(index));
        foreach (var level in _levels.Values)
            if (level.Rows.Remove(row))
            {
                if (level.Total is { } total) level.Total = Math.Max(0, total - 1);
                SyncLoadRows(level);
                break;
            }
        if (forget) Forget(row);
    }

    /// <summary>A row not loaded left <paramref name="parent"/>'s level: its "more" count drops.</summary>
    private void Uncount(TKey? parent)
    {
        if (!_levels.TryGetValue(ParentKey.Of(parent), out var level) || !level.Loaded || level.Total is not { } total) return;
        level.Total = Math.Max(0, total - 1);
        SyncLoadRows(level);
    }

    private void Forget(TreeRow<TKey, TRow> row)
    {
        _rows.Remove(row.Key);
        _expanded.Remove(row.Key);
        if (_levels.Remove(ParentKey.Of(row.Key), out var below))
            foreach (var child in below.Rows.ToList()) Forget(child);
    }

    /// <summary>Changes a parent's child count by <paramref name="delta"/>; at 0 it is no longer expandable.</summary>
    private void CountChild(TKey? parent, int delta)
    {
        if (parent is not { } key || !_rows.TryGetValue(key, out var row) || row.ChildCount < 0) return;
        var count = Math.Max(0, row.ChildCount + delta);
        row.Node = row.Node with { ChildCount = count };
        row.IsExpandable = count != 0;
        if (count == 0 && row.IsExpanded)
        {
            row.IsExpanded = false;
            _expanded.Remove(key);
        }
    }

    /// <summary>Moves a row's loaded subtree by <paramref name="delta"/> levels.</summary>
    private void Shift(TreeRow<TKey, TRow> row, int delta)
    {
        if (delta == 0 || !_levels.TryGetValue(ParentKey.Of(row.Key), out var level)) return;
        level.Depth += delta;
        foreach (var child in level.Rows)
        {
            child.Node = child.Node with { Depth = child.Depth + delta };
            Shift(child, delta);
        }
        if (level.More is { } more) more.Node = more.Node with { Depth = level.Depth };
        if (level.Earlier is { } earlier) earlier.Node = earlier.Node with { Depth = level.Depth };
    }

    // --- Search in context (04 §3) ---

    private async Task StartSearchAsync(ViewSpec view)
    {
        var root = LevelOf(null, 0);
        var page = await Fetch(root, ct => _source.SearchAsync(new TreeRequest<TKey>(null, view, PageSize), ct), null, () => StartSearchAsync(view));
        if (page is null) return;
        var wasSearching = _search is not null;
        if (_search is not null) EndSearch();
        var search = new Search();
        search.Add(page.Items, Upsert);
        search.Next = page.Next;
        _search = search;
        search.Mark();
        if (!wasSearching) OnPropertyChanged(nameof(IsSearching));
        Rebuild();
    }

    private async Task SearchMoreAsync(Search search, TreeRow<TKey, TRow> load)
    {
        if (search.Next is not { } next) return;
        var page = await Fetch(null, ct => _source.SearchAsync(new TreeRequest<TKey>(null, _view, PageSize, next), ct), load, () => LoadMoreAsync(load));
        if (page is null || !ReferenceEquals(_search, search)) return;
        search.Add(page.Items, Upsert);
        search.Next = page.Next;
        search.Mark();
        Rebuild();
    }

    private void EndSearch()
    {
        _search = null;
        foreach (var row in _rows.Values)
        {
            row.IsExpandable = row.Node.IsExpandable;
            row.IsExpanded = _expanded.Contains(row.Key) && _levels.ContainsKey(ParentKey.Of(row.Key));
        }
        ForgetUnlisted();
    }

    /// <summary>The matches of a search with their ancestors, depth-first; collapsing hides a row's matches below it.</summary>
    private sealed class Search
    {
        public List<TreeRow<TKey, TRow>> Rows { get; } = [];

        public HashSet<TKey> Collapsed { get; } = [];

        public string? Next { get; set; }

        public TreeRow<TKey, TRow>? More { get; set; }

        /// <summary>Adds a page's rows; an ancestor already listed is skipped and a new row goes after its parent's last listed descendant.</summary>
        public void Add(IReadOnlyList<TreeItem<TKey, TRow>> items, Func<TreeItem<TKey, TRow>, TreeRow<TKey, TRow>> upsert)
        {
            var listed = new HashSet<TKey>();
            foreach (var row in Rows) listed.Add(row.Key);
            foreach (var item in items)
            {
                if (!listed.Add(item.Node.Key)) continue;
                var row = upsert(item);
                var at = Rows.Count;
                if (item.Node.Parent is { } parent)
                {
                    var index = Rows.FindIndex(r => r.Key.Equals(parent));
                    if (index >= 0)
                    {
                        at = index + 1;
                        while (at < Rows.Count && Rows[at].Depth > Rows[index].Depth) at++;
                    }
                }
                Rows.Insert(at, row);
            }
        }

        /// <summary>Every listed row with a listed row below it is expanded (unless collapsed by the user); the others show no expander.</summary>
        public void Mark()
        {
            for (var i = 0; i < Rows.Count; i++)
            {
                var hasBelow = i + 1 < Rows.Count && Rows[i + 1].Depth > Rows[i].Depth;
                Rows[i].IsExpandable = hasBelow;
                Rows[i].IsExpanded = hasBelow && !Collapsed.Contains(Rows[i].Key);
            }
            More = Next is null ? null : More ?? new TreeRow<TKey, TRow>(TreeRowKind.LoadMore, null, 0);
        }

        /// <summary>The visible rows: listed rows not under a collapsed one, then "more".</summary>
        public void AppendVisible(List<TreeRow<TKey, TRow>> into)
        {
            var hiddenBelow = int.MaxValue;
            foreach (var row in Rows)
            {
                if (row.Depth > hiddenBelow) continue;
                hiddenBelow = int.MaxValue;
                into.Add(row);
                if (!row.IsExpanded && row.IsExpandable) hiddenBelow = row.Depth;
            }
            if (More is { } more) into.Add(more);
        }

        /// <summary>The visible rows below <paramref name="row"/> once it is expanded.</summary>
        public List<TreeRow<TKey, TRow>> Below(TreeRow<TKey, TRow> row)
        {
            var below = new List<TreeRow<TKey, TRow>>();
            var start = Rows.IndexOf(row);
            var hiddenBelow = int.MaxValue;
            for (var i = start + 1; i < Rows.Count && Rows[i].Depth > row.Depth; i++)
            {
                if (Rows[i].Depth > hiddenBelow) continue;
                hiddenBelow = int.MaxValue;
                below.Add(Rows[i]);
                if (!Rows[i].IsExpanded && Rows[i].IsExpandable) hiddenBelow = Rows[i].Depth;
            }
            return below;
        }
    }

    // --- Levels ---

    private enum Placement { Replace, Append, Prepend }

    /// <summary>A node's loaded children: a contiguous run of its list, with the cursors around it and the "more" rows.</summary>
    private sealed class Level(TKey? parent, int depth)
    {
        public TKey? Parent { get; } = parent;

        public int Depth { get; set; } = depth;

        public List<TreeRow<TKey, TRow>> Rows { get; } = [];

        public bool Loaded { get; set; }

        /// <summary>The rows start at the list's first child (a level opened at a node does not until "earlier" reaches it).</summary>
        public bool FromFirst { get; set; } = true;

        public string? Next { get; set; }

        public string? Previous { get; set; }

        public int? Total { get; set; }

        public TreeRow<TKey, TRow>? More { get; set; }

        public TreeRow<TKey, TRow>? Earlier { get; set; }

        public CancellationTokenSource? Pending { get; set; }

        public Task? Loading { get; set; }
    }

    private Level LevelOf(TKey? parent, int depth)
    {
        var key = ParentKey.Of(parent);
        if (!_levels.TryGetValue(key, out var level)) _levels[key] = level = new Level(parent, depth);
        return level;
    }

    /// <summary>Loads a level's first page, one request at a time: a second expand waits for the running one.</summary>
    private Task LoadFirstAsync(Level level, TreeRow<TKey, TRow> owner)
    {
        if (level.Loading is { IsCompleted: false } running) return running;
        return level.Loading = Load();

        async Task Load()
        {
            var page = await Fetch(level, ct => _source.ChildrenAsync(new TreeRequest<TKey>(level.Parent, Tree(_view), PageSize), ct), owner,
                () => ExpandAsync(owner));
            if (page is not null) Fill(level, page, Placement.Replace);
        }
    }

    /// <summary>
    /// Puts a page's rows into <paramref name="level"/> (and, for a page of several levels, the deeper rows into their levels, their
    /// parents expanded); returns the level's new rows in order.
    /// </summary>
    private List<TreeRow<TKey, TRow>> Fill(Level level, TreePage<TKey, TRow> page, Placement placement)
    {
        var added = new List<TreeRow<TKey, TRow>>();
        Dictionary<ParentKey, Level>? deeper = null;
        foreach (var item in page.Items)
        {
            var row = Upsert(item);
            if (Nullable.Equals(item.Node.Parent, level.Parent))
            {
                added.Add(row);
                continue;
            }
            if (item.Node.Parent is not { } parent) continue;
            var key = ParentKey.Of(parent);
            deeper ??= [];
            if (!deeper.TryGetValue(key, out var below))
            {
                below = LevelOf(parent, item.Node.Depth);
                below.Rows.Clear();
                below.Loaded = true;
                below.FromFirst = true;
                below.Previous = null;
                below.Next = page.NextOf?.GetValueOrDefault(parent);
                below.Total = _rows.TryGetValue(parent, out var owner) && owner.ChildCount >= 0 ? owner.ChildCount : null;
                deeper[key] = below;
                if (owner is not null)
                {
                    _expanded.Add(parent);
                    owner.IsExpanded = true;
                }
            }
            below.Rows.Add(row);
        }
        foreach (var below in deeper?.Values ?? Enumerable.Empty<Level>()) SyncLoadRows(below);

        switch (placement)
        {
            case Placement.Replace:
                level.Rows.Clear();
                level.Rows.AddRange(added);
                level.Next = page.Next;
                level.Previous = page.Previous;
                level.FromFirst = page.Previous is null;
                break;
            case Placement.Append:
                level.Rows.AddRange(added);
                level.Next = page.Next;
                break;
            case Placement.Prepend:
                level.Rows.InsertRange(0, added);
                level.Previous = page.Previous;
                level.FromFirst = page.Previous is null;
                break;
        }
        if (page.TotalCount is { } total) level.Total = total;
        level.Loaded = true;
        if (placement == Placement.Replace) SyncLoadRows(level);
        return added;
    }

    /// <summary>Creates or drops the level's "more" and "earlier" rows to match its cursors; shown ones are added or removed in place.</summary>
    private void SyncLoadRows(Level level)
    {
        var shown = Shows(level);
        if (level.Next is null && level.More is { } more)
        {
            level.More = null;
            if (shown && _visible.IndexOf(more) is var at and >= 0) Remove(at, 1);
        }
        else if (level.Next is not null && level.More is null)
        {
            level.More = new TreeRow<TKey, TRow>(TreeRowKind.LoadMore, level.Parent, level.Depth);
            if (shown) Insert(VisibleIndexAt(level, level.Rows.Count), [level.More]);
        }
        if (level.More is { } remaining)
            remaining.Remaining = level.FromFirst && level.Total is { } total ? Math.Max(0, total - level.Rows.Count) : null;

        if (level.Previous is null && level.Earlier is { } earlier)
        {
            level.Earlier = null;
            if (shown && _visible.IndexOf(earlier) is var at and >= 0) Remove(at, 1);
        }
        else if (level.Previous is not null && level.Earlier is null)
        {
            var at = shown ? VisibleIndexAt(level, 0) : -1;
            level.Earlier = new TreeRow<TKey, TRow>(TreeRowKind.LoadEarlier, level.Parent, level.Depth);
            if (at >= 0) Insert(at, [level.Earlier]);
        }
    }

    /// <summary>
    /// True when the level's rows are on screen now: the top level, or the rows right under an expanded, visible row (not while a
    /// level is filled before its rows are inserted, nor during a batch that ends in a rebuild).
    /// </summary>
    private bool Shows(Level level)
    {
        if (_search is not null || !HasLoaded || _rebuilding > 0) return false;
        if (level.Parent is not { } parent) return true;
        if (!_rows.TryGetValue(parent, out var owner) || !owner.IsExpanded) return false;
        var at = _visible.IndexOf(owner);
        return at >= 0 && at + 1 < _visible.Count && _visible[at + 1].Depth > owner.Depth;
    }

    /// <summary>Runs <paramref name="fill"/> without touching the visible rows: a rebuild follows.</summary>
    private void Batch(Action fill)
    {
        _rebuilding++;
        try
        {
            fill();
        }
        finally
        {
            _rebuilding--;
        }
    }

    /// <summary>The visible index where the level's row at <paramref name="place"/> goes (before the row now there, else before "more").</summary>
    private int VisibleIndexAt(Level level, int place)
    {
        if (place < level.Rows.Count && _visible.IndexOf(level.Rows[place]) is var at and >= 0)
            return place == 0 && level.Earlier is { } earlier && _visible.IndexOf(earlier) is var e and >= 0 ? e + 1 : at;
        if (level.More is { } more && _visible.IndexOf(more) is var m and >= 0) return m;
        if (place > 0 && _visible.IndexOf(level.Rows[place - 1]) is var p and >= 0) return p + 1 + Extent(p);
        var start = level.Parent is { } parent && _rows.TryGetValue(parent, out var owner) ? _visible.IndexOf(owner) + 1 : 0;
        return level.Earlier is { } first && _visible.IndexOf(first) >= 0 ? start + 1 : start;
    }

    private void AppendSegment(List<TreeRow<TKey, TRow>> into, Level level)
    {
        if (level.Earlier is { } earlier) into.Add(earlier);
        foreach (var row in level.Rows) AppendRow(into, row);
        if (level.More is { } more) into.Add(more);
    }

    private void AppendRow(List<TreeRow<TKey, TRow>> into, TreeRow<TKey, TRow> row)
    {
        into.Add(row);
        if (row.IsExpanded && _levels.TryGetValue(ParentKey.Of(row.Key), out var below) && below.Loaded) AppendSegment(into, below);
    }

    /// <summary>How many visible rows below the row at <paramref name="index"/> belong to it (deeper rows right after it).</summary>
    private int Extent(int index)
    {
        var depth = _visible[index].Depth;
        var end = index + 1;
        while (end < _visible.Count && _visible[end].Depth > depth) end++;
        return end - index - 1;
    }

    private TreeRow<TKey, TRow> Upsert(TreeItem<TKey, TRow> item)
    {
        if (_rows.TryGetValue(item.Node.Key, out var row))
        {
            Update(row, item);
            return row;
        }
        row = new TreeRow<TKey, TRow>(item);
        _rows[item.Node.Key] = row;
        return row;
    }

    private void Update(TreeRow<TKey, TRow> row, TreeItem<TKey, TRow> item)
    {
        row.Row = item.Row;
        row.Node = item.Node;
        if (_search is null) row.IsExpandable = item.Node.IsExpandable;
    }

    /// <summary>Drops rows no level or search lists any more (their keys stay expanded or selected).</summary>
    private void ForgetUnlisted()
    {
        var listed = new HashSet<TKey>();
        foreach (var level in _levels.Values)
            foreach (var row in level.Rows) listed.Add(row.Key);
        if (_search is { } search)
            foreach (var row in search.Rows) listed.Add(row.Key);
        foreach (var key in _rows.Keys.ToList())
            if (!listed.Contains(key)) _rows.Remove(key);
    }

    private void CancelAll()
    {
        foreach (var level in _levels.Values) level.Pending?.Cancel();
    }

    /// <summary>
    /// Runs one request for <paramref name="level"/> (cancelling the level's previous one), with <paramref name="owner"/> showing it
    /// loads; a failure is kept in <see cref="Error"/> with <paramref name="retry"/>; null when it failed or was cancelled.
    /// </summary>
    private async Task<T?> Fetch<T>(Level? level, Func<CancellationToken, ValueTask<T>> call, TreeRow<TKey, TRow>? owner, Func<Task> retry)
        where T : class
    {
        var cts = new CancellationTokenSource();
        if (level is not null)
        {
            level.Pending?.Cancel();
            level.Pending = cts;
        }
        if (owner is not null) owner.IsLoading = true;
        Error = null;
        _running++;
        if (_running == 1) OnPropertyChanged(nameof(IsLoading));
        try
        {
            return await call(cts.Token);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception error) when (!cts.IsCancellationRequested)
        {
            _retry = retry;
            Error = error;
            return null;
        }
        finally
        {
            if (owner is not null) owner.IsLoading = false;
            if (level is not null && ReferenceEquals(level.Pending, cts)) level.Pending = null;
            cts.Dispose();
            _running--;
            if (_running == 0) OnPropertyChanged(nameof(IsLoading));
        }
    }

    /// <summary>The view a level request carries: filters apply per level, search goes to <see cref="ITreeSource{TKey, TRow}.SearchAsync"/>.</summary>
    private ViewSpec Tree(ViewSpec view) => _answersPaths && view.Search is not null ? view with { Search = null } : view;

    private static bool SameFilters(ViewSpec a, ViewSpec b) => a.Search == b.Search && a.Filters.SequenceEqual(b.Filters) && a.Sort.SequenceEqual(b.Sort);

    // --- The visible list ---

    private void Rebuild()
    {
        _visible.Clear();
        if (_search is { } search) search.AppendVisible(_visible);
        else if (_levels.TryGetValue(ParentKey.Top, out var root)) AppendSegment(_visible, root);
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged("Item[]");
        Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    private void Insert(int index, List<TreeRow<TKey, TRow>> rows)
    {
        if (rows.Count == 0) return;
        _visible.InsertRange(index, rows);
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged("Item[]");
        Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, rows, index));
    }

    private void Remove(int index, int count)
    {
        if (count == 0) return;
        var removed = _visible.GetRange(index, count);
        _visible.RemoveRange(index, count);
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged("Item[]");
        Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removed, index));
    }

    private void Raise(NotifyCollectionChangedEventArgs e) => CollectionChanged?.Invoke(this, e);

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }

    private void OnPropertyChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public IEnumerator<TreeRow<TKey, TRow>> GetEnumerator() => _visible.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => _visible.GetEnumerator();

    // A read-only list for the controls: rows change through the tree's own operations.
    bool IList.IsFixedSize => false;
    bool IList.IsReadOnly => true;
    object? IList.this[int index] { get => _visible[index]; set => throw ReadOnly(); }
    int IList.Add(object? value) => throw ReadOnly();
    void IList.Clear() => throw ReadOnly();
    bool IList.Contains(object? value) => value is TreeRow<TKey, TRow> row && _visible.Contains(row);
    int IList.IndexOf(object? value) => value is TreeRow<TKey, TRow> row ? _visible.IndexOf(row) : -1;
    void IList.Insert(int index, object? value) => throw ReadOnly();
    void IList.Remove(object? value) => throw ReadOnly();
    void IList.RemoveAt(int index) => throw ReadOnly();
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_visible).CopyTo(array, index);

    private static NotSupportedException ReadOnly() => new("The rows of a tree change through ExpandAsync, Collapse, LoadMoreAsync and the source.");

    private readonly record struct ParentKey(bool IsTop, TKey Key)
    {
        public static ParentKey Top => new(true, default);

        public static ParentKey Of(TKey? parent) => parent is { } key ? new(false, key) : Top;
    }

    /// <summary>A source that only answers children, through the app's delegate.</summary>
    private sealed class ChildrenOnly(Func<TreeRequest<TKey>, CancellationToken, ValueTask<TreePage<TKey, TRow>>> children) : ITreeSource<TKey, TRow>
    {
        public ValueTask<TreePage<TKey, TRow>> ChildrenAsync(TreeRequest<TKey> request, CancellationToken cancellationToken) => children(request, cancellationToken);

        public ValueTask<IReadOnlyList<TreeItem<TKey, TRow>>> PathToAsync(TKey node, CancellationToken cancellationToken)
            => throw new NotSupportedException("This tree was built from a children delegate.");

        public ValueTask<TreePage<TKey, TRow>> SearchAsync(TreeRequest<TKey> request, CancellationToken cancellationToken)
            => throw new NotSupportedException("This tree was built from a children delegate.");
    }
}
