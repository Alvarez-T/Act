using System.Globalization;
using System.Text;
using System.Text.Json;
using YFex.Filters;
using YFex.Primitives.Collections;

namespace YFex.Tests.Filters;

/// <summary>
/// What spans the four filter types (filters FL-P1 step 6a): one empties JSON, problems with their path (⚑FL85), the
/// <c>FilterSpec</c> mapping (⚑FL88), the generic <c>TryParse</c> and in-memory <c>Where</c>.
/// </summary>
public class FilterConsistencyTests
{
    public enum Status { Open, Paid, Canceled }

    public sealed record Search(
        ValueRange<decimal> Total = default,
        ValueRange<Money> Amount = default,
        ValueSet<int> Store = default,
        ValueSet<Status> Status = default,
        TextMatch Customer = default,
        EmptyMatch Attachment = default);

    private static readonly ValueRange<decimal>[] Ranges =
    [
        default, ValueRange.Exactly(5m), ValueRange.AtLeast(1m), ValueRange.Above(1m), ValueRange.AtMost(9m), ValueRange.Below(9m),
        ValueRange.Between(1m, 9m), ValueRange.From(1m).Until(9m), ValueRange.Above(1m).AtMost(9m), ValueRange.AtLeast(1m).OrEmpty(),
        ValueRange.Exactly(5m).OrEmpty(), Filter.Empty, Filter.NotEmpty, ValueRange<decimal>.Nothing,
    ];

    private static readonly ValueSet<Status>[] Sets =
    [
        default, ValueSet.In(Status.Open), ValueSet.In(Status.Open, Status.Paid), ValueSet.In(Status.Paid).OrEmpty(),
        ValueSet.NotIn(Status.Canceled), ValueSet.NotIn(Status.Canceled).OrEmpty(), ValueSet.NotIn(Status.Open, Status.Paid),
        Filter.Empty, Filter.NotEmpty, ValueSet<Status>.Nothing,
    ];

    private static readonly TextMatch[] Texts =
    [
        default, TextMatch.Contains("silva"), TextMatch.StartsWith("NF"), TextMatch.EqualTo("São Paulo"), TextMatch.EndsWith("ltda"),
        TextMatch.Words("joão silva"), TextMatch.Contains("x", TextFold.Exact), TextMatch.StartsWith("a", TextFold.IgnoreCase),
        !TextMatch.Contains("teste"), TextMatch.Contains("silva").OrEmpty(), Filter.Empty, Filter.NotEmpty, TextMatch.Nothing,
    ];

    private static readonly EmptyMatch[] Presences = [EmptyMatch.Any, EmptyMatch.Empty, EmptyMatch.NotEmpty, EmptyMatch.Nothing];

    [Fact]
    public void Text_utf8_and_json_round_trip_for_every_type()
    {
        foreach (var range in Ranges) RoundTrip<ValueRange<decimal>, decimal>(range);
        foreach (var set in Sets) RoundTrip<ValueSet<Status>, Status>(set);
        foreach (var text in Texts) RoundTrip<TextMatch, string>(text);
        foreach (var presence in Presences)
        {
            Assert.Equal(presence, EmptyMatch.Parse(presence.ToString(), null));
            Assert.Equal(presence, JsonSerializer.Deserialize<EmptyMatch>(JsonSerializer.Serialize(presence)));
        }
    }

    private static void RoundTrip<TFilter, TValue>(TFilter filter) where TFilter : struct, IFilter<TFilter, TValue>
    {
        var text = filter.ToString(null, CultureInfo.InvariantCulture);
        Assert.True(TFilter.TryParse(text, CultureInfo.InvariantCulture, out var parsed, out var problem), text);
        Assert.Equal(FilterProblem.None, problem);
        Assert.Equal(filter, parsed);

        Span<byte> utf8 = stackalloc byte[512];
        Assert.True(filter.TryFormat(utf8, out var written, default, null));
        Assert.Equal(text, Encoding.UTF8.GetString(utf8[..written]));
        Assert.Equal(filter, TFilter.Parse(utf8[..written], null));

        Assert.Equal(filter, JsonSerializer.Deserialize<TFilter>(JsonSerializer.Serialize(filter)));
    }

