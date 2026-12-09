using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace YFex.Values.Generator.Tests;

internal sealed record GeneratorRun(
    Compilation Output,
    ImmutableArray<Diagnostic> GeneratorDiagnostics,
    ImmutableArray<Diagnostic> CompileDiagnostics,
    IReadOnlyDictionary<string, string> Sources)
{
    public string Source(string hintContains) => Sources.First(kv => kv.Key.Contains(hintContains, StringComparison.Ordinal)).Value;

    public IReadOnlyList<string> Ids() => GeneratorDiagnostics.Select(d => d.Id).ToList();

    public IReadOnlyList<string> Messages(string id) => GeneratorDiagnostics.Where(d => d.Id == id).Select(d => d.GetMessage()).ToList();

    /// <summary>Compiler errors and warnings of the final compilation: generated code must be clean.</summary>
    public IEnumerable<Diagnostic> CompileProblems => CompileDiagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning);
}

/// <summary>Runs the generator with Roslyn 4.11 (the generator pin) over sources that reference core.</summary>
internal static class GeneratorHarness
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> s_references = new(() =>
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).ToList();
        paths.Add(typeof(YFex.IPrimitiveValue<,>).Assembly.Location);
        return paths.Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(File.Exists)
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToImmutableArray();
    });

    public static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    public static GeneratorRun Run(params string[] sources)
    {
        var compilation = CSharpCompilation.Create(
            "App.Tests",
            sources.Select((s, i) => CSharpSyntaxTree.ParseText(s, ParseOptions, path: "Input" + i + ".cs")),
            s_references.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new PrimitiveValueGenerator().AsSourceGenerator()],
            parseOptions: ParseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        var result = driver.GetRunResult();
        var generated = result.Results.SelectMany(r => r.GeneratedSources).ToDictionary(s => s.HintName, s => s.SourceText.ToString());
        return new GeneratorRun(output, result.Diagnostics, output.GetDiagnostics(), generated);
    }
}
