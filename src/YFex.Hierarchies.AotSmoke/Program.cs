using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using YFex.Hierarchies;
using YFex.Hierarchies.AotSmoke;
using YFex.Tenancy;

var failures = new List<string>();

void Check(bool condition, string what)
{
    if (!condition) failures.Add(what);
}

void Run(string what, Action body)
{
    try { body(); }
    catch (Exception e) { failures.Add($"{what}: {e.GetType().Name}: {e.Message}"); }
}

static int Walk<T>(T key) where T : struct, IHierarchyKey<T>
{
    int levels = 0;
    foreach (var level in key.SelfAndAncestors()) levels += level.PathText.IsEmpty ? 0 : 1;
    return levels;
}

static bool Within<T>(T path, T ancestor) where T : struct, IHierarchyKey<T> => path.IsWithin(ancestor) && HierarchyRange.Descendants(ancestor).Contains(path.PathText) == !path.Equals(ancestor);

Run("keys", () =>
{
    var store = TenancyPath.Parse("0=acme/1=sul/2=loja7");
    Check(Walk(store) == 3 && store.Parent.Equals(TenancyPath.Parse("0=acme/1=sul")), "tenancy walk");
    Check(Within(store, TenancyPath.Parse("0=acme")) && !TenancyPath.Parse("0=acmex").IsWithin(TenancyPath.Parse("0=acme")), "tenancy within");
    var path = HierarchyPath<long>.FromKeys(12, 57, 203);
    Check(path.ToString() == "12/57/203" && path.Node == 203 && Walk(path) == 3, "path keys");
    Check(Within(path, HierarchyPath<long>.Parse("12/57")) && !HierarchyPath<long>.Parse("12/570").IsWithin(HierarchyPath<long>.Parse("12/57")), "path within");
    Check(path.Rebase(HierarchyPath<long>.Parse("12"), HierarchyPath<long>.Parse("9")).ToString() == "9/57/203", "rebase");
    var guid = HierarchyPath<Guid>.FromKeys(Guid.NewGuid(), Guid.NewGuid());
    Check(HierarchyPath<Guid>.Parse(guid.ToString()).Equals(guid), "guid path");
    Check(!HierarchyPath<long>.TryParse("012", out _), "strict parse");
    Span<byte> bytes = stackalloc byte[HierarchyPath<long>.MaxCanonicalLength];
    Check(HierarchyPath<long>.TryWriteCanonical(path.Parent, bytes, out int written) && Convert.ToHexString(bytes[..written]) == "050031322F3537", "canonical");
});

Run("ranges", () =>
{
    var slash = HierarchyRange.Descendants(HierarchyPath<long>.Parse("12/57"));
    Check(slash.Low == "12/57/" && slash.High == "12/570", "slash bounds");
    var dot = HierarchyRange.Descendants("1.01", '.');
    Check(dot.Low == "1.01." && dot.High == "1.01/" && dot.Contains("1.01.02") && !dot.Contains("1.010"), "dot bounds");
    Check(HierarchyRange.Descendants(TenancyPath.None).IsAll, "root range");
});

Run("index", () =>
{
    var tree = new HierarchyIndex<long>();
    tree.Add(1, null);
    tree.Add(2, 1);
    tree.Add(3, 2);
    tree.Add(4, null);
    Check(tree.CanMove(1, 3) == MoveCheck.Cycle && tree.CanMove(4, 3) == MoveCheck.Ok, "can move");
    tree.Move(4, 1, position: 0);
    Check(tree.Depth(3) == 2 && tree.ParentOf(4) == 1, "move");
    Check(tree.Below(2).Count == 2, "below");
    tree.Remove(2, RemoveMode.LiftChildren);
    Check(tree.ParentOf(3) == 1 && tree.ChildCount(1) == 2, "lift");
    tree.Remove(1, RemoveMode.Subtree);
    Check(tree.Count == 0, "subtree");
});

Run("json", () =>
{
    var tree = new HierarchyIndex<long>();
    tree.Add(1, null);
    tree.Add(2, 1);
    tree.Add(3, null);
    string json = JsonSerializer.Serialize(tree, SmokeJson.Default.HierarchyIndexInt64);
    Check(json == """{"keys":[1,2,3],"parents":[-1,0,-1]}""", "index json: " + json);
    var read = JsonSerializer.Deserialize(json, SmokeJson.Default.HierarchyIndexInt64)!;
    Check(read.Count == 3 && read.ParentOf(2) == 1, "index read");

    var path = HierarchyPath<long>.Parse("12/57");
    Check(JsonSerializer.Serialize(path, SmokeJson.Default.HierarchyPathInt64) == "\"12/57\"", "path json");
    Check(JsonSerializer.Deserialize("\"12/57\"", SmokeJson.Default.HierarchyPathInt64).Equals(path), "path read");

    TreeChange<long> moved = new TreeChange<long>.Moved(5, 1, 3, "1/5", "3/5");
    string change = JsonSerializer.Serialize(moved, SmokeJson.Default.TreeChangeInt64);
    Check(change.Contains("\"$type\":\"Moved\"") && JsonSerializer.Deserialize(change, SmokeJson.Default.TreeChangeInt64) == moved, "tree change json: " + change);
});

