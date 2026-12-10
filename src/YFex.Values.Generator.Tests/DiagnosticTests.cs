using Microsoft.CodeAnalysis;

namespace YFex.Values.Generator.Tests;

/// <summary>YFPV0001–YFPV0007 (primitive values 01 §6) and the hand-written implementers the generator leaves alone (⚑VO22).</summary>
public sealed class DiagnosticTests
{
    private const string Usings = """
        using System;
        using System.Numerics;
        using System.Text.Json.Serialization;
        using YFex;
        using YFex.Canonical;
        namespace Shop;
        """;

    private static GeneratorRun Run(string source) => GeneratorHarness.Run(Usings + "\n" + source);

    [Theory]
    [InlineData("internal partial struct Id : IPrimitiveValue<Id, int>;", "must be declared 'readonly'")]
    [InlineData("internal readonly partial record struct Id : IPrimitiveValue<Id, int>;", "is a record struct")]
    [InlineData("internal readonly partial struct Id : IPrimitiveValue<Id, int> { private readonly int _other; }", "instance field '_other'")]
    [InlineData("internal readonly partial struct Id : IPrimitiveValue<Id, int> { public int Other { get; } }", "auto-property 'Other'")]
    [InlineData("internal readonly partial struct Id(int raw) : IPrimitiveValue<Id, int>;", "primary constructor")]
    [InlineData("internal static class Outer { internal readonly partial struct Id : IPrimitiveValue<Id, int>; }", "nested in 'Outer'")]
    public void YFPV0001_the_declaration_must_leave_the_storage_to_the_generator(string source, string message)
    {
        var run = Run(source);
        run.Ids().Should().Contain("YFPV0001");
        run.Messages("YFPV0001").Should().Contain(m => m.Contains(message));
        run.Sources.Should().BeEmpty();
    }

    [Theory]
    [InlineData("double")]
    [InlineData("DateTime")]
    [InlineData("Int128")]
    public void YFPV0002_unsupported_backing_type(string backing)
    {
        var run = Run("internal readonly partial struct Id : IPrimitiveValue<Id, " + backing + ">;");
        run.Ids().Should().Equal("YFPV0002");
        run.Sources.Should().BeEmpty();
    }

    [Theory]
    [InlineData("IAdditionOperators<Code, Code, Code>", "IAdditionOperators<string, string, string>")]
    [InlineData("IMultiplyOperators<Code, string, Code>", "IMultiplyOperators<string, string, string>")]
    [InlineData("IAdditiveIdentity<Code, Code>", "IAdditiveIdentity<string, string>")]
    public void YFPV0003_an_opt_in_the_backing_type_cannot_support(string listed, string needed)
    {
        var run = Run("internal readonly partial struct Code : IPrimitiveValue<Code, string>, " + listed + ";");
        run.Ids().Should().Contain("YFPV0003");
        run.Messages("YFPV0003").Should().Contain(m => m.Contains(needed));
    }

    [Fact]
    public void YFPV0003_canonical_bytes_of_a_string_need_MaxLength()
    {
        var run = Run("internal readonly partial struct Code : IPrimitiveValue<Code, string>, ICanonicalValue<Code>;");
        run.Ids().Should().Equal("YFPV0003");
        run.Messages("YFPV0003").Single().Should().Contain("MaxLength");
        run.Sources.Should().BeEmpty();
    }

    [Fact]
    public void YFPV0005_raw_value_without_RawType()
    {
        var run = Run("internal readonly partial struct Code : IPrimitiveValue<Code, int>, IRawValue<Code>;");
        run.Ids().Should().Equal("YFPV0005");
        run.Messages("YFPV0005").Single().Should().Contain("declares no RawType").And.Contain("ValueKind.Int64");
        run.Sources.Should().BeEmpty();
    }

