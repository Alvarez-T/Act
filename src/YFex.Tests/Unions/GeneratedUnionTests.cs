using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace YFex.Tests.Unions;

/// <summary>Unions UN-P1: a generated union behaves like its hand-written twin, stores without boxing, and reads and writes JSON.</summary>
public sealed class GeneratedUnionTests
{
    public static TheoryData<int> ShapeSamples => [0, 1, 2];

    private static (Shape Generated, HandShape Hand) Sample(int which) => which switch
    {
        1 => (new Point(1, 2), new HandShape(new Point(1, 2))),
        2 => (7, new HandShape(7)),
        _ => (default, default),
    };

    [Theory]
    [MemberData(nameof(ShapeSamples))]
    public void Generated_and_hand_written_twin_match_the_same_way(int which)
    {
        var (generated, hand) = Sample(which);

        Describe.Of(generated).Should().Be(Describe.Of(hand));
        generated.HasValue.Should().Be(hand.HasValue);
        generated.Value.Should().Be(hand.Value);
        (generated is Point).Should().Be(hand is Point);
        (generated is int).Should().Be(hand is int);
        generated.ToString().Should().Be(hand.ToString());
    }

    [Theory]
    [MemberData(nameof(ShapeSamples))]
    public void Generated_and_hand_written_twin_write_the_same_JSON(int which)
    {
        var (generated, hand) = Sample(which);
        var options = JsonSerializerOptions.Default;

        var json = JsonSerializer.Serialize(generated, options);

        json.Should().Be(JsonSerializer.Serialize(hand, options));
        JsonSerializer.Deserialize<Shape>(json, options).Should().Be(generated);
    }

    [Fact]
    public void Default_holds_no_case_and_the_switch_takes_the_null_arm()
    {
        Verdict verdict = default;

        verdict.HasValue.Should().BeFalse();
        verdict.Value.Should().BeNull();
        Describe.Of(verdict).Should().Be("undecided");
        Describe.Of(new Verdict(new Denied("late"))).Should().Be("late");
    }

    [Fact]
    public void Default_of_a_union_with_a_default_case_is_that_case()
    {
        Amount amount = default;

        amount.HasValue.Should().BeTrue();
        amount.TryGetValue(out NoAmount _).Should().BeTrue();
        amount.Value.Should().Be(new NoAmount());
        (amount is NoAmount).Should().BeTrue();
        Describe.Of(amount).Should().Be("none");
        Describe.Of(new Amount(5)).Should().Be("5");
        Describe.Of(new Amount("five")).Should().Be("five");
        new Amount(new NoAmount()).Should().Be(amount);
    }

    [Fact]
    public void Equality_compares_case_and_value()
    {
        Shape a = new Point(1, 2);
        Shape same = new Point(1, 2);
        Shape other = new Point(2, 1);
        Shape number = 3;

        (a == same).Should().BeTrue();
        a.GetHashCode().Should().Be(same.GetHashCode());
        (a != other).Should().BeTrue();
        a.Equals(number).Should().BeFalse();
        default(Shape).Should().Be(default(Shape));
        a.Equals((object)same).Should().BeTrue();
        new Verdict(new Denied("x")).Should().Be(new Verdict(new Denied("x")), "records compare by value");
        new Verdict(new Denied("x")).Should().NotBe(new Verdict(new Allowed()));
    }

    [Fact]
    public void A_null_reference_case_is_refused()
    {
        var create = () => new Verdict((Denied)null!);

        create.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Reference_cases_share_one_field_and_value_cases_have_their_own()
    {
        var verdict = typeof(Verdict).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var shape = typeof(Shape).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        verdict.Select(f => f.FieldType).Should().BeEquivalentTo([typeof(object), typeof(byte)], "Allowed is an empty struct: nothing is stored for it");
        shape.Select(f => f.FieldType).Should().BeEquivalentTo([typeof(Point), typeof(int), typeof(byte)]);
    }

    [Fact]
    public void Construction_and_matching_allocate_nothing()
    {
        var denied = new Denied("late");
        long sum = 0;
        for (var i = 0; i < 20_000; i++) sum += Work(i, denied);   // tier-0 JIT allocates: warm up first

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10_000; i++) sum += Work(i, denied);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        allocated.Should().Be(0);
        sum.Should().NotBe(0);
    }

    private static long Work(int i, Denied denied)
    {
        Shape shape = (i & 1) == 0 ? new Shape(new Point(i, 1)) : new Shape(i);
        Verdict verdict = (i & 1) == 0 ? new Verdict(new Allowed()) : new Verdict(denied);
        Amount amount = (i & 2) == 0 ? new Amount(i) : default;
        long result = shape switch { Point p => p.X, int n => n, null => 0 };
        result += verdict switch { Allowed => 1, Denied d => d.Reason.Length, null => 0 };
        result += amount switch { NoAmount => 1, int n => n, string s => s.Length };
        if (shape.TryGetValue(out Point point)) result += point.Y;
        if (shape == new Shape(i)) result++;
        result += shape.GetHashCode() & 1;
        return result;
    }

