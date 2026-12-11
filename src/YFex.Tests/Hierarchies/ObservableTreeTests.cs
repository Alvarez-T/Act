using System.Collections.Specialized;
using YFex.Hierarchies;
using YFex.Primitives.Collections;

namespace YFex.Tests.Hierarchies;

/// <summary>
/// HR-P5 core (hierarchies 04 §2–§6, ⚑HR24, ⚑HR59–HR63): <see cref="ObservableTree{TKey, TRow}"/> loads a level per expand as one
/// change, pages long levels, reveals a node by pages that start at the next ancestor, shows search matches in context, keeps
/// expansion and selection by key, and applies live changes to the loaded part only. Every test replays the collection's change
/// events on a copy and checks the copy equals the tree, so each event is right, not only the final list.
/// </summary>
public sealed class ObservableTreeTests
{
    //  roots 1, 2, 3
    //  1 ─ 10 … 259 (250 children); 10 ─ 1000 … 1004; 1000 ─ 5000
    //  2 ─ 600 ─ 601
    private static HierarchyIndex<long> Sample()
    {
        var index = new HierarchyIndex<long>();
        index.Add(1, null);
        index.Add(2, null);
        index.Add(3, null);
        for (long child = 10; child < 260; child++) index.Add(child, 1);
        for (long grandchild = 1000; grandchild < 1005; grandchild++) index.Add(grandchild, 10);
        index.Add(5000, 1000);
        index.Add(600, 2);
        index.Add(601, 600);
        return index;
    }

    private static string Name(long key) => key % 2 == 0 ? "even " + key : "odd " + key;

    private static Counting Source(HierarchyIndex<long> index)
        => new(new HierarchyIndexTreeSource<long, string>(index, Name,
            (row, view) => view.Search is not { } text || row.StartsWith(text, StringComparison.Ordinal)));

    private static long[] Keys(ObservableTree<long, string> tree) => [.. tree.Where(r => r.Kind == TreeRowKind.Node).Select(r => r.Key)];

