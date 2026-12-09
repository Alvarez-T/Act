using System.Runtime.CompilerServices;

namespace YFex.Unions.Generator.Tests;

/// <summary>
/// Classifiers written from the cases' <c>[UnionCaseJson]</c> shapes and <c>[UnionJsonNames]</c> classes (unions ⚑UN19,
/// YFU0008, YFU0009). Their behaviour on JSON is tested with core's filter unions in YFex.Tests (Filters/FilterUnionTests).
/// </summary>
public sealed class JsonShapeTests
{
    private const string Cases = """
        namespace Shop;
        [System.Text.Json.Serialization.JsonConverter(typeof(NoneJson))]
        public readonly record struct None;
        public sealed class NoneJson : System.Text.Json.Serialization.JsonConverter<None>
        {
            public override None Read(ref System.Text.Json.Utf8JsonReader r, System.Type t, System.Text.Json.JsonSerializerOptions o) => default;
            public override void Write(System.Text.Json.Utf8JsonWriter w, None v, System.Text.Json.JsonSerializerOptions o) => w.WriteNullValue();
        }
        [YFex.UnionCaseJson(Keys = [">=", "between"], SharedKeys = ["empty"], Bare = YFex.UnionJsonBare.TypeArgument)]
        public readonly record struct Range<T>(T Low);
        [YFex.UnionCaseJson(Keys = ["this", "last"], Words = ["today"], SharedKeys = ["empty"])]
        public readonly record struct Period(string Rule);
        [YFex.UnionCaseJson(Keys = ["in"], SharedKeys = ["empty"], Bare = YFex.UnionJsonBare.Array)]
        public readonly record struct Set(int[] Values);
        [YFex.UnionCaseJson(Keys = ["contains"], SharedKeys = ["empty"], Bare = YFex.UnionJsonBare.String)]
        public readonly record struct Text(string Value);
        [YFex.UnionCaseJson(Bare = YFex.UnionJsonBare.Boolean)]
        public readonly record struct Flag(bool On);
        public readonly record struct Plain(int X);
        public interface IFilterUnion<A, B> : YFex.IUnionCasesWithDefault<None, A, B>;
        public interface IFilterUnion<A, B, C> : YFex.IUnionCasesWithDefault<None, A, B, C>;
        """;

    [Fact]
    public Task Classifier_is_written_from_the_case_shapes() => Verify("ShapeClassifier", "Shop.DateFilter.Union.g.cs", """
        namespace Shop;
        public readonly partial struct DateFilter : IFilterUnion<Range<System.DateOnly>, Period, Flag>;
        """);

    [Fact]
    public async Task Shape_classifier_goes_into_the_union_and_the_resolver()
    {
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\npublic readonly partial struct F : IFilterUnion<Range<int>, Period>;");

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Source("Shop.F.Union").Should().Contain("[global::System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(global::Shop.F.JsonShapeClassifier))]");
        run.Source("GeneratedUnions").Should().Contain("TypeClassifierFactory = new global::Shop.F.JsonShapeClassifier(),");
    }

