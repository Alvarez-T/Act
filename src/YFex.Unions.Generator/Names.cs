using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace YFex.Unions.Generator;

/// <param name="Accessibility">The property's own modifiers, repeated on the implementing part: "public", "internal"…</param>
internal sealed record JsonNameModel(string Property, string Accessibility, string Name);

/// <param name="Keyword">The class declaration's modifiers before <c>class</c>, without <c>partial</c>: "public static".</param>
internal sealed record JsonNamesModel(
    string Namespace,
    EquatableArray<ContainerModel> Containers,
    string Keyword,
    string Name,
    EquatableArray<JsonNameModel> Names,
    string HintName);

internal sealed record NamesResult(JsonNamesModel? Names, EquatableArray<DiagnosticInfo> Diagnostics);

/// <summary>
/// Reads and writes <c>[UnionJsonNames]</c> classes (unions ⚑UN19): each <c>[UnionJsonName("x")]</c> property becomes a
/// <c>JsonEncodedText</c> written as spelled, and the class gets a nested <c>Keys</c> class of constants.
/// </summary>
internal static class Names
{
    private const string EncodedText = "global::System.Text.Json.JsonEncodedText";

    public static NamesResult? Transform(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.TargetSymbol is not INamedTypeSymbol type || context.TargetNode is not ClassDeclarationSyntax node) return null;
        var diagnostics = new List<DiagnosticInfo>();
        var location = node.Identifier.GetLocation();

        if (!type.IsStatic || !node.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, location, type.Name, "carries [UnionJsonNames] and must be a 'static partial' class"));
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
            if (!outer.DeclaringSyntaxReferences.All(r => r.GetSyntax(cancellationToken) is MemberDeclarationSyntax m && m.Modifiers.Any(x => x.IsKind(SyntaxKind.PartialKeyword))))
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, location, type.Name, "is nested in '" + outer.Name + "', which must be declared 'partial'"));
        if (type.GetMembers("Keys").Any(m => !m.IsImplicitlyDeclared))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, location, type.Name, "declares a member 'Keys'; the generator writes the Keys class"));

        var names = new List<JsonNameModel>();
        var seen = new Dictionary<string, string>(System.StringComparer.Ordinal);
        foreach (var property in type.GetMembers().OfType<IPropertySymbol>())
        {
            var attribute = property.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == Symbols.UnionJsonNameAttribute);
            if (attribute is null) continue;
            var at = property.Locations.FirstOrDefault() ?? location;
            var name = attribute.ConstructorArguments.Length == 1 ? attribute.ConstructorArguments[0].Value as string : null;
            if (string.IsNullOrEmpty(name))
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, at, type.Name, "declares JSON name property '" + property.Name + "' with an empty name"));
                continue;
            }
            if (!property.IsStatic || !IsPartialDeclaration(property, cancellationToken) || property.SetMethod is not null
                || property.Type.ToDisplayString() != "System.Text.Json.JsonEncodedText")
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, at, type.Name,
                    "declares JSON name property '" + property.Name + "', which must be 'static partial JsonEncodedText " + property.Name + " { get; }'"));
                continue;
            }
            if (seen.TryGetValue(name!, out var other))
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, at, type.Name,
                    "declares JSON name \"" + name + "\" twice ('" + other + "' and '" + property.Name + "')"));
                continue;
            }
            seen[name!] = property.Name;
            names.Add(new JsonNameModel(property.Name, Modifier(property.DeclaredAccessibility), name!));
        }

        if (diagnostics.Count > 0) return new NamesResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));

        var containers = new List<ContainerModel>();
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
            containers.Insert(0, new ContainerModel(Keyword(outer), outer.Name + TypeParameterList(outer)));
        var ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
        var keyword = Modifier(type.DeclaredAccessibility) + " static";
        var hint = (ns.Length == 0 ? "" : ns + ".") + string.Concat(containers.Select(c => c.Name + ".")) + type.Name + ".JsonNames.g.cs";
        var model = new JsonNamesModel(ns, new EquatableArray<ContainerModel>(containers.ToArray()), keyword, type.Name,
            new EquatableArray<JsonNameModel>(names.ToArray()), hint.Replace('<', '{').Replace('>', '}'));
        return new NamesResult(model, default);
    }

    public static string Emit(JsonNamesModel names)
    {
        var w = new CodeWriter();
        w.Line("// <auto-generated/>");
        w.Line("#nullable enable");
        w.Line();
        if (names.Namespace.Length > 0)
        {
            w.Line("namespace " + names.Namespace);
            w.Open();
        }
        foreach (var container in names.Containers)
        {
            w.Line("partial " + container.Keyword + " " + container.Name);
            w.Open();
        }
        w.Line("[global::System.CodeDom.Compiler.GeneratedCode(\"YFex.Unions.Generator\", \"1.0\")]");
        w.Line(names.Keyword + " partial class " + names.Name);
        w.Open();
        foreach (var name in names.Names)
        {
            var literal = SymbolDisplay.FormatLiteral(name.Name, quote: true);
            w.Line("private static readonly " + EncodedText + " __" + name.Property + " = " + EncodedText + ".Encode(" + literal
                + ", global::System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping);");
            w.Line();
            w.Line(name.Accessibility + " static partial " + EncodedText + " " + name.Property + " { get => __" + name.Property + "; }");
            w.Line();
        }
        w.Line("/// <summary>The JSON names as constants, for attribute arguments and <c>switch</c> labels.</summary>");
        w.Line("public static class Keys");
        w.Open();
        foreach (var name in names.Names)
        {
            w.Line("/// <summary><c>" + Xml(name.Name) + "</c></summary>");
            w.Line("public const string " + name.Property + " = " + SymbolDisplay.FormatLiteral(name.Name, quote: true) + ";");
        }
        w.Close();
        w.Close();
        foreach (var _ in names.Containers) w.Close();
        if (names.Namespace.Length > 0) w.Close();
        return w.ToString();
    }

    // Roslyn 4.11 has no IPropertySymbol.IsPartialDefinition: a 'partial' property whose accessors have no bodies.
    private static bool IsPartialDeclaration(IPropertySymbol property, CancellationToken cancellationToken)
        => property.DeclaringSyntaxReferences.Length == 1
           && property.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken) is PropertyDeclarationSyntax syntax
           && syntax.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword))
           && syntax.ExpressionBody is null
           && syntax.AccessorList is { } accessors
           && accessors.Accessors.All(a => a.Body is null && a.ExpressionBody is null);

    private static string Xml(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string Modifier(Accessibility accessibility) => accessibility switch
    {
        Accessibility.Public => "public",
        Accessibility.Internal => "internal",
        Accessibility.Private => "private",
        Accessibility.Protected => "protected",
        Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected",
        _ => "internal",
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
}
