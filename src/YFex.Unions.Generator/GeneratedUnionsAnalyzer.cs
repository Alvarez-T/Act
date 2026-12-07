using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace YFex.Unions.Generator;

/// <summary>
/// YFU0006 (unions ⚑UN9, 01 §5, §8): a <c>JsonSerializerContext</c> lists a generated union, or a type with a property of
/// one, while this compilation never uses the <c>GeneratedUnions</c> resolver of the union's assembly. The JSON source
/// generator cannot see the union and writes it as <c>{}</c> without a warning.
/// </summary>
/// <remarks>
/// Checked at compilation end, so it does not show live in the IDE. Generic unions are not checked: the resolver does not
/// cover them.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GeneratedUnionsAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Diagnostics.GeneratedUnionsNotCombined);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (start.Compilation.GetTypeByMetadataName(Symbols.JsonSerializerContext) is null) return;
            var used = new ConcurrentDictionary<IAssemblySymbol, bool>(SymbolEqualityComparer.Default);
            var reached = new ConcurrentBag<(INamedTypeSymbol Context, INamedTypeSymbol Union, Location Location)>();

            start.RegisterOperationAction(operation =>
            {
                var property = ((IPropertyReferenceOperation)operation.Operation).Property;
                if (IsResolver(property.ContainingType)) used[property.ContainingAssembly] = true;
            }, OperationKind.PropertyReference);

            start.RegisterSymbolAction(symbol =>
            {
                var type = (INamedTypeSymbol)symbol.Symbol;
                if (!Symbols.DerivesFrom(type, Symbols.JsonSerializerContext)) return;
                foreach (var attribute in type.GetAttributes())
                {
                    if (attribute.AttributeClass?.ToDisplayString() != Symbols.JsonSerializableAttribute) continue;
                    if (attribute.ConstructorArguments.FirstOrDefault().Value is not ITypeSymbol listed) continue;
                    var location = attribute.ApplicationSyntaxReference?.GetSyntax(symbol.CancellationToken).GetLocation() ?? type.Locations[0];
                    foreach (var union in UnionsReachedFrom(listed))
                        reached.Add((type, union, location));
                }
            }, SymbolKind.NamedType);

            start.RegisterCompilationEndAction(end =>
            {
                var reported = new HashSet<(string, string)>();
                foreach (var (contextType, union, location) in reached)
                {
                    if (used.ContainsKey(union.ContainingAssembly)) continue;
                    if (!reported.Add((contextType.ToDisplayString(), union.ToDisplayString()))) continue;
                    var resolver = Symbols.ResolverNamespace(union.ContainingAssembly.Name) + "." + Symbols.ResolverName;
                    end.ReportDiagnostic(Diagnostic.Create(Diagnostics.GeneratedUnionsNotCombined, location,
                        contextType.Name, union.ToDisplayString(), resolver));
                }
            });
        });
    }

    private static bool IsResolver(INamedTypeSymbol? type)
        => type is { Name: Symbols.ResolverName, TypeKind: TypeKind.Class }
           && Symbols.Implements(type, "System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver");

    /// <summary>The listed type itself and the types of its public instance properties, one level deep.</summary>
    private static IEnumerable<INamedTypeSymbol> UnionsReachedFrom(ITypeSymbol listed)
    {
        if (IsResolvableUnion(listed)) yield return (INamedTypeSymbol)listed;
        foreach (var property in listed.GetMembers().OfType<IPropertySymbol>())
        {
            if (property.IsStatic || property.DeclaredAccessibility != Accessibility.Public) continue;
            var propertyType = property.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
                ? nullable.TypeArguments[0]
                : property.Type;
            if (IsResolvableUnion(propertyType)) yield return (INamedTypeSymbol)propertyType;
        }
    }

    private static bool IsResolvableUnion(ITypeSymbol type)
        => Symbols.IsGeneratedUnion(type, out _) && type is INamedTypeSymbol { IsGenericType: false };
}
