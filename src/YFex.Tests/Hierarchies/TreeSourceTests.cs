using YFex.Hierarchies;
using YFex.Primitives.Collections;

namespace YFex.Tests.Hierarchies;

/// <summary>
/// HR-P4 in core (hierarchies 04 §1–§5): <see cref="HierarchyIndexTreeSource{TKey, TRow}"/> pages, cursors, levels, paths and
/// search; <see cref="TreePageCache{TKey, TRow}"/> serves repeats and a <see cref="TreeChange{TKey}"/> evicts only what it touched.
/// </summary>
public sealed class TreeSourceTests
{
    //  1
    //  ├─ 10 … 19   (10 has 100 … 104 below it)
    //  2
    //  └─ 20
    //     └─ 21
    private static HierarchyIndex<long> Sample()
    {
        var index = new HierarchyIndex<long>();
        index.Add(1, null);
        index.Add(2, null);
        for (long child = 10; child < 20; child++) index.Add(child, 1);
        for (long grandchild = 100; grandchild < 105; grandchild++) index.Add(grandchild, 10);
        index.Add(20, 2);
        index.Add(21, 20);
        return index;
    }

    private static string Name(long key) => key % 2 == 0 ? "even " + key : "odd " + key;

    private static HierarchyIndexTreeSource<long, string> Source(HierarchyIndex<long> index)
        => new(index, Name, (row, view) => view.Search is not { } text || row.StartsWith(text, StringComparison.Ordinal));

    private static TreeRequest<long> Request(long? parent, int limit, string? after = null, int maxDepth = 1, ViewSpec? view = null)
        => new(parent, view ?? ViewSpec.Default, limit, after, maxDepth);

