using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using YFex.Filters;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Tests.Filters;

/// <summary>A field that takes an amount range or chosen amounts (filters ⚑FL11).</summary>
public readonly partial struct AmountFilter : IFilterUnion<ValueRange<int>, ValueSet<int>>;

/// <summary>A name searched as text or picked from a list.</summary>
public readonly partial struct NameFilter : IFilterUnion<TextMatch, ValueSet<string>>;

/// <summary>Days as a range; a bare date string reads as exactly that day.</summary>
public readonly partial struct DayFilter : IFilterUnion<ValueRange<DateOnly>, ValueSet<int>>;

public sealed record FilterSearch
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public AmountFilter Amount { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public NameFilter Name { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public DayFilter Day { get; init; }
}

/// <summary>The case types only: the unions come from <c>GeneratedUnions</c> (unions ⚑UN9).</summary>
[JsonSerializable(typeof(FilterSearch))]
[JsonSerializable(typeof(NoFilter))]
[JsonSerializable(typeof(ValueRange<int>))]
[JsonSerializable(typeof(ValueSet<int>))]
[JsonSerializable(typeof(TextMatch))]
[JsonSerializable(typeof(ValueSet<string>))]
[JsonSerializable(typeof(ValueRange<DateOnly>))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(DateOnly))]
public partial class FilterUnionJsonContext : JsonSerializerContext;

/// <summary>
/// Filter unions (filters ⚑FL11, ⚑FL101; unions ⚑UN19): <see cref="NoFilter"/> as the default case, the classifier the
/// union generator writes from the filter types' JSON shapes, and <see cref="IContextualFilter{TSelf, TContext, TResolved}"/>.
/// </summary>
public class FilterUnionTests
{
    private static readonly JsonSerializerOptions s_reflection = JsonSerializerOptions.Default;

    private static readonly JsonSerializerOptions s_generated = new()
    {
        TypeInfoResolver = JsonTypeInfoResolver.Combine(YFex.Tests.GeneratedUnions.Default, FilterUnionJsonContext.Default),
    };

    [Fact]
    public void Default_is_no_filter_and_a_switch_handles_it()
    {
        AmountFilter none = default;

        none.TryGetValue(out NoFilter _).Should().BeTrue();
        Describe(none).Should().Be("none");
        Describe(ValueRange.AtLeast(5)).Should().Be("5..");
        Describe(ValueSet.In(1, 2)).Should().Be("1,2");
    }

    [Fact]
    public void Equality_is_by_case_and_value()
    {
        AmountFilter a = ValueRange.AtLeast(5);
        AmountFilter b = ValueRange.AtLeast(5);
        AmountFilter set = ValueSet.In(5);

        a.Should().Be(b);
        (a == set).Should().BeFalse();
        default(AmountFilter).Should().Be(new AmountFilter(new NoFilter()));
    }

    public static TheoryData<string, string> Reads => new()
    {
        { """{"Amount":5}""", "amount =5" },
        { """{"Amount":{">=":5}}""", "amount 5.." },
        { """{"Amount":{"\u003E=":5}}""", "amount 5.." },
        { """{"Amount":{"empty":true,"in":[1,2]}}""", "amount 1,2|empty" },
        { """{"Amount":[1,2]}""", "amount 1,2" },
        { """{"Amount":{"notIn":[3]}}""", "amount !3" },
        { """{"Amount":{"nothing":true}}""", "amount nothing" },
        { """{"Amount":null}""", "none" },
        { """{"Name":"silva"}""", "name silva" },
        { """{"Name":{"fold":"exact","contains":"Silva"}}""", "name Silva:exact" },
        { """{"Name":["ana","bia"]}""", "name ana,bia" },
        { """{"Day":"2026-01-05"}""", "day =2026-01-05" },
        { """{"Day":{"between":["2026-01-01","2026-01-31"]}}""", "day 2026-01-01..2026-01-31" },
        { """{}""", "none" },
    };

    [Theory]
    [MemberData(nameof(Reads))]
    public void The_shape_classifier_picks_the_case(string json, string expected)
    {
        var info = (JsonTypeInfo<FilterSearch>)s_generated.GetTypeInfo(typeof(FilterSearch));

        var byResolver = JsonSerializer.Deserialize(json, info)!;
        var byReflection = JsonSerializer.Deserialize<FilterSearch>(json, s_reflection)!;

        Describe(byResolver).Should().Be(expected);
        byReflection.Should().Be(byResolver, "reflection reads the generated [JsonUnion], the context goes through GeneratedUnions");
    }

