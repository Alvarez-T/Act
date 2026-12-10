using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace YFex.Values.Generator;

/// <summary>
/// Reads a primitive value declaration (primitive values 01 §4–§6) into a <see cref="PrimitiveModel"/>, with the YFPV0001–YFPV0004
/// checks. A non-partial implementer, or one that declares its own <c>Value</c>, is hand-written and left alone (⚑VO22).
/// </summary>
internal static class PrimitiveParser
{
    public const string MarkerName = "IPrimitiveValue";
    private const string SensitiveAttribute = "YFex.Privacy.SensitiveAttribute";
    private const string JsonConverterAttribute = "System.Text.Json.Serialization.JsonConverterAttribute";
    private const string DebuggerDisplayAttribute = "System.Diagnostics.DebuggerDisplayAttribute";
    private const string PrimitiveFormatAttribute = "YFex.PrimitiveFormatAttribute";

    private static readonly SymbolDisplayFormat s_typeFormat = SymbolDisplayFormat.FullyQualifiedFormat;
    private static readonly SymbolDisplayFormat s_shortFormat = SymbolDisplayFormat.MinimallyQualifiedFormat;

    /// <summary>Syntax-only filter: a struct with a base list.</summary>
    public static bool IsCandidate(SyntaxNode node, CancellationToken _)
        => node is StructDeclarationSyntax { BaseList: not null } or RecordDeclarationSyntax { BaseList: not null };