    [Theory]
    [InlineData("int", "Int32", "Int64")]
    [InlineData("ulong", "Int64", "Decimal")]
    [InlineData("string", "Guid", "Text")]
    [InlineData("DateOnly", "DateTime", "Date")]
    public void YFPV0005_raw_value_with_another_storage_kind(string backing, string written, string needed)
    {
        var run = Run("internal readonly partial struct Code : IPrimitiveValue<Code, " + backing + ">, IRawValue<Code> "
            + "{ public static RawType RawType { get; } = RawType.Define<Code>(\"code\", ValueKind." + written + "); }");
        run.Ids().Should().Equal("YFPV0005");
        run.Messages("YFPV0005").Single().Should().Contain("ValueKind." + written).And.Contain("stored as ValueKind." + needed);
    }

    [Fact]
    public void A_non_Guid_new_id_writes_New_itself()
    {
        var run = Run("""
            internal readonly partial struct EventKey : IPrimitiveValue<EventKey, long>, INewId<EventKey>
            {
                public static EventKey New(TimeProvider? time = null) => From((time ?? TimeProvider.System).GetUtcNow().ToUnixTimeMilliseconds() << 22);
            }
            """);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Sources.Values.Single().Should().NotContain("CreateVersion7");
    }

    [Fact]
    public void A_non_Guid_new_id_without_New_is_a_compile_error()
    {
        var run = Run("internal readonly partial struct EventKey : IPrimitiveValue<EventKey, long>, INewId<EventKey>;");
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().Contain(d => d.Id == "CS0535");
    }

    [Fact]
    public void Members_written_by_hand_replace_the_opt_in_members()
    {
        var run = Run("""
            internal readonly partial struct OrderId : IPrimitiveValue<OrderId, Guid>, INewId<OrderId>, ICanonicalValue<OrderId>, IRawValue<OrderId>
            {
                public static RawType RawType { get; } = RawType.Define<OrderId>("order-id-by-hand", ValueKind.Guid);
                public static OrderId New(TimeProvider? time = null) => From(Guid.NewGuid());
                public static int MaxCanonicalLength => 16;
                public static bool TryWriteCanonical(in OrderId value, Span<byte> destination, out int written) => value.Value.TryWriteBytes(destination, false, out written);
                public RawValue ToRaw() => RawValue.Typed(RawType, Value);
                public static bool TryFromRaw(in RawValue raw, out OrderId value) { var ok = raw.TryRead(RawType, out Guid g); value = From(g); return ok; }
            }
            """);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        var source = run.Sources.Values.Single();
        source.Should().NotContain("CreateVersion7").And.NotContain("TryWriteCanonical").And.NotContain("ToRaw");
    }

    [Fact]
    public void YFPV0004_a_public_value_without_a_JSON_converter()
    {
        var run = Run("public readonly partial struct Id : IPrimitiveValue<Id, int>;");
        run.Ids().Should().Equal("YFPV0004");
        run.Messages("YFPV0004").Single().Should().Contain("PrimitiveValueJsonConverter<Id, int>");
        run.Sources.Should().ContainSingle("a warning still emits the members");
        run.CompileProblems.Should().BeEmpty();
    }