    /// <summary>
    /// ⚑UN20: an app's source-generated JSON context, in another assembly, constructs the classifier of a public union, so
    /// it is public (hidden from IntelliSense); a union other assemblies cannot reach keeps it internal.
    /// </summary>
    [Theory]
    [InlineData("public readonly partial struct F : IFilterUnion<Range<int>, Period>;", "Shop.F.Union", "public")]
    [InlineData("internal readonly partial struct F : IFilterUnion<Range<int>, Period>;", "Shop.F.Union", "internal")]
    [InlineData("internal static partial class Outer { public readonly partial struct F : IFilterUnion<Range<int>, Period>; }", "Shop.Outer.F.Union", "internal")]
    public async Task Shape_classifier_is_public_only_when_the_union_is(string declaration, string hint, string accessibility)
    {
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\n" + declaration);

        run.Ids().Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        var source = string.Join(" ", run.Source(hint).Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries));
        source.Should().Contain("[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)] "
            + accessibility + " sealed class JsonShapeClassifier");
    }

    [Fact]
    public async Task A_bare_value_of_the_type_argument_takes_its_JSON_kind()
    {
        // Range<int> reads bare numbers, Text bare strings: no clash. Range<string> would clash with Text.
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\npublic readonly partial struct F : IFilterUnion<Range<int>, Text>;");

        run.Ids().Should().BeEmpty();
        var source = string.Join(" ", run.Source("Shop.F.Union").Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries));
        source.Should().Contain("case global::System.Text.Json.JsonTokenType.Number: return typeof(global::Shop.Range<int>);");
        source.Should().Contain("case global::System.Text.Json.JsonTokenType.String: { return typeof(global::Shop.Text); }");
    }

    [Fact]
    public async Task Shapes_are_read_from_a_referenced_assembly()
    {
        var library = GeneratorHarness.Library("Filters", Cases);
        var run = await GeneratorHarness.RunAsync([library], "namespace App;\nusing Shop;\npublic readonly partial struct F : IFilterUnion<Range<int>, Period>;");

        run.Ids().Should().BeEmpty();
        run.Source("App.F.Union").Should().Contain("if (copy.ValueTextEquals(\"this\"u8)) return typeof(global::Shop.Period);");
    }

    [Fact]
    public async Task A_JsonUnion_on_the_declaration_wins_over_shapes()
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            [System.Text.Json.Serialization.JsonUnion(TypeClassifier = typeof(YFex.DefaultCaseClassifier<None>))]
            public readonly partial struct F : IFilterUnion<Range<int>, Period>;
            """);

        run.Ids().Should().BeEmpty();
        run.Source("Shop.F.Union").Should().NotContain("JsonShapeClassifier");
    }

    [Fact]
    public async Task Unions_without_shapes_are_unchanged()
    {
        var run = await GeneratorHarness.RunAsync(Cases, "namespace Shop;\npublic readonly partial struct F : YFex.IUnionCases<Plain, int>;");

        run.Ids().Should().BeEmpty();
        run.Source("Shop.F.Union").Should().NotContain("JsonShapeClassifier");
    }

    [Theory]
    [InlineData("IFilterUnion<Range<string>, Text>", "Cases 'Shop.Range<string>' and 'Shop.Text' of 'F' both read a bare JSON string")]
    [InlineData("IFilterUnion<Period, Clash>", "Cases 'Shop.Period' and 'Shop.Clash' of 'F' both read key \"this\"")]
    [InlineData("IFilterUnion<Period, Today>", "both read the string \"today\"")]
    [InlineData("IFilterUnion<Text, Owner>", "both read key \"empty\", which one owns and the other shares")]
    public async Task YFU0008_cases_that_cannot_be_told_apart(string marker, string message)
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            [YFex.UnionCaseJson(Keys = ["this"])] public readonly record struct Clash(int X);
            [YFex.UnionCaseJson(Words = ["today"])] public readonly record struct Today(int X);
            [YFex.UnionCaseJson(Keys = ["empty"])] public readonly record struct Owner(int X);
            """, "namespace Shop;\npublic readonly partial struct F : " + marker + ";");

        run.Messages("YFU0008").Should().ContainSingle().Which.Should().Contain(message);
        run.Sources.Keys.Should().Contain(k => k.Contains(".F.Union"), "the union is still written so the rest compiles");
        run.Source("Shop.F.Union").Should().NotContain("JsonShapeClassifier");
    }

    [Theory]
    [InlineData("public readonly partial struct F : IFilterUnion<Period, Plain>;", "has case 'Shop.Plain', which declares no JSON shape while other cases do")]
    [InlineData("public readonly partial struct F : IFilterUnion<Period, NotGeneric>;", "whose JSON shape says Bare = TypeArgument but which has not exactly one type argument")]
    [InlineData("public readonly partial struct F : IFilterUnion<Period, Unread>;", "whose JSON shape names 'Missing.Keys.X', which is neither a constant string nor a [UnionJsonNames] key")]
    [InlineData("public static partial class Outer<T> { public readonly partial struct F : IFilterUnion<Period, Set>; }", "is generic, and its cases declare JSON shapes")]
    public async Task YFU0009_unusable_shapes(string declaration, string message)
    {
        var run = await GeneratorHarness.RunAsync(Cases, """
            namespace Shop;
            [YFex.UnionCaseJson(Keys = ["x"], Bare = YFex.UnionJsonBare.TypeArgument)] public readonly record struct NotGeneric(int X);
            [YFex.UnionCaseJson(Keys = [Missing.Keys.X])] public readonly record struct Unread(int X);
            """, "namespace Shop;\n" + declaration);

        run.Messages("YFU0009").Should().ContainSingle().Which.Should().Contain(message);
    }

    [Fact]
    public Task Names_class_gets_encoded_texts_and_keys() => VerifyNames("JsonNames", """
        namespace Shop;
        [YFex.UnionJsonNames]
        internal static partial class FilterNames
        {
            [YFex.UnionJsonName(">=")] public static partial System.Text.Json.JsonEncodedText AtLeast { get; }
            [YFex.UnionJsonName("between")] internal static partial System.Text.Json.JsonEncodedText Between { get; }
        }
        """);

    [Theory]
    [InlineData("[YFex.UnionJsonNames] public partial class N { }", "carries [UnionJsonNames] and must be a 'static partial' class")]
    [InlineData("[YFex.UnionJsonNames] public static class N { }", "carries [UnionJsonNames] and must be a 'static partial' class")]
    [InlineData("[YFex.UnionJsonNames] public static partial class N { [YFex.UnionJsonName(\"a\")] public static string A => \"a\"; }", "declares JSON name property 'A', which must be 'static partial JsonEncodedText A { get; }'")]
    [InlineData("[YFex.UnionJsonNames] public static partial class N { [YFex.UnionJsonName(\"\")] public static string A => \"\"; }", "declares JSON name property 'A' with an empty name")]
    [InlineData("[YFex.UnionJsonNames] public static partial class N { public const int Keys = 1; }", "declares a member 'Keys'")]
    public async Task YFU0009_misdeclared_names(string declaration, string message)
    {
        var run = await GeneratorHarness.RunAsync("namespace Shop;\n" + declaration);

        run.Messages("YFU0009").Should().ContainSingle().Which.Should().Contain(message);
        run.Sources.Keys.Should().NotContain(k => k.Contains("JsonNames"));
    }

    private static async Task Verify(string name, string hint, string declaration, [CallerFilePath] string testFile = "")
    {
        var run = await GeneratorHarness.RunAsync(Cases, declaration);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        await Compare(name, run.Source(hint), testFile);
    }

    private static async Task VerifyNames(string name, string declaration, [CallerFilePath] string testFile = "")
    {
        var run = await GeneratorHarness.RunAsync(declaration);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        await Compare(name, run.Source(".JsonNames.g.cs"), testFile);
    }

    private static async Task Compare(string name, string actual, string testFile)
    {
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