    [Theory]
    [MemberData(nameof(Reads))]
    public void Every_read_value_round_trips(string json, string expected)
    {
        _ = expected;
        var info = (JsonTypeInfo<FilterSearch>)s_generated.GetTypeInfo(typeof(FilterSearch));
        var search = JsonSerializer.Deserialize(json, info)!;

        var written = JsonSerializer.Serialize(search, info);

        JsonSerializer.Deserialize(written, info).Should().Be(search);
        JsonSerializer.Serialize(search, s_reflection).Should().Be(written);
    }

    [Fact]
    public void No_filter_is_left_out_or_written_null()
    {
        var info = (JsonTypeInfo<FilterSearch>)s_generated.GetTypeInfo(typeof(FilterSearch));

        JsonSerializer.Serialize(new FilterSearch(), info).Should().Be("{}");
        JsonSerializer.Serialize(default(AmountFilter), s_generated).Should().Be("null");
        JsonSerializer.Serialize(new FilterSearch { Amount = ValueRange.AtLeast(5) }, info).Should().Be("""{"Amount":{">=":5}}""");
    }

    [Fact]
    public void An_object_no_key_decides_goes_to_the_first_case_that_reads_objects()
    {
        // The range converter then reports the problem with its path (⚑FL85), as for a plain range field.
        var read = () => JsonSerializer.Deserialize<FilterSearch>("""{"Amount":{"weird":1}}""", s_generated);

        read.Should().Throw<FilterJsonException>()
            .Where(e => e.Problem == FilterProblem.Malformed && e.Message.Contains("weird", StringComparison.Ordinal));
    }

    [Fact]
    public void A_JSON_kind_no_case_reads_fails_clearly()
    {
        var read = () => JsonSerializer.Deserialize<FilterSearch>("""{"Amount":true}""", s_generated);

        read.Should().Throw<JsonException>().WithMessage("*No case of union*AmountFilter*True*");
    }

    [Fact]
    public void Construction_and_matching_allocate_nothing()
    {
        var sets = new[] { ValueSet.In(1, 2), ValueSet.NotIn(3) };
        long sum = 0;
        long allocated = -1;
        for (var round = 0; round < 30 && allocated != 0; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 20_000; i++) sum += Work(i, sets);
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (allocated != 0) Thread.Sleep(100);
        }

        allocated.Should().Be(0);
        sum.Should().NotBe(0);
    }

    private static long Work(int i, ValueSet<int>[] sets)
    {
        AmountFilter filter = (i % 3) switch
        {
            0 => default,
            1 => new AmountFilter(ValueRange.AtLeast(i)),
            _ => new AmountFilter(sets[i & 1]),
        };
        return filter switch
        {
            NoFilter => 1,
            ValueRange<int> range => range.Matches(i) ? 2 : 3,
            ValueSet<int> set => set.Matches(i & 3) ? 4 : 5,
        };
    }

    [Fact]
    public void NoFilter_is_one_empty_value()
    {
        var none = new NoFilter();

        none.Should().Be(default(NoFilter));
        (none == default).Should().BeTrue();
        none.IsEmpty.Should().BeTrue();
        none.ToString().Should().BeEmpty();
        JsonSerializer.Serialize(none, s_reflection).Should().Be("null");
        JsonSerializer.Deserialize<NoFilter>("null", s_reflection).Should().Be(none);
        var read = () => JsonSerializer.Deserialize<NoFilter>("{}", s_reflection);
        read.Should().Throw<FilterJsonException>().Where(e => e.Problem == FilterProblem.Malformed);
    }

    [Fact]
    public void A_contextual_filter_resolves_through_the_interface()
    {
        var today = new DateOnly(2026, 12, 8);

        ResolveAny<RecentDays, DateOnly, ValueRange<DateOnly>>(RecentDays.Last(7), today)
            .Should().Be(ValueRange.Between(new DateOnly(2026, 12, 2), today));
        ResolveAny<RecentDays, DateOnly, ValueRange<DateOnly>>(default, today).IsUnrestricted.Should().BeTrue();
        RecentDays.Parse("7", null).Should().Be(RecentDays.Last(7));
        RecentDays.Last(7).ToFilterSpec("Day")!.Operator.Should().Be(FilterOperator.Rule);
    }

    private static TResolved ResolveAny<TFilter, TContext, TResolved>(in TFilter filter, in TContext context)
        where TFilter : struct, IContextualFilter<TFilter, TContext, TResolved>
        => filter.Resolve(in context);

    private static string Describe(FilterSearch search)
    {
        if (search.Amount.TryGetValue(out NoFilter _) is false) return "amount " + Describe(search.Amount);
        if (search.Name.TryGetValue(out NoFilter _) is false) return "name " + search.Name;
        if (search.Day.TryGetValue(out NoFilter _) is false)
            return "day " + (search.Day.TryGetValue(out ValueRange<DateOnly> days) && days.HasLow && days.Low == days.High
                ? "=" + days.Low.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : search.Day.ToString());
        return "none";
    }

    private static string Describe(AmountFilter filter) => filter switch
    {
        NoFilter => "none",
        ValueRange<int> range when range.HasLow && range.HasHigh && range.Low == range.High && !range.AcceptsEmpty => "=" + range.Low,
        ValueRange<int> range => range.AllowsNothing ? "nothing" : range.ToString(),
        ValueSet<int> set => set.ToString(),
    };
}

