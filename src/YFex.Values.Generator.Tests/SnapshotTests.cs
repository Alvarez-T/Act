using System.Runtime.CompilerServices;

namespace YFex.Values.Generator.Tests;

/// <summary>
/// The generated code for the declarations of primitive values 01 §4–§5, compared with <c>Snapshots/*.cs</c>. Set
/// <c>YFEX_UPDATE_SNAPSHOTS=1</c> to rewrite them after a deliberate change, then review the diff.
/// </summary>
public sealed class SnapshotTests
{
    private const string Usings = """
        using System;
        using System.Numerics;
        using System.Text.Json.Serialization;
        using YFex;
        """;

    [Fact]
    public void Int_id_with_comparison_and_empty_value() => Verify("IntId", "Shop.CustomerId.PrimitiveValue.g.cs", """
        namespace Shop;
        [JsonConverter(typeof(PrimitiveValueJsonConverter<CustomerId, int>))]
        public readonly partial struct CustomerId : IPrimitiveValue<CustomerId, int>, IComparable<CustomerId>, IValueObject
        {
            static bool IPrimitiveValue<CustomerId, int>.IsValid(int value) => value >= 0;
        }
        """);

    [Fact]
    public void String_identity_with_max_length_and_utf8() => Verify("StringIdentity", "Shop.Sku.PrimitiveValue.g.cs", """
        namespace Shop;
        [JsonConverter(typeof(PrimitiveValueJsonConverter<Sku, string>))]
        public readonly partial struct Sku : IPrimitiveValue<Sku, string>, IComparable<Sku>, IValueObject,
            IUtf8SpanFormattable, IUtf8SpanParsable<Sku>
        {
            public const int MaxLength = 16;
            static string IPrimitiveValue<Sku, string>.Normalize(string value) => value.Trim();
        }
        """);

    [Fact]
    public void Guid_id_with_utf8() => Verify("GuidId", "Shop.OrderId.PrimitiveValue.g.cs", """
        namespace Shop;
        internal readonly partial struct OrderId : IPrimitiveValue<OrderId, Guid>, IUtf8SpanFormattable, IUtf8SpanParsable<OrderId>;
        """);

    [Fact]
    public void Decimal_measure_with_arithmetic() => Verify("DecimalMeasure", "Shop.Weight.PrimitiveValue.g.cs", """
        namespace Shop;
        internal readonly partial struct Weight : IPrimitiveValue<Weight, decimal>, IComparable<Weight>,
            IAdditionOperators<Weight, Weight, Weight>, ISubtractionOperators<Weight, Weight, Weight>,
            IMultiplyOperators<Weight, decimal, Weight>, IDivisionOperators<Weight, decimal, Weight>,
            IUnaryNegationOperators<Weight, Weight>, IAdditiveIdentity<Weight, Weight>;
        """);

    [Fact]
    public void Date_and_bool_values() => Verify("DateOnly", "Shop.Day.PrimitiveValue.g.cs", """
        namespace Shop;
        internal readonly partial struct Day : IPrimitiveValue<Day, DateOnly>, IUtf8SpanParsable<Day>;
        internal readonly partial struct Enabled : IPrimitiveValue<Enabled, bool>;
        """);

    [Fact]
    public void Nested_value_with_hand_written_members() => Verify("NestedHandWritten", "Shop.Catalog.ShortKey.PrimitiveValue.g.cs", """
        namespace Shop;
        public static partial class Catalog
        {
            internal readonly partial struct ShortKey : IPrimitiveValue<ShortKey, Guid>
            {
                public override string ToString() => Value.ToString("N")[..8];
                public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
                    => Value.TryFormat(destination, out charsWritten, "N");
            }
        }
        """);

    [Fact]
    public void Sensitive_value_logs_through_the_mask() => Verify("Sensitive", "Shop.Nickname.PrimitiveValue.g.cs", """
        namespace Shop;
        using YFex.Privacy;
        [Sensitive(DataSensitivity.Personal)]
        internal readonly partial struct Nickname : IPrimitiveValue<Nickname, string>, IClassifiedData<Nickname>
        {
            // Stands in for the YFex.Privacy generator's output.
            public static DataClassification Classification => new(DataSensitivity.Personal, DataCategory.None);
            public static int MaxMaskedLength => 8;
            public static bool TryWriteMasked(in Nickname value, Span<char> destination, out int written) => Masks.TryWriteHidden(destination, out written);
        }
        """);

    [Fact]
    public void Guid_id_with_new_canonical_and_raw() => Verify("GuidNewId", "Shop.OrderId.PrimitiveValue.g.cs", """
        namespace Shop;
        using YFex.Canonical;
        [JsonConverter(typeof(PrimitiveValueJsonConverter<OrderId, Guid>))]
        public readonly partial struct OrderId : IPrimitiveValue<OrderId, Guid>, INewId<OrderId>, ICanonicalValue<OrderId>, IRawValue<OrderId>
        {
            public static RawType RawType { get; } = RawType.Define<OrderId>("order-id", ValueKind.Guid, RawType.SpanFormatter<OrderId>());
        }
        """);

    [Fact]
    public void Int_code_with_canonical_and_raw() => Verify("IntCanonicalRaw", "Shop.StoreNumber.PrimitiveValue.g.cs", """
        namespace Shop;
        using YFex.Canonical;
        internal readonly partial struct StoreNumber : IPrimitiveValue<StoreNumber, int>, ICanonicalValue<StoreNumber>, IRawValue<StoreNumber>
        {
            public static RawType RawType { get; } = RawType.Define<StoreNumber>("store-number", ValueKind.Int64);
            static bool IPrimitiveValue<StoreNumber, int>.IsValid(int value) => value > 0;
        }
        """);

    [Fact]
    public void String_code_with_canonical_and_raw() => Verify("StringCanonicalRaw", "Shop.Sku.PrimitiveValue.g.cs", """
        namespace Shop;
        using YFex.Canonical;
        internal readonly partial struct Sku : IPrimitiveValue<Sku, string>, IValueObject, ICanonicalValue<Sku>, IRawValue<Sku>
        {
            public const int MaxLength = 16;
            public static RawType RawType { get; } = RawType.Define<Sku>("sku", ValueKind.Text);
        }
        """);

    [Fact]
    public void Decimal_with_canonical_and_raw() => Verify("DecimalCanonicalRaw", "Shop.Rate.PrimitiveValue.g.cs", """
        namespace Shop;
        using YFex.Canonical;
        internal readonly partial struct Rate : IPrimitiveValue<Rate, decimal>, ICanonicalValue<Rate>, IRawValue<Rate>
        {
            public static RawType RawType { get; } = RawType.Define<Rate>("rate", ValueKind.Decimal);
        }
        """);

    private static void Verify(string name, string hint, string declaration, [CallerFilePath] string testFile = "")
    {
        var run = GeneratorHarness.Run(Usings + "\n" + declaration);
        run.GeneratorDiagnostics.Should().BeEmpty();
        run.CompileProblems.Should().BeEmpty();
        var actual = run.Source(hint);

        var snapshot = Path.Combine(Path.GetDirectoryName(testFile)!, "Snapshots", name + ".cs");
        if (Environment.GetEnvironmentVariable("YFEX_UPDATE_SNAPSHOTS") == "1")
        {
            File.WriteAllText(snapshot, actual);
            return;
        }
        File.Exists(snapshot).Should().BeTrue("snapshot {0} exists; run with YFEX_UPDATE_SNAPSHOTS=1 to create it", snapshot);
        var expected = File.ReadAllText(snapshot).ReplaceLineEndings("\n");
        actual.Should().Be(expected);
    }
}
