using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace YFex.Unions.Generator.Tests;

internal sealed record GeneratorRun(
    Compilation Output,
    ImmutableArray<Diagnostic> GeneratorDiagnostics,
    ImmutableArray<Diagnostic> CompileDiagnostics,
    ImmutableArray<Diagnostic> AnalyzerDiagnostics,
    IReadOnlyDictionary<string, string> Sources)
{
    public string Source(string hintContains) => Sources.First(kv => kv.Key.Contains(hintContains, StringComparison.Ordinal)).Value;

    public IReadOnlyList<string> Ids() => GeneratorDiagnostics.Concat(AnalyzerDiagnostics).Select(d => d.Id).ToList();

    public IReadOnlyList<string> Messages(string id)
        => GeneratorDiagnostics.Concat(AnalyzerDiagnostics).Where(d => d.Id == id).Select(d => d.GetMessage()).ToList();

    /// <summary>Compiler errors and warnings of the final compilation: generated code must be clean.</summary>
    public IEnumerable<Diagnostic> CompileProblems => CompileDiagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning);
}

/// <summary>
/// Runs the generator and the analyzers with Roslyn 4.11 (the generator pin). That compiler does not know custom unions,
/// so union conversions and union patterns are checked with the SDK compiler instead (<see cref="CompilerFixtureTests"/>).
/// </summary>
internal static class GeneratorHarness
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> s_references = new(() =>
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).ToList();
        paths.Add(typeof(YFex.DefaultCaseClassifier<>).Assembly.Location);
        return paths.Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(File.Exists)
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToImmutableArray();
    });

    public static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    public static Task<GeneratorRun> RunAsync(params string[] sources) => RunAsync([], sources);

    /// <summary>Runs over <paramref name="sources"/> with <paramref name="references"/> added, such as a <see cref="Library"/>.</summary>
    public static async Task<GeneratorRun> RunAsync(IReadOnlyList<MetadataReference> references, params string[] sources)
    {
        var compilation = CSharpCompilation.Create(
            "App.Tests",
            sources.Select((s, i) => CSharpSyntaxTree.ParseText(s, ParseOptions, path: "Input" + i + ".cs")),
            s_references.Value.AddRange(references),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new UnionGenerator().AsSourceGenerator()],
            parseOptions: ParseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        var result = driver.GetRunResult();
        var generated = result.Results.SelectMany(r => r.GeneratedSources).ToDictionary(s => s.HintName, s => s.SourceText.ToString());

        var analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(new MissingNoCaseArmAnalyzer(), new GeneratedUnionsAnalyzer(), new UnionJsonClassifierAnalyzer());
        var analyzerDiagnostics = await output.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync();
        return new GeneratorRun(output, result.Diagnostics, output.GetDiagnostics(), analyzerDiagnostics, generated);
    }

    /// <summary>
    /// Compiles <paramref name="source"/> into a referenced assembly <paramref name="name"/>, without the generator: a
    /// library that declares markers (filters' <c>IFilterUnion</c>) and is seen by the app as metadata.
    /// </summary>
    public static MetadataReference Library(string name, string source)
    {
        var compilation = CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(source, ParseOptions, path: name + ".cs")],
            s_references.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        using var stream = new MemoryStream();
        var emit = compilation.Emit(stream);
        emit.Success.Should().BeTrue("library {0} compiles: {1}", name, string.Join(", ", emit.Diagnostics));
        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}
