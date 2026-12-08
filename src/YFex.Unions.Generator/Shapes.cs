using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace YFex.Unions.Generator;

/// <param name="TypeOf">The case type, fully qualified, for <c>typeof</c>.</param>
/// <param name="BareKinds">The bare JSON kinds it reads; <see cref="JsonKinds.Unknown"/> = any kind no other case reads.</param>
/// <param name="ReadsObjects">It reads JSON objects: it has keys or shared keys, or a bare object.</param>
internal sealed record CaseShapeModel(
    string TypeOf,
    EquatableArray<string> Keys,
    EquatableArray<string> Words,
    JsonKinds BareKinds,
    bool ReadsObjects);

/// <param name="DefaultTypeOf">The default case, read from JSON <c>null</c>; null for a union without one.</param>
/// <param name="Cases">The other cases in declaration order.</param>
internal sealed record ShapeTableModel(string? DefaultTypeOf, EquatableArray<CaseShapeModel> Cases);

/// <summary>
/// Reads the JSON shapes the case types of a union declare with <c>[UnionCaseJson]</c> and checks that every JSON value
/// picks one case (unions ⚑UN19, YFU0008, YFU0009).
/// </summary>
internal static class Shapes
{
    public const string ClassifierName = "JsonShapeClassifier";

    private static readonly JsonKinds[] Kinds = [JsonKinds.Object, JsonKinds.Array, JsonKinds.String, JsonKinds.Number, JsonKinds.Boolean];

    private sealed class CaseShape(ITypeSymbol type)
    {
        public ITypeSymbol Type { get; } = type;
        public List<string> Keys { get; } = [];
        public List<string> Words { get; } = [];
        public List<string> SharedKeys { get; } = [];
        public JsonKinds Bare { get; set; }
    }

