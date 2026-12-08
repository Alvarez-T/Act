using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace YFex.Unions.Generator;

/// <summary>
/// Writes a non-boxing union for each <c>readonly partial struct X : IUnionCases&lt;A, B&gt;</c> or
/// <c>IUnionCasesWithDefault&lt;D, A, B&gt;</c> declaration, and one <c>GeneratedUnions</c> JSON resolver per assembly
/// (unions design 01 §2–§5).
/// </summary>
/// <remarks>
/// The markers are interfaces, so <c>ForAttributeWithMetadataName</c> cannot find them: the syntax filter keeps types with a
/// base list, and the semantic step drops those without a marker.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class UnionGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var parsed = context.SyntaxProvider
            .CreateSyntaxProvider(UnionParser.IsCandidate, UnionParser.Transform)
            .Where(static result => result is not null)
            .Select(static (result, _) => result!);

        context.RegisterSourceOutput(parsed, static (spc, result) =>
        {
            if (result.Union is { } union)
                spc.AddSource(union.HintName, UnionEmitter.Emit(union));
        });

        // Diagnostics are reported on the compilation's own syntax trees, so #pragma and [SuppressMessage] apply to them.
        // Only this step depends on the compilation; the emitted unions stay cached.
        var diagnostics = parsed
            .Select(static (result, _) => result.Diagnostics)
            .Where(static list => !list.IsEmpty)
            .Combine(context.CompilationProvider);
        context.RegisterSourceOutput(diagnostics, static (spc, input) =>
        {
            foreach (var diagnostic in input.Left)
                spc.ReportDiagnostic(diagnostic.ToDiagnostic(input.Right));
        });

        // [UnionJsonNames] classes (⚑UN19): JsonEncodedText names and their Keys constants.
        var names = context.SyntaxProvider.ForAttributeWithMetadataName(Symbols.UnionJsonNamesAttribute,
                static (node, _) => node is Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax,
                Names.Transform)
            .Where(static result => result is not null)
            .Select(static (result, _) => result!);
        context.RegisterSourceOutput(names, static (spc, result) =>
        {
            if (result.Names is { } model) spc.AddSource(model.HintName, Names.Emit(model));
        });
        var nameDiagnostics = names
            .Select(static (result, _) => result.Diagnostics)
            .Where(static list => !list.IsEmpty)
            .Combine(context.CompilationProvider);
        context.RegisterSourceOutput(nameDiagnostics, static (spc, input) =>
        {
            foreach (var diagnostic in input.Left)
                spc.ReportDiagnostic(diagnostic.ToDiagnostic(input.Right));
        });

        var resolved = parsed
            .Select(static (result, _) => result.Union)
            .Where(static union => union is { InResolver: true })
            .Collect()
            .Combine(context.CompilationProvider.Select(static (compilation, _) => compilation.AssemblyName));

        context.RegisterSourceOutput(resolved, static (spc, input) =>
        {
            var unions = input.Left
                .Where(u => u is not null)
                .Select(u => u!)
                .GroupBy(u => u.FullName)
                .Select(g => g.First())
                .OrderBy(u => u.FullName, System.StringComparer.Ordinal)
                .ToList();
            if (unions.Count == 0) return;
            spc.AddSource(Symbols.ResolverName + ".g.cs", ResolverEmitter.Emit(Symbols.ResolverNamespace(input.Right), unions));
        });
    }
}