    [Fact]
    public async Task Pages_walk_the_children_in_sibling_order_with_counts()
    {
        var index = Sample();
        var source = Source(index);
        var walked = new List<long>();
        string? after = null;
        do
        {
            var page = await source.ChildrenAsync(Request(1, 3, after), default);
            page.TotalCount.Should().Be(10);
            walked.AddRange(page.Items.Select(i => i.Node.Key));
            after = page.Next;
        }
        while (after is not null);
        walked.Should().Equal(10, 11, 12, 13, 14, 15, 16, 17, 18, 19);

        var first = (await source.ChildrenAsync(Request(1, 3), default)).Items[0];
        first.Node.Should().Be(new TreeNodeInfo<long>(10, 1, 1, 5));
        first.Row.Should().Be("even 10");
        (await source.ChildrenAsync(Request(999, 3), default)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task A_page_starts_at_a_child_and_reads_back_to_the_first()
    {
        var source = Source(Sample());
        var around = await source.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, StartAt: 16), default);
        around.Items.Select(i => i.Node.Key).Should().Equal(16, 17, 18);
        around.TotalCount.Should().Be(10);
        around.Next.Should().NotBeNull();
        around.Previous.Should().NotBeNull();

        var walked = new List<long>();
        var before = around.Previous;
        while (before is not null)
        {
            var page = await source.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 4, Before: before), default);
            walked.InsertRange(0, page.Items.Select(i => i.Node.Key));
            before = page.Previous;
        }
        walked.Should().Equal(10, 11, 12, 13, 14, 15);

        (await source.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, StartAt: 10), default)).Previous.Should().BeNull();
        (await source.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3), default)).Previous.Should().BeNull();
        (await source.ChildrenAsync(Request(1, 3, around.Next), default)).Previous.Should().NotBeNull();
        (await source.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, StartAt: 21), default))
            .Items.Select(i => i.Node.Key).Should().Equal(10, 11, 12);            // not a child of 1: the first page
    }

    [Fact]
    public async Task Reading_back_skips_rows_the_view_hides()
    {
        var source = Source(Sample());
        var odd = ViewSpec.Default with { Search = "odd" };
        var around = await source.ChildrenAsync(new TreeRequest<long>(1, odd, 2, StartAt: 17), default);
        around.Items.Select(i => i.Node.Key).Should().Equal(17, 19);
        var above = await source.ChildrenAsync(new TreeRequest<long>(1, odd, 2, Before: around.Previous), default);
        above.Items.Select(i => i.Node.Key).Should().Equal(13, 15);
        var top = await source.ChildrenAsync(new TreeRequest<long>(1, odd, 2, Before: above.Previous), default);
        top.Items.Select(i => i.Node.Key).Should().Equal(11);
        top.Previous.Should().BeNull();
    }

    [Fact]
    public async Task Requests_with_two_starting_points_are_refused()
    {
        var source = Source(Sample());
        var page = await source.ChildrenAsync(Request(1, 3), default);
        var both = () => source.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, page.Next, StartAt: 12), default).AsTask();
        await both.Should().ThrowAsync<ArgumentException>();
        var deep = () => source.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, MaxDepth: 2, Before: page.Next), default).AsTask();
        await deep.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task A_cursor_stays_in_place_when_siblings_are_added_above()
    {
        var index = Sample();
        var source = Source(index);
        var page = await source.ChildrenAsync(Request(1, 3), default);
        index.Add(9, 1, position: 0);
        index.Add(8, 1, position: 0);
        var next = await source.ChildrenAsync(Request(1, 3, page.Next), default);
        next.Items.Select(i => i.Node.Key).Should().Equal(13, 14, 15);
    }

    [Fact]
    public async Task Several_levels_cut_each_parent_and_say_where_to_go_on()
    {
        var source = Source(Sample());
        var page = await source.ChildrenAsync(Request(null, 2, maxDepth: 3), default);
        page.Items.Select(i => i.Node.Key).Should().Equal(1, 10, 100, 101, 11, 2, 20, 21);
        page.Next.Should().BeNull("there are two top-level nodes");
        page.NextOf.Should().NotBeNull();
        page.NextOf!.Keys.Should().BeEquivalentTo([1L, 10L]);

        var more = await source.ChildrenAsync(Request(10, 10, page.NextOf[10]), default);
        more.Items.Select(i => i.Node.Key).Should().Equal(102, 103, 104);
    }

    [Fact]
    public async Task The_path_to_a_node_starts_at_the_top()
    {
        var source = Source(Sample());
        (await source.PathToAsync(103, default)).Select(i => (i.Node.Key, i.Node.Depth)).Should().Equal((1L, 0), (10L, 1), (103L, 2));
        (await source.PathToAsync(999, default)).Should().BeEmpty();
    }

    [Fact]
    public async Task Search_shows_matches_with_their_ancestors_page_by_page()
    {
        var source = Source(Sample());
        var view = new ViewSpec { Search = "odd 1" };      // 1, 11, 13, 15, 17, 19, 101, 103
        var page = await source.SearchAsync(Request(null, 3, view: view), default);
        page.Items.Select(i => i.Node.Key).Should().Equal(1, 10, 101, 103);   // 1, 101, 103 match; 10 is their way down
        var next = await source.SearchAsync(Request(null, 3, page.Next, view: view), default);
        next.Items.Select(i => i.Node.Key).Should().Equal(1, 11, 13, 15);

        var filtered = await source.ChildrenAsync(Request(1, 10, view: view), default);
        filtered.Items.Select(i => i.Node.Key).Should().Equal(11, 13, 15, 17, 19);
        filtered.TotalCount.Should().Be(5);
    }

    [Fact]
    public async Task Views_it_cannot_answer_are_refused()
    {
        var source = Source(Sample());
        var sorted = new ViewSpec { Sort = [new SortSpec("Name")] };
        await source.Invoking(s => s.ChildrenAsync(Request(1, 3, view: sorted), default).AsTask()).Should().ThrowAsync<NotSupportedException>();
        var plain = new HierarchyIndexTreeSource<long, string>(Sample(), Name);
        await plain.Invoking(s => s.ChildrenAsync(Request(1, 3, view: new ViewSpec { Search = "x" }), default).AsTask())
            .Should().ThrowAsync<NotSupportedException>();
        await source.Invoking(s => s.ChildrenAsync(Request(1, 3, "nonsense"), default).AsTask()).Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task The_cache_serves_repeats_and_a_change_evicts_only_the_parents_it_touched()
    {
        var index = Sample();
        var inner = new Counting(Source(index));
        var cache = new TreePageCache<long, string>(inner, TimeProvider.System);
        async Task Load()
        {
            await cache.ChildrenAsync(Request(null, 10), default);
            await cache.ChildrenAsync(Request(1, 10), default);
            await cache.ChildrenAsync(Request(10, 10), default);
            await cache.ChildrenAsync(Request(2, 10), default);
            await cache.ChildrenAsync(Request(20, 10), default);
            await cache.PathToAsync(21, default);
        }

        await Load();
        inner.Calls.Should().Be(6);
        await Load();
        inner.Calls.Should().Be(6, "every page is served from the cache");

        // A child added under 10: the page of 10 and the page listing 10 (its child count changed) reload, nothing else.
        index.Add(105, 10);
        await cache.ApplyAsync(new TreeChange<long>.Added(105, 10, -1), default);
        await Load();
        inner.Requests.Skip(6).Should().Equal("children 1", "children 10");

        // 20 moves under 1: the old and new parents, the pages listing them, and the moved subtree's pages (depths changed).
        inner.Requests.Clear();
        index.Move(20, 1);
        await cache.ApplyAsync(new TreeChange<long>.Moved(20, 2, 1, "2/20", "1/20"), default);
        await Load();
        inner.Requests.Should().BeEquivalentTo(["children top", "children 1", "children 2", "children 20", "path 21"]);
        inner.Requests.Should().NotContain("children 10");
    }

    [Fact]
    public async Task The_cache_keeps_pages_started_at_a_child_apart()
    {
        var inner = new Counting(Source(Sample()));
        var cache = new TreePageCache<long, string>(inner, TimeProvider.System);
        var first = await cache.ChildrenAsync(Request(1, 3), default);
        var around = await cache.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, StartAt: 16), default);
        var above = await cache.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, Before: around.Previous), default);
        inner.Calls.Should().Be(3);
        around.Items[0].Node.Key.Should().Be(16);
        above.Items.Select(i => i.Node.Key).Should().Equal(13, 14, 15);
        first.Items[0].Node.Key.Should().Be(10);
        await cache.ChildrenAsync(new TreeRequest<long>(1, ViewSpec.Default, 3, StartAt: 16), default);
        inner.Calls.Should().Be(3);
    }

    [Fact]
    public async Task The_cache_keeps_scopes_apart_and_forgets_after_its_lifetime()
    {
        var time = new ManualTime();
        var inner = new Counting(Source(Sample()));
        var tenant = "a";
        var cache = new TreePageCache<long, string>(inner, time, new TreePageCacheOptions { Lifetime = TimeSpan.FromSeconds(30), MaxEntries = 2 },
            scope: () => tenant);

        await cache.ChildrenAsync(Request(1, 5), default);
        tenant = "b";
        await cache.ChildrenAsync(Request(1, 5), default);
        inner.Calls.Should().Be(2, "each scope has its own pages");
        await cache.ChildrenAsync(Request(1, 5, view: new ViewSpec { Search = "odd" }), default);
        await cache.ChildrenAsync(Request(1, 5, view: new ViewSpec { Search = "odd" }), default);
        inner.Calls.Should().Be(3, "equal views share a page");
        cache.Count.Should().Be(2, "the oldest page went past the limit");

        time.Advance(TimeSpan.FromSeconds(31));
        await cache.ChildrenAsync(Request(1, 5, view: new ViewSpec { Search = "odd" }), default);
        inner.Calls.Should().Be(4);
    }

    private sealed class Counting(ITreeSource<long, string> inner) : ITreeSource<long, string>
    {
        public List<string> Requests { get; } = [];

        public int Calls => Requests.Count;

        public ValueTask<TreePage<long, string>> ChildrenAsync(TreeRequest<long> request, CancellationToken cancellationToken)
        {
            Requests.Add("children " + (request.Parent?.ToString() ?? "top"));
            return inner.ChildrenAsync(request, cancellationToken);
        }

        public ValueTask<IReadOnlyList<TreeItem<long, string>>> PathToAsync(long node, CancellationToken cancellationToken)
        {
            Requests.Add("path " + node);
            return inner.PathToAsync(node, cancellationToken);
        }

        public ValueTask<TreePage<long, string>> SearchAsync(TreeRequest<long> request, CancellationToken cancellationToken)
        {
            Requests.Add("search");
            return inner.SearchAsync(request, cancellationToken);
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}
