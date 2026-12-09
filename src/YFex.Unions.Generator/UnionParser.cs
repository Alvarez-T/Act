using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace YFex.Unions.Generator;

/// <summary>Reads a union declaration (unions 01 §2) into a <see cref="UnionModel"/>, with the YFU0002–YFU0005 checks and YFU0007 on the union.</summary>
internal static class UnionParser
{
    /// <summary>Syntax-only filter: a type with a base list. Interfaces are library markers, not unions.</summary>
    public static bool IsCandidate(SyntaxNode node, CancellationToken _)
        => node is TypeDeclarationSyntax { BaseList: not null } and not InterfaceDeclarationSyntax;

    public static ParseResult? Transform(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var node = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(node, cancellationToken) is not INamedTypeSymbol type) return null;
        if (!ContributesMarker(node, context.SemanticModel, cancellationToken)) return null;
        // A partial type whose parts all list the marker is reported and emitted once, from its first such part.
        if (!IsFirstContributingPart(type, node, context.SemanticModel.Compilation, cancellationToken)) return null;

        var diagnostics = new List<DiagnosticInfo>();
        var location = node.Identifier.GetLocation();
        var name = type.Name;
        var markers = Symbols.CoreMarkers(type);

        if (node is not StructDeclarationSyntax and not ClassDeclarationSyntax and not RecordDeclarationSyntax)
        {
            // Roslyn 4.11 has no syntax node for a C# 'union' declaration: any other type declaration is one.
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.MixedUnionForms, location, name,
                "is a C# 'union' declaration; a union marker belongs on a 'readonly partial struct', and a 'union' declaration lists its cases itself"));
            return new ParseResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));
        }
        if (type.TypeKind != TypeKind.Struct || type.IsRecord)
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name,
                "is a " + Describe(type) + "; declare it as 'readonly partial struct'"));
        else
        {
            if (!type.IsReadOnly)
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name, "must be declared 'readonly'"));
            if (!AllPartsPartial(type, cancellationToken))
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name, "must be declared 'partial' on every part"));
            for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
                if (!AllPartsPartial(outer, cancellationToken))
                    diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name,
                        "is nested in '" + outer.Name + "', which must be declared 'partial'"));
            foreach (var field in type.GetMembers().OfType<IFieldSymbol>())
            {
                if (field.IsStatic || field.IsConst) continue;
                var member = field.AssociatedSymbol is IPropertySymbol property ? "auto-property '" + property.Name + "'" : "instance field '" + field.Name + "'";
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, field.Locations.FirstOrDefault() ?? location, name,
                    "declares " + member + "; the union generator owns the storage"));
            }
        }

        if (Symbols.HasAttribute(type, Symbols.UnionAttribute))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.MixedUnionForms, location, name, "carries [Union]; the union generator adds it"));
        if (type.Interfaces.Any(i => i.ToDisplayString() == Symbols.IUnion))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.MixedUnionForms, location, name, "lists IUnion; the union generator adds it"));

        if (markers.Count > 1)
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidCaseList, location, name,
                "implements more than one union marker ('" + markers[0].ToDisplayString() + "' and '" + markers[1].ToDisplayString() + "')"));

        var marker = markers[0];
        Symbols.IsCoreMarker(marker, out var withDefault);
        var caseTypes = marker.TypeArguments;
        for (var i = 0; i < caseTypes.Length; i++)
        {
            if (SymbolEqualityComparer.Default.Equals(caseTypes[i], type))
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidCaseList, location, name, "lists itself as a case"));
            for (var j = 0; j < i; j++)
                if (SymbolEqualityComparer.Default.Equals(caseTypes[i], caseTypes[j]))
                {
                    diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidCaseList, location, name,
                        "lists case '" + caseTypes[i].ToDisplayString() + "' twice"));
                    break;
                }
        }

        var json = Classify(type, caseTypes, withDefault, markers.Count == 1, context.SemanticModel.Compilation, location, diagnostics);

        // A JSON problem (YFU0005, YFU0007–YFU0009) still emits the union, so the rest of the code keeps compiling.
        var hasErrors = diagnostics.Any(d => d.Id != Diagnostics.AmbiguousJsonKind.Id && d.Id != Diagnostics.InvalidJsonClassifier.Id
            && d.Id != Diagnostics.JsonShapeClash.Id && d.Id != Diagnostics.InvalidJsonShape.Id);
        UnionModel? union = hasErrors ? null : Build(type, caseTypes, withDefault, json);
        return new ParseResult(union, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));
    }

    /// <summary>
    /// The classifier to emit in <c>[JsonUnion]</c>, the one <c>GeneratedUnions</c> uses (unions 01 §5–§6), and the shape
    /// table when the classifier is written from the cases' JSON shapes (⚑UN19).
    /// </summary>
    private readonly record struct JsonChoice(string? Attribute, string? Resolver, ShapeTableModel? Shapes = null);

    /// <summary>
    /// Picks the union's JSON classifier (⚑UN14, ⚑UN19): a <c>[JsonUnion]</c> written on the declaration wins; else the
    /// nearest library marker's <c>[UnionJsonClassifier]</c>; else one written from the cases' <c>[UnionCaseJson]</c> shapes;
    /// else <c>DefaultCaseClassifier&lt;D&gt;</c> for a union with a default case, whether its marker is a core or a library
    /// one; else the built-in classifier, checked by YFU0005.
    /// </summary>
    private static JsonChoice Classify(INamedTypeSymbol type, IReadOnlyList<ITypeSymbol> caseTypes, bool withDefault, bool oneMarker,
        Compilation compilation, Location location, List<DiagnosticInfo> diagnostics)
    {
        var name = type.Name;
        var userJsonUnion = type.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == Symbols.JsonUnionAttribute);
        if (userJsonUnion is not null)
        {
            if (userJsonUnion.NamedArguments.FirstOrDefault(a => a.Key == "TypeClassifier").Value.Value is not ITypeSymbol user
                || user.TypeKind == TypeKind.Error)
                return default;
            var problem = Classifiers.Problem(user, compilation);
            if (problem is null) return new JsonChoice(null, user.ToDisplayString(Symbols.TypeOfFormat));
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonClassifier, location, name,
                "names JSON classifier '" + user.ToDisplayString() + "' in [JsonUnion], which " + problem));
            return default;
        }
        if (!oneMarker) return default;

        if (Classifiers.FromMarkers(type) is { } found)
        {
            if (found.Conflict is { } other)
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonClassifier, location, name,
                    "gets two JSON classifiers from its markers ('" + Display(found.Classifier) + "' from '" + found.Marker.ToDisplayString()
                    + "' and '" + Display(other.Classifier) + "' from '" + other.Marker.ToDisplayString()
                    + "'); choose one with [JsonUnion(TypeClassifier = typeof(...))] on '" + name + "'"));
                return default;
            }
            if (found.Classifier is { TypeKind: TypeKind.Error }) return default;
            var problem = found.Classifier is null ? "is null" : Classifiers.Problem(found.Classifier, compilation);
            if (problem is null)
            {
                var classifier = found.Classifier!.ToDisplayString(Symbols.TypeOfFormat);
                return new JsonChoice(classifier, classifier);
            }
            // A marker declared in this compilation is reported on its attribute by UnionJsonClassifierAnalyzer.
            if (!found.Marker.Locations.Any(l => l.IsInSource))
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonClassifier, location, name,
                    "gets JSON classifier '" + Display(found.Classifier) + "' from [UnionJsonClassifier] on '" + found.Marker.ToDisplayString()
                    + "', which " + problem));
            return default;
        }

        var before = diagnostics.Count;
        if (Shapes.Read(type, caseTypes, withDefault, compilation, location, diagnostics) is { } shapes)
        {
            var classifier = type.ToDisplayString(Symbols.TypeOfFormat) + "." + Shapes.ClassifierName;
            return new JsonChoice(classifier, classifier, shapes);
        }
        if (diagnostics.Count > before) return default;

        CheckJsonKinds(type, caseTypes, location, diagnostics);
        if (!withDefault) return default;
        var classifierOfDefault = "global::YFex.DefaultCaseClassifier<"
            + caseTypes[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(Symbols.TypeOfFormat) + ">";
        return new JsonChoice(classifierOfDefault, classifierOfDefault);
    }

    private static string Display(ITypeSymbol? type) => type?.ToDisplayString() ?? "null";

    private static UnionModel Build(INamedTypeSymbol type, IReadOnlyList<ITypeSymbol> caseTypes, bool withDefault, JsonChoice json)
    {
        var cases = new CaseModel[caseTypes.Count];
        for (var i = 0; i < caseTypes.Count; i++)
        {
            var caseType = caseTypes[i];
            var tag = withDefault ? i : i + 1;
            var isTypeParameter = caseType is ITypeParameterSymbol;
            var storage = isTypeParameter || caseType.IsValueType
                ? (IsEmptyStruct(caseType) ? CaseStorage.Empty : CaseStorage.Field)
                : CaseStorage.Shared;
            var allowsNull = isTypeParameter
                ? !caseType.IsValueType
                : caseType.IsReferenceType && caseType.NullableAnnotation == NullableAnnotation.Annotated;
            cases[i] = new CaseModel(
                caseType.ToDisplayString(Symbols.TypeFormat),
                caseType.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(Symbols.TypeOfFormat),
                tag, storage, allowsNull, isTypeParameter);
        }

        var containers = new List<ContainerModel>();
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
            containers.Insert(0, new ContainerModel(Keyword(outer), outer.Name + TypeParameterList(outer)));

        var ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
        var fullName = type.ToDisplayString(Symbols.TypeOfFormat);
        var hint = (ns.Length == 0 ? "" : ns + ".")
                   + string.Concat(containers.Select(c => Sanitize(c.Name) + "."))
                   + Sanitize(type.Name + TypeParameterList(type));

        return new UnionModel(
            ns,
            new EquatableArray<ContainerModel>(containers.ToArray()),
            type.Name,
            TypeParameterList(type),
            fullName,
            withDefault,
            new EquatableArray<CaseModel>(cases),
            json.Attribute,
            json.Resolver,
            InResolver(type),
            HasUserToString(type),
            HasUserEquality(type),
            json.Shapes,
            Classifiers.IsVisibleEverywhere(type),
            hint + ".Union.g.cs");
    }

    private static void CheckJsonKinds(INamedTypeSymbol type, IReadOnlyList<ITypeSymbol> caseTypes, Location location, List<DiagnosticInfo> diagnostics)
    {
        var seen = new Dictionary<JsonKinds, ITypeSymbol>();
        for (var i = 0; i < caseTypes.Count; i++)
        {
            var kinds = JsonKindsOf.Of(caseTypes[i]);
            // A default case with a converter of its own (NoFilter writes null) reads only null: no collision.
            if ((kinds & JsonKinds.Unknown) != 0) continue;
            foreach (var kind in new[] { JsonKinds.Object, JsonKinds.Array, JsonKinds.String, JsonKinds.Number, JsonKinds.Boolean })
            {
                if ((kinds & kind) == 0) continue;
                if (seen.TryGetValue(kind, out var first))
                {
                    diagnostics.Add(DiagnosticInfo.Create(Diagnostics.AmbiguousJsonKind, location, type.Name,
                        first.ToDisplayString(), caseTypes[i].ToDisplayString(), JsonKindsOf.Name(kind)));
                    return;
                }
                seen[kind] = caseTypes[i];
            }
        }
    }

    private static bool ContributesMarker(TypeDeclarationSyntax node, SemanticModel model, CancellationToken cancellationToken)
    {
        foreach (var baseType in node.BaseList!.Types)
        {
            if (model.GetTypeInfo(baseType.Type, cancellationToken).Type is not INamedTypeSymbol listed) continue;
            if (Symbols.IsCoreMarker(listed, out _)) return true;
            if (listed.TypeKind == TypeKind.Interface && listed.AllInterfaces.Any(i => Symbols.IsCoreMarker(i, out _))) return true;
        }
        return false;
    }

    private static bool IsFirstContributingPart(INamedTypeSymbol type, TypeDeclarationSyntax node, Compilation compilation, CancellationToken cancellationToken)
    {
        if (type.DeclaringSyntaxReferences.Length < 2) return true;
        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax { BaseList: not null } part) continue;
            if (part == node) return true;
            var model = compilation.GetSemanticModel(part.SyntaxTree);
            if (ContributesMarker(part, model, cancellationToken)) return false;
        }
        return true;
    }

    private static bool AllPartsPartial(INamedTypeSymbol type, CancellationToken cancellationToken)
    {
        foreach (var reference in type.DeclaringSyntaxReferences)
            if (reference.GetSyntax(cancellationToken) is MemberDeclarationSyntax member
                && !member.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
                return false;
        return true;
    }

    /// <summary>
    /// A struct with no instance fields has one value, so the union stores nothing for it. Only source types are trusted:
    /// a referenced assembly's private fields may not be imported.
    /// </summary>
    private static bool IsEmptyStruct(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Struct, SpecialType: SpecialType.None } named) return false;
        if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T) return false;
        if (!named.Locations.Any(l => l.IsInSource)) return false;
        return named.GetMembers().OfType<IFieldSymbol>().All(f => f.IsStatic || f.IsConst);
    }

    private static bool InResolver(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.TypeParameters.Length > 0) return false;
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal)) return false;
        }
        return true;
    }

    private static bool HasUserToString(INamedTypeSymbol type)
        => type.GetMembers("ToString").OfType<IMethodSymbol>().Any(m => m.Parameters.Length == 0 && !m.IsImplicitlyDeclared);

    private static bool HasUserEquality(INamedTypeSymbol type)
        => type.GetMembers("GetHashCode").OfType<IMethodSymbol>().Any(m => m.Parameters.Length == 0 && !m.IsImplicitlyDeclared)
           || type.GetMembers("Equals").OfType<IMethodSymbol>().Any(m => m.Parameters.Length == 1 && !m.IsImplicitlyDeclared
               && SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type, type));

    private static string Describe(INamedTypeSymbol type) => type switch
    {
        { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
        { IsRecord: true } => "record",
        { TypeKind: TypeKind.Class } => "class",
        _ => type.TypeKind.ToString().ToLowerInvariant(),
    };

    private static string Keyword(INamedTypeSymbol type) => type switch
    {
        { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
        { IsRecord: true } => "record",
        { TypeKind: TypeKind.Struct } => "struct",
        { TypeKind: TypeKind.Interface } => "interface",
        _ => "class",
    };

    private static string TypeParameterList(INamedTypeSymbol type)
        => type.TypeParameters.Length == 0 ? "" : "<" + string.Join(", ", type.TypeParameters.Select(p => p.Name)) + ">";

    private static string Sanitize(string name)
        => name.Replace('<', '{').Replace('>', '}').Replace(", ", ",");
}
