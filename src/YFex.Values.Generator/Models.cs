using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace YFex.Values.Generator;

/// <summary>The backing types of primitive values 01 §2 (⚑VO3).</summary>
internal enum BackingKind
{
    Bool,
    Byte,
    SByte,
    Int16,
    UInt16,
    Int32,
    UInt32,
    Int64,
    UInt64,
    Decimal,
    Guid,
    DateOnly,
    String,
}

/// <summary>The arithmetic opt-ins the generator writes (⚑VO7).</summary>
[System.Flags]
internal enum Operators
{
    None = 0,
    Add = 1,
    Subtract = 2,
    Multiply = 4,
    Divide = 8,
    Negate = 16,
    AdditiveIdentity = 32,
}

/// <summary>The options of <c>[PrimitiveFormat]</c> (⚑VO20, primitive values log VO-P5).</summary>
/// <param name="Prefix">Printable ASCII written before the value; empty for none.</param>
/// <param name="Hex">Style = Hex: upper-case hex digits (integers).</param>
/// <param name="Digits">Minimum digits, zero padded (integers); 0 for none.</param>
/// <param name="IgnoreCase">String equality, hash and order ignore case.</param>
internal sealed record TextFormatModel(string Prefix, bool Hex, int Digits, bool IgnoreCase)
{
    /// <summary>The text differs from the backing type's own: format, parse and the log go through the shaped text.</summary>
    public bool Shapes => Prefix.Length > 0 || Hex || Digits > 0;
}

/// <param name="Keyword">class, struct, record, record struct or interface.</param>
/// <param name="Name">The name with its type parameter list.</param>
internal sealed record ContainerModel(string Keyword, string Name);

/// <param name="Namespace">Empty for the global namespace.</param>
/// <param name="Name">The simple name.</param>
/// <param name="TypeParameters">"&lt;T&gt;" or empty.</param>
/// <param name="ValueType">The backing type as code writes it (<c>int</c>, <c>global::System.Guid</c>).</param>
/// <param name="UserMembers">Signatures of members the declaration writes itself (<see cref="Signature"/>): not generated.</param>
/// <param name="Sensitive">The declaration carries <c>[Sensitive]</c>: logs through the Privacy-generated mask (⚑VO10).</param>
/// <param name="HasMaxLength">A string-backed type declares <c>const int MaxLength</c>: <c>From</c> checks it.</param>
/// <param name="ValueUtf8Format">The backing type formats UTF-8 itself.</param>
/// <param name="ValueUtf8Parse">The backing type parses UTF-8 itself.</param>
/// <param name="NewId">The declaration lists <c>INewId&lt;X&gt;</c>: Guid types get <c>New</c> (⚑VO9).</param>
/// <param name="Canonical">The declaration lists <c>ICanonicalValue&lt;X&gt;</c> (⚑VO11).</param>
/// <param name="Raw">The declaration lists <c>IRawValue&lt;X&gt;</c> and writes its <c>RawType</c> (⚑VO12).</param>
/// <param name="Format">The declaration carries <c>[PrimitiveFormat]</c>; null otherwise (⚑VO20).</param>
internal sealed record PrimitiveModel(
    string Namespace,
    EquatableArray<ContainerModel> Containers,
    string Name,
    string TypeParameters,
    BackingKind Kind,
    string ValueType,
    bool IsValueObject,
    bool IsComparable,
    bool Utf8Format,
    bool Utf8Parse,
    Operators Operators,
    bool Sensitive,
    bool HasMaxLength,
    bool ValueUtf8Format,
    bool ValueUtf8Parse,
    bool HasDebuggerDisplay,
    bool NewId,
    bool Canonical,
    bool Raw,
    TextFormatModel? Format,
    EquatableArray<string> UserMembers,
    string HintName)
{
    public string SelfType => Name + TypeParameters;

    public bool IsString => Kind == BackingKind.String;

    public bool IsNumber => Kind is not (BackingKind.Bool or BackingKind.Guid or BackingKind.DateOnly or BackingKind.String);

    public bool IsInteger => IsNumber && Kind != BackingKind.Decimal;

    /// <summary>String equality, hash and order ignore case (<c>[PrimitiveFormat(IgnoreCase = true)]</c>).</summary>
    public bool IgnoreCase => Format is { IgnoreCase: true };

    /// <summary>The declaration writes this member: <c>Name(Param,Param)</c>, the type itself spelled <c>X</c> (<see cref="PrimitiveParser"/>).</summary>
    public bool Has(string signature)
    {
        foreach (var member in UserMembers)
            if (member == signature) return true;
        return false;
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
            "YFPV0001" => Diagnostics.NotReadonlyPartialStruct,
            "YFPV0002" => Diagnostics.UnsupportedBackingType,
            "YFPV0003" => Diagnostics.UnsupportedOptIn,
            "YFPV0005" => Diagnostics.MissingRawType,
            "YFPV0006" => Diagnostics.UnsupportedFormat,
            "YFPV0007" => Diagnostics.CheckNotImplemented,
            _ => Diagnostics.MissingJsonConverter,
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

/// <summary>What the parser found for one declaration: a primitive value to emit, diagnostics, or both.</summary>
internal sealed record ParseResult(PrimitiveModel? Value, EquatableArray<DiagnosticInfo> Diagnostics);