    [Fact]
    public async Task Expanding_inserts_the_first_page_after_the_row_as_one_change_and_collapsing_keeps_it_loaded()
    {
        var source = Source(Sample());
        var tree = new ObservableTree<long, string>(source, pageSize: 100);
        using var mirror = new Mirror(tree);
        await tree.LoadAsync();
        Keys(tree).Should().Equal(1, 2, 3);
        tree[0].ChildCount.Should().Be(250);
        tree[2].IsExpandable.Should().BeFalse();

        mirror.Events.Clear();
        await tree.ExpandAsync(tree[0]);
        mirror.Events.Should().ContainSingle().Which.Should().Be((NotifyCollectionChangedAction.Add, 101));
        tree.Count.Should().Be(3 + 100 + 1);
        tree[101].Kind.Should().Be(TreeRowKind.LoadMore);
        tree[101].Remaining.Should().Be(150);
        tree[1].Depth.Should().Be(1);

        mirror.Events.Clear();
        tree.Collapse(tree[0]);
        mirror.Events.Should().Equal((NotifyCollectionChangedAction.Remove, 101));
        Keys(tree).Should().Equal(1, 2, 3);
        var requests = source.Calls;
        await tree.ExpandAsync(tree[0]);
        source.Calls.Should().Be(requests, "collapsed children stay loaded");

        await tree.ExpandAsync(tree[2]);
        source.Calls.Should().Be(requests, "a row without children is never asked for them");
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task The_more_row_loads_the_next_page_in_place_and_goes_away_at_the_end()
    {
        var tree = new ObservableTree<long, string>(Source(Sample()), pageSize: 100);
        using var mirror = new Mirror(tree);
        await tree.LoadAsync();
        await tree.ExpandAsync(tree[0]);
        await tree.ExpandAsync(tree.Find(10)!);                 // 10's children inside the first page

        var more = tree.First(r => r.Kind == TreeRowKind.LoadMore);
        await tree.LoadMoreAsync(more);
        more.Remaining.Should().Be(50);
        await tree.LoadMoreAsync(more);
        tree.Should().NotContain(r => r.Kind == TreeRowKind.LoadMore);
        Keys(tree).Count(k => k is >= 10 and < 260).Should().Be(250);
        Keys(tree).Should().ContainInOrder(1, 10, 1000, 1004, 11, 259, 2, 3);
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task Expanding_a_thousand_rows_is_one_change()
    {
        var index = new HierarchyIndex<long>();
        index.Add(1, null);
        for (long child = 2; child < 1002; child++) index.Add(child, 1);
        var tree = new ObservableTree<long, string>(Source(index), pageSize: 1000);
        using var mirror = new Mirror(tree);
        await tree.LoadAsync();
        mirror.Events.Clear();
        await tree.ExpandAsync(tree[0]);
        mirror.Events.Should().Equal((NotifyCollectionChangedAction.Add, 1000));
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task Reveal_opens_each_level_at_the_next_ancestor_and_earlier_reads_back_to_the_first()
    {
        var source = Source(Sample());
        var tree = new ObservableTree<long, string>(source, pageSize: 20);
        using var mirror = new Mirror(tree);
        var row = await tree.RevealAsync(5000);
        row!.Key.Should().Be(5000);
        source.Requests.Should().Equal("path 5000", "children top from 1", "children 1 from 10", "children 10 from 1000", "children 1000 from 5000");
        Keys(tree).Should().StartWith([1, 10, 1000, 5000]);
        tree.Find(1)!.IsExpanded.Should().BeTrue();
        tree.Find(1000)!.IsExpanded.Should().BeTrue();
        tree.Should().NotContain(r => r.Kind == TreeRowKind.LoadEarlier, "every ancestor is its parent's first child");
        mirror.ShouldMatch();

        // A node deep in a long level: its page starts at it, "earlier" reads back.
        source.Requests.Clear();
        await tree.RevealAsync(200);
        source.Requests.Should().Equal("path 200", "children 1 from 200");
        var earlier = tree.Single(r => r.Kind == TreeRowKind.LoadEarlier);
        tree.IndexOf(earlier).Should().Be(tree.IndexOf(tree.Find(1)!) + 1);
        tree.First(r => r.Kind == TreeRowKind.LoadMore).Remaining.Should().BeNull("rows above are not counted");
        while (tree.FirstOrDefault(r => r.Kind == TreeRowKind.LoadEarlier) is { } load) await tree.LoadMoreAsync(load);
        Keys(tree).Where(k => k is >= 10 and < 260).Should().Equal(Enumerable.Range(10, 210).Select(i => (long)i));
        tree.First(r => r.Kind == TreeRowKind.LoadMore).Remaining.Should().Be(40);
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task Search_shows_matches_in_context_and_clearing_it_brings_the_expansion_back()
    {
        var source = Source(Sample());
        var tree = new ObservableTree<long, string>(source, pageSize: 100);
        using var mirror = new Mirror(tree);
        await tree.LoadAsync();
        await tree.ExpandAsync(tree.Find(2)!);
        var before = Keys(tree);

        await tree.SetViewAsync(new ViewSpec { Search = "odd 100" });
        tree.IsSearching.Should().BeTrue();
        Keys(tree).Should().Equal(1, 10, 1001, 1003);
        tree.Find(10)!.IsExpanded.Should().BeTrue();
        tree.Find(1001)!.IsExpandable.Should().BeFalse();
        tree.Collapse(tree.Find(10)!);
        Keys(tree).Should().Equal(1, 10);
        await tree.ExpandAsync(tree.Find(10)!);
        Keys(tree).Should().Equal(1, 10, 1001, 1003);

        await tree.SetViewAsync(ViewSpec.Default);
        tree.IsSearching.Should().BeFalse();
        Keys(tree).Should().Equal(before);
        tree.Find(2)!.IsExpanded.Should().BeTrue();
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task Live_changes_touch_only_the_loaded_part_and_keep_row_objects()
    {
        var index = Sample();
        var source = Source(index);
        var tree = new ObservableTree<long, string>(source, pageSize: 100);
        using var mirror = new Mirror(tree);
        await tree.LoadAsync();
        await tree.ExpandAsync(tree.Find(2)!);
        await tree.ExpandAsync(tree.Find(600)!);
        var twentyOne = tree.Find(601)!;
        tree.SelectRows([twentyOne]);

        // Added under a loaded parent at a known position: inserted there.
        index.Add(602, 2, 0);
        await tree.ApplyAsync(new TreeChange<long>.Added(602, 2, 0), default);
        Keys(tree).Should().Equal(1, 2, 602, 600, 601, 3);
        tree.Find(2)!.ChildCount.Should().Be(2);

        // Added under a collapsed parent: only its count.
        source.Requests.Clear();
        index.Add(700, 3);
        await tree.ApplyAsync(new TreeChange<long>.Added(700, 3, -1), default);
        source.Requests.Should().BeEmpty();
        tree.Find(3)!.IsExpandable.Should().BeTrue();
        tree.Find(3)!.ChildCount.Should().Be(1);

        // Moved with its expanded subtree to another loaded level: the same objects, one level deeper.
        await tree.ExpandAsync(tree.Find(3)!);
        index.Move(600, 3, 0);
        await tree.ApplyAsync(new TreeChange<long>.Moved(600, 2, 3, "2/600", "3/600", 0), default);
        Keys(tree).Should().Equal(1, 2, 602, 3, 600, 601, 700);
        tree.Find(601).Should().BeSameAs(twentyOne);
        twentyOne.Depth.Should().Be(2);
        tree.IsSelected(twentyOne).Should().BeTrue();

        // Updated: the row is read again and redrawn in place.
        mirror.Events.Clear();
        await tree.ApplyAsync(new TreeChange<long>.Updated(601), default);
        mirror.Events.Should().Equal((NotifyCollectionChangedAction.Replace, 1));

        // Removed: the row and its subtree go.
        index.Remove(600, RemoveMode.Subtree);
        await tree.ApplyAsync(new TreeChange<long>.Removed(600, 3), default);
        Keys(tree).Should().Equal(1, 2, 602, 3, 700);
        tree.Find(601).Should().BeNull();
        tree.SelectedKeys.Should().Contain(601L, "a selected key stays selected when its row is gone");
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task Reload_keeps_rows_expansion_and_selection_by_key()
    {
        var index = Sample();
        var tree = new ObservableTree<long, string>(Source(index), pageSize: 100);
        using var mirror = new Mirror(tree);
        await tree.LoadAsync();
        await tree.ExpandAsync(tree.Find(2)!);
        await tree.ExpandAsync(tree.Find(600)!);
        var twenty = tree.Find(600)!;
        tree.SelectRows([twenty]);

        index.Add(603, 2);
        await tree.ReloadAsync();
        tree.Find(600).Should().BeSameAs(twenty);
        tree.Find(600)!.IsExpanded.Should().BeTrue();
        Keys(tree).Should().Equal(1, 2, 600, 601, 603, 3);
        tree.IsSelected(twenty).Should().BeTrue();
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task Expand_to_a_level_is_one_request_and_a_saved_expansion_restores_parents_first()
    {
        var source = Source(Sample());
        var tree = new ObservableTree<long, string>(source, pageSize: 3);
        using var mirror = new Mirror(tree);
        await tree.ExpandToLevelAsync(2);
        source.Requests.Should().Equal("children top depth 2");
        Keys(tree).Should().Equal(1, 10, 11, 12, 2, 600, 3);
        tree.Count(r => r.Kind == TreeRowKind.LoadMore).Should().Be(1);
        mirror.ShouldMatch();

        var restored = new ObservableTree<long, string>(Source(Sample()), pageSize: 3);
        using var restoredMirror = new Mirror(restored);
        await restored.RestoreExpansionAsync([1000, 10, 1, 600, 2]);
        Keys(restored).Should().Equal(1, 10, 1000, 5000, 1001, 1002, 11, 12, 2, 600, 601, 3);
        restoredMirror.ShouldMatch();
    }

    [Fact]
    public async Task A_collapse_cancels_the_pending_request()
    {
        var gate = new Gated(Source(Sample()));
        var tree = new ObservableTree<long, string>(gate, pageSize: 100);
        using var mirror = new Mirror(tree);
        gate.Open();
        await tree.LoadAsync();
        gate.Close();
        var expanding = tree.ExpandAsync(tree[0]);
        tree[0].IsLoading.Should().BeTrue();
        tree.Collapse(tree[0]);
        gate.Open();
        await expanding;
        Keys(tree).Should().Equal(1, 2, 3);
        tree[0].IsExpanded.Should().BeFalse();
        tree.Error.Should().BeNull();
        mirror.ShouldMatch();
    }

    [Fact]
    public async Task A_failure_is_kept_and_retried()
    {
        var failing = new Failing(Source(Sample()));
        var tree = new ObservableTree<long, string>(failing, pageSize: 100);
        await tree.LoadAsync();
        failing.FailNext = true;
        await tree.ExpandAsync(tree.Find(2)!);
        tree.Error.Should().BeOfType<InvalidOperationException>();
        tree.Find(2)!.IsExpanded.Should().BeFalse();
        await tree.RetryAsync();
        tree.Error.Should().BeNull();
        Keys(tree).Should().Equal(1, 2, 600, 3);
    }

    [Fact]
    public async Task A_children_delegate_cannot_reveal_and_filters_search_per_level()
    {
        var inner = Source(Sample());
        var tree = new ObservableTree<long, string>((request, ct) => inner.ChildrenAsync(request, ct), pageSize: 100);
        await tree.LoadAsync();
        tree.CanReveal.Should().BeFalse();
        await tree.Invoking(t => t.RevealAsync(601)).Should().ThrowAsync<NotSupportedException>();
        await tree.SetViewAsync(new ViewSpec { Search = "even" });
        tree.IsSearching.Should().BeFalse();
        Keys(tree).Should().Equal(2);
    }

    [Fact]
    public async Task Changes_from_another_thread_are_applied_on_the_creating_context()
    {
        var context = new QueueContext();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        ObservableTree<long, string> tree;
        try
        {
            tree = new ObservableTree<long, string>(Source(Sample()), pageSize: 100);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        var load = tree.LoadAsync();
        context.RunAll();
        await load;
        var applied = Task.Run(() => tree.ApplyAsync(new TreeChange<long>.Updated(1), default).AsTask());
        await Task.Delay(50);
        applied.IsCompleted.Should().BeFalse("the change waits for the tree's context");
        while (!applied.IsCompleted)
        {
            context.RunAll();
            await Task.Delay(5);
        }
        await applied;
        context.Ran.Should().BeGreaterThan(0);
    }

    /// <summary>Replays the tree's collection events on a copy: after any test, the copy must equal the tree.</summary>
    private sealed class Mirror : IDisposable
    {
        private readonly ObservableTree<long, string> _tree;
        private readonly List<object?> _copy = [];

        public Mirror(ObservableTree<long, string> tree)
        {
            _tree = tree;
            _copy.AddRange(tree);
            tree.CollectionChanged += OnChanged;
        }

        public List<(NotifyCollectionChangedAction Action, int Count)> Events { get; } = [];

        public void ShouldMatch()
        {
            _copy.Should().Equal(_tree.Cast<object?>(), "the events replayed give the same rows");
            for (var i = 1; i < _tree.Count; i++)
                _tree[i].Depth.Should().BeLessThanOrEqualTo(_tree[i - 1].Depth + 1, $"row {i} is at most one level below the row above it");
        }

        public void Dispose() => _tree.CollectionChanged -= OnChanged;

        private void OnChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    _copy.InsertRange(e.NewStartingIndex, e.NewItems!.Cast<object?>());
                    Events.Add((e.Action, e.NewItems!.Count));
                    break;
                case NotifyCollectionChangedAction.Remove:
                    _copy.Should().ContainInOrder(e.OldItems!.Cast<object?>());
                    _copy.RemoveRange(e.OldStartingIndex, e.OldItems!.Count);
                    Events.Add((e.Action, e.OldItems!.Count));
                    break;
                case NotifyCollectionChangedAction.Replace:
                    _copy[e.NewStartingIndex] = e.NewItems![0];
                    Events.Add((e.Action, e.NewItems!.Count));
                    break;
                case NotifyCollectionChangedAction.Reset:
                    _copy.Clear();
                    _copy.AddRange(_tree);
                    Events.Add((e.Action, 0));
                    break;
            }
        }
    }

    private class Counting(ITreeSource<long, string> inner) : ITreeSource<long, string>
    {
        public List<string> Requests { get; } = [];

        public int Calls { get; private set; }

        public virtual ValueTask<TreePage<long, string>> ChildrenAsync(TreeRequest<long> request, CancellationToken cancellationToken)
        {
            Calls++;
            Requests.Add("children " + (request.Parent?.ToString() ?? "top")
                + (request.StartAt is { } at ? " from " + at : "")
                + (request.MaxDepth > 1 ? " depth " + request.MaxDepth : ""));
            return inner.ChildrenAsync(request, cancellationToken);
        }

        public ValueTask<IReadOnlyList<TreeItem<long, string>>> PathToAsync(long node, CancellationToken cancellationToken)
        {
            Calls++;
            Requests.Add("path " + node);
            return inner.PathToAsync(node, cancellationToken);
        }

        public ValueTask<TreePage<long, string>> SearchAsync(TreeRequest<long> request, CancellationToken cancellationToken)
        {
            Calls++;
            Requests.Add("search");
            return inner.SearchAsync(request, cancellationToken);
        }
    }

    private sealed class Gated(ITreeSource<long, string> inner) : Counting(inner)
    {
        private TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Open() => _gate.TrySetResult();

        public void Close() => _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<TreePage<long, string>> ChildrenAsync(TreeRequest<long> request, CancellationToken cancellationToken)
        {
            await _gate.Task.WaitAsync(cancellationToken);
            return await base.ChildrenAsync(request, cancellationToken);
        }
    }

    private sealed class Failing(ITreeSource<long, string> inner) : Counting(inner)
    {
        public bool FailNext { get; set; }

        public override ValueTask<TreePage<long, string>> ChildrenAsync(TreeRequest<long> request, CancellationToken cancellationToken)
        {
            if (!FailNext) return base.ChildrenAsync(request, cancellationToken);
            FailNext = false;
            throw new InvalidOperationException("the source is down");
        }
    }

    private sealed class QueueContext : SynchronizationContext
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<(SendOrPostCallback, object?)> _queue = new();

        public int Ran { get; private set; }

        public override void Post(SendOrPostCallback d, object? state) => _queue.Enqueue((d, state));

        public void RunAll()
        {
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                while (_queue.TryDequeue(out var work))
                {
                    work.Item1(work.Item2);
                    Ran++;
                }
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }
    }
}