/// <summary>
/// "The last N days up to the context's today": the smallest <see cref="IContextualFilter{TSelf, TContext, TResolved}"/>,
/// to show the interface is implementable and generic code can resolve through it. Text: the day count.
/// </summary>
[SuppressMessage("Design", "CA1067", Justification = "Equality is by the day count only.")]
public readonly struct RecentDays : IContextualFilter<RecentDays, DateOnly, ValueRange<DateOnly>>
{
    private readonly int _days;

    private RecentDays(int days) => _days = days;

    public static RecentDays Last(int days) => days > 0 ? new(days) : throw new ArgumentOutOfRangeException(nameof(days));

    public static RecentDays Unrestricted => default;

    public bool IsUnrestricted => _days == 0;

    public bool IsEmpty => IsUnrestricted;

    public ValueRange<DateOnly> Resolve(in DateOnly context)
        => IsUnrestricted ? default : ValueRange.Between(context.AddDays(1 - _days), context);

    public RecentDays Canonical() => this;

    public void AppendTo(ref StableHash64 hash) => hash.Append(_days);

    public FilterSpec? ToFilterSpec(string path)
        => IsUnrestricted ? null : new FilterSpec(path, FilterOperator.Rule) { Value = ToString() };

    public static bool TryFromFilterSpec(FilterSpec spec, out RecentDays result, out FilterProblem problem)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.Operator != FilterOperator.Rule)
        {
            result = default;
            problem = FilterProblem.NotSupported;
            return false;
        }
        return TryParse((spec.Value as string).AsSpan(), null, out result, out problem);
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RecentDays result, out FilterProblem problem)
    {
        if (s.IsWhiteSpace())
        {
            (result, problem) = (default, FilterProblem.None);
            return true;
        }
        if (int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var days) && days > 0)
        {
            (result, problem) = (new RecentDays(days), FilterProblem.None);
            return true;
        }
        (result, problem) = (default, FilterProblem.Malformed);
        return false;
    }

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RecentDays result) => TryParse(s, provider, out result, out _);

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out RecentDays result) => TryParse(s.AsSpan(), provider, out result);

    public static RecentDays Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new FormatException("Not a day count.");

    public static RecentDays Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out RecentDays result)
    {
        Span<char> chars = stackalloc char[16];
        var ok = Encoding.UTF8.TryGetChars(utf8Text, chars, out var written);
        result = default;
        return ok && TryParse(chars[..written], provider, out result);
    }

    public static RecentDays Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
        => TryParse(utf8Text, provider, out var result) ? result : throw new FormatException("Not a day count.");

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        if (IsUnrestricted)
        {
            charsWritten = 0;
            return true;
        }
        return _days.TryFormat(destination, out charsWritten, default, CultureInfo.InvariantCulture);
    }

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        if (IsUnrestricted)
        {
            bytesWritten = 0;
            return true;
        }
        return _days.TryFormat(utf8Destination, out bytesWritten, default, CultureInfo.InvariantCulture);
    }

    public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

    public override string ToString() => IsUnrestricted ? "" : _days.ToString(CultureInfo.InvariantCulture);

    public bool Equals(RecentDays other) => _days == other._days;

    public override bool Equals(object? obj) => obj is RecentDays other && Equals(other);

    public override int GetHashCode() => _days;
}