    /// <summary>
    /// The union's shape table, or null when no case declares a shape (the union keeps the other classifiers). Problems
    /// are added to <paramref name="diagnostics"/>; a union with problems gets no table.
    /// </summary>
    public static ShapeTableModel? Read(INamedTypeSymbol union, IReadOnlyList<ITypeSymbol> caseTypes, bool withDefault, Compilation compilation,
        Location location, List<DiagnosticInfo> diagnostics)
    {
        var first = withDefault ? 1 : 0;
        var declared = new List<(ITypeSymbol Type, AttributeData? Attribute)>();
        for (var i = first; i < caseTypes.Count; i++)
            declared.Add((caseTypes[i], ShapeAttribute(caseTypes[i])));
        if (declared.All(d => d.Attribute is null)) return null;

        var name = union.Name;
        var before = diagnostics.Count;
        for (var outer = (INamedTypeSymbol?)union; outer is not null; outer = outer.ContainingType)
            if (outer.TypeParameters.Length > 0)
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, location, name,
                    "is generic, and its cases declare JSON shapes: the generated classifier needs a union that is not generic; declare [JsonUnion(TypeClassifier = typeof(...))]"));
                return null;
            }

        var shapes = new List<CaseShape>();
        foreach (var (type, attribute) in declared)
        {
            if (attribute is null)
            {
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, location, name,
                    "has case '" + type.ToDisplayString() + "', which declares no JSON shape while other cases do; add [UnionCaseJson] to it"));
                continue;
            }
            shapes.Add(ReadShape(type, attribute, compilation, location, name, diagnostics));
        }
        if (diagnostics.Count > before) return null;

        Check(shapes, location, name, diagnostics);
        if (diagnostics.Count > before) return null;

        var cases = shapes.Select(s => new CaseShapeModel(
            s.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(Symbols.TypeOfFormat),
            new EquatableArray<string>(s.Keys.ToArray()),
            new EquatableArray<string>(s.Words.ToArray()),
            s.Bare,
            s.Keys.Count > 0 || s.SharedKeys.Count > 0 || (s.Bare & (JsonKinds.Object | JsonKinds.Unknown)) != 0)).ToArray();
        var defaultType = withDefault
            ? caseTypes[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(Symbols.TypeOfFormat)
            : null;
        return new ShapeTableModel(defaultType, new EquatableArray<CaseShapeModel>(cases));
    }

    private static AttributeData? ShapeAttribute(ITypeSymbol type)
        => type.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == Symbols.UnionCaseJsonAttribute);

    private static CaseShape ReadShape(ITypeSymbol type, AttributeData attribute, Compilation compilation, Location location, string union,
        List<DiagnosticInfo> diagnostics)
    {
        var shape = new CaseShape(type);
        var syntax = attribute.ApplicationSyntaxReference?.GetSyntax() as AttributeSyntax;
        var bare = 0;
        if (syntax is not null)
        {
            // In this compilation, names may come from a [UnionJsonNames] class whose Keys constants this generator
            // writes, so the compiler has no value for them yet: read the argument syntax and look the names up.
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);
            foreach (var argument in syntax.ArgumentList?.Arguments ?? default)
            {
                var property = argument.NameEquals?.Name.Identifier.ValueText;
                switch (property)
                {
                    case "Keys":
                        ReadNames(argument.Expression, model, shape.Keys, type, union, location, diagnostics);
                        break;
                    case "Words":
                        ReadNames(argument.Expression, model, shape.Words, type, union, location, diagnostics);
                        break;
                    case "SharedKeys":
                        ReadNames(argument.Expression, model, shape.SharedKeys, type, union, location, diagnostics);
                        break;
                    case "Bare":
                        if (model.GetConstantValue(argument.Expression).Value is { } value) bare = System.Convert.ToInt32(value);
                        break;
                }
            }
        }
        else
        {
            foreach (var argument in attribute.NamedArguments)
            {
                var target = argument.Key switch
                {
                    "Keys" => shape.Keys,
                    "Words" => shape.Words,
                    "SharedKeys" => shape.SharedKeys,
                    _ => null,
                };
                if (target is not null && argument.Value.Kind == TypedConstantKind.Array)
                    target.AddRange(argument.Value.Values.Select(v => v.Value as string).Where(v => v is not null)!);
                else if (argument.Key == "Bare" && argument.Value.Value is { } value)
                    bare = System.Convert.ToInt32(value);
            }
        }

        shape.Bare = bare switch
        {
            0 => JsonKinds.None,
            1 => JsonKinds.String,
            2 => JsonKinds.Number,
            3 => JsonKinds.Boolean,
            4 => JsonKinds.Array,
            5 => JsonKinds.Object,
            _ => TypeArgumentKinds(type, location, union, diagnostics),
        };
        return shape;
    }

    private static JsonKinds TypeArgumentKinds(ITypeSymbol type, Location location, string union, List<DiagnosticInfo> diagnostics)
    {
        if (type is INamedTypeSymbol { TypeArguments.Length: 1 } named)
        {
            var kinds = JsonKindsOf.Of(named.TypeArguments[0]);
            return (kinds & JsonKinds.Unknown) != 0 ? JsonKinds.Unknown : kinds;
        }
        diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, location, union,
            "has case '" + type.ToDisplayString() + "', whose JSON shape says Bare = TypeArgument but which has not exactly one type argument"));
        return JsonKinds.None;
    }

    private static void ReadNames(ExpressionSyntax expression, SemanticModel model, List<string> names, ITypeSymbol type, string union,
        Location location, List<DiagnosticInfo> diagnostics)
    {
        IEnumerable<ExpressionSyntax> elements = expression switch
        {
            CollectionExpressionSyntax collection => collection.Elements.OfType<ExpressionElementSyntax>().Select(e => e.Expression),
            ArrayCreationExpressionSyntax { Initializer: { } init } => init.Expressions,
            ImplicitArrayCreationExpressionSyntax array => array.Initializer.Expressions,
            _ => [expression],
        };
        foreach (var element in elements)
        {
            if (model.GetConstantValue(element).Value is string constant) names.Add(constant);
            else if (GeneratedName(element, model) is { } generated) names.Add(generated);
            else
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.InvalidJsonShape, location, union,
                    "has case '" + type.ToDisplayString() + "', whose JSON shape names '" + element + "', which is neither a constant string nor a [UnionJsonNames] key"));
        }
    }

    /// <summary><c>Names.Keys.Between</c>: the <c>[UnionJsonName]</c> of property <c>Between</c> on <c>Names</c>.</summary>
    private static string? GeneratedName(ExpressionSyntax element, SemanticModel model)
    {
        if (element is not MemberAccessExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Keys" } keys } access)
            return null;
        if (model.GetSymbolInfo(keys.Expression).Symbol is not INamedTypeSymbol names) return null;
        if (!Symbols.HasAttribute(names, Symbols.UnionJsonNamesAttribute)) return null;
        var property = names.GetMembers(access.Name.Identifier.ValueText).OfType<IPropertySymbol>().FirstOrDefault();
        var attribute = property?.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == Symbols.UnionJsonNameAttribute);
        return attribute is { ConstructorArguments.Length: 1 } ? attribute.ConstructorArguments[0].Value as string : null;
    }

    /// <summary>Every key, word and bare kind picks one case; a shared key of one case is no other case's own key.</summary>
    private static void Check(List<CaseShape> shapes, Location location, string union, List<DiagnosticInfo> diagnostics)
    {
        var keys = new Dictionary<string, CaseShape>(System.StringComparer.Ordinal);
        var words = new Dictionary<string, CaseShape>(System.StringComparer.Ordinal);
        var bare = new Dictionary<JsonKinds, CaseShape>();
        foreach (var shape in shapes)
        {
            foreach (var key in shape.Keys.Distinct())
                if (keys.TryGetValue(key, out var other)) Clash(other, shape, "key \"" + key + "\"");
                else keys[key] = shape;
            foreach (var word in shape.Words.Distinct())
                if (words.TryGetValue(word, out var other)) Clash(other, shape, "the string \"" + word + "\"");
                else words[word] = shape;
            if (shape.Bare == JsonKinds.Unknown)
            {
                if (bare.TryGetValue(JsonKinds.Unknown, out var other)) Clash(other, shape, "a bare value of a type with a converter of its own");
                else bare[JsonKinds.Unknown] = shape;
                continue;
            }
            foreach (var kind in Kinds)
            {
                if ((shape.Bare & kind) == 0) continue;
                if (bare.TryGetValue(kind, out var other)) Clash(other, shape, "a bare JSON " + JsonKindsOf.Name(kind));
                else bare[kind] = shape;
            }
        }
        foreach (var shape in shapes)
            foreach (var shared in shape.SharedKeys)
                if (keys.TryGetValue(shared, out var owner) && owner != shape) Clash(owner, shape, "key \"" + shared + "\", which one owns and the other shares");

        void Clash(CaseShape a, CaseShape b, string what)
            => diagnostics.Add(DiagnosticInfo.Create(Diagnostics.JsonShapeClash, location, union,
                a.Type.ToDisplayString(), b.Type.ToDisplayString(), what));
    }

    /// <summary>A C# UTF-8 literal of <paramref name="text"/>: <c>"&gt;="u8</c>.</summary>
    public static string Utf8Literal(string text) => SymbolDisplay.FormatLiteral(text, quote: true) + "u8";
}
