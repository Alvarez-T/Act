using System.Text.Json;
using YFex.Filters;

namespace YFex.Tests.Filters;

/// <summary>
/// The examples of filters 01 that FL-P1 builds, compiled and checked (07 FL-P1 "the 01 examples compile"). Examples with
/// later types (<c>Period</c>, <c>DateFilter</c>, <c>ActorFilter</c>, <c>RangeSet</c>, the query-side <c>Where</c>) wait for
/// their phases.
/// </summary>
public class DesignExampleTests
{
    public enum SaleStatus { Open, Paid, Canceled }

    public sealed record Sale(int Store, Money Total, SaleStatus Status, string? CustomerName, Percentual? Discount);

    // 01 §5.1: filter parameters are not nullable; a parameter with its own default is an init property.
    public sealed record SalesSearch(ValueSet<int> StoreId = default, ValueRange<Money> Total = default, TextMatch CustomerName = default)
    {
        public ValueSet<SaleStatus> Status { get; init; } = ValueSet.NotIn(SaleStatus.Canceled);
        public ValueRange<Percentual> Discount { get; init; }
    }

    private const int CurrentStore = 12;

    private static readonly Sale[] Sales =
    [
        new(12, new Money(150), SaleStatus.Paid, "Ana Silva", null),
        new(12, new Money(80), SaleStatus.Open, "João Silva", new Percentual(10m, 2)),
        new(15, new Money(300), SaleStatus.Canceled, "Silvana", new Percentual(5m, 2)),
        new(12, new Money(200, Currency.USD), SaleStatus.Paid, null, new Percentual(20m, 2)),
    ];

    // 01 §2.1, in memory: the same parameters a query would take.
    [Fact]
    public void A_view_model_fills_the_search_with_plain_values()
    {
        var q = new SalesSearch
        {
            StoreId = [CurrentStore],                    // collection expression → ValueSet<int>
            Total = ValueRange.AtLeast(new Money(100)),
            CustomerName = "silva",                      // string → TextMatch.Contains, folded
        };

        var rows = Sales.Where(q.StoreId, s => s.Store).Where(q.Total, s => s.Total).Where(q.Status, s => s.Status)
            .Where(q.CustomerName, s => s.CustomerName).ToArray();

        Assert.Equal([Sales[0]], rows);
    }

    // 01 §2.2: no filter & allowed == allowed; an empty intersection answers without the source.
    [Fact]
    public void A_handler_intersects_the_request_with_what_the_caller_may_see()
    {
        ValueSet<int> visibleStores = [12, 15];
        var q = new SalesSearch();

        var stores = q.StoreId & visibleStores;
        Assert.Equal(visibleStores, stores);

        var other = new SalesSearch(StoreId: [99]);
        Assert.True((other.StoreId & visibleStores).AllowsNothing);
    }

    // 01 §4: each implicit conversion of the table, and the named factories for what has none.
    [Fact]
    public void The_conversions_of_the_table_mean_what_a_reader_guesses()
    {
        ValueRange<Money> exactly = new Money(100);
        Assert.True(exactly.IsExactly(out var only) && only == new Money(100));
        Assert.Equal(exactly, ValueRange.Exactly<Money>(100m));     // trap 1: decimal → Money → range needs a factory

        ValueRange<int> fromLimits = new Limits<int>(1, 5);
        Assert.Equal(ValueRange.Between(1, 5), fromLimits);
        Assert.Equal(new Limits<int>(1, 5), (Limits<int>)ValueRange.Between(1, 5));
        Assert.Throws<InvalidOperationException>(() => (Limits<int>)ValueRange.AtLeast(1));
        Assert.False(ValueRange.Below(5).TryGetLimits(out _));

        var from = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        ValueRange<DateTimeOffset> valid = new ValidityPeriod(from, from.AddMonths(1));
        Assert.Equal(ValueRange.From(from).Until(from.AddMonths(1)), valid);
        ValueRange<DateTimeOffset> openEnded = ValidityPeriod.Starting(from);
        Assert.Equal(ValueRange.AtLeast(from), openEnded);

        ValueSet<int> one = 5;
        ValueSet<int> array = new[] { 1, 2 };
        ValueSet<int> expression = [1, 2];
        ValueSet<int> cleared = [];
        ValueSet<int> emptyArray = Array.Empty<int>();
        Assert.Equal(ValueSet.In(5), one);
        Assert.Equal(array, expression);
        Assert.True(cleared.IsUnrestricted);
        Assert.True(emptyArray.AllowsNothing && !emptyArray.AcceptsEmpty);

        TextMatch text = "silva";
        Assert.Equal(TextMatch.Contains("silva"), text);
        Assert.True(text.Matches("João SILVA"));
        TextMatch none = "";
        Assert.True(none.IsUnrestricted);

        Assert.Equal(ValueRange.Between(1, 9), ValueRange.From(1).To(9));
        Assert.Equal(ValueRange.AtLeast(1).Below(9), ValueRange.From(1).Until(9));
    }

    // 01 §5: & intersects, | and ! close over sets, == is canonical equality.
    [Fact]
    public void Operators_intersect_unite_and_complement()
    {
        Assert.Equal(ValueRange.Between(5, 9), ValueRange.AtLeast(5) & ValueRange.AtMost(9));
        Assert.True((ValueRange.Below(5) & ValueRange.Above(9)).AllowsNothing);
        Assert.Equal(ValueRange.Between(1, 9), ValueRange.Between(1, 9) & default(ValueRange<int>));

        Assert.Equal(ValueSet.In(1, 2, 3), ValueSet.In(1, 2) | ValueSet.In(3));
        Assert.Equal(ValueSet.NotIn(SaleStatus.Canceled).OrEmpty(), !ValueSet.In(SaleStatus.Canceled));   // ! flips the empties bit (⚑FL83)
        Assert.Equal(ValueSet.In(2), ValueSet.In(1, 2) & ValueSet.NotIn(1));

        Assert.True(ValueSet.In(3, 1, 2) == ValueSet.In(1, 2, 3));
        Assert.True(ValueRange.Between(1, 9) != ValueRange.Between(1, 8));
        Assert.True((!TextMatch.Contains("teste")).Matches("venda"));
    }

