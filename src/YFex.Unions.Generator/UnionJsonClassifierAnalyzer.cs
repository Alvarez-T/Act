using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace YFex.Unions.Generator;

/// <summary>
/// YFU0007 on a library marker (unions ⚑UN14, 01 §6): <c>[UnionJsonClassifier]</c> on an interface that extends no core
/// marker, or naming a type that cannot be the classifier. Reported on the attribute, where the library author sees it
/// before any union uses the marker; the union generator reports the same problem on the union only when the marker comes
/// from a referenced assembly.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnionJsonClassifierAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Diagnostics.InvalidJsonClassifier);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind != TypeKind.Interface) return;
        var attribute = type.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == Symbols.UnionJsonClassifierAttribute);
        if (attribute is null) return;
        var location = attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation() ?? type.Locations[0];
        var name = type.ToDisplayString();

        if (!Classifiers.IsLibraryMarker(type))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidJsonClassifier, location, name,
                "carries [UnionJsonClassifier] but extends neither IUnionCases nor IUnionCasesWithDefault, so no union reads it"));
            return;
        }

        var classifier = Classifiers.ClassifierOf(attribute);
        if (classifier is { TypeKind: TypeKind.Error }) return;
        var problem = classifier is null ? "is null" : Classifiers.Problem(classifier, context.Compilation);
        if (problem is null && Classifiers.IsVisibleEverywhere(type) && !Classifiers.IsVisibleEverywhere(classifier!))
            problem = "is not public, so unions declared in other assemblies cannot use it";
        if (problem is not null)
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidJsonClassifier, location, name,
                "names JSON classifier '" + (classifier?.ToDisplayString() ?? "null") + "' in [UnionJsonClassifier], which " + problem));
    }
}
