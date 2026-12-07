namespace YFex.Unions.Generator.Tests;

/// <summary>YFU0002–YFU0006 (unions 01 §4, ⚑UN9). YFU0001 and YFU0003 on a C# union need the SDK compiler: <see cref="CompilerFixtureTests"/>.</summary>
public sealed class DiagnosticTests
{
    private const string Cases = """
        namespace Shop;
        public readonly record struct Point(int X, int Y);
        public readonly record struct NoFilter;
        [System.Text.Json.Serialization.JsonConverter(typeof(NullConverter))]
        public readonly record struct NoAmount;
        public sealed class NullConverter : System.Text.Json.Serialization.JsonConverter<NoAmount>
        {
            public override NoAmount Read(ref System.Text.Json.Utf8JsonReader r, System.Type t, System.Text.Json.JsonSerializerOptions o) => default;
            public override void Write(System.Text.Json.Utf8JsonWriter w, NoAmount v, System.Text.Json.JsonSerializerOptions o) => w.WriteNullValue();
        }
        public sealed record Words(string Text);
        public sealed record Error(string Code);
        """;

    [Fact]
    public async Task A_valid_declaration_reports_nothing_and_compiles()
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public readonly partial struct Shape : YFex.IUnionCases<Point, int>;
            /// <summary>Own members are allowed.</summary>
            public readonly partial struct Amount : YFex.IUnionCasesWithDefault<NoAmount, int, string>
            {
                public static Amount Of(int value) => new(value);
                public static readonly Amount None = default;
            }
            """);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
    }

    [Theory]
    [InlineData("public partial struct S : YFex.IUnionCases<Point, int>;", "must be declared 'readonly'")]
    [InlineData("public readonly struct S : YFex.IUnionCases<Point, int>;", "must be declared 'partial'")]
    [InlineData("public partial class S : YFex.IUnionCases<Point, int>;", "is a class")]
    [InlineData("public readonly partial record struct S : YFex.IUnionCases<Point, int>;", "is a record struct")]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<Point, int> { private readonly int _x; }", "declares instance field '_x'")]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<Point, int> { public int X { get; } }", "declares auto-property 'X'")]
    [InlineData("public class Outer { public readonly partial struct S : YFex.IUnionCases<Point, int>; }", "is nested in 'Outer', which must be declared 'partial'")]
    public async Task YFU0002_wrong_declarations(string declaration, string message)
    {
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\n" + declaration);

        run.Messages("YFU0002").Should().ContainSingle().Which.Should().Contain(message);
        run.Sources.Keys.Should().NotContain(k => k.Contains(".S.Union"));
    }

    [Fact]
    public async Task YFU0002_an_instance_field_is_reported_where_it_is_declared()
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public readonly partial struct S : YFex.IUnionCases<Point, int>
            {
                private readonly int _x;
            }
            """);

        var diagnostic = run.GeneratorDiagnostics.Single(d => d.Id == "YFU0002");
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.Should().Be(3);
    }

    [Theory]
    [InlineData("[System.Runtime.CompilerServices.Union] public readonly partial struct S : YFex.IUnionCases<Point, int>;", "carries [Union]")]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<Point, int>, System.Runtime.CompilerServices.IUnion { public object? Value => null; }", "lists IUnion")]
    public async Task YFU0003_union_parts_written_by_hand(string declaration, string message)
    {
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\n" + declaration);

        run.Messages("YFU0003").Should().ContainSingle().Which.Should().Contain(message);
    }

    [Theory]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<Point, Point>;", "lists case 'Shop.Point' twice")]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<string, string?>;", "lists case 'string?' twice")]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<S, int>;", "lists itself as a case")]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<Point, int>, YFex.IUnionCases<Words, int>;", "implements more than one union marker")]
    public async Task YFU0004_invalid_case_lists(string declaration, string message)
    {
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\n" + declaration);

        run.Messages("YFU0004").Should().ContainSingle().Which.Should().Contain(message);
    }

    [Theory]
    [InlineData("YFex.IUnionCases<Point, Words>", "Cases 'Shop.Point' and 'Shop.Words' of 'S' are both JSON objects")]
    [InlineData("YFex.IUnionCases<int, long>", "are both JSON numbers")]
    [InlineData("YFex.IUnionCases<string, System.Guid>", "are both JSON strings")]
    [InlineData("YFex.IUnionCases<int[], System.Collections.Generic.List<string>>", "are both JSON arrays")]
    [InlineData("YFex.IUnionCasesWithDefault<NoFilter, Point>", "Cases 'Shop.NoFilter' and 'Shop.Point' of 'S' are both JSON objects")]
    [InlineData("IMyUnion<Point, Words>", "Cases 'Shop.NoFilter' and 'Shop.Point' of 'S' are both JSON objects")]
    public async Task YFU0005_two_cases_of_one_JSON_kind(string marker, string message)
    {
        // A library marker without [UnionJsonClassifier] is checked like a core one (⚑UN14).
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public interface IMyUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            """, "namespace Shop;\npublic readonly partial struct S : " + marker + ";");

        run.Messages("YFU0005").Should().ContainSingle().Which.Should().Contain(message);
        run.Sources.Keys.Should().Contain(k => k.Contains(".S.Union"), "a warning does not stop the union");
    }

    [Theory]
    [InlineData("public readonly partial struct S : YFex.IUnionCases<Point, int, string, bool, int[]>;")]
    [InlineData("public readonly partial struct S : YFex.IUnionCasesWithDefault<NoAmount, Point, int>;")]
    [InlineData("[System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(KeyClassifier))] public readonly partial struct S : YFex.IUnionCases<Point, Words>;")]
    [InlineData("[YFex.UnionJsonClassifier(typeof(KeyClassifier))] public interface IMyUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>; public readonly partial struct S : IMyUnion<Point, Words>;")]
    [InlineData("[YFex.UnionJsonClassifier(typeof(KeyClassifier))] public interface IMyUnion<A, B> : YFex.IUnionCases<A, B>; public readonly partial struct S : IMyUnion<Point, Words>;")]
    public async Task YFU0005_not_reported(string declaration)
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, "namespace Shop;\n" + declaration);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
    }

    private const string Classifiers = """
        namespace Shop;
        public sealed class KeyClassifier : System.Text.Json.Serialization.JsonTypeClassifierFactory
        {
            public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
            public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(Point);
        }
        public sealed class OtherClassifier : System.Text.Json.Serialization.JsonTypeClassifierFactory
        {
            public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
            public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(Words);
        }
        """;

    private const string KeyAttribute = "[global::System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(global::Shop.KeyClassifier))]";
    private const string KeyFactory = "TypeClassifierFactory = new global::Shop.KeyClassifier(),";

    [Fact]
    public async Task Library_marker_without_classifier_gets_the_default_case_classifier()
    {
        // Supersedes ⚑UN11, which left library markers without a classifier (⚑UN14).
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoAmount, A, B>;
            public readonly partial struct SellerFilter : IFilterUnion<Point, int>;
            """);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        var source = run.Source("SellerFilter.Union");
        source.Should().Contain("public SellerFilter(global::Shop.NoAmount value)");
        source.Should().Contain("[global::System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(global::YFex.DefaultCaseClassifier<global::Shop.NoAmount>))]");
        run.Source("GeneratedUnions").Should().Contain("TypeClassifierFactory = new global::YFex.DefaultCaseClassifier<global::Shop.NoAmount>(),");
    }

    [Theory]
    [InlineData("YFex.IUnionCasesWithDefault<NoFilter, A, B>")]
    [InlineData("YFex.IUnionCases<A, B>")]
    public async Task Marker_classifier_goes_into_the_union_and_the_resolver(string coreMarker)
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, $$"""
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(KeyClassifier))]
            public interface IFilterUnion<A, B> : {{coreMarker}};
            public readonly partial struct SellerFilter : IFilterUnion<Point, Words>;
            """);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().Contain(KeyAttribute);
        run.Source("GeneratedUnions").Should().Contain(KeyFactory);
    }

    [Fact]
    public async Task Marker_classifier_is_found_through_intermediate_markers()
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(KeyClassifier))]
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            public interface ISellerFilterUnion<A, B> : IFilterUnion<A, B>;
            public readonly partial struct SellerFilter : ISellerFilterUnion<Point, Words>;
            """);

        run.Ids().Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().Contain(KeyAttribute);
    }

    [Fact]
    public async Task The_nearest_marker_classifier_wins()
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(OtherClassifier))]
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            [YFex.UnionJsonClassifier(typeof(KeyClassifier))]
            public interface ISellerFilterUnion<A, B> : IFilterUnion<A, B>;
            public readonly partial struct SellerFilter : ISellerFilterUnion<Point, Words>;
            """);

        run.Ids().Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().Contain(KeyAttribute).And.NotContain("OtherClassifier");
        run.Source("GeneratedUnions").Should().Contain(KeyFactory);
    }

    [Fact]
    public async Task A_JsonUnion_on_the_declaration_wins_over_the_marker()
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(OtherClassifier))]
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            [System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(KeyClassifier))]
            public readonly partial struct SellerFilter : IFilterUnion<Point, Words>;
            """);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().NotContain("JsonUnion");
        run.Source("GeneratedUnions").Should().Contain(KeyFactory).And.NotContain("OtherClassifier");
    }

    [Fact]
    public async Task Two_markers_naming_one_classifier_agree()
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(KeyClassifier))]
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            [YFex.UnionJsonClassifier(typeof(KeyClassifier))]
            public interface IKeyed<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            public readonly partial struct SellerFilter : IFilterUnion<Point, Words>, IKeyed<Point, Words>;
            """);

        run.Ids().Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().Contain(KeyAttribute);
    }

    [Fact]
    public async Task Marker_from_a_referenced_library_brings_its_classifier()
    {
        var library = GeneratorHarness.Library("Filters", """
            namespace Filters;
            public readonly record struct NoFilter;
            public sealed class FilterKeyClassifier : System.Text.Json.Serialization.JsonTypeClassifierFactory
            {
                public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
                public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                    System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(NoFilter);
            }
            [YFex.UnionJsonClassifier(typeof(FilterKeyClassifier))]
            public interface IFilterUnion<T1, T2> : YFex.IUnionCasesWithDefault<NoFilter, T1, T2>;
            """);
        var run = await GeneratorHarness.RunAsync([library], Cases,
            "namespace Shop;\npublic readonly partial struct SellerFilter : Filters.IFilterUnion<Point, Words>;");

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().Contain("[global::System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(global::Filters.FilterKeyClassifier))]");
        run.Source("GeneratedUnions").Should().Contain("TypeClassifierFactory = new global::Filters.FilterKeyClassifier(),");
    }

    private const string BadClassifiers = """
        namespace Shop;
        public abstract class AbstractClassifier : System.Text.Json.Serialization.JsonTypeClassifierFactory;
        public sealed class NeedsArgument(int seed) : System.Text.Json.Serialization.JsonTypeClassifierFactory
        {
            public int Seed => seed;
            public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
            public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(Point);
        }
        public sealed class Generic<T> : System.Text.Json.Serialization.JsonTypeClassifierFactory
        {
            public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
            public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(T);
        }
        internal sealed class Hidden : System.Text.Json.Serialization.JsonTypeClassifierFactory
        {
            public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
            public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(Point);
        }
        """;

    [Theory]
    [InlineData("typeof(string)", "names JSON classifier 'string' in [UnionJsonClassifier], which is not a JsonTypeClassifierFactory")]
    [InlineData("typeof(AbstractClassifier)", "which is abstract")]
    [InlineData("typeof(NeedsArgument)", "which has no public parameterless constructor")]
    [InlineData("typeof(Generic<>)", "which is an open generic type")]
    [InlineData("null!", "names JSON classifier 'null' in [UnionJsonClassifier], which is null")]
    public async Task YFU0007_on_the_marker_attribute(string argument, string message)
    {
        var run = await GeneratorHarness.RunAsync(Cases, BadClassifiers, $$"""
            namespace Shop;
            [YFex.UnionJsonClassifier({{argument}})]
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            public readonly partial struct SellerFilter : IFilterUnion<Point, Words>;
            """);

        // Once, on the attribute; the union is still generated, without a classifier, and compiles.
        var diagnostic = run.AnalyzerDiagnostics.Should().ContainSingle(d => d.Id == "YFU0007").Subject;
        diagnostic.GetMessage().Should().StartWith("'Shop.IFilterUnion<A, B>' ").And.Contain(message);
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.Should().Be(1);
        run.Ids().Should().ContainSingle(id => id == "YFU0007").And.NotContain("YFU0005");
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().NotContain("JsonUnion");
        run.Source("GeneratedUnions").Should().NotContain("TypeClassifierFactory");
    }

    [Fact]
    public async Task YFU0007_internal_classifier_on_a_public_marker()
    {
        var run = await GeneratorHarness.RunAsync(Cases, BadClassifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(Hidden))]
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            public readonly partial struct SellerFilter : IFilterUnion<Point, Words>;
            """);

        run.Messages("YFU0007").Should().ContainSingle().Which.Should()
            .Be("'Shop.IFilterUnion<A, B>' names JSON classifier 'Shop.Hidden' in [UnionJsonClassifier], which is not public, so unions declared in other assemblies cannot use it");
        // Inside the marker's own assembly the classifier is reachable, so its unions keep it.
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().Contain("typeof(global::Shop.Hidden)");
    }

    [Fact]
    public async Task YFU0007_internal_classifier_on_an_internal_marker_is_fine()
    {
        var run = await GeneratorHarness.RunAsync(Cases, BadClassifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(Hidden))]
            internal interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            internal readonly partial struct SellerFilter : IFilterUnion<Point, Words>;
            """);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().Contain("typeof(global::Shop.Hidden)");
    }

    [Fact]
    public async Task YFU0007_attribute_on_an_interface_that_is_no_union_marker()
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(KeyClassifier))]
            public interface INotAMarker;
            """);

        run.Messages("YFU0007").Should().ContainSingle().Which.Should()
            .Be("'Shop.INotAMarker' carries [UnionJsonClassifier] but extends neither IUnionCases nor IUnionCasesWithDefault, so no union reads it");
    }

    [Fact]
    public async Task YFU0007_on_the_union_when_the_marker_comes_from_a_referenced_library()
    {
        var library = GeneratorHarness.Library("Filters", """
            namespace Filters;
            public readonly record struct NoFilter;
            [YFex.UnionJsonClassifier(typeof(string))]
            public interface IFilterUnion<T1, T2> : YFex.IUnionCasesWithDefault<NoFilter, T1, T2>;
            """);
        var run = await GeneratorHarness.RunAsync([library], Cases,
            "namespace Shop;\npublic readonly partial struct SellerFilter : Filters.IFilterUnion<Point, Words>;");

        run.Messages("YFU0007").Should().ContainSingle().Which.Should()
            .Be("'SellerFilter' gets JSON classifier 'string' from [UnionJsonClassifier] on 'Filters.IFilterUnion<Shop.Point, Shop.Words>', which is not a JsonTypeClassifierFactory");
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().NotContain("JsonUnion");
    }

    [Fact]
    public async Task YFU0007_two_markers_naming_different_classifiers()
    {
        var run = await GeneratorHarness.RunAsync(Cases, Classifiers, """
            namespace Shop;
            [YFex.UnionJsonClassifier(typeof(KeyClassifier))]
            public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            [YFex.UnionJsonClassifier(typeof(OtherClassifier))]
            public interface IKeyed<A, B> : YFex.IUnionCasesWithDefault<NoFilter, A, B>;
            public readonly partial struct SellerFilter : IFilterUnion<Point, Words>, IKeyed<Point, Words>;
            """);

        run.Messages("YFU0007").Should().ContainSingle().Which.Should()
            .Be("'SellerFilter' gets two JSON classifiers from its markers ('Shop.KeyClassifier' from 'Shop.IFilterUnion<Shop.Point, Shop.Words>' and 'Shop.OtherClassifier' from 'Shop.IKeyed<Shop.Point, Shop.Words>'); choose one with [JsonUnion(TypeClassifier = typeof(...))] on 'SellerFilter'");
        run.CompileProblems.Should().BeEmpty();
        run.Source("SellerFilter.Union").Should().NotContain("JsonUnion");
    }

    [Theory]
    [InlineData("typeof(object)", "which is not a JsonTypeClassifierFactory")]
    [InlineData("typeof(NeedsArgument)", "which has no public parameterless constructor")]
    [InlineData("typeof(Outer.Private)", "which is not accessible from assembly 'App.Tests'")]
    public async Task YFU0007_on_a_JsonUnion_written_on_the_declaration(string argument, string message)
    {
        var run = await GeneratorHarness.RunAsync(Cases, BadClassifiers, $$"""
            namespace Shop;
            public partial class Outer
            {
                [System.Text.Json.Serialization.JsonUnion(TypeClassifier = {{argument}})]
                public readonly partial struct S : YFex.IUnionCases<Point, int>;
                private sealed class Private : System.Text.Json.Serialization.JsonTypeClassifierFactory
                {
                    public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
                    public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                        System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(Point);
                }
            }
            """);

        run.Messages("YFU0007").Should().ContainSingle().Which.Should().StartWith("'S' names JSON classifier").And.Contain(message);
        run.CompileProblems.Should().BeEmpty("the resolver leaves the classifier out instead of writing 'new C()'");
        run.Source("GeneratedUnions").Should().NotContain("TypeClassifierFactory");
    }

    [Fact]
    public async Task Default_case_union_through_a_core_marker_gets_the_default_case_classifier()
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public readonly partial struct Amount : YFex.IUnionCasesWithDefault<NoAmount, int, string>;
            """);

        run.Source("Amount.Union").Should().Contain("[global::System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(global::YFex.DefaultCaseClassifier<global::Shop.NoAmount>))]");
    }

    [Fact]
    public async Task A_declared_classifier_is_kept_and_used_by_the_resolver()
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public sealed class MyClassifier : System.Text.Json.Serialization.JsonTypeClassifierFactory
            {
                public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext c) => true;
                public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                    System.Text.Json.Serialization.JsonTypeClassifierContext c, System.Text.Json.JsonSerializerOptions o) => (ref System.Text.Json.Utf8JsonReader r) => typeof(Point);
            }
            [System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(MyClassifier))]
            public readonly partial struct Amount : YFex.IUnionCasesWithDefault<NoFilter, Point, Words>;
            """);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Source("Amount.Union").Should().NotContain("JsonUnion");
        run.Source("GeneratedUnions").Should().Contain("TypeClassifierFactory = new global::Shop.MyClassifier(),");
    }

    [Fact]
    public async Task User_ToString_and_equality_are_kept()
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public readonly partial struct Shape : YFex.IUnionCases<Point, int>, System.IEquatable<Shape>
            {
                public override string ToString() => "shape";
                public bool Equals(Shape other) => true;
                public override bool Equals(object? obj) => obj is Shape;
                public override int GetHashCode() => 1;
            }
            """);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        var source = run.Source("Shape.Union");
        source.Should().NotContain("ToString");
        source.Should().NotContain("GetHashCode");
    }

    [Fact]
    public async Task A_partial_union_split_over_files_is_generated_once()
    {
        var run = await GeneratorHarness.RunAsync(Cases,
            "namespace Shop;\npublic readonly partial struct Shape : YFex.IUnionCases<Point, int>;",
            "namespace Shop;\npublic readonly partial struct Shape : YFex.IUnionCases<Point, int> { public static Shape Origin => new(new Point(0, 0)); }");

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Sources.Keys.Count(k => k.Contains("Shape.Union")).Should().Be(1);
    }

    [Fact]
    public async Task No_union_means_no_resolver()
    {
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\npublic struct Plain : System.IEquatable<Plain> { public bool Equals(Plain other) => true; }");

        run.Sources.Should().BeEmpty();
    }

    [Fact]
    public async Task Private_nested_unions_stay_out_of_the_resolver()
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            public partial class Outer { private readonly partial struct Hidden : YFex.IUnionCases<Point, int>; }
            public readonly partial struct Shape : YFex.IUnionCases<Point, int>;
            """);

        run.CompileProblems.Should().BeEmpty();
        var resolver = run.Source("GeneratedUnions");
        resolver.Should().Contain("typeof(global::Shop.Shape)");
        resolver.Should().NotContain("Hidden");
        resolver.Should().Contain("namespace App.Tests");
    }

    private const string JsonContext = """
        namespace Shop;
        public readonly partial struct Shape : YFex.IUnionCases<Point, int>;
        public sealed record Owner(Shape Shape, int Count);
        [System.Text.Json.Serialization.JsonSerializable(typeof(Owner))]
        public partial class AppJson : System.Text.Json.Serialization.JsonSerializerContext
        {
            public AppJson() : base(null) { }
            protected override System.Text.Json.JsonSerializerOptions? GeneratedSerializerOptions => null;
            public override System.Text.Json.Serialization.Metadata.JsonTypeInfo? GetTypeInfo(System.Type type) => null;
        }
        """;

    [Fact]
    public async Task YFU0006_context_reaching_a_union_without_the_resolver()
    {
        var run = await GeneratorHarness.RunAsync(Cases, JsonContext);

        run.Messages("YFU0006").Should().ContainSingle().Which.Should()
            .Be("'AppJson' reaches generated union 'Shop.Shape', which the JSON source generator cannot see and writes as {}; combine 'App.Tests.GeneratedUnions.Default' first: JsonTypeInfoResolver.Combine(App.Tests.GeneratedUnions.Default, AppJson.Default)");
    }

    [Fact]
    public async Task YFU0006_not_reported_once_the_resolver_is_used()
    {
        var run = await GeneratorHarness.RunAsync(Cases, JsonContext, """
            namespace Shop;
            public static class Json
            {
                public static System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver Resolver { get; } =
                    System.Text.Json.Serialization.Metadata.JsonTypeInfoResolver.Combine(App.Tests.GeneratedUnions.Default, new AppJson());
            }
            """);

        run.Ids().Should().NotContain("YFU0006");
    }
}