    public static TheoryData<int, string> EmptiesJson => new()
    {
        { 0, "null" },
        { 1, """{"empty":"only"}""" },
        { 2, """{"empty":false}""" },
        { 3, """{"nothing":true}""" },
    };

    // ⚑FL89: a shortcut converted from EmptyMatch writes the same JSON in every type, and each reads what EmptyMatch writes.
    [Theory]
    [MemberData(nameof(EmptiesJson))]
    public void Every_type_writes_and_reads_the_same_empties_json(int which, string json)
    {
        var presence = Presences[which];
        Assert.Equal(json, JsonSerializer.Serialize(presence));
        Assert.Equal(json, JsonSerializer.Serialize((ValueRange<decimal>)presence));
        Assert.Equal(json, JsonSerializer.Serialize((ValueSet<Status>)presence));
        Assert.Equal(json, JsonSerializer.Serialize((TextMatch)presence));
        Assert.Equal((ValueRange<decimal>)presence, JsonSerializer.Deserialize<ValueRange<decimal>>(json));
        Assert.Equal((ValueSet<Status>)presence, JsonSerializer.Deserialize<ValueSet<Status>>(json));
        Assert.Equal((TextMatch)presence, JsonSerializer.Deserialize<TextMatch>(json));
    }

    [Fact]
    public void Operator_keys_are_written_as_spelled_whatever_the_encoder()
    {
        Assert.Equal("""{">=":1,"<":9}""", JsonSerializer.Serialize(ValueRange.From(1m).Until(9m)));
        Assert.Equal("""{">":1,"<=":9}""", JsonSerializer.Serialize(ValueRange.Above(1m).AtMost(9m)));
        Assert.Equal("""{"==":5,"empty":true}""", JsonSerializer.Serialize(ValueRange.Exactly(5m).OrEmpty()));
        Assert.Equal(ValueRange.From(1m).Until(9m), JsonSerializer.Deserialize<ValueRange<decimal>>("""{">=":1,"<":9}"""));
    }

    public static TheoryData<string, string, FilterProblem> RefusedJson => new()
    {
        { """{"Total":{"between":[9,1]}}""", "$.Total", FilterProblem.InvertedRange },
        { """{"Total":{">":5,"<":5}}""", "$.Total", FilterProblem.EmptyRange },
        { """{"Total":{"from":1}}""", "$.Total", FilterProblem.Malformed },
        { """{"Total":"x"}""", "$.Total", FilterProblem.Malformed },
        { """{"Total":{"between":[1]}}""", "$.Total", FilterProblem.Malformed },
        { """{"Amount":{"between":[1,{"amount":2,"currency":"USD"}]}}""", "$.Amount", FilterProblem.IncomparableEnds },
        { """{"Amount":{">=":{"amount":2,"currency":"??"}}}""", "$.Amount", FilterProblem.Malformed },
        { """{"Store":[1,null]}""", "$.Store", FilterProblem.Malformed },
        { """{"Store":{"in":[1],"notIn":[2]}}""", "$.Store", FilterProblem.Malformed },
        { """{"Status":["Shipped"]}""", "$.Status", FilterProblem.Malformed },
        { """{"Customer":{"contains":"a","startsWith":"b"}}""", "$.Customer", FilterProblem.Malformed },
        { """{"Customer":{"nothing":true,"contains":"a"}}""", "$.Customer", FilterProblem.Malformed },
        { """{"Customer":7}""", "$.Customer", FilterProblem.Malformed },
        { """{"Attachment":"absent"}""", "$.Attachment", FilterProblem.Malformed },
    };

