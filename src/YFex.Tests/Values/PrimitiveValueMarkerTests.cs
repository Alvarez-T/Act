using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using YFex.Diagnostics;
using YFex.Privacy;

namespace YFex.Tests.Values;

/// <summary>VO-P1: the core marker over hand-written implementers (no generator yet).</summary>
public sealed class PrimitiveValueMarkerTests
{
    [Fact]
    public void From_round_trips_through_Value()
    {
        ShelfCode.From(" a12 ").Value.Should().Be("A12");
        ShelfCode.From("A12").Should().Be(ShelfCode.From(" a12 "));
    }

    [Fact]
    public void Generic_code_reaches_the_type_through_the_marker()
    {
        ReadBack<ShelfCode, string>(" b7").Should().Be("B7");
        IsValid<ShelfCode, string>("B 7").Should().BeFalse();
        IsValid<ShelfCode, string>("B7").Should().BeTrue();
        Normalize<ShelfCode, string>(" b7 ").Should().Be("B7");
    }

    [Fact]
    public void Defaults_accept_and_keep_every_value()
    {
        IsValid<Bin, int>(-5).Should().BeTrue();
        Normalize<Bin, int>(-5).Should().Be(-5);
        ReadBack<Bin, int>(42).Should().Be(42);
    }

    [Fact]
    public void From_refuses_an_invalid_value_without_naming_it()
    {
        Action act = () => ShelfCode.From("no way");
        act.Should().Throw<ArgumentException>().Which.Message.Should().Contain(nameof(ShelfCode)).And.NotContain("no way");
    }

    [Fact]
    public void Logs_through_the_marker_default_as_formatted_text()
    {
        Span<byte> buffer = stackalloc byte[256];
        var w = new LogWriter(buffer);
        w.Write(0, ShelfCode.From("c3"));
        w.Write(1, Bin.From(42));

        var r = new LogFieldReader(w.Written);
        r.TryRead(out LogField code).Should().BeTrue();
        code.Kind.Should().Be(LogValueKind.Text);
        code.GetText(out _).ToString().Should().Be("C3");
        r.TryRead(out LogField bin).Should().BeTrue();
        bin.Field.Should().Be(1);
        bin.GetText(out _).ToString().Should().Be("42");
    }

    [Fact]
    public void A_sensitive_type_logs_as_omitted()
    {
        Span<byte> buffer = stackalloc byte[64];
        var w = new LogWriter(buffer);
        w.Write(0, Badge.From(1234));

        var r = new LogFieldReader(w.Written);
        r.TryRead(out LogField entry).Should().BeTrue();
        entry.Kind.Should().Be(LogValueKind.Omitted);
        entry.GetOmission().Should().Be(LogOmission.Sensitive);
    }

    private static T ReadBack<TSelf, T>(T stored) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
        => TSelf.From(stored).Value;

    private static bool IsValid<TSelf, T>(T value) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
        => TSelf.IsValid(value);

    private static T Normalize<TSelf, T>(T value) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
        => TSelf.Normalize(value);

    /// <summary>String-backed, with its own normal form and check.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(PrimitiveValueJsonConverter<ShelfCode, string>))]
    internal readonly struct ShelfCode : IPrimitiveValue<ShelfCode, string>
    {
        private readonly string? _value;
        private ShelfCode(string value) => _value = value;

        public string Value => _value ?? "";

        public static ShelfCode From(string value)
        {
            string normal = Normalize(value);
            return IsValid(normal) ? new ShelfCode(normal) : throw new ArgumentException($"Not a valid {nameof(ShelfCode)}.", nameof(value));
        }

        private static string Normalize(string value) => value.Trim().ToUpperInvariant();
        private static bool IsValid(string value) => value.Length > 0 && !value.Contains(' ');
        static string IPrimitiveValue<ShelfCode, string>.Normalize(string value) => Normalize(value);
        static bool IPrimitiveValue<ShelfCode, string>.IsValid(string value) => IsValid(value);

        public bool Equals(ShelfCode other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object? obj) => obj is ShelfCode other && Equals(other);
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
        public static bool operator ==(ShelfCode left, ShelfCode right) => left.Equals(right);
        public static bool operator !=(ShelfCode left, ShelfCode right) => !left.Equals(right);

        public override string ToString() => Value;
        public string ToString(string? format, IFormatProvider? formatProvider) => Value;
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        {
            charsWritten = Value.TryCopyTo(destination) ? Value.Length : 0;
            return charsWritten == Value.Length;
        }

        public static ShelfCode Parse(string s, IFormatProvider? provider) => From(s);
        public static ShelfCode Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => From(s.ToString());
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ShelfCode result)
            => TryParse(s.AsSpan(), provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ShelfCode result)
        {
            string normal = Normalize(s.ToString());
            result = IsValid(normal) ? new ShelfCode(normal) : default;
            return IsValid(normal);
        }
    }

    /// <summary>Integer-backed, marker defaults only.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(PrimitiveValueJsonConverter<Bin, int>))]
    internal readonly record struct Bin(int Value) : IPrimitiveValue<Bin, int>
    {
        public static Bin From(int value) => new(value);
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
        public string ToString(string? format, IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
            => Value.TryFormat(destination, out charsWritten, format, provider);
        public static Bin Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static Bin Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Bin result)
            => TryParse(s.AsSpan(), provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Bin result)
        {
            bool ok = int.TryParse(s, provider, out int value);
            result = new Bin(value);
            return ok;
        }
    }

    /// <summary>Personal data: the marker's log default must not write it.</summary>
    [Sensitive(DataSensitivity.PersonalIdentifier)]
    private readonly record struct Badge(int Value) : IPrimitiveValue<Badge, int>
    {
        public static Badge From(int value) => new(value);
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
        public string ToString(string? format, IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
            => Value.TryFormat(destination, out charsWritten, format, provider);
        public static Badge Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static Badge Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(int.Parse(s, provider));
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Badge result)
            => TryParse(s.AsSpan(), provider, out result);
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Badge result)
        {
            bool ok = int.TryParse(s, provider, out int value);
            result = new Badge(value);
            return ok;
        }
    }
}
