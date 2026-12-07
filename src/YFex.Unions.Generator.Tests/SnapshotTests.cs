using System.Runtime.CompilerServices;

namespace YFex.Unions.Generator.Tests;

/// <summary>
/// The generated code for the shapes of unions 01 §3, compared with <c>Snapshots/*.cs</c>. Set
/// <c>YFEX_UPDATE_SNAPSHOTS=1</c> to rewrite them after a deliberate change, then review the diff.
/// </summary>
public sealed class SnapshotTests
{
    private const string Cases = """
        namespace Shop;
        public readonly record struct Point(int X, int Y);
        [System.Text.Json.Serialization.JsonConverter(typeof(NoFilterJson))]
        public readonly record struct NoFilter;
        public sealed class NoFilterJson : System.Text.Json.Serialization.JsonConverter<NoFilter>
        {
            public override NoFilter Read(ref System.Text.Json.Utf8JsonReader r, System.Type t, System.Text.Json.JsonSerializerOptions o) => default;
            public override void Write(System.Text.Json.Utf8JsonWriter w, NoFilter v, System.Text.Json.JsonSerializerOptions o) => w.WriteNullValue();
        }
        public sealed record Words(string Text);
        public sealed record Error(string Code);
        """;

    [Fact]
    public Task Value_type_cases_get_a_field_each() => Verify("ValueCases", "Shop.Shape.Union.g.cs", """
        namespace Shop;
        public readonly partial struct Shape : YFex.IUnionCases<Point, int>;
        """);

    [Fact]
    public Task Default_case_is_tag_zero_and_reference_cases_share_one_field() => Verify("DefaultCase", "Shop.Search.Union.g.cs", """
        namespace Shop;
        public readonly partial struct Search : YFex.IUnionCasesWithDefault<NoFilter, Words, string?, int>;
        """);

    [Fact]
    public Task Generic_and_nested_unions_repeat_their_containers() => Verify("GenericNested", "Shop.Outer.Result{T}.Union.g.cs", """
        namespace Shop;
        public static partial class Outer
        {
            public readonly partial struct Result<T> : YFex.IUnionCases<T, Error>;
        }
        """);

    [Fact]
    public Task Library_marker_names_the_classifier() => Verify("LibraryMarker", "Shop.SellerFilter.Union.g.cs", """
        namespace Shop;
        public sealed class FilterKeyClassifier : System.Text.Json.Serialization.JsonTypeClassifierFactory
        {
            public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
            public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(Point);
        }
        [YFex.UnionJsonClassifier(typeof(FilterKeyClassifier))]
        public interface IFilterUnion<T1, T2> : YFex.IUnionCasesWithDefault<NoFilter, T1, T2>;
        public readonly partial struct SellerFilter : IFilterUnion<Point, Words>;
        """);

    [Fact]
    public Task Assembly_resolver_lists_the_non_generic_unions() => Verify("Resolver", "GeneratedUnions.g.cs", """
        namespace Shop;
        public readonly partial struct Shape : YFex.IUnionCases<Point, int>;
        public readonly partial struct Search : YFex.IUnionCasesWithDefault<NoFilter, Words, int>;
        public static partial class Outer
        {
            public readonly partial struct Result<T> : YFex.IUnionCases<T, Error>;
        }
        """);

    private static async Task Verify(string name, string hint, string declaration, [CallerFilePath] string testFile = "")
    {
        var run = await GeneratorHarness.RunAsync(Cases, declaration);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        var actual = run.Source(hint);

        var snapshot = Path.Combine(Path.GetDirectoryName(testFile)!, "Snapshots", name + ".cs");
        if (Environment.GetEnvironmentVariable("YFEX_UPDATE_SNAPSHOTS") == "1")
        {
            await File.WriteAllTextAsync(snapshot, actual);
            return;
        }
        File.Exists(snapshot).Should().BeTrue("snapshot {0} exists; run with YFEX_UPDATE_SNAPSHOTS=1 to create it", snapshot);
        var expected = (await File.ReadAllTextAsync(snapshot)).ReplaceLineEndings("\n");
        actual.Should().Be(expected);
    }
}
