using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace YFex.Unions.Generator;

/// <summary>How a case is stored (unions ⚑UN3).</summary>
internal enum CaseStorage
{
    /// <summary>A value-type case with a field of its own.</summary>
    Field,

    /// <summary>A reference-type case in the one <c>object</c> field all reference cases share.</summary>
    Shared,

    /// <summary>A struct with no instance fields: it has one value, so nothing is stored.</summary>
    Empty,
}

/// <param name="Type">Fully qualified, with nullable annotations: parameter and out types.</param>
/// <param name="TypeOf">Fully qualified, without nullable annotations: <c>typeof</c> and casts.</param>
/// <param name="Tag">0 for the default case of <c>IUnionCasesWithDefault</c>, otherwise 1..n.</param>
/// <param name="AllowsNull">A reference case annotated nullable, or a type parameter that may be null.</param>
/// <param name="IsTypeParameter">A type parameter of the union: stored in a field of its own.</param>
internal sealed record CaseModel(
    string Type,
    string TypeOf,
    int Tag,
    CaseStorage Storage,
    bool AllowsNull,
    bool IsTypeParameter)
{
    public string FieldName => Storage == CaseStorage.Shared ? "_reference" : "_case" + Tag;
}

/// <param name="Keyword">class, struct, record, record struct or interface.</param>
/// <param name="Name">The name with its type parameter list.</param>
internal sealed record ContainerModel(string Keyword, string Name);

/// <param name="Namespace">Empty for the global namespace.</param>
/// <param name="Name">The simple name.</param>
/// <param name="TypeParameters">"&lt;T&gt;" or empty.</param>
/// <param name="FullName">Fully qualified, as code writes it: global::N.Outer.Name&lt;T&gt;.</param>
/// <param name="JsonClassifier">The classifier type to emit in [JsonUnion], or null when none is added.</param>
/// <param name="ResolverClassifier">The classifier the GeneratedUnions resolver uses, or null for the built-in one.</param>
/// <param name="InResolver">Listed in the assembly's GeneratedUnions resolver: not generic, reachable from a namespace.</param>
/// <param name="Shapes">The cases' JSON shapes when the union's classifier is written from them (⚑UN19), else null.</param>
/// <param name="IsPublic">Public on every level, so other assemblies (their source-generated JSON contexts) reach its members.</param>
internal sealed record UnionModel(
    string Namespace,
    EquatableArray<ContainerModel> Containers,
    string Name,
    string TypeParameters,
    string FullName,
    bool HasDefault,
    EquatableArray<CaseModel> Cases,
    string? JsonClassifier,
    string? ResolverClassifier,
    bool InResolver,
    bool UserToString,
    bool UserEquality,
    ShapeTableModel? Shapes,
    bool IsPublic,
    string HintName)
{
    public string SelfType => Name + TypeParameters;

    public bool HasSharedField
    {
        get
        {
            foreach (var c in Cases)
                if (c.Storage == CaseStorage.Shared) return true;
            return false;
        }
    }
}

/// <summary>A diagnostic in an equatable form, so the pipeline caches it (no <see cref="Location"/> or symbols).</summary>
internal sealed record DiagnosticInfo(string Id, string FilePath, TextSpan Span, LinePositionSpan LineSpan, EquatableArray<string> Arguments)
{
    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, Location? location, params string[] arguments)
    {
        var span = location?.SourceTree is null ? default : location.SourceSpan;
        var lines = location?.GetLineSpan().Span ?? default;
        return new DiagnosticInfo(descriptor.Id, location?.SourceTree?.FilePath ?? "", span, lines, new EquatableArray<string>(arguments));
    }

    public Diagnostic ToDiagnostic(Compilation compilation)
    {
        var descriptor = Id switch
        {
            "YFU0002" => Diagnostics.NotReadonlyPartialStruct,
            "YFU0003" => Diagnostics.MixedUnionForms,
            "YFU0004" => Diagnostics.InvalidCaseList,
            "YFU0007" => Diagnostics.InvalidJsonClassifier,
            "YFU0008" => Diagnostics.JsonShapeClash,
            "YFU0009" => Diagnostics.InvalidJsonShape,
            _ => Diagnostics.AmbiguousJsonKind,
        };
        var tree = FilePath.Length == 0 ? null : compilation.SyntaxTrees.FirstOrDefault(t => t.FilePath == FilePath);
        var location = tree is not null ? Location.Create(tree, Span)
            : FilePath.Length == 0 ? Location.None
            : Location.Create(FilePath, Span, LineSpan);
        var arguments = new object[Arguments.Length];
        for (var i = 0; i < arguments.Length; i++) arguments[i] = Arguments[i];
        return Diagnostic.Create(descriptor, location, arguments);
    }
}

/// <summary>What the parser found for one declaration: a union to emit, diagnostics, or both.</summary>
internal sealed record ParseResult(UnionModel? Union, EquatableArray<DiagnosticInfo> Diagnostics);