    [Fact]
    public void An_internal_value_needs_no_converter_attribute()
    {
        var run = Run("internal readonly partial struct Id : IPrimitiveValue<Id, int>;");
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""
        internal readonly record struct Id(int Value) : IPrimitiveValue<Id, int>
        {
            public static Id From(int value) => new(value);
            public string ToString(string? f, IFormatProvider? p) => Value.ToString(f, p);
            public bool TryFormat(Span<char> d, out int n, ReadOnlySpan<char> f, IFormatProvider? p) => Value.TryFormat(d, out n, f, p);
            public static Id Parse(string s, IFormatProvider? p) => new(int.Parse(s, p));
            public static Id Parse(ReadOnlySpan<char> s, IFormatProvider? p) => new(int.Parse(s, p));
            public static bool TryParse(string? s, IFormatProvider? p, out Id r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
            public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? p, out Id r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
        }
        """)]
    [InlineData("""
        internal readonly partial struct Id : IPrimitiveValue<Id, int>, IEquatable<Id>
        {
            private readonly int _v;
            private Id(int v) => _v = v;
            public int Value => _v;
            public static Id From(int value) => new(value);
            public bool Equals(Id o) => _v == o._v;
            public override bool Equals(object? o) => o is Id i && Equals(i);
            public override int GetHashCode() => _v;
            public static bool operator ==(Id a, Id b) => a.Equals(b);
            public static bool operator !=(Id a, Id b) => !a.Equals(b);
            public string ToString(string? f, IFormatProvider? p) => _v.ToString(f, p);
            public bool TryFormat(Span<char> d, out int n, ReadOnlySpan<char> f, IFormatProvider? p) => _v.TryFormat(d, out n, f, p);
            public static Id Parse(string s, IFormatProvider? p) => new(int.Parse(s, p));
            public static Id Parse(ReadOnlySpan<char> s, IFormatProvider? p) => new(int.Parse(s, p));
            public static bool TryParse(string? s, IFormatProvider? p, out Id r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
            public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? p, out Id r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
        }
        """)]
    public void A_hand_written_implementer_is_left_alone(string source)
    {
        var run = Run(source);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.Sources.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
    }

    [Fact]
    public void A_partial_declared_twice_is_written_once()
    {
        var run = GeneratorHarness.Run(
            Usings + "\ninternal readonly partial struct Id : IPrimitiveValue<Id, int>;",
            "namespace Shop;\ninternal readonly partial struct Id : YFex.IPrimitiveValue<Id, int> { public const int Answer = 42; }");
        run.Sources.Should().ContainSingle();
        run.CompileProblems.Should().BeEmpty();
    }

    [Fact]
    public void Generic_values_and_every_backing_type_compile()
    {
        var types = new[] { "bool", "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong", "decimal", "Guid", "DateOnly", "string" };
        var source = string.Join("\n", types.Select((t, i) =>
            "internal readonly partial struct V" + i + " : IPrimitiveValue<V" + i + ", " + t + ">, IComparable<V" + i + ">, IValueObject, IUtf8SpanFormattable, IUtf8SpanParsable<V" + i + ">;"));
        source += "\n" + string.Join("\n", types.Select((t, i) =>
            "internal readonly partial struct W" + i + " : IPrimitiveValue<W" + i + ", " + t + ">, IValueObject, ICanonicalValue<W" + i + ">, IRawValue<W" + i + ">"
            + (t == "string" ? "{ public const int MaxLength = 8; " : "{ ")
            + "public static RawType RawType { get; } = RawType.Define<W" + i + ">(\"w" + i + "\", ValueKind." + Storage(t) + "); }"));
        source += "\ninternal readonly partial struct N : IPrimitiveValue<N, Guid>, INewId<N>;";
        source += "\ninternal readonly partial struct Tagged<TTag> : IPrimitiveValue<Tagged<TTag>, long>, IComparable<Tagged<TTag>>;";
        var run = Run(source);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Sources.Should().HaveCount(2 * types.Length + 2);
    }

    [Theory]
    [InlineData("bool", "", "a bool value has no text to shape")]
    [InlineData("decimal", "Style = PrimitiveTextStyle.Hex", "Style = Hex")]
    [InlineData("Guid", "Style = PrimitiveTextStyle.Hex", "Style = Hex")]
    [InlineData("string", "Style = PrimitiveTextStyle.Hex", "Style = Hex")]
    [InlineData("int", "Style = (PrimitiveTextStyle)7", "unknown Style")]
    [InlineData("DateOnly", "Digits = 4", "pads integers")]
    [InlineData("ushort", "Digits = 6", "1 to 5")]
    [InlineData("ushort", "Style = PrimitiveTextStyle.Hex, Digits = 5", "1 to 4 hex")]
    [InlineData("int", "Digits = -1", "Digits = -1")]
    [InlineData("int", "IgnoreCase = true", "applies to string values")]
    [InlineData("int", "Prefix = \"\"", "empty Prefix")]
    [InlineData("int", "Prefix = \"N \"", "printable ASCII")]
    [InlineData("string", "Prefix = \"Nº\"", "printable ASCII")]
    [InlineData("int", "Prefix = \"N1\"", "last character '1'")]
    [InlineData("int", "Prefix = \"N-\"", "last character '-'")]
    [InlineData("decimal", "Prefix = \"R.\"", "last character '.'")]
    [InlineData("uint", "Prefix = \"KA\", Style = PrimitiveTextStyle.Hex", "last character 'A'")]
    [InlineData("Guid", "Prefix = \"id-f\"", "last character 'f'")]
    [InlineData("DateOnly", "Prefix = \"D2\"", "last character '2'")]
    public void YFPV0006_an_option_the_backing_type_cannot_use(string backing, string options, string message)
    {
        var run = Run("[PrimitiveFormat(" + options + ")] internal readonly partial struct Id : IPrimitiveValue<Id, " + backing + ">;");
        run.Ids().Should().Equal("YFPV0006");
        run.Messages("YFPV0006").Single().Should().Contain(message);
        run.Sources.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""
        [PrimitiveFormat(Prefix = "K")]
        internal readonly struct Key : IPrimitiveValue<Key, int>
        {
            private readonly int _v;
            private Key(int v) => _v = v;
            public int Value => _v;
            public static Key From(int value) => new(value);
            public bool Equals(Key o) => _v == o._v;
            public override bool Equals(object? o) => o is Key k && Equals(k);
            public override int GetHashCode() => _v;
            public static bool operator ==(Key a, Key b) => a.Equals(b);
            public static bool operator !=(Key a, Key b) => !a.Equals(b);
            public string ToString(string? f, IFormatProvider? p) => _v.ToString(f, p);
            public bool TryFormat(Span<char> d, out int n, ReadOnlySpan<char> f, IFormatProvider? p) => _v.TryFormat(d, out n, f, p);
            public static Key Parse(string s, IFormatProvider? p) => new(int.Parse(s, p));
            public static Key Parse(ReadOnlySpan<char> s, IFormatProvider? p) => new(int.Parse(s, p));
            public static bool TryParse(string? s, IFormatProvider? p, out Key r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
            public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? p, out Key r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
        }
        """)]
    [InlineData("""
        [PrimitiveFormat]
        internal readonly partial struct Key : IPrimitiveValue<Key, int>
        {
            private readonly int _v;
            private Key(int v) => _v = v;
            public int Value => _v;
            public static Key From(int value) => new(value);
            public bool Equals(Key o) => _v == o._v;
            public override bool Equals(object? o) => o is Key k && Equals(k);
            public override int GetHashCode() => _v;
            public static bool operator ==(Key a, Key b) => a.Equals(b);
            public static bool operator !=(Key a, Key b) => !a.Equals(b);
            public string ToString(string? f, IFormatProvider? p) => _v.ToString(f, p);
            public bool TryFormat(Span<char> d, out int n, ReadOnlySpan<char> f, IFormatProvider? p) => _v.TryFormat(d, out n, f, p);
            public static Key Parse(string s, IFormatProvider? p) => new(int.Parse(s, p));
            public static Key Parse(ReadOnlySpan<char> s, IFormatProvider? p) => new(int.Parse(s, p));
            public static bool TryParse(string? s, IFormatProvider? p, out Key r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
            public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? p, out Key r) { var ok = int.TryParse(s, p, out var v); r = new(v); return ok; }
        }
        """)]
    public void YFPV0006_the_attribute_on_a_hand_written_implementer(string source)
    {
        var run = Run(source);
        run.Ids().Should().Equal("YFPV0006");
        run.Messages("YFPV0006").Single().Should().Contain("hand-written");
        run.Sources.Should().BeEmpty();
    }

    [Fact]
    public void YFPV0003_canonical_bytes_of_a_value_that_ignores_case()
    {
        var run = Run("[PrimitiveFormat(IgnoreCase = true)] internal readonly partial struct Code : IPrimitiveValue<Code, string>, ICanonicalValue<Code> { public const int MaxLength = 8; }");
        run.Ids().Should().Equal("YFPV0003");
        run.Messages("YFPV0003").Single().Should().Contain("IgnoreCase").And.Contain("Normalize");
    }

    [Theory]
    [InlineData("private static bool IsValid(int value) => value > 0;", "IsValid", "static bool IPrimitiveValue<Id, int>.IsValid(int value)")]
    [InlineData("internal static bool IsValid(int value) => value > 0;", "IsValid", "static bool")]
    [InlineData("private static int Normalize(int value) => Math.Abs(value);", "Normalize", "static int IPrimitiveValue<Id, int>.Normalize(int value)")]
    [InlineData("public static bool IsValid(int value, int limit) => value < limit; private static bool IsValid(int value) => true;", "IsValid", "static bool")]
    public void YFPV0007_a_check_by_name_is_never_called(string member, string name, string fix)
    {
        var run = Run("internal readonly partial struct Id : IPrimitiveValue<Id, int> { " + member + " }");
        run.Ids().Should().Equal("YFPV0007");
        run.Messages("YFPV0007").Single().Should().Contain(name + "(int)").And.Contain(fix);
        run.Sources.Should().HaveCount(1, "a warning: the value is still written");
        run.GeneratorDiagnostics.Single().Severity.Should().Be(DiagnosticSeverity.Warning);
    }

    [Theory]
    [InlineData("static bool IPrimitiveValue<Id, int>.IsValid(int value) => value > 0;")]
    [InlineData("public static bool IsValid(int value) => value > 0;")]
    [InlineData("static int IPrimitiveValue<Id, int>.Normalize(int value) => value;")]
    [InlineData("public static bool IsValid(string text) => text.Length > 0; private static bool Normalize(long value) => true;")]
    public void YFPV0007_not_for_the_marker_member_or_another_parameter_type(string member)
    {
        var run = Run("internal readonly partial struct Id : IPrimitiveValue<Id, int> { " + member + " }");
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
    }

    [Fact]
    public void TryParse_overloads_the_declaration_writes_are_not_written_again()
    {
        var run = Run("""
            internal readonly partial struct Id : IPrimitiveValue<Id, int>, IUtf8SpanParsable<Id>
            {
                public static bool TryParse(string? s, out Id result) { result = default; return false; }
                public static bool TryParse(ReadOnlySpan<char> s, out Id result) { result = default; return false; }
                public static bool TryParse(ReadOnlySpan<byte> utf8Text, out Id result) { result = default; return false; }
            }
            """);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
    }

    [Fact]
    public void Every_backing_type_but_bool_compiles_with_a_prefix()
    {
        var types = new[] { "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong", "decimal", "Guid", "DateOnly", "string" };
        var source = string.Join("\n", types.Select((t, i) =>
            "[PrimitiveFormat(Prefix = \"P_\")] internal readonly partial struct P" + i + " : IPrimitiveValue<P" + i + ", " + t + ">, IComparable<P" + i + ">, IValueObject, IUtf8SpanFormattable, IUtf8SpanParsable<P" + i + ">;"));
        source += "\n" + string.Join("\n", types.Take(8).Select((t, i) =>
            "[PrimitiveFormat(Prefix = \"H\\\\\\\"\", Style = PrimitiveTextStyle.Hex, Digits = 2)] internal readonly partial struct H" + i + " : IPrimitiveValue<H" + i + ", " + t + ">, IUtf8SpanFormattable, IUtf8SpanParsable<H" + i + ">;"));
        var run = Run(source);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Sources.Should().HaveCount(types.Length + 8);
    }

    private static string Storage(string backing) => backing switch
    {
        "bool" => "Bool",
        "ulong" or "decimal" => "Decimal",
        "Guid" => "Guid",
        "DateOnly" => "Date",
        "string" => "Text",
        _ => "Int64",
    };
}