    public static ParseResult? Transform(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var node = (TypeDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(node, cancellationToken) is not INamedTypeSymbol type) return null;
        if (FindMarker(type) is not { } marker) return null;
        var formatAttribute = type.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == PrimitiveFormatAttribute);
        if (!node.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword))) return HandWritten(type, formatAttribute, cancellationToken);
        if (!ContributesMarker(node, context.SemanticModel, cancellationToken)) return null;
        if (!IsFirstContributingPart(type, node, context.SemanticModel.Compilation, cancellationToken)) return null;
        if (type.GetMembers("Value").Any(m => m is IPropertySymbol { IsStatic: false } && !m.IsImplicitlyDeclared))
            return HandWritten(type, formatAttribute, cancellationToken);

        var diagnostics = new List<DiagnosticInfo>();
        var location = node.Identifier.GetLocation();
        var name = type.Name;
        var valueType = marker.TypeArguments[1];

        if (type.IsRecord)
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name,
                "is a record struct; declare it as 'readonly partial struct' (the generator writes equality and ToString)"));
        if (!type.IsReadOnly)
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name, "must be declared 'readonly'"));
        if (!AllPartsPartial(type, cancellationToken))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name, "must be declared 'partial' on every part"));
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
            if (!AllPartsPartial(outer, cancellationToken))
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, location, name,
                    "is nested in '" + outer.Name + "', which must be declared 'partial'"));
        foreach (var reference in type.DeclaringSyntaxReferences)
            if (reference.GetSyntax(cancellationToken) is TypeDeclarationSyntax { ParameterList: not null } withParameters)
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, withParameters.ParameterList.GetLocation(), name,
                    "declares a primary constructor; the generator owns the storage and the constructor"));
        foreach (var field in type.GetMembers().OfType<IFieldSymbol>())
        {
            if (field.IsStatic || field.IsConst || field.IsImplicitlyDeclared && field.AssociatedSymbol is null) continue;
            var member = field.AssociatedSymbol is IPropertySymbol property ? "auto-property '" + property.Name + "'" : "instance field '" + field.Name + "'";
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.NotReadonlyPartialStruct, field.Locations.FirstOrDefault() ?? location, name,
                "declares " + member + "; the generator owns the storage"));
        }

        if (Kind(valueType) is not { } kind)
        {
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.UnsupportedBackingType, location, name, valueType.ToDisplayString()));
            return new ParseResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));
        }

        var isComparable = Lists(type, "System.IComparable`1", type);
        if (isComparable && !Implements(valueType, "System.IComparable`1", valueType))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.UnsupportedOptIn, location, name,
                "IComparable<" + name + ">", valueType.ToDisplayString(), NotImplemented("IComparable<" + valueType.ToDisplayString() + ">")));
        var operators = ReadOperators(type, valueType, location, diagnostics);
        var format = formatAttribute is null ? null : ReadFormat(type, formatAttribute, kind, valueType.ToDisplayString(), location, diagnostics, cancellationToken);

        var hasMaxLength = kind == BackingKind.String && type.GetMembers("MaxLength").OfType<IFieldSymbol>()
            .Any(f => f.IsConst && f.Type.SpecialType == SpecialType.System_Int32);
        var isCanonical = Lists(type, "YFex.Canonical.ICanonicalValue`1", type);
        if (isCanonical && kind == BackingKind.String && !hasMaxLength && !WritesCanonicalLength(type))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.UnsupportedOptIn, location, name, "ICanonicalValue<" + name + ">", valueType.ToDisplayString(),
                "declare 'public const int MaxLength' to bound MaxCanonicalLength"));
        if (isCanonical && format is { IgnoreCase: true } && !type.GetMembers("TryWriteCanonical").Any())
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.UnsupportedOptIn, location, name, "ICanonicalValue<" + name + ">", valueType.ToDisplayString(),
                "[PrimitiveFormat(IgnoreCase = true)] makes values equal whose bytes differ; fold the case in Normalize instead"));
        var isRaw = Lists(type, "YFex.IRawValue`1", type);
        if (isRaw) CheckRawType(type, kind, valueType.ToDisplayString(), context.SemanticModel.Compilation, location, diagnostics, cancellationToken);

        if (IsPublic(type) && !HasAttribute(type, JsonConverterAttribute))
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.MissingJsonConverter, location, name, valueType.ToDisplayString(s_shortFormat)));
        CheckChecksImplemented(type, marker, valueType, diagnostics);

        var hasErrors = diagnostics.Any(d => d.Id != Diagnostics.MissingJsonConverter.Id && d.Id != Diagnostics.CheckNotImplemented.Id);
        if (hasErrors) return new ParseResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));

        var model = new PrimitiveModel(
            type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString(),
            new EquatableArray<ContainerModel>(Containers(type)),
            type.Name,
            TypeParameterList(type),
            kind,
            valueType.ToDisplayString(s_typeFormat),
            IsValueObject: type.AllInterfaces.Any(i => i.ToDisplayString() == "YFex.IValueObject"),
            IsComparable: isComparable,
            Utf8Format: type.AllInterfaces.Any(i => i.ToDisplayString() == "System.IUtf8SpanFormattable"),
            Utf8Parse: Lists(type, "System.IUtf8SpanParsable`1", type),
            operators,
            Sensitive: HasAttribute(type, SensitiveAttribute),
            HasMaxLength: hasMaxLength,
            ValueUtf8Format: valueType.AllInterfaces.Any(i => i.ToDisplayString() == "System.IUtf8SpanFormattable"),
            ValueUtf8Parse: Implements(valueType, "System.IUtf8SpanParsable`1", valueType),
            HasDebuggerDisplay: HasAttribute(type, DebuggerDisplayAttribute),
            NewId: Lists(type, "YFex.INewId`1", type),
            Canonical: isCanonical,
            Raw: isRaw,
            format,
            new EquatableArray<string>(UserMembers(type).ToArray()),
            HintName(type));
        return new ParseResult(model, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));
    }

    /// <summary>
    /// YFPV0007 (⚑VO26): a static <c>IsValid(T)</c> or <c>Normalize(T)</c> of the declaration that is not the implementation of
    /// the marker's member (private, or another shape) is never called by the generated code.
    /// </summary>
    private static void CheckChecksImplemented(INamedTypeSymbol type, INamedTypeSymbol marker, ITypeSymbol valueType, List<DiagnosticInfo> diagnostics)
    {
        foreach (var memberName in new[] { "IsValid", "Normalize" })
        {
            var markerMember = marker.GetMembers(memberName).OfType<IMethodSymbol>().FirstOrDefault(m => m.IsStatic);
            if (markerMember is null) continue;
            var implementation = type.FindImplementationForInterfaceMember(markerMember);
            foreach (var method in type.GetMembers(memberName).OfType<IMethodSymbol>())
            {
                if (!method.IsStatic || method.MethodKind != MethodKind.Ordinary || method.Parameters.Length != 1
                    || !SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated),
                        valueType.WithNullableAnnotation(NullableAnnotation.NotAnnotated))
                    || SymbolEqualityComparer.Default.Equals(method, implementation))
                    continue;
                var shown = valueType.ToDisplayString(s_shortFormat);
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.CheckNotImplemented, method.Locations.FirstOrDefault(), type.Name, memberName, shown,
                    memberName == "IsValid" ? "bool" : shown));
            }
        }
    }

    /// <summary>A hand-written implementer is left alone (⚑VO22); <c>[PrimitiveFormat]</c> on it would do nothing (YFPV0006).</summary>
    private static ParseResult? HandWritten(INamedTypeSymbol type, AttributeData? formatAttribute, CancellationToken cancellationToken)
    {
        if (formatAttribute is null) return null;
        var diagnostic = DiagnosticInfo.Create(Diagnostics.UnsupportedFormat, AttributeLocation(formatAttribute, cancellationToken), type.Name,
            "but is hand-written (it declares its own Value, or is not partial), so the generator leaves it alone; implement HasTextFormat, TryFormat and TryParse yourself");
        return new ParseResult(null, new EquatableArray<DiagnosticInfo>([diagnostic]));
    }

    private static Location? AttributeLocation(AttributeData attribute, CancellationToken cancellationToken)
        => attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation();

    /// <summary>
    /// The options of <c>[PrimitiveFormat]</c> (⚑VO20), each checked against the backing type (YFPV0006): Hex and Digits for
    /// integers, IgnoreCase for strings, nothing for bool, a printable ASCII prefix whose last character the value's text
    /// cannot start with.
    /// </summary>
    private static TextFormatModel? ReadFormat(INamedTypeSymbol type, AttributeData attribute, BackingKind kind, string backing, Location fallback,
        List<DiagnosticInfo> diagnostics, CancellationToken cancellationToken)
    {
        string prefix = "";
        int style = 0, digits = 0;
        bool ignoreCase = false;
        foreach (var argument in attribute.NamedArguments)
        {
            switch (argument.Key)
            {
                case "Prefix": prefix = argument.Value.Value as string ?? ""; break;
                case "Style": style = argument.Value.Value is int value ? value : 0; break;
                case "Digits": digits = argument.Value.Value is int count ? count : 0; break;
                case "IgnoreCase": ignoreCase = argument.Value.Value is true; break;
            }
        }
        var location = AttributeLocation(attribute, cancellationToken) ?? fallback;
        var before = diagnostics.Count;
        void Refuse(string reason) => diagnostics.Add(DiagnosticInfo.Create(Diagnostics.UnsupportedFormat, location, type.Name, reason));

        var isInteger = kind is not (BackingKind.Bool or BackingKind.Decimal or BackingKind.Guid or BackingKind.DateOnly or BackingKind.String);
        if (kind == BackingKind.Bool) Refuse("but a bool value has no text to shape");
        if (style is not (0 or 1)) Refuse("with an unknown Style (" + style + ")");
        var hex = style == 1;
        if (hex && !isInteger) Refuse("with Style = Hex, which needs an integer backing type; '" + backing + "' is not one");
        if (digits != 0 && !isInteger) Refuse("with Digits, which pads integers; '" + backing + "' is not one");
        else if (digits < 0 || isInteger && digits > MaxDigits(kind, hex))
            Refuse("with Digits = " + digits + "; a '" + backing + "' needs 1 to " + MaxDigits(kind, hex) + (hex ? " hex" : "") + " digits (0 for no padding)");
        if (ignoreCase && kind != BackingKind.String) Refuse("with IgnoreCase, which applies to string values; prefix and hex digits already parse in any case");
        if (attribute.NamedArguments.Any(a => a.Key == "Prefix"))
        {
            if (prefix.Length == 0) Refuse("with an empty Prefix; leave it out instead");
            else if (prefix.Any(c => c < '!' || c > '~')) Refuse("with Prefix \"" + prefix + "\", which must be printable ASCII without spaces");
            else if (StartsValueText(prefix[prefix.Length - 1], kind, hex))
                Refuse("with Prefix \"" + prefix + "\", whose last character '" + prefix[prefix.Length - 1] + "' can start the value's text, so text without the prefix would read as another value");
        }
        return diagnostics.Count > before ? null : new TextFormatModel(prefix, hex, digits, ignoreCase);
    }

    /// <summary>The widest invariant text of an integer in the style, without sign.</summary>
    private static int MaxDigits(BackingKind kind, bool hex) => kind switch
    {
        BackingKind.Byte or BackingKind.SByte => hex ? 2 : 3,
        BackingKind.Int16 or BackingKind.UInt16 => hex ? 4 : 5,
        BackingKind.Int32 or BackingKind.UInt32 => hex ? 8 : 10,
        BackingKind.Int64 => hex ? 16 : 19,
        _ => hex ? 16 : 20,
    };

    private static bool StartsValueText(char c, BackingKind kind, bool hex) => kind switch
    {
        BackingKind.String or BackingKind.Bool => false,
        BackingKind.Guid => IsHexDigit(c) || c is '{' or '(',
        _ when hex => IsHexDigit(c),
        BackingKind.Decimal => c is >= '0' and <= '9' or '+' or '-' or '.',
        _ => c is >= '0' and <= '9' or '+' or '-',
    };

    private static bool IsHexDigit(char c) => c is >= '0' and <= '9' or >= 'A' and <= 'F' or >= 'a' and <= 'f';

    /// <summary>The marker the type implements as itself: <c>YFex.IPrimitiveValue&lt;Type, T&gt;</c>.</summary>
    private static INamedTypeSymbol? FindMarker(INamedTypeSymbol type)
    {
        foreach (var candidate in type.AllInterfaces)
            if (IsMarker(candidate) && SymbolEqualityComparer.Default.Equals(candidate.TypeArguments[0], type)) return candidate;
        return null;
    }

    private static bool IsMarker(INamedTypeSymbol type)
    {
        var definition = type.OriginalDefinition;
        return definition is { TypeKind: TypeKind.Interface, Name: MarkerName, Arity: 2 }
            && definition.ContainingNamespace is { Name: "YFex", ContainingNamespace.IsGlobalNamespace: true };
    }

    private static BackingKind? Kind(ITypeSymbol type) => type.SpecialType switch
    {
        SpecialType.System_Boolean => BackingKind.Bool,
        SpecialType.System_Byte => BackingKind.Byte,
        SpecialType.System_SByte => BackingKind.SByte,
        SpecialType.System_Int16 => BackingKind.Int16,
        SpecialType.System_UInt16 => BackingKind.UInt16,
        SpecialType.System_Int32 => BackingKind.Int32,
        SpecialType.System_UInt32 => BackingKind.UInt32,
        SpecialType.System_Int64 => BackingKind.Int64,
        SpecialType.System_UInt64 => BackingKind.UInt64,
        SpecialType.System_Decimal => BackingKind.Decimal,
        SpecialType.System_String => BackingKind.String,
        _ => type.ToDisplayString() switch
        {
            "System.Guid" => BackingKind.Guid,
            "System.DateOnly" => BackingKind.DateOnly,
            _ => null,
        },
    };

    private static string NotImplemented(string needed) => "it does not implement '" + needed + "'";

    private static bool WritesCanonicalLength(INamedTypeSymbol type)
        => type.GetMembers().OfType<IPropertySymbol>().Any(p => p.IsStatic && p.Name.EndsWith("MaxCanonicalLength"));

    /// <summary>The <c>ValueKind</c> member name a backing type is stored as in a <c>RawValue</c> (⚑VO12, primitive values log VO-P4).</summary>
    public static string RawStorage(BackingKind kind) => kind switch
    {
        BackingKind.Bool => "Bool",
        BackingKind.UInt64 or BackingKind.Decimal => "Decimal",
        BackingKind.Guid => "Guid",
        BackingKind.DateOnly => "Date",
        BackingKind.String => "Text",
        _ => "Int64",
    };

    /// <summary>
    /// YFPV0005: an <c>IRawValue&lt;X&gt;</c> declaration writes <c>public static RawType RawType { get; } = RawType.Define&lt;X&gt;("key", ValueKind.K)</c>,
    /// with the storage kind the generated <c>ToRaw</c> uses (otherwise <c>RawValue.Typed</c> throws on first use).
    /// </summary>
    private static void CheckRawType(INamedTypeSymbol type, BackingKind kind, string backing, Compilation compilation, Location location,
        List<DiagnosticInfo> diagnostics, CancellationToken cancellationToken)
    {
        var storage = RawStorage(kind);
        var expected = "'public static RawType RawType { get; } = RawType.Define<" + type.Name + ">(\"<stored key>\", ValueKind." + storage + ")'";
        var property = type.GetMembers().OfType<IPropertySymbol>()
            .FirstOrDefault(p => p.IsStatic && (p.Name == "RawType" || p.Name.EndsWith(".RawType")) && p.Type.ToDisplayString() == "YFex.RawType");
        if (property is null)
        {
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.MissingRawType, location, type.Name, "but declares no RawType; add " + expected));
            return;
        }
        foreach (var reference in property.DeclaringSyntaxReferences)
        {
            var syntax = reference.GetSyntax(cancellationToken);
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);
            foreach (var access in syntax.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
            {
                if (model.GetSymbolInfo(access, cancellationToken).Symbol is not IFieldSymbol { ContainingType: { } enumType } field
                    || enumType.ToDisplayString() != "YFex.ValueKind" || field.Name == storage) continue;
                diagnostics.Add(DiagnosticInfo.Create(Diagnostics.MissingRawType, access.GetLocation(), type.Name,
                    "with storage ValueKind." + field.Name + ", but a '" + backing + "' value is stored as ValueKind." + storage + "; write " + expected));
            }
        }
    }

    /// <summary>The arithmetic opt-ins listed by the type (⚑VO7), each checked against the backing type (YFPV0003).</summary>
    private static Operators ReadOperators(INamedTypeSymbol type, ITypeSymbol value, Location location, List<DiagnosticInfo> diagnostics)
    {
        var result = Operators.None;
        void Check(Operators op, string listed, ITypeSymbol[] listedArguments, string needed, ITypeSymbol[] neededArguments)
        {
            if (!Lists(type, listed, listedArguments)) return;
            if (Implements(value, needed, neededArguments))
            {
                result |= op;
                return;
            }
            diagnostics.Add(DiagnosticInfo.Create(Diagnostics.UnsupportedOptIn, location, type.Name,
                Display(listed, type.Name, listedArguments, type), value.ToDisplayString(), NotImplemented(Display(needed, value.ToDisplayString(), neededArguments, value))));
        }

        Check(Operators.Add, "System.Numerics.IAdditionOperators`3", [type, type, type], "System.Numerics.IAdditionOperators`3", [value, value, value]);
        Check(Operators.Subtract, "System.Numerics.ISubtractionOperators`3", [type, type, type], "System.Numerics.ISubtractionOperators`3", [value, value, value]);
        Check(Operators.Multiply, "System.Numerics.IMultiplyOperators`3", [type, value, type], "System.Numerics.IMultiplyOperators`3", [value, value, value]);
        Check(Operators.Divide, "System.Numerics.IDivisionOperators`3", [type, value, type], "System.Numerics.IDivisionOperators`3", [value, value, value]);
        Check(Operators.Negate, "System.Numerics.IUnaryNegationOperators`2", [type, type], "System.Numerics.IUnaryNegationOperators`2", [value, value]);
        Check(Operators.AdditiveIdentity, "System.Numerics.IAdditiveIdentity`2", [type, type], "System.Numerics.IAdditiveIdentity`2", [value, value]);
        return result;
    }

    private static string Display(string metadataName, string self, ITypeSymbol[] arguments, ITypeSymbol selfType)
    {
        var simple = metadataName.Substring(metadataName.LastIndexOf('.') + 1);
        simple = simple.Substring(0, simple.IndexOf('`'));
        return simple + "<" + string.Join(", ", arguments.Select(a => SymbolEqualityComparer.Default.Equals(a, selfType) ? self : a.ToDisplayString())) + ">";
    }

    /// <summary>The type implements the generic interface <paramref name="metadataName"/> with exactly these arguments.</summary>
    private static bool Implements(ITypeSymbol type, string metadataName, params ITypeSymbol[] arguments)
        => type.AllInterfaces.Any(i => Matches(i, metadataName, arguments));

    private static bool Lists(INamedTypeSymbol type, string metadataName, params ITypeSymbol[] arguments) => Implements(type, metadataName, arguments);

    private static bool Matches(INamedTypeSymbol candidate, string metadataName, ITypeSymbol[] arguments)
    {
        var definition = candidate.OriginalDefinition;
        if (definition.ContainingNamespace.ToDisplayString() + "." + definition.MetadataName != metadataName) return false;
        if (candidate.TypeArguments.Length != arguments.Length) return false;
        for (var i = 0; i < arguments.Length; i++)
            if (!SymbolEqualityComparer.Default.Equals(candidate.TypeArguments[i], arguments[i])) return false;
        return true;
    }

    /// <summary>
    /// Signatures of the members the declaration writes, as <see cref="PrimitiveModel.Has"/> spells them: <c>Name(Param,…)</c>
    /// with the type itself as <c>X</c>, properties by name, an explicit <c>ILogValue.Write</c> as <c>LogWrite</c>.
    /// </summary>
    private static IEnumerable<string> UserMembers(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            if (member.IsImplicitlyDeclared) continue;
            switch (member)
            {
                case IPropertySymbol property:
                    yield return property.Name;
                    break;
                case IMethodSymbol method when method.MethodKind is MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.Conversion:
                    yield return method.Name + "(" + string.Join(",", method.Parameters.Select(p => Spell(p.Type, type))) + ")";
                    break;
                case IMethodSymbol method when method.MethodKind == MethodKind.ExplicitInterfaceImplementation:
                    if (method.ExplicitInterfaceImplementations.Any(m => m.Name == "Write" && m.ContainingType.Name == "ILogValue"))
                        yield return "LogWrite";
                    break;
            }
        }
    }

    private static string Spell(ITypeSymbol parameter, INamedTypeSymbol self)
        => SymbolEqualityComparer.Default.Equals(parameter, self) ? "X" : parameter.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(s_shortFormat);

    private static bool ContributesMarker(TypeDeclarationSyntax node, SemanticModel model, CancellationToken cancellationToken)
    {
        foreach (var baseType in node.BaseList!.Types)
        {
            if (model.GetTypeInfo(baseType.Type, cancellationToken).Type is not INamedTypeSymbol listed) continue;
            if (IsMarker(listed)) return true;
            if (listed.TypeKind == TypeKind.Interface && listed.AllInterfaces.Any(IsMarker)) return true;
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
            if (ContributesMarker(part, compilation.GetSemanticModel(part.SyntaxTree), cancellationToken)) return false;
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

    private static bool HasAttribute(ISymbol symbol, string metadataName)
        => symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == metadataName);

    private static bool IsPublic(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
            if (current.DeclaredAccessibility != Accessibility.Public) return false;
        return true;
    }

    private static ContainerModel[] Containers(INamedTypeSymbol type)
    {
        var containers = new List<ContainerModel>();
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
            containers.Insert(0, new ContainerModel(Keyword(outer), outer.Name + TypeParameterList(outer)));
        return containers.ToArray();
    }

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

    private static string HintName(INamedTypeSymbol type)
    {
        var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "");
        return name.Replace('<', '{').Replace('>', '}').Replace(", ", ",") + ".PrimitiveValue.g.cs";
    }
}
