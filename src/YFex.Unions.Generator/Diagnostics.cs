using Microsoft.CodeAnalysis;

namespace YFex.Unions.Generator;

/// <summary>The YFU checks of unions 01 §4, ⚑UN9 and ⚑UN14.</summary>
internal static class Diagnostics
{
    private const string Category = "YFex.Unions";

    public static readonly DiagnosticDescriptor MissingNoCaseArm = new(
        "YFU0001",
        "A switch over a union must handle \"no case\"",
        "This switch over '{0}' has no arm for the union's default value, which holds no case; add a 'null =>' arm (it throws SwitchExpressionException otherwise)",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "default(U) of a union declared with IUnionCases<...> holds no case, and C# does not ask for the arm when the cases are not nullable. On hand-written [Union] structs this is a warning.");

    public static readonly DiagnosticDescriptor NotReadonlyPartialStruct = new(
        "YFU0002",
        "A generated union must be a readonly partial struct without fields",
        "'{0}' {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "The union generator owns the storage: declare 'readonly partial struct X : IUnionCases<A, B>;' with no instance fields or auto-properties of your own. Containing types must be partial too.");

    public static readonly DiagnosticDescriptor MixedUnionForms = new(
        "YFU0003",
        "Do not mix a generated union with other union forms",
        "'{0}' {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "A union marker belongs on a 'readonly partial struct', never on a C# 'union' declaration; and the generator writes [Union] and IUnion itself.");

    public static readonly DiagnosticDescriptor InvalidCaseList = new(
        "YFU0004",
        "Invalid union case list",
        "'{0}' {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "Each case of a union is listed once, the union is not its own case, and a type carries one union marker.");

    public static readonly DiagnosticDescriptor AmbiguousJsonKind = new(
        "YFU0005",
        "Two union cases read the same JSON value kind",
        "Cases '{1}' and '{2}' of '{0}' are both JSON {3}s: reading '{0}' fails as ambiguous; declare [JsonUnion(TypeClassifier = typeof(...))] on '{0}'",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true,
        description: "System.Text.Json picks a union case by the JSON value kind (object, array, string, number, boolean). Two cases of the same kind need a classifier.");

    public static readonly DiagnosticDescriptor InvalidJsonClassifier = new(
        "YFU0007",
        "Invalid union JSON classifier",
        "'{0}' {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "The classifier named by [UnionJsonClassifier] on a library marker, or by [JsonUnion(TypeClassifier = ...)] on a generated union, must be a non-abstract JsonTypeClassifierFactory with a public parameterless constructor, reachable from the assembly that declares the union. [UnionJsonClassifier] goes on an interface that extends IUnionCases or IUnionCasesWithDefault.");

    public static readonly DiagnosticDescriptor JsonShapeClash = new(
        "YFU0008",
        "Union cases cannot be told apart by their JSON shapes",
        "Cases '{1}' and '{2}' of '{0}' both read {3}: a JSON value of that form would pick either; give one of them another name or no bare value",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "The classifier written from the cases' [UnionCaseJson] shapes picks a case by an object key, a fixed string or the kind of a bare value; each of them belongs to one case (unions ⚑UN19).");

    public static readonly DiagnosticDescriptor InvalidJsonShape = new(
        "YFU0009",
        "Invalid JSON shape or JSON names declaration",
        "'{0}' {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "Every case of a union that uses JSON shapes declares [UnionCaseJson] with names that are constants or [UnionJsonNames] keys; a [UnionJsonNames] class is 'static partial' and declares 'static partial JsonEncodedText' properties with distinct, non-empty names (unions ⚑UN19).");

    public static readonly DiagnosticDescriptor GeneratedUnionsNotCombined = new(
        "YFU0006",
        "Combine GeneratedUnions before a JsonSerializerContext that reaches a generated union",
        "'{0}' reaches generated union '{1}', which the JSON source generator cannot see and writes as {{}}; combine '{2}.Default' first: JsonTypeInfoResolver.Combine({2}.Default, {0}.Default)",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true,
        description: "Source generators do not see each other's output, so a JsonSerializerContext treats a generated union as an empty object. The union generator emits one GeneratedUnions resolver per assembly for it.",
        customTags: WellKnownDiagnosticTags.CompilationEnd);
}
