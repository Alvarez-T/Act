using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace YFex.Unions.Generator;

/// <summary>Finds the core markers and the BCL union types by metadata name.</summary>
internal static class Symbols
{
    public const string CasesName = "IUnionCases";
    public const string CasesWithDefaultName = "IUnionCasesWithDefault";
    public const string UnionAttribute = "System.Runtime.CompilerServices.UnionAttribute";
    public const string IUnion = "System.Runtime.CompilerServices.IUnion";
    public const string JsonUnionAttribute = "System.Text.Json.Serialization.JsonUnionAttribute";
    public const string UnionJsonClassifierAttribute = "YFex.UnionJsonClassifierAttribute";
    public const string UnionCaseJsonAttribute = "YFex.UnionCaseJsonAttribute";
    public const string UnionJsonNamesAttribute = "YFex.UnionJsonNamesAttribute";
    public const string UnionJsonNameAttribute = "YFex.UnionJsonNameAttribute";
    public const string JsonTypeClassifierFactory = "System.Text.Json.Serialization.JsonTypeClassifierFactory";
    public const string JsonConverterAttribute ="System.Text.Json.Serialization.JsonConverterAttribute";
    public const string JsonSerializableAttribute = "System.Text.Json.Serialization.JsonSerializableAttribute";
    public const string JsonSerializerContext = "System.Text.Json.Serialization.JsonSerializerContext";
    public const string ResolverName = "GeneratedUnions";

    public static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static readonly SymbolDisplayFormat TypeOfFormat = SymbolDisplayFormat.FullyQualifiedFormat;

    /// <summary>A core marker: <c>YFex.IUnionCases`n</c> or <c>YFex.IUnionCasesWithDefault`n</c>.</summary>
    public static bool IsCoreMarker(INamedTypeSymbol type, out bool withDefault)
    {
        withDefault = false;
        var definition = type.OriginalDefinition;
        if (definition.TypeKind != TypeKind.Interface || !IsYFexNamespace(definition.ContainingNamespace)) return false;
        if (definition.Name == CasesName && definition.Arity is >= 2 and <= 8) return true;
        if (definition.Name == CasesWithDefaultName && definition.Arity is >= 2 and <= 8)
        {
            withDefault = true;
            return true;
        }
        return false;
    }

    /// <summary>Every core marker the type implements, directly or through a library marker.</summary>
    public static List<INamedTypeSymbol> CoreMarkers(INamedTypeSymbol type)
    {
        var markers = new List<INamedTypeSymbol>();
        foreach (var candidate in type.AllInterfaces)
            if (IsCoreMarker(candidate, out _)) markers.Add(candidate);
        return markers;
    }

    public static bool IsGeneratedUnion(ITypeSymbol? type, out bool withDefault)
    {
        withDefault = false;
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Struct } named) return false;
        var markers = CoreMarkers(named);
        if (markers.Count != 1) return false;
        IsCoreMarker(markers[0], out withDefault);
        return true;
    }

    public static bool HasAttribute(ISymbol symbol, string metadataName)
        => symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == metadataName);

    public static bool Implements(ITypeSymbol type, string metadataName)
        => type.AllInterfaces.Any(i => i.ToDisplayString() == metadataName);

    public static bool DerivesFrom(ITypeSymbol type, string metadataName)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
            if (current.ToDisplayString() == metadataName) return true;
        return false;
    }

    /// <summary>The namespace the assembly's <c>GeneratedUnions</c> resolver lives in: the assembly name as an identifier path.</summary>
    public static string ResolverNamespace(string? assemblyName)
    {
        var parts = (assemblyName ?? "Generated").Split('.')
            .Select(Identifier)
            .Where(p => p.Length > 0)
            .ToArray();
        return parts.Length == 0 ? "Generated" : string.Join(".", parts);
    }

    private static string Identifier(string part)
    {
        var chars = part.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray();
        if (chars.Length > 0 && char.IsDigit(chars[0])) return "_" + new string(chars);
        return new string(chars);
    }

    private static bool IsYFexNamespace(INamespaceSymbol? ns)
        => ns is { Name: "YFex", ContainingNamespace.IsGlobalNamespace: true };
}
