using System;
using Microsoft.CodeAnalysis;

namespace YFex.Unions.Generator;

/// <summary>JSON value kinds a case type reads from, as System.Text.Json's built-in converters see them (unions 01 §5).</summary>
[Flags]
internal enum JsonKinds
{
    None = 0,
    Object = 1,
    Array = 2,
    String = 4,
    Number = 8,
    Boolean = 16,

    /// <summary>A converter of its own or a type parameter: the kind is not known at compile time.</summary>
    Unknown = 32,
}

internal static class JsonKindsOf
{
    public static JsonKinds Of(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol) return JsonKinds.Unknown;
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
            return Of(nullable.TypeArguments[0]);
        if (Symbols.HasAttribute(type, Symbols.JsonConverterAttribute)) return JsonKinds.Unknown;

        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean:
                return JsonKinds.Boolean;
            case SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16
                or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
                or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal
                or SpecialType.System_IntPtr or SpecialType.System_UIntPtr:
                return JsonKinds.Number;
            case SpecialType.System_String or SpecialType.System_Char or SpecialType.System_DateTime:
                return JsonKinds.String;
            case SpecialType.System_Object:
                return JsonKinds.Unknown;
        }

        if (type.TypeKind == TypeKind.Enum) return JsonKinds.Number | JsonKinds.String;
        if (type is IArrayTypeSymbol array)
            return array.ElementType.SpecialType == SpecialType.System_Byte ? JsonKinds.String : JsonKinds.Array;

        switch (type.ToDisplayString())
        {
            case "System.Half" or "System.Int128" or "System.UInt128" or "System.Numerics.BigInteger":
                return JsonKinds.Number;
            case "System.Guid" or "System.DateTimeOffset" or "System.DateOnly" or "System.TimeOnly" or "System.TimeSpan"
                or "System.Uri" or "System.Version":
                return JsonKinds.String;
            case "System.Text.Json.JsonElement" or "System.Text.Json.Nodes.JsonNode":
                return JsonKinds.Unknown;
        }

        if (Implements(type, "System.Collections.IDictionary") || ImplementsGeneric(type, "System.Collections.Generic.IDictionary<TKey, TValue>")
            || ImplementsGeneric(type, "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>"))
            return JsonKinds.Object;
        if (Implements(type, "System.Collections.IEnumerable")) return JsonKinds.Array;
        if (Symbols.Implements(type, Symbols.IUnion)) return JsonKinds.Unknown;

        return JsonKinds.Object;
    }

    public static string Name(JsonKinds kind) => kind switch
    {
        JsonKinds.Object => "object",
        JsonKinds.Array => "array",
        JsonKinds.String => "string",
        JsonKinds.Number => "number",
        JsonKinds.Boolean => "boolean",
        _ => kind.ToString().ToLowerInvariant(),
    };

    private static bool Implements(ITypeSymbol type, string name)
    {
        if (type.ToDisplayString() == name) return true;
        foreach (var i in type.AllInterfaces)
            if (i.ToDisplayString() == name) return true;
        return false;
    }

    private static bool ImplementsGeneric(ITypeSymbol type, string definition)
    {
        if (type is INamedTypeSymbol named && named.OriginalDefinition.ToDisplayString() == definition) return true;
        foreach (var i in type.AllInterfaces)
            if (i.OriginalDefinition.ToDisplayString() == definition) return true;
        return false;
    }
}