    [Theory]
    [InlineData("null", "none")]
    [InlineData("5", "5")]
    [InlineData("\"five\"", "five")]
    public void Default_case_reads_from_null_by_reflection(string json, string expected)
    {
        var amount = JsonSerializer.Deserialize<Amount>(json, JsonSerializerOptions.Default);

        Describe.Of(amount).Should().Be(expected);
        JsonSerializer.Serialize(amount, JsonSerializerOptions.Default).Should().Be(json);
    }

    [Fact]
    public void Default_case_with_a_converter_and_an_object_case_read_by_reflection()
    {
        // The built-in classifier refuses this union: AnySeller's converter could read any kind (unions 01 §5).
        var options = JsonSerializerOptions.Default;

        JsonSerializer.Serialize(default(Seller), options).Should().Be("null");
        JsonSerializer.Serialize(new Seller(new SellerName("Ana")), options).Should().Be("""{"Name":"Ana"}""");
        JsonSerializer.Deserialize<Seller>("null", options).TryGetValue(out AnySeller _).Should().BeTrue();
        JsonSerializer.Deserialize<Seller>("""{"Name":"Ana"}""", options).Should().Be(new Seller(new SellerName("Ana")));
    }

    [Fact]
    public void A_JSON_kind_no_case_reads_fails_clearly()
    {
        var read = () => JsonSerializer.Deserialize<Seller>("5", JsonSerializerOptions.Default);

        read.Should().Throw<JsonException>().WithMessage("*No case of union*Seller*Number*");
    }

    private static readonly JsonSerializerOptions s_combined = new()
    {
        TypeInfoResolver = JsonTypeInfoResolver.Combine(YFex.Tests.GeneratedUnions.Default, UnionJsonContext.Default),
    };

    public static TheoryData<string> Orders =>
    [
        """{"Shape":{"X":1,"Y":2},"Amount":5,"Seller":{"Name":"Ana"}}""",
        """{"Shape":7,"Amount":"five","Seller":null}""",
        """{"Shape":null,"Amount":null,"Seller":null}""",
    ];

    [Theory]
    [MemberData(nameof(Orders))]
    public void Source_generated_context_with_GeneratedUnions_round_trips(string json)
    {
        var info = (JsonTypeInfo<Order>)s_combined.GetTypeInfo(typeof(Order));

        var order = JsonSerializer.Deserialize(json, info)!;

        JsonSerializer.Serialize(order, info).Should().Be(json);
        JsonSerializer.Serialize(order, JsonSerializerOptions.Default).Should().Be(json, "reflection and the resolver agree");
    }

    [Fact]
    public void Source_generated_context_alone_sees_a_plain_object()
    {
        // Why GeneratedUnions exists (unions 01 §8): the JSON source generator never sees generated code.
        UnionJsonContext.Default.GetTypeInfo(typeof(Shape))!.Kind.Should().Be(JsonTypeInfoKind.Object);
        UnionJsonContext.Default.HandShape.Kind.Should().Be(JsonTypeInfoKind.Union, "a hand-written union is visible to it");
        s_combined.GetTypeInfo(typeof(Shape)).Kind.Should().Be(JsonTypeInfoKind.Union);
    }

    public static TheoryData<string> Places => ["""{"X":1,"Y":2}""", """{"Name":"Ana"}""", "null"];

    [Theory]
    [MemberData(nameof(Places))]
    public void Library_marker_classifier_reads_both_object_cases(string json)
    {
        // Reflection reads the generated [JsonUnion]; the context goes through GeneratedUnions' new PlaceClassifier().
        var info = (JsonTypeInfo<Place>)s_combined.GetTypeInfo(typeof(Place));

        var byReflection = JsonSerializer.Deserialize<Place>(json, JsonSerializerOptions.Default);
        var byResolver = JsonSerializer.Deserialize(json, info);

        byResolver.Should().Be(byReflection);
        JsonSerializer.Serialize(byResolver, info).Should().Be(json);
        JsonSerializer.Serialize(byReflection, JsonSerializerOptions.Default).Should().Be(json);
        var expected = json switch
        {
            "null" => default(Place),
            _ when json.Contains("Name", StringComparison.Ordinal) => new Place(new SellerName("Ana")),
            _ => new Place(new Point(1, 2)),
        };
        byResolver.Should().Be(expected);
    }
}
