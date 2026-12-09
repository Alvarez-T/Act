using System.Diagnostics;
using System.Text.Json;
using YFex.Hierarchies;

namespace YFex.Tests.Hierarchies;

public sealed class HierarchyIndexTests
{
    //  1
    //  ├─ 2
    //  │  ├─ 4
    //  │  └─ 5
    //  └─ 3
    //     └─ 6
    //  7
    private static HierarchyIndex<long> Sample()
    {
        var tree = new HierarchyIndex<long>();
        tree.Add(1, null).Should().BeTrue();
        tree.Add(2, 1);
        tree.Add(3, 1);
        tree.Add(4, 2);
        tree.Add(5, 2);
        tree.Add(6, 3);
        tree.Add(7, null);
        return tree;
    }

    [Fact]
    public void Add_keeps_sibling_order_and_positions()
    {
        var tree = Sample();
        tree.Count.Should().Be(7);
        Children(tree, null).Should().Equal(1, 7);
        Children(tree, 1).Should().Equal(2, 3);
        tree.Add(8, 1, position: 0).Should().BeTrue();
        tree.Add(9, 1, position: 2).Should().BeTrue();
        tree.Add(10, 1, position: -1).Should().BeTrue();
        Children(tree, 1).Should().Equal(8, 2, 9, 3, 10);
        tree.ChildCount(1).Should().Be(5);
        tree.ChildrenOf(1).Count.Should().Be(5);
        tree.ChildCount(null).Should().Be(2);

        tree.Add(2, 7).Should().BeFalse("2 is already in the index");
        tree.ParentOf(2).Should().Be(1);
        FluentActions.Invoking(() => tree.Add(11, 99)).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => tree.Add(11, 1, position: 6)).Should().Throw<ArgumentOutOfRangeException>();
        FluentActions.Invoking(() => tree.Add(11, 1, position: -2)).Should().Throw<ArgumentOutOfRangeException>();
        tree.Contains(11).Should().BeFalse();
    }

    [Fact]
    public void Parent_depth_and_ancestors()
    {
        var tree = Sample();
        tree.ParentOf(1).Should().BeNull();
        tree.ParentOf(4).Should().Be(2);
        tree.Depth(1).Should().Be(0);
        tree.Depth(4).Should().Be(2);
        Ancestors(tree, 4).Should().Equal(4, 2, 1);
        Ancestors(tree, 7).Should().Equal(7);
        FluentActions.Invoking(() => tree.Depth(99)).Should().Throw<KeyNotFoundException>();
        FluentActions.Invoking(() => tree.ParentOf(99)).Should().Throw<KeyNotFoundException>();
        FluentActions.Invoking(() => tree.ChildrenOf(99)).Should().Throw<KeyNotFoundException>();
    }

    [Fact]
    public void Descendants_are_depth_first_and_bounded()
    {
        var tree = Sample();
        Descendants(tree, 1).Should().Equal(2, 4, 5, 3, 6);
        Descendants(tree, 1, maxDepth: 1).Should().Equal(2, 3);
        Descendants(tree, 2).Should().Equal(4, 5);
        Descendants(tree, 4).Should().BeEmpty();
        Descendants(tree, null).Should().Equal(1, 2, 4, 5, 3, 6, 7);
        Descendants(tree, null, maxDepth: 1).Should().Equal(1, 7);
        var walk = tree.Descendants(1);
        var depths = new List<int>();
        while (walk.MoveNext()) depths.Add(walk.RelativeDepth);
        depths.Should().Equal(1, 2, 2, 1, 2);
        walk.MoveNext().Should().BeFalse("a finished walk stays finished");
        FluentActions.Invoking(() => tree.Descendants(1, maxDepth: 0)).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Cycles_are_refused()
    {
        var tree = Sample();
        tree.CanMove(1, 1).Should().Be(MoveCheck.Cycle);
        tree.CanMove(1, 4).Should().Be(MoveCheck.Cycle);
        tree.CanMove(2, 5).Should().Be(MoveCheck.Cycle);
        tree.CanMove(2, 3).Should().Be(MoveCheck.Ok);
        tree.CanMove(2, null).Should().Be(MoveCheck.Ok);
        tree.CanMove(99, 1).Should().Be(MoveCheck.MissingNode);
        tree.CanMove(2, 99).Should().Be(MoveCheck.MissingNode);
        FluentActions.Invoking(() => tree.Move(1, 4)).Should().Throw<InvalidOperationException>();
        Descendants(tree, null).Should().Equal(1, 2, 4, 5, 3, 6, 7);
    }

    [Fact]
    public void Depth_limits_adds_and_moves()
    {
        var tree = new HierarchyIndex<long>(maxLevels: 3);
        tree.Add(1, null);
        tree.Add(2, 1);
        tree.Add(3, 2);
        FluentActions.Invoking(() => tree.Add(4, 3)).Should().Throw<ArgumentException>();
        tree.Add(10, null);
        tree.Add(11, 10);
        tree.CanMove(10, 1).Should().Be(MoveCheck.Ok, "10/11 under 1 is three levels");
        tree.CanMove(10, 2).Should().Be(MoveCheck.TooDeep, "11 would be on the fourth level");
        tree.CanMove(11, 2).Should().Be(MoveCheck.Ok);
        tree.CanMove(2, 10).Should().Be(MoveCheck.Ok, "2/3 under 10 is three levels");
        tree.CanMove(2, 11).Should().Be(MoveCheck.TooDeep);
        FluentActions.Invoking(() => tree.Move(10, 2)).Should().Throw<InvalidOperationException>();
        new HierarchyIndex<long>().MaxLevels.Should().Be(HierarchyIndex<long>.DefaultMaxLevels);

        var deep = new HierarchyIndex<long>();
        for (long i = 1; i <= 32; i++) deep.Add(i, i == 1 ? null : i - 1);
        deep.Depth(32).Should().Be(31);
        FluentActions.Invoking(() => deep.Add(33, 32)).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Move_reparents_and_reorders()
    {
        var tree = Sample();
        tree.Move(2, 3);
        Children(tree, 1).Should().Equal(3);
        Children(tree, 3).Should().Equal(6, 2);
        tree.Depth(4).Should().Be(3);
        Descendants(tree, null).Should().Equal(1, 3, 6, 2, 4, 5, 7);

        tree.Move(2, 3, position: 0);
        Children(tree, 3).Should().Equal(2, 6);
        tree.Move(2, 3, position: 1);
        Children(tree, 3).Should().Equal(6, 2);
        FluentActions.Invoking(() => tree.Move(2, 3, position: 2)).Should().Throw<ArgumentOutOfRangeException>();

        tree.Move(3, null, position: 1);
        Children(tree, null).Should().Equal(1, 3, 7);
        tree.ParentOf(3).Should().BeNull();
        tree.ChildCount(1).Should().Be(0);
        tree.Depth(4).Should().Be(2);
    }

    [Fact]
    public void Remove_refuses_a_node_with_children()
    {
        var tree = Sample();
        FluentActions.Invoking(() => tree.Remove(2, RemoveMode.RefuseIfChildren)).Should().Throw<InvalidOperationException>();
        tree.Count.Should().Be(7);
        tree.Remove(4, RemoveMode.RefuseIfChildren).Should().BeTrue();
        Children(tree, 2).Should().Equal(5);
        tree.Remove(99, RemoveMode.RefuseIfChildren).Should().BeFalse();
        tree.Contains(4).Should().BeFalse();
    }

    [Fact]
    public void Remove_subtree_takes_everything_below()
    {
        var tree = Sample();
        tree.Remove(2, RemoveMode.Subtree).Should().BeTrue();
        tree.Count.Should().Be(4);
        foreach (long gone in new long[] { 2, 4, 5 }) tree.Contains(gone).Should().BeFalse();
        Descendants(tree, null).Should().Equal(1, 3, 6, 7);
        tree.ChildCount(1).Should().Be(1);

        // Freed slots are reused.
        tree.Add(20, 3).Should().BeTrue();
        tree.Add(21, 3).Should().BeTrue();
        tree.Add(22, 20).Should().BeTrue();
        Descendants(tree, null).Should().Equal(1, 3, 6, 20, 22, 21, 7);
        tree.Depth(22).Should().Be(3);
    }

    [Fact]
    public void Remove_lift_children_puts_them_in_its_place()
    {
        var tree = Sample();
        tree.Add(8, 1);                                   // 1: 2, 3, 8
        tree.Remove(2, RemoveMode.LiftChildren).Should().BeTrue();
        Children(tree, 1).Should().Equal(4, 5, 3, 8);
        tree.ParentOf(4).Should().Be(1);
        tree.Depth(5).Should().Be(1);
        tree.ChildCount(1).Should().Be(4);

        tree.Remove(1, RemoveMode.LiftChildren);
        Children(tree, null).Should().Equal(4, 5, 3, 8, 7);
        tree.ParentOf(3).Should().BeNull();
        Descendants(tree, null).Should().Equal(4, 5, 3, 6, 8, 7);

        tree.Remove(6, RemoveMode.LiftChildren).Should().BeTrue("a leaf lifts nothing");
        Children(tree, 3).Should().BeEmpty();
    }

    [Fact]
    public void Below_expands_each_key_once()
    {
        var tree = Sample();
        tree.Below(2).Should().BeEquivalentTo(new long[] { 2, 4, 5 });
        tree.Below(1, 2, 4).Should().BeEquivalentTo(new long[] { 1, 2, 4, 5, 3, 6 });
        tree.Below(4, 6, 7).Should().BeEquivalentTo(new long[] { 4, 6, 7 });
        tree.Below(2, 99, 99).Should().BeEquivalentTo(new long[] { 2, 4, 5, 99 }, "an unknown node stays as itself");
        tree.Below().Count.Should().Be(0);
    }

    [Fact]
    public async Task The_index_is_an_in_memory_hierarchy_source()
    {
        IHierarchySource<long> source = Sample();
        (await source.BelowAsync([3], default)).Should().BeEquivalentTo(new long[] { 3, 6 });
        (await source.PathOfAsync(5, default)).Should().Equal(1, 2, 5);
        (await source.PathOfAsync(7, default)).Should().Equal(7);
        (await source.PathOfAsync(99, default)).Should().BeEmpty();
        (await source.ChildrenKeysAsync(null, default)).Should().Equal(1, 7);
        (await source.ChildrenKeysAsync(2, default)).Should().Equal(4, 5);
        (await source.ChildrenKeysAsync(99, default)).Should().BeEmpty();
    }

    [Fact]
    public void Snapshot_is_a_read_only_copy()
    {
        var tree = Sample();
        var snapshot = tree.Snapshot();
        snapshot.IsReadOnly.Should().BeTrue();
        snapshot.Snapshot().Should().BeSameAs(snapshot);
        tree.Add(8, 7);
        tree.Remove(2, RemoveMode.Subtree);
        snapshot.Count.Should().Be(7);
        Descendants(snapshot, null).Should().Equal(1, 2, 4, 5, 3, 6, 7);
        FluentActions.Invoking(() => snapshot.Add(9, null)).Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() => snapshot.Move(2, 3)).Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() => snapshot.Remove(4, RemoveMode.Subtree)).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Version_moves_and_enumerators_see_changes()
    {
        var tree = Sample();
        long version = tree.Version;
        tree.Add(8, 1);
        tree.Version.Should().BeGreaterThan(version);
        version = tree.Version;
        tree.Add(8, 1);
        tree.Version.Should().Be(version, "a refused add changes nothing");

        FluentActions.Invoking(() =>
        {
            foreach (long child in tree.ChildrenOf(1)) tree.Add(child * 100, null);
        }).Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() =>
        {
            foreach (long node in tree.Descendants(null)) tree.Remove(node, RemoveMode.Subtree);
        }).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Json_round_trips_in_depth_first_order()
    {
        var tree = Sample();
        tree.Move(7, 1, position: 0);
        var json = JsonSerializer.Serialize(tree);
        json.Should().Be("""{"keys":[1,7,2,4,5,3,6],"parents":[-1,0,0,2,2,0,5]}""");
        var read = JsonSerializer.Deserialize<HierarchyIndex<long>>(json)!;
        Descendants(read, null).Should().Equal(1, 7, 2, 4, 5, 3, 6);
        Children(read, 1).Should().Equal(7, 2, 3);
        JsonSerializer.Serialize(new HierarchyIndex<long>()).Should().Be("""{"keys":[],"parents":[]}""");
        JsonSerializer.Deserialize<HierarchyIndex<long>>("null").Should().BeNull();
    }

    [Theory]
    [InlineData("""{"keys":[1,2],"parents":[-1]}""")]             // lengths differ
    [InlineData("""{"keys":[1,2],"parents":[1,-1]}""")]           // parent after child
    [InlineData("""{"keys":[1,1],"parents":[-1,-1]}""")]          // duplicate key
    [InlineData("""{"keys":[1],"parents":[-2]}""")]
    [InlineData("""{"nodes":[1]}""")]
    [InlineData("""[1,2]""")]
    public void Invalid_json_is_refused(string json)
        => FluentActions.Invoking(() => JsonSerializer.Deserialize<HierarchyIndex<long>>(json)).Should().Throw<JsonException>();

    [Fact]
    public void A_million_nodes_build_in_under_a_second()
    {
        const int count = 1_000_000;
        Build(10_000);                                    // warm up the JIT
        var watch = Stopwatch.StartNew();
        var tree = Build(count);
        watch.Stop();
        tree.Count.Should().Be(count);
        tree.Depth(count).Should().Be(5);
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1), $"built in {watch.Elapsed.TotalMilliseconds:F0} ms");

        // ten children per node, as a category or account tree of six levels
        static HierarchyIndex<long> Build(int nodes)
        {
            var tree = new HierarchyIndex<long>(nodes);
            for (long key = 1; key <= nodes; key++) tree.Add(key, key <= 10 ? null : (key - 1) / 10);
            return tree;
        }
    }

    private static List<long> Children(HierarchyIndex<long> tree, long? parent)
    {
        var keys = new List<long>();
        foreach (long key in tree.ChildrenOf(parent)) keys.Add(key);
        return keys;
    }

    private static List<long> Ancestors(HierarchyIndex<long> tree, long node)
    {
        var keys = new List<long>();
        foreach (long key in tree.SelfAndAncestors(node)) keys.Add(key);
        return keys;
    }

    private static List<long> Descendants(HierarchyIndex<long> tree, long? node, int maxDepth = int.MaxValue)
    {
        var keys = new List<long>();
        foreach (long key in tree.Descendants(node, maxDepth)) keys.Add(key);
        return keys;
    }
}
