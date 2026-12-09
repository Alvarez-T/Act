using YFex.Hierarchies;
using YFex.Tenancy;

namespace YFex.Tests.Hierarchies;

/// <summary>Walking a key's ancestors allocates nothing (hierarchies 08 §2: 0 B per <c>SelfAndAncestors</c> walk).</summary>
public sealed class HierarchyAllocationTests
{
    [Fact]
    public void Tenancy_path_walk_allocates_nothing()
    {
        var path = TenancyPath.Parse("0=acme/1=sul/2=loja7/3=pdv2");
        Allocated(() => Count(path)).Should().Be(0);
        Count(path).Should().Be(5);
    }

    [Fact]
    public void Hierarchy_path_walk_allocates_nothing()
    {
        var path = HierarchyPath<long>.FromKeys(12, 57, 203, 9001);
        Allocated(() => Count(path)).Should().Be(0);
        Count(path).Should().Be(5);
    }

    [Fact]
    public void Hierarchy_path_keys_allocate_nothing()
    {
        var path = HierarchyPath<Guid>.FromKeys(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Allocated(() =>
        {
            int count = 0;
            foreach (Guid key in path.Keys) count += key == Guid.Empty ? 0 : 1;
            return count;
        }).Should().Be(0);
    }

    [Fact]
    public void Index_walks_allocate_nothing()
    {
        var tree = new HierarchyIndex<long>();
        tree.Add(1, null);
        for (long key = 2; key <= 20; key++) tree.Add(key, key - 1);
        Allocated(() =>
        {
            int count = 0;
            foreach (long key in tree.SelfAndAncestors(20)) count++;
            foreach (long key in tree.Descendants(1)) count++;
            foreach (long key in tree.ChildrenOf(1)) count++;
            return count;
        }).Should().Be(0);
    }

    [Fact]
    public void Lookups_by_ancestor_allocate_nothing()
    {
        var settings = new Dictionary<TenancyPath, int> { [TenancyPath.Parse("0=acme")] = 3 };
        var store = TenancyPath.Parse("0=acme/1=sul/2=loja7");
        Allocated(() => Resolve(store, settings)).Should().Be(0);
        Resolve(store, settings).Should().Be(3);
    }

    private static int Resolve(TenancyPath scope, Dictionary<TenancyPath, int> settings)
    {
        foreach (var level in scope.SelfAndAncestors())
            if (settings.TryGetValue(level, out int value)) return value;
        return -1;
    }

    private static int Count<T>(T key) where T : struct, IHierarchyKey<T>
    {
        int count = 0;
        foreach (var level in key.SelfAndAncestors()) count += level.Depth >= 0 ? 1 : 0;
        return count;
    }

    private static long Allocated(Func<int> walk)
    {
        walk();                                           // JIT and static constructors first
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) walk();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
