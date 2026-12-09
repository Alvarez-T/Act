namespace YFex.Values.Generator.Tests;

/// <summary>YFPV0001–YFPV0004 (primitive values 01 §6) and the hand-written implementers the generator leaves alone (⚑VO22).</summary>
public sealed class DiagnosticTests
{
    private const string Usings = """
        using System;
        using System.Numerics;
        using System.Text.Json.Serialization;
        using YFex;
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
        source += "\ninternal readonly partial struct Tagged<TTag> : IPrimitiveValue<Tagged<TTag>, long>, IComparable<Tagged<TTag>>;";
        var run = Run(source);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        run.Sources.Should().HaveCount(types.Length + 1);
    }
}
