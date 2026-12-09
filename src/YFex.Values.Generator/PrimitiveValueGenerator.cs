using Microsoft.CodeAnalysis;

namespace YFex.Values.Generator;

/// <summary>
/// Writes the members of each <c>readonly partial struct X : IPrimitiveValue&lt;X, T&gt;</c> declaration (primitive values 01 §4):
/// storage, <c>Value</c>, <c>From</c>, <c>TryFrom</c>, equality, format, parse, a typed log writer, and the opt-ins the
/// declaration lists (01 §5).
/// </summary>
/// <remarks>
/// The marker is an interface, so <c>ForAttributeWithMetadataName</c> cannot find it: the syntax filter keeps structs with a
/// base list, and the semantic step drops those without the marker.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class PrimitiveValueGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var parsed = context.SyntaxProvider
            .CreateSyntaxProvider(PrimitiveParser.IsCandidate, PrimitiveParser.Transform)
            .Where(static result => result is not null)
            .Select(static (result, _) => result!);

        context.RegisterSourceOutput(parsed, static (spc, result) =>
        {
            if (result.Value is { } value) spc.AddSource(value.HintName, PrimitiveEmitter.Emit(value));
        });

        // Diagnostics are reported on the compilation's own syntax trees, so #pragma and [SuppressMessage] apply to them.
        // Only this step depends on the compilation; the emitted members stay cached.
        var diagnostics = parsed
            .Select(static (result, _) => result.Diagnostics)
            .Where(static list => !list.IsEmpty)
            .Combine(context.CompilationProvider);
        context.RegisterSourceOutput(diagnostics, static (spc, input) =>
        {
            foreach (var diagnostic in input.Left)
                spc.ReportDiagnostic(diagnostic.ToDiagnostic(input.Right));
        });
    }
}