Run("million", () =>
{
    var watch = Stopwatch.StartNew();
    var tree = new HierarchyIndex<long>(1_000_000);
    for (long key = 1; key <= 1_000_000; key++) tree.Add(key, key <= 10 ? null : (key - 1) / 10);
    watch.Stop();
    Console.WriteLine($"1 000 000 nodes built in {watch.Elapsed.TotalMilliseconds:F0} ms");
    Check(tree.Count == 1_000_000 && watch.Elapsed < TimeSpan.FromSeconds(1), "million build");

    var store = TenancyPath.Parse("0=acme/1=sul/2=loja7");
    var path = HierarchyPath<long>.FromKeys(12, 57, 203);
    Walk(store);
    Walk(path);
    long before = GC.GetAllocatedBytesForCurrentThread();
    int levels = 0;
    for (int i = 0; i < 1000; i++)
    {
        levels += Walk(store) + Walk(path);
        foreach (long key in tree.SelfAndAncestors(1_000_000)) levels++;
    }
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0 && levels > 0, $"walks allocated {allocated} B");
});

Run("tree source and page cache", () =>
{
    var index = new HierarchyIndex<long>();
    index.Add(1, null);
    for (long child = 10; child < 15; child++) index.Add(child, 1);
    var source = new HierarchyIndexTreeSource<long, string>(index, key => "row " + key);
    var cache = new TreePageCache<long, string>(source, TimeProvider.System);
    var request = new TreeRequest<long>(1, YFex.Primitives.Collections.ViewSpec.Default, 2);
    var first = cache.ChildrenAsync(request, default).AsTask().GetAwaiter().GetResult();
    var second = cache.ChildrenAsync(request with { After = first.Next }, default).AsTask().GetAwaiter().GetResult();
    cache.ApplyAsync(new TreeChange<long>.Added(15, 1, -1), default).AsTask().GetAwaiter().GetResult();
    Check(first.Items.Count == 2 && first.TotalCount == 5 && second.Items[0].Node.Key == 12 && cache.Count == 0,
        $"pages {first.Items.Count}+{second.Items.Count}, cache {cache.Count} after a change");

    var around = source.ChildrenAsync(request with { StartAt = 13 }, default).AsTask().GetAwaiter().GetResult();
    var above = source.ChildrenAsync(new TreeRequest<long>(1, YFex.Primitives.Collections.ViewSpec.Default, 2, Before: around.Previous), default)
        .AsTask().GetAwaiter().GetResult();
    Check(around.Items[0].Node.Key == 13 && above.Items.Count == 2 && above.Items[0].Node.Key == 11, "start at and before");
});

Run("observable tree", () =>
{
    var index = new HierarchyIndex<long>();
    index.Add(1, null);
    for (long child = 10; child < 15; child++) index.Add(child, 1);
    var tree = new YFex.Primitives.Collections.ObservableTree<long, string>(new HierarchyIndexTreeSource<long, string>(index, key => "row " + key), pageSize: 3);
    var changes = 0;
    tree.CollectionChanged += (_, _) => changes++;
    tree.LoadAsync().GetAwaiter().GetResult();
    tree.ExpandAsync(tree[0]).GetAwaiter().GetResult();
    var more = tree[^1];
    tree.LoadMoreAsync(more).GetAwaiter().GetResult();
    var revealed = tree.RevealAsync(14).GetAwaiter().GetResult();
    Check(tree.Count == 6 && revealed?.Key == 14 && changes >= 3 && more.Kind == YFex.Primitives.Collections.TreeRowKind.LoadMore,
        $"tree rows {tree.Count}, changes {changes}");
});

if (failures.Count > 0)
{
    foreach (var failure in failures) Console.Error.WriteLine("FAIL " + failure);
    return 1;
}
Console.WriteLine("ok");
return 0;

namespace YFex.Hierarchies.AotSmoke
{
    [JsonSerializable(typeof(HierarchyIndex<long>))]
    [JsonSerializable(typeof(HierarchyPath<long>))]
    [JsonSerializable(typeof(TreeChange<long>))]
    [JsonSerializable(typeof(long))]
    internal sealed partial class SmokeJson : JsonSerializerContext;
}
