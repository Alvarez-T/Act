using Microsoft.CodeAnalysis;

namespace YFex.Values.Generator;

/// <summary>The YFPV checks of primitive values 01 §6.</summary>
internal static class Diagnostics
{
    private const string Category = "YFex.Values";

    public static readonly DiagnosticDescriptor NotReadonlyPartialStruct = new(
        "YFPV0001",
        "A generated primitive value must be a readonly partial struct without fields",
        "'{0}' {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "The generator owns the storage: declare 'readonly partial struct X : IPrimitiveValue<X, T>;' with no instance fields, auto-properties or primary constructor. Containing types must be partial too. A type that declares its own Value property is hand-written and left alone.");

    public static readonly DiagnosticDescriptor UnsupportedBackingType = new(
        "YFPV0002",
        "The backing type of a primitive value is not supported",
        "'{0}' is backed by '{1}'; a generated primitive value holds a Guid, an integer, decimal, string, DateOnly or bool",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "The generator writes format, parse, JSON and log members for a fixed set of backing types (primitive values ⚑VO3).");

    public static readonly DiagnosticDescriptor UnsupportedOptIn = new(
        "YFPV0003",
        "The backing type cannot support a listed interface",
        "'{0}' lists '{1}', which its backing type '{2}' cannot support: {3}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "Comparison and arithmetic opt-ins are written through the backing type's own interfaces (primitive values ⚑VO7); canonical bytes of a string need a 'const int MaxLength' to bound MaxCanonicalLength (⚑VO11).");

    public static readonly DiagnosticDescriptor MissingJsonConverter = new(
        "YFPV0004",
        "A public primitive value has no JSON converter",
        "'{0}' has no [JsonConverter] and would serialize as {{}}; add [JsonConverter(typeof(global::YFex.PrimitiveValueJsonConverter<{0}, {1}>))]",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true,
        description: "Source generators do not see each other's output: System.Text.Json reads the converter only from an attribute written in source (primitive values ⚑VO8).");

    public static readonly DiagnosticDescriptor MissingRawType = new(
        "YFPV0005",
        "A raw primitive value needs its RawType line",
        "'{0}' lists IRawValue<{0}> {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "The stored key of a raw type is written once by hand, so renaming the C# type never changes stored rule data; the generator writes ToRaw and TryFromRaw for the storage kind of the backing type (primitive values ⚑VO12).");

    public static readonly DiagnosticDescriptor UnsupportedFormat = new(
        "YFPV0006",
        "A [PrimitiveFormat] option the primitive value cannot use",
        "'{0}' has [PrimitiveFormat] {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true,
        description: "Hex and Digits shape integers, IgnoreCase string equality; a prefix is printable ASCII whose last character the value's text cannot start with, so text without it never reads as another value; a hand-written implementer gets nothing from the attribute (primitive values ⚑VO20).");

    public static readonly DiagnosticDescriptor CheckNotImplemented = new(
        "YFPV0007",
        "A static IsValid or Normalize that the generator never calls",
        "'{0}' declares static {1}({2}), which does not implement the marker's member, so From, TryFrom and Parse never call it; write it as 'static {3} IPrimitiveValue<{0}, {2}>.{1}({2} value)'",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true,
        description: "The generated code calls the marker's static virtual IsValid and Normalize. A private or differently shaped method with the same name, as the Vogen and YFex.Devices conventions wrote it, compiles and is never called, so the type accepts every value (primitive values ⚑VO4, ⚑VO26).");
}
