using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace YFex.Unions.Generator;

/// <summary>What the nearest library markers of a union say about its JSON classifier (unions ⚑UN14, 01 §6).</summary>
/// <param name="Marker">The marker interface that carries <c>[UnionJsonClassifier]</c>.</param>
/// <param name="Attribute">Its <c>[UnionJsonClassifier]</c>.</param>
/// <param name="Classifier">The type it names: null when the argument is <c>null</c>, an error type when it does not resolve.</param>
/// <param name="Conflict">Another marker at the same distance naming a different classifier, or null.</param>
internal sealed record MarkerClassifier(INamedTypeSymbol Marker, AttributeData Attribute, ITypeSymbol? Classifier, MarkerClassifier? Conflict);

/// <summary>Finds and checks the JSON classifier of a generated union: <c>[JsonUnion]</c> or a marker's <c>[UnionJsonClassifier]</c>.</summary>
internal static class Classifiers
{
    /// <summary>
    /// The <c>[UnionJsonClassifier]</c> of the nearest library marker: the interfaces in the union's base list that lead
    /// to the core marker come first, then their own base interfaces, level by level. Null when no marker carries one.
    /// </summary>
    public static MarkerClassifier? FromMarkers(INamedTypeSymbol union)
    {
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var level = union.Interfaces.Where(i => IsLibraryMarker(i) && visited.Add(i)).ToList();
        while (level.Count > 0)
        {
            MarkerClassifier? found = null;
            foreach (var marker in level)
            {
                var attribute = marker.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == Symbols.UnionJsonClassifierAttribute);
                if (attribute is null) continue;
                var classifier = ClassifierOf(attribute);
                if (found is null) found = new MarkerClassifier(marker, attribute, classifier, null);
                else if (!SymbolEqualityComparer.Default.Equals(found.Classifier, classifier))
                    return found with { Conflict = new MarkerClassifier(marker, attribute, classifier, null) };
            }
            if (found is not null) return found;
            level = level.SelectMany(i => i.Interfaces).Where(i => IsLibraryMarker(i) && visited.Add(i)).ToList();
        }
        return null;
    }

    /// <summary>An interface that extends a core marker without being one.</summary>
    public static bool IsLibraryMarker(INamedTypeSymbol type)
        => type.TypeKind == TypeKind.Interface
           && !Symbols.IsCoreMarker(type, out _)
           && type.AllInterfaces.Any(i => Symbols.IsCoreMarker(i, out _));

    public static ITypeSymbol? ClassifierOf(AttributeData attribute)
        => attribute.ConstructorArguments.Length == 1 ? attribute.ConstructorArguments[0].Value as ITypeSymbol : null;

    /// <summary>
    /// Why <paramref name="classifier"/> cannot be the union's classifier: the generated code writes
    /// <c>typeof(C)</c> and <c>new C()</c> from the union's assembly. Null when it can.
    /// </summary>
    public static string? Problem(ITypeSymbol classifier, Compilation compilation)
    {
        if (classifier is not INamedTypeSymbol { TypeKind: TypeKind.Class } named) return "is not a JsonTypeClassifierFactory";
        if (named.IsUnboundGenericType) return "is an open generic type";
        var factory = compilation.GetTypeByMetadataName(Symbols.JsonTypeClassifierFactory);
        if (factory is null || !InheritsFrom(named, factory)) return "is not a JsonTypeClassifierFactory";
        if (named.IsAbstract) return "is abstract";
        if (!named.InstanceConstructors.Any(c => c.Parameters.Length == 0 && c.DeclaredAccessibility == Accessibility.Public))
            return "has no public parameterless constructor";
        if (!compilation.IsSymbolAccessibleWithin(named, compilation.Assembly)) return "is not accessible from assembly '" + compilation.AssemblyName + "'";
        return null;
    }

    /// <summary>Public on every level: reachable from any assembly.</summary>
    public static bool IsVisibleEverywhere(ITypeSymbol type)
    {
        for (ISymbol? current = type; current is INamedTypeSymbol named; current = named.ContainingType)
            if (named.DeclaredAccessibility != Accessibility.Public) return false;
        return true;
    }

    private static bool InheritsFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
            if (SymbolEqualityComparer.Default.Equals(current, baseType)) return true;
        return false;
    }
}