    [Theory]
    [MemberData(nameof(RefusedJson))]
    public void Refused_json_reports_its_problem_and_path(string json, string path, FilterProblem problem)
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search>(json));
        Assert.Equal(problem, e.Problem);
        Assert.Equal(path, e.Path);
    }

    [Fact]
    public void Limits_report_their_own_problem_with_the_path()
    {
        var tooMany = "[" + string.Join(',', Enumerable.Range(0, ValueSet.MaxValues + 1)) + "]";
        var sets = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search[]>($$"""[{},{"Store":{{tooMany}}}]"""));
        Assert.Equal(FilterProblem.TooManyValues, sets.Problem);
        Assert.Equal("$[1].Store", sets.Path);

        var tooLong = new string('a', TextMatch.MaxLength + 1);
        var texts = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<Search>("""{"Customer":{"not":{"equals":""" + "\"" + tooLong + "\"}}}"));
        Assert.Equal(FilterProblem.TextTooLong, texts.Problem);
        Assert.Equal("$.Customer", texts.Path);
    }

    [Fact]
    public void An_end_its_own_converter_refuses_keeps_the_cause()
    {
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<ValueRange<decimal>>("""{">=":"ten"}"""));
        Assert.Equal(FilterProblem.Malformed, e.Problem);
        Assert.NotNull(e.InnerException);
    }

    [Fact]
    public void A_record_of_every_type_round_trips()
    {
        var search = new Search(ValueRange.Above(1m).AtMost(9m), ValueRange.AtLeast(new Money(10)), ValueSet.In(1, 2),
            ValueSet.NotIn(Status.Canceled), !TextMatch.StartsWith("NF"), Filter.Empty);
        Assert.Equal(search, JsonSerializer.Deserialize<Search>(JsonSerializer.Serialize(search)));
    }

    public static TheoryData<int, FilterOperator?, string?, string[]> RangeSpecs => new()
    {
        { 0, null, null, [] },
        { 1, FilterOperator.Equals, "5", [] },
        { 2, FilterOperator.GreaterOrEqual, "1", [] },
        { 3, FilterOperator.GreaterThan, "1", [] },
        { 4, FilterOperator.LessOrEqual, "9", [] },
        { 5, FilterOperator.LessThan, "9", [] },
        { 6, FilterOperator.Between, null, ["1", "9"] },
        { 7, FilterOperator.Rule, "[1..9)", [] },
        { 8, FilterOperator.Rule, "(1..9]", [] },
        { 9, FilterOperator.Rule, "1..|empty", [] },
        { 10, FilterOperator.Rule, "5|empty", [] },
        { 11, FilterOperator.IsEmpty, null, [] },
        { 12, FilterOperator.IsNotEmpty, null, [] },
        { 13, FilterOperator.Rule, "nothing", [] },
    };

    [Theory]
    [MemberData(nameof(RangeSpecs))]
    public void Ranges_map_to_classic_operators_or_rule(int which, FilterOperator? op, string? value, string[] values)
    {
        var range = Ranges[which];
        var spec = range.ToFilterSpec("Total");
        if (op is null)
        {
            Assert.Null(spec);
            return;
        }
        Assert.NotNull(spec);
        Assert.Equal("Total", spec.Path);
        Assert.Equal(op, spec.Operator);
        Assert.Equal(value, spec.Value);
        Assert.Equal(values, spec.Values);
        Assert.True(ValueRange<decimal>.TryFromFilterSpec(spec, out var back, out var problem));
        Assert.Equal(FilterProblem.None, problem);
        Assert.Equal(range, back);
    }

    public static TheoryData<int, FilterOperator?, string?, string[]> SetSpecs => new()
    {
        { 0, null, null, [] },
        { 1, FilterOperator.OneOf, null, ["Open"] },
        { 2, FilterOperator.OneOf, null, ["Open", "Paid"] },
        { 3, FilterOperator.OneOf, null, ["Paid", ""] },
        { 4, FilterOperator.NotEquals, "Canceled", [] },
        { 5, FilterOperator.Rule, "!Canceled|empty", [] },
        { 6, FilterOperator.Rule, "!Open,Paid", [] },
        { 7, FilterOperator.IsEmpty, null, [] },
        { 8, FilterOperator.IsNotEmpty, null, [] },
        { 9, FilterOperator.Rule, "nothing", [] },
    };

    [Theory]
    [MemberData(nameof(SetSpecs))]
    public void Sets_map_to_classic_operators_or_rule(int which, FilterOperator? op, string? value, string[] values)
    {
        var set = Sets[which];
        var spec = set.ToFilterSpec("Status");
        if (op is null)
        {
            Assert.Null(spec);
            return;
        }
        Assert.NotNull(spec);
        Assert.Equal(op, spec.Operator);
        Assert.Equal(value, spec.Value);
        Assert.Equal(values, spec.Values);
        Assert.True(ValueSet<Status>.TryFromFilterSpec(spec, out var back, out var problem));
        Assert.Equal(FilterProblem.None, problem);
        Assert.Equal(set, back);
    }

    public static TheoryData<int, FilterOperator?, string?> TextSpecs => new()
    {
        { 0, null, null },
        { 1, FilterOperator.Contains, "silva" },
        { 2, FilterOperator.StartsWith, "NF" },
        { 3, FilterOperator.Equals, "São Paulo" },
        { 4, FilterOperator.Rule, "*ltda" },
        { 5, FilterOperator.Rule, "~joão silva" },
        { 6, FilterOperator.Rule, "x:exact" },
        { 7, FilterOperator.Rule, "a*:case" },
        { 8, FilterOperator.Rule, "!teste|empty" },
        { 9, FilterOperator.Rule, "silva|empty" },
        { 10, FilterOperator.IsEmpty, null },
        { 11, FilterOperator.IsNotEmpty, null },
        { 12, FilterOperator.Rule, "nothing" },
    };

    [Theory]
    [MemberData(nameof(TextSpecs))]
    public void Texts_map_to_classic_operators_or_rule(int which, FilterOperator? op, string? value)
    {
        var text = Texts[which];
        var spec = text.ToFilterSpec("Customer");
        if (op is null)
        {
            Assert.Null(spec);
            return;
        }
        Assert.NotNull(spec);
        Assert.Equal(op, spec.Operator);
        Assert.Equal(value, spec.Value);
        Assert.True(TextMatch.TryFromFilterSpec(spec, out var back, out var problem));
        Assert.Equal(FilterProblem.None, problem);
        Assert.Equal(text, back);
    }

    [Fact]
    public void Presence_maps_to_is_empty_and_is_not_empty()
    {
        Assert.Null(EmptyMatch.Any.ToFilterSpec("Attachment"));
        foreach (var presence in Presences[1..])
        {
            var spec = presence.ToFilterSpec("Attachment")!;
            Assert.True(EmptyMatch.TryFromFilterSpec(spec, out var back, out _));
            Assert.Equal(presence, back);
        }
        Assert.Equal(FilterOperator.IsEmpty, EmptyMatch.Empty.ToFilterSpec("Attachment")!.Operator);
        Assert.Equal(FilterOperator.IsNotEmpty, EmptyMatch.NotEmpty.ToFilterSpec("Attachment")!.Operator);
        Assert.False(EmptyMatch.TryFromFilterSpec(new FilterSpec("Attachment", FilterOperator.Contains) { Value = "x" }, out _, out var problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
    }

    // What YFex.UI's grid sends today (YDataGrid.ToFilterSpec): invariant text, "" for an open Between end and empty cells.
    [Fact]
    public void Specs_from_the_grid_read_as_typed_filters()
    {
        Assert.Equal(ValueRange.AtLeast(100m), Range(new FilterSpec("Total", FilterOperator.GreaterOrEqual) { Value = "100" }));
        Assert.Equal(ValueRange.AtLeast(1.5m), Range(new FilterSpec("Total", FilterOperator.Between) { Values = ["1.5", ""] }));
        Assert.Equal(ValueRange.AtMost(9m), Range(new FilterSpec("Total", FilterOperator.Between) { Values = ["", "9"] }));
        Assert.Equal(default, Range(new FilterSpec("Total", FilterOperator.Between) { Values = ["", ""] }));
        Assert.Equal(ValueRange.Exactly(5m).OrEmpty(), Range(new FilterSpec("Total", FilterOperator.OneOf) { Values = ["5", ""] }));
        Assert.Equal(Filter.Empty, Range(new FilterSpec("Total", FilterOperator.OneOf) { Values = [""] }));

        var day = new FilterSpec("Day", FilterOperator.Between) { Values = ["2026-01-01", "2026-01-31"] };
        Assert.True(ValueRange<DateOnly>.TryFromFilterSpec(day, out var days, out _));
        Assert.Equal(ValueRange.Between(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)), days);

        Assert.True(ValueSet<int>.TryFromFilterSpec(new FilterSpec("Store", FilterOperator.OneOf) { Values = ["12", "15", ""] }, out var stores, out _));
        Assert.Equal(ValueSet.In(12, 15).OrEmpty(), stores);
        Assert.True(ValueSet<int>.TryFromFilterSpec(new FilterSpec("Store", FilterOperator.OneOf), out var none, out _));
        Assert.True(none.AllowsNothing);                                                   // a checklist with nothing ticked
        Assert.True(ValueSet<int>.TryFromFilterSpec(new FilterSpec("Store", FilterOperator.Equals) { Value = "12" }, out var one, out _));
        Assert.Equal(ValueSet.In(12), one);

        Assert.True(TextMatch.TryFromFilterSpec(new FilterSpec("Customer", FilterOperator.Contains) { Value = "  " }, out var blank, out _));
        Assert.True(blank.IsUnrestricted);
    }

    private static ValueRange<decimal> Range(FilterSpec spec)
    {
        Assert.True(ValueRange<decimal>.TryFromFilterSpec(spec, out var range, out var problem), problem.ToString());
        return range;
    }

    public static TheoryData<FilterSpec, FilterProblem> RefusedRangeSpecs => new()
    {
        { new FilterSpec("Total", FilterOperator.Contains) { Value = "1" }, FilterProblem.NotSupported },
        { new FilterSpec("Total", FilterOperator.StartsWith) { Value = "1" }, FilterProblem.NotSupported },
        { new FilterSpec("Total", FilterOperator.NotEquals) { Value = "1" }, FilterProblem.NotSupported },
        { new FilterSpec("Total", FilterOperator.OneOf) { Values = ["1", "2"] }, FilterProblem.NotSupported },
        { new FilterSpec("", FilterOperator.Expression) { Expression = "Total > 1" }, FilterProblem.NotSupported },
        { new FilterSpec("Total", (FilterOperator)200) { Value = "1" }, FilterProblem.NotSupported },
        { new FilterSpec("Total", FilterOperator.GreaterOrEqual) { Value = "ten" }, FilterProblem.Malformed },
        { new FilterSpec("Total", FilterOperator.GreaterOrEqual), FilterProblem.Malformed },
        { new FilterSpec("Total", FilterOperator.Between) { Values = ["1"] }, FilterProblem.Malformed },
        { new FilterSpec("Total", FilterOperator.Between) { Values = ["9", "1"] }, FilterProblem.InvertedRange },
        { new FilterSpec("Total", FilterOperator.Rule), FilterProblem.Malformed },
        { new FilterSpec("Total", FilterOperator.Rule) { Value = "9..1" }, FilterProblem.InvertedRange },
    };

    [Theory]
    [MemberData(nameof(RefusedRangeSpecs))]
    public void Range_specs_it_cannot_hold_are_refused(FilterSpec spec, FilterProblem expected)
    {
        Assert.False(ValueRange<decimal>.TryFromFilterSpec(spec, out var range, out var problem));
        Assert.Equal(expected, problem);
        Assert.Equal(default, range);
    }

    [Fact]
    public void Set_and_text_specs_they_cannot_hold_are_refused()
    {
        Assert.False(ValueSet<int>.TryFromFilterSpec(new FilterSpec("Store", FilterOperator.GreaterThan) { Value = "1" }, out _, out var problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
        Assert.False(ValueSet<int>.TryFromFilterSpec(new FilterSpec("Store", FilterOperator.OneOf) { Values = ["1", "x"] }, out _, out problem));
        Assert.Equal(FilterProblem.Malformed, problem);
        var many = Enumerable.Range(0, ValueSet.MaxValues + 1).Select(i => i.ToString(CultureInfo.InvariantCulture)).ToArray();
        Assert.False(ValueSet<int>.TryFromFilterSpec(new FilterSpec("Store", FilterOperator.OneOf) { Values = many }, out _, out problem));
        Assert.Equal(FilterProblem.TooManyValues, problem);

        Assert.False(TextMatch.TryFromFilterSpec(new FilterSpec("Customer", FilterOperator.OneOf) { Values = ["a"] }, out _, out problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
        Assert.False(TextMatch.TryFromFilterSpec(new FilterSpec("Customer", FilterOperator.Between) { Values = ["a", "b"] }, out _, out problem));
        Assert.Equal(FilterProblem.NotSupported, problem);
        Assert.False(TextMatch.TryFromFilterSpec(new FilterSpec("Customer", FilterOperator.Contains) { Value = new string('a', TextMatch.MaxLength + 1) }, out _, out problem));
        Assert.Equal(FilterProblem.TextTooLong, problem);
    }

    // FL-P4's generated translator only knows TFilter: the mapping and the parse are reachable through the interface.
    [Fact]
    public void Generic_code_maps_any_filter_type()
    {
        Assert.Equal(ValueRange.AtLeast(1m), FromSpec<ValueRange<decimal>, decimal>(ValueRange.AtLeast(1m), "Total"));
        Assert.Equal(ValueSet.In(Status.Paid), FromSpec<ValueSet<Status>, Status>(ValueSet.In(Status.Paid), "Status"));
        Assert.Equal(TextMatch.Words("a b"), FromSpec<TextMatch, string>(TextMatch.Words("a b"), "Customer"));
        Assert.False(Parse<ValueSet<int>, int>("1,x", out var problem));
        Assert.Equal(FilterProblem.Malformed, problem);
        Assert.False(Parse<TextMatch, string>(new string('a', TextMatch.MaxLength + 1), out problem));
        Assert.Equal(FilterProblem.TextTooLong, problem);
    }

    private static TFilter FromSpec<TFilter, TValue>(TFilter filter, string path) where TFilter : struct, IFilter<TFilter, TValue>
    {
        Assert.True(TFilter.TryFromFilterSpec(filter.ToFilterSpec(path)!, out var back, out _));
        return back;
    }

    private static bool Parse<TFilter, TValue>(string text, out FilterProblem problem) where TFilter : struct, IFilter<TFilter, TValue>
        => TFilter.TryParse(text, CultureInfo.InvariantCulture, out _, out problem);

    public readonly record struct Code(string? Value) : IValueObject
    {
        public bool IsEmpty => Value is null;
    }

    public sealed record Row(int Id, int? Quantity, Money Total, string? Name, Status Status, Code Code);

    private static readonly Row[] Rows =
    [
        new(1, 5, new Money(10), "João Silva", Status.Open, new Code("a")),
        new(2, null, new Money(50), null, Status.Paid, default),
        new(3, 20, new Money(50, Currency.USD), "", Status.Canceled, new Code("b")),
        new(4, 1, new Money(500), "Maria", Status.Paid, new Code("a")),
    ];

    private static int[] Ids(IEnumerable<Row> rows) => [.. rows.Select(r => r.Id)];

    [Fact]
    public void Where_filters_rows_by_one_field()
    {
        Assert.Equal([1, 3], Ids(Rows.Where(ValueRange.AtLeast(5), r => r.Quantity)));
        Assert.Equal([1, 2, 3], Ids(Rows.Where(ValueRange.AtLeast(5).OrEmpty(), r => r.Quantity)));
        Assert.Equal([2], Ids(Rows.Where((ValueRange<int>)Filter.Empty, r => r.Quantity)));
        Assert.Equal([1, 2], Ids(Rows.Where(ValueRange.AtMost(new Money(100)), r => r.Total)));      // USD never matches BRL
        Assert.Equal([2, 4], Ids(Rows.Where(ValueSet.In(Status.Paid), r => r.Status)));
        Assert.Equal([1], Ids(Rows.Where(TextMatch.Contains("joao"), r => r.Name)));
        Assert.Equal([2, 3, 4], Ids(Rows.Where(!TextMatch.Contains("silva"), r => r.Name)));          // ! lets empty names through
        Assert.Equal([2, 3], Ids(Rows.Where((TextMatch)Filter.Empty, r => r.Name)));                 // null and "" are empty
        Assert.Equal([1, 3, 4], Ids(Rows.Where(ValueSet.NotIn(new Code("c")), r => r.Code)));         // an empty value object is empty
    }

    [Fact]
    public void Where_without_a_restriction_returns_the_rows()
    {
        Assert.Same(Rows, Rows.Where(default(ValueRange<int>), r => r.Quantity));
        Assert.Same(Rows, Rows.Where(default(TextMatch), r => r.Name));
        Assert.Empty(Rows.Where(ValueSet<Status>.Nothing, r => r.Status));
    }

    [Fact]
    public void Where_refuses_a_query_source()
        => Assert.Throws<NotSupportedException>(() => Rows.AsQueryable().Where(ValueRange.AtLeast(5), r => r.Quantity));
}
