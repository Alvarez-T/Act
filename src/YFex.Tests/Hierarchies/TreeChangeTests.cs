using System.Text.Json;
using YFex.Hierarchies;
using YFex.Primitives.Collections;

namespace YFex.Tests.Hierarchies;

public sealed class TreeChangeTests
{
    public static TheoryData<TreeChange<long>> Changes => new()
    {
        new TreeChange<long>.Added(5, 1, 0),
        new TreeChange<long>.Added(5, null, 3),
        new TreeChange<long>.Updated(5),
        new TreeChange<long>.Removed(5, 1),
        new TreeChange<long>.Moved(5, 1, null, "1/5", "5"),
    };

    [Theory]
    [MemberData(nameof(Changes))]
    public void Json_round_trips_every_case(TreeChange<long> change)
    {
        var json = JsonSerializer.Serialize(change);
        JsonSerializer.Deserialize<TreeChange<long>>(json).Should().Be(change);
        change.Node.Should().Be(5);
    }

    [Fact]
    public void Json_names_the_case()
    {
        TreeChange<long> moved = new TreeChange<long>.Moved(5, 1, 3, "1/5", "3/5", 2);
        JsonSerializer.Serialize(moved).Should().Be("""{"$type":"Moved","OldParent":1,"NewParent":3,"OldPath":"1/5","NewPath":"3/5","NewPosition":2,"Node":5}""");
        JsonSerializer.Deserialize<TreeChange<long>>("""{"$type":"Moved","OldParent":1,"NewParent":3,"OldPath":"1/5","NewPath":"3/5","Node":5}""")
            .Should().Be(new TreeChange<long>.Moved(5, 1, 3, "1/5", "3/5"), "a change written before NewPosition reads as −1");
    }

    [Fact]
    public void A_switch_names_every_case()
    {
        static string Describe(TreeChange<long> change) => change switch
        {
            TreeChange<long>.Added added => $"added under {added.Parent}",
            TreeChange<long>.Updated => "updated",
            TreeChange<long>.Removed removed => $"removed from {removed.Parent}",
            TreeChange<long>.Moved moved => $"moved to {moved.NewParent}",
        };
        Describe(new TreeChange<long>.Moved(5, 1, 3, "1/5", "3/5")).Should().Be("moved to 3");
        Describe(new TreeChange<long>.Added(5, null, 0)).Should().Be("added under ");
    }

    [Fact]
    public void Loading_records_carry_node_info()
    {
        var top = new TreeNodeInfo<long>(1, null, 0, 3);
        top.IsExpandable.Should().BeTrue();
        new TreeNodeInfo<long>(2, 1, 1, 0).IsExpandable.Should().BeFalse();
        new TreeNodeInfo<long>(2, 1, 1, TreeNodeInfo<long>.UnknownChildCount).IsExpandable.Should().BeTrue();
        var request = new TreeRequest<long>(null, ViewSpec.Default, 100);
        request.MaxDepth.Should().Be(1);
        request.After.Should().BeNull();
        var page = new TreePage<long, string>([new TreeItem<long, string>(top, "Beverages")], Next: null, TotalCount: 1);
        page.Items[0].Row.Should().Be("Beverages");
    }
}