    // 01 §5.1: absent means the parameter's default, explicit "no filter" is default; JSON null is no filter.
    [Fact]
    public void A_parameter_default_is_lifted_only_on_purpose()
    {
        Assert.Equal(ValueSet.NotIn(SaleStatus.Canceled), new SalesSearch().Status);
        Assert.True(new SalesSearch { Status = default }.Status.IsUnrestricted);

        Assert.Equal(ValueSet.NotIn(SaleStatus.Canceled), JsonSerializer.Deserialize<SalesSearch>("{}")!.Status);
        Assert.True(JsonSerializer.Deserialize<SalesSearch>("""{"Status":null}""")!.Status.IsUnrestricted);
        Assert.True(JsonSerializer.Deserialize<SalesSearch>("""{"Total":null}""")!.Total.IsUnrestricted);

        var all = Sales.Where(new SalesSearch().Status, s => s.Status).Count();
        Assert.Equal(3, all);
    }

    // 01 §6: a value in another partition never matches and never throws; a field-currency range compares the amount.
    [Fact]
    public void Money_in_another_currency_does_not_match()
    {
        var brl = ValueRange.AtLeast(new Money(100));
        Assert.True(brl.Matches(new Money(150)));
        Assert.False(brl.Matches(new Money(150, Currency.USD)));
        Assert.True(brl.InFieldPartition().Matches(new Money(150, Currency.USD)));
        Assert.Throws<ArgumentException>(() => ValueRange.Between(new Money(1), new Money(2, Currency.USD)));
    }

    // 01 §9: Filter.Empty and Filter.NotEmpty convert to the target type; OrEmpty lets empty fields pass.
    [Fact]
    public void Empties_need_no_generic_argument()
    {
        var any = new SalesSearch { Status = default, Discount = Filter.NotEmpty };
        var without = new SalesSearch { Status = default, Discount = Filter.Empty };
        var atLeast10 = new SalesSearch { Status = default, Discount = ValueRange.AtLeast(new Percentual(10m, 2)).OrEmpty() };

        Assert.Equal(3, Sales.Where(any.Discount, s => s.Discount).Count());
        Assert.Equal([Sales[0]], Sales.Where(without.Discount, s => s.Discount));
        Assert.Equal([Sales[0], Sales[1], Sales[3]], Sales.Where(atLeast10.Discount, s => s.Discount));

        EmptyMatch attachment = Filter.Empty;
        Assert.True(attachment.Matches(hasValue: false));
        Assert.False(attachment.Matches(hasValue: true));
    }

    // 01 §7, 05 §3.1: Matches(T?) for a nullable struct field.
    [Fact]
    public void Matches_takes_a_nullable_field()
    {
        var atLeast10 = ValueRange.AtLeast(new Percentual(10m, 2));
        Percentual? none = null;

        Assert.False(atLeast10.Matches(none));
        Assert.True(atLeast10.OrEmpty().Matches(none));
        Assert.True(atLeast10.Matches((Percentual?)new Percentual(20m, 2)));
        Assert.False(atLeast10.Matches((Percentual?)new Percentual(5m, 2)));

        int? store = 12;
        Assert.True(ValueSet.In(12, 15).Matches(store));
        Assert.True(ValueSet.NotIn(12).OrEmpty().Matches((int?)null));
        Assert.True(default(ValueSet<int>).Matches((int?)null));
        Assert.False(ValueSet<int>.Nothing.Matches((int?)null));
    }

    [Fact]
    public void Matches_on_a_nullable_field_allocates_nothing()
    {
        var range = ValueRange.AtLeast(new Money(10)).OrEmpty();
        var set = ValueSet.In(1, 2, 3);
        Money?[] money = [null, new Money(5), new Money(50), new Money(50, Currency.USD)];
        int?[] stores = [null, 1, 7];
        long allocated = -1;
        var count = 0;
        for (var round = 0; round < 30 && allocated != 0; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                foreach (var m in money) if (range.Matches(m)) count++;
                foreach (var s in stores) if (set.Matches(s)) count++;
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (allocated != 0) Thread.Sleep(100);
        }
        Assert.Equal(0, allocated);
        Assert.True(count > 0);
    }

    // ⚑FL92: an engine that computes in decimal hands a USD amount back as USD.
    [Fact]
    public void FromDecimal_keeps_the_unit_of_the_inputs()
    {
        var price = new Money(100m, Currency.USD).ToRaw();
        Assert.True(price.TryGet(out decimal amount));

        var total = RawValueConvert.FromDecimal(amount * 3, price.Type!, price.Unit);
        Assert.True(RawValueConvert.TryGet(in total, out Money back));
        Assert.Equal(new Money(300m, Currency.USD), back);

        Assert.Equal(RawValueConvert.FromDecimal(5m, Money.RawType), RawValueConvert.FromDecimal(5m, Money.RawType, null));
        Assert.Throws<ArgumentException>(() => RawValueConvert.FromDecimal(5m, RawType.Decimal, "USD"));
        Assert.Throws<ArgumentException>(() => RawValueConvert.FromDecimal(5m, RawType.Int32, "USD"));
    }
}
