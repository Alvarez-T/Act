using System.Diagnostics;
using System.Text.RegularExpressions;

namespace YFex.Unions.Generator.Tests;

/// <summary>
/// Builds a small project with the SDK compiler, which knows custom unions (Roslyn 4.11 in this test project does not):
/// union conversions and patterns on generated unions, CS8509 on a missing default case, YFU0001 with the real operation
/// tree, YFU0003 on a C# <c>union</c> declaration, and a union through a library marker with <c>[UnionJsonClassifier]</c>
/// (YFU0007 on a wrong one). A line ending in <c>//#ID</c> expects that diagnostic; every
/// other line must compile cleanly.
/// </summary>
public sealed partial class CompilerFixtureTests
{
    private const string Fixture = """
        using System.Runtime.CompilerServices;
        using YFex;

        namespace Fixture;

        public readonly record struct Allowed;
        public sealed record Denied(string Reason);
        public readonly record struct Pristine;
        public sealed record Invalid(string Message);

        public readonly partial struct Verdict : IUnionCases<Allowed, Denied>;
        public readonly partial struct FieldState : IUnionCasesWithDefault<Pristine, Allowed, Invalid>;
        public readonly partial struct Result<T> : IUnionCases<T, Denied>;

        public static class Uses
        {
            public static string Complete(Verdict v) => v switch { Allowed => "a", Denied d => d.Reason, null => "none" };
            public static string Discard(Verdict v) => v switch { Allowed => "a", _ => "other" };
            public static string OrNull(Verdict v) => v switch { Allowed or null => "a", Denied d => d.Reason };
            public static string MissingNull(Verdict v) => v switch { Allowed => "a", Denied d => d.Reason }; //#YFU0001
            public static string GuardedNull(Verdict v) => v switch { Allowed => "a", Denied d => d.Reason, null when v.HasValue => "?" }; //#YFU0001 CS8847
            public static string DefaultComplete(FieldState s) => s switch { Pristine => "", Allowed => "ok", Invalid i => i.Message };
            public static string MissingDefault(FieldState s) => s switch { Allowed => "ok", Invalid i => i.Message }; //#CS8509
            public static string Generic(Result<int> r) => r switch { int i => i.ToString(), Denied d => d.Reason, null => "" };
            public static bool Is(Verdict v) => v is Denied { Reason: "x" };
            public static bool IsDefaultCase(FieldState s) => s is Pristine;
            public static Verdict Convert() => new Denied("x");
            public static Result<string> ConvertGeneric() => "text";
            public static FieldState Default() => default;
        }

        [Union]
        public readonly struct HandMade : IUnion
        {
            private readonly int _value;
            private readonly byte _tag;
            public HandMade(int value) { _value = value; _tag = 1; }
            public object? Value => _tag == 1 ? _value : null;
            public bool HasValue => _tag != 0;
            public bool TryGetValue(out int value) { value = _value; return _tag == 1; }
        }

        [Union]
        public readonly struct HandMadeWithDefault : IUnion
        {
            private readonly int _value;
            public HandMadeWithDefault(int value) { _value = value; }
            public object? Value => _value;
            public bool HasValue => true;
            public bool TryGetValue(out int value) { value = _value; return true; }
        }

        public static class HandUses
        {
            public static int Missing(HandMade h) => h switch { int i => i }; //#YFU0001
            public static int Always(HandMadeWithDefault h) => h switch { int i => i };
        }

        public union Pet(Allowed, Denied) : IUnionCases<Allowed, Denied>; //#YFU0003

        public sealed class KeyClassifier : System.Text.Json.Serialization.JsonTypeClassifierFactory
        {
            public override bool CanClassify(System.Text.Json.Serialization.JsonTypeClassifierContext context) => true;
            public override System.Text.Json.Serialization.JsonTypeClassifier CreateJsonClassifier(
                System.Text.Json.Serialization.JsonTypeClassifierContext context, System.Text.Json.JsonSerializerOptions options)
                => (ref System.Text.Json.Utf8JsonReader reader) => typeof(Invalid);
        }

        [UnionJsonClassifier(typeof(KeyClassifier))]
        public interface IKeyedUnion<T1, T2> : IUnionCasesWithDefault<Pristine, T1, T2>;
        public readonly partial struct Keyed : IKeyedUnion<Allowed, Invalid>;

        public static class KeyedUses
        {
            public static string Complete(Keyed k) => k switch { Pristine => "", Allowed => "a", Invalid i => i.Message };
            public static string MissingDefault(Keyed k) => k switch { Allowed => "a", Invalid i => i.Message }; //#CS8509
            public static Keyed Convert() => new Invalid("x");
        }

        [UnionJsonClassifier(typeof(string))] //#YFU0007
        public interface IBadUnion<T1, T2> : IUnionCases<T1, T2>;
        [UnionJsonClassifier(typeof(KeyClassifier))] //#YFU0007
        public interface INotAMarker;
        """;

    [Fact]
    public async Task The_SDK_compiler_sees_generated_unions_as_unions()
    {
        var directory = Path.Combine(Path.GetTempPath(), "yfex-unions-fixture-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(directory);
        try
        {
            var core = typeof(YFex.DefaultCaseClassifier<>).Assembly.Location;
            var generator = typeof(UnionGenerator).Assembly.Location;
            await File.WriteAllTextAsync(Path.Combine(directory, "Fixture.csproj"), $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net11.0</TargetFramework>
                    <LangVersion>preview</LangVersion>
                    <Nullable>enable</Nullable>
                    <ImplicitUsings>enable</ImplicitUsings>
                    <!-- YFU0005 has its own tests; these cases are all records. -->
                    <NoWarn>$(NoWarn);CS1591;YFU0005</NoWarn>
                  </PropertyGroup>
                  <ItemGroup>
                    <Reference Include="YFex"><HintPath>{core}</HintPath></Reference>
                    <Analyzer Include="{generator}" />
                  </ItemGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(Path.Combine(directory, "Fixture.cs"), Fixture);

            var output = await BuildAsync(directory);

            var lines = Fixture.ReplaceLineEndings("\n").Split('\n');
            var expected = new HashSet<string>();
            for (var i = 0; i < lines.Length; i++)
            {
                var marker = lines[i].IndexOf("//#", StringComparison.Ordinal);
                if (marker < 0) continue;
                foreach (var id in lines[i][(marker + 3)..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    expected.Add((i + 1) + " " + id);
            }

            var actual = new HashSet<string>();
            foreach (Match match in DiagnosticLine().Matches(output))
                actual.Add(match.Groups["line"].Value + " " + match.Groups["id"].Value);

            actual.Should().BeEquivalentTo(expected, "the build output was:\n{0}", output);
            output.Should().Contain("warning YFU0001", "YFU0001 is a warning on a hand-written [Union] struct");
            output.Should().Contain("error YFU0001", "YFU0001 is an error on an IUnionCases union");
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); } catch (IOException) { }
        }
    }

    private static async Task<string> BuildAsync(string directory)
    {
        var start = new ProcessStartInfo("dotnet", ["build", directory, "-nologo", "-nodeReuse:false", "-clp:NoSummary", "-p:UseSharedCompilation=false"])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        await process.WaitForExitAsync(timeout.Token);
        return await stdout + await stderr;
    }

    [GeneratedRegex(@"Fixture\.cs\((?<line>\d+),\d+\): (?:error|warning) (?<id>[A-Z]+\d+)")]
    private static partial Regex DiagnosticLine();
}
