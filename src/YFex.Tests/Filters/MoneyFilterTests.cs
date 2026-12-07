using System.Buffers;
using System.Globalization;
using System.Text.Json;
using YFex.Filters;
using YFex.Helpers;
using YFex.Primitives.Collections;

namespace YFex.Tests.Filters;

/// <summary>
/// <c>Money</c> with its currency in filters (filters FL-P1 step 6b): the raw form with a unit (⚑FL86), the wire text and
/// the field's currency in text, JSON and <c>FilterSpec</c> (⚑FL79, ⚑FL80, ⚑FL87).
/// </summary>
public class MoneyFilterTests
{
    private static readonly Currency Jpy = Currency.Parse("JPY");
    private static readonly Money Usd100 = new(100m, Currency.USD);

    [Fact]
    public void Money_has_a_wire_text_with_its_currency()
    {
        Assert.Equal("USD 100.00", Usd100.ToString("W", null));
        Assert.Equal("BRL -5.50", new Money(-5.5m).ToString("W", CultureInfo.GetCultureInfo("pt-BR")));
        Assert.Equal("JPY 100", new Money(100, Jpy).ToString("W", null));
        Span<char> chars = stackalloc char[32];
        Assert.True(Usd100.TryFormat(chars, out var written, "W", null));
        Assert.Equal("USD 100.00", chars[..written].ToString());
        Assert.False(Usd100.TryFormat(chars[..5], out _, "W", null));

        Assert.Equal(Usd100, Money.Parse("USD 100.00"));
        Assert.Equal(new Money(-3.5m, Currency.EUR), Money.Parse("eur -3.5"));
        Assert.Equal(new Money(100), Money.Parse("100"));                                            // no code: BRL, as before
        Assert.Equal(new Money(1234.5m), Money.Parse("R$ 1.234,50", CultureInfo.GetCultureInfo("pt-BR")));
        Assert.False(Money.TryParse("USD 1,000.00", out _));                                         // the wire text has no separators
    }

    // The wire text and filter amounts lose no decimal place (user, 2026-12-07): a bound 5.899 is not 5.90.
    [Fact]
    public void Wire_text_and_filter_amounts_keep_every_decimal_place()
    {
        var price = Money.Parse("BRL 5.899");
        Assert.Equal(5.899m, price.Amount);
        Assert.Equal("BRL 5.899", price.ToString("W", null));
        Assert.Equal("KWD 1.500", new Money(1.5m, Currency.Parse("KWD")).ToString("W", null));       // three-digit currency
        Assert.Equal("USD 0.12345", Money.Parse("USD 0.12345").ToString("W", null));
        Assert.Equal(new Money(5.90m), Money.Parse("5.899", CultureInfo.InvariantCulture));          // no code: rounded to cents, as before

        var bound = ValueRange<Money>.Parse("5.899..", null);
        Assert.Equal(5.899m, bound.Low.Amount);
        Assert.True(bound.IsInFieldPartition);
        Assert.Equal("5.899..", bound.ToString());
        Assert.False(bound.Matches(new Money(5.89m)));
        Assert.True(bound.Matches(new Money(5.90m)));
        Assert.Equal("BRL 5.899..", ValueRange<Money>.Parse("BRL 5.899..", null).ToString());
        Assert.Equal("5.899", bound.ToFilterSpec("Price")!.Value);
        Assert.Equal(5.899m, ValueSet<Money>.Parse("BRL 5.899", null).Single().Amount);
    }

    [Fact]
    public void Money_raw_form_carries_its_currency()
    {
        var brl = new Money(100).ToRaw();
        Assert.Null(brl.Unit);
        Assert.Equal(RawValue.Typed(Money.RawType, 100m), brl);                                     // BRL as before (⚑FL86)
        Assert.Equal(brl, RawValue.Typed(Money.RawType, 100m, (string?)null));

        var usd = Usd100.ToRaw();
        Assert.Equal("USD", usd.Unit);
        Assert.NotEqual(brl, usd);
        Assert.NotEqual(brl.GetHashCode(), usd.GetHashCode());
        Assert.Equal(Usd100, usd.As<Money>());
        Assert.Equal(Usd100, RawValueConvert.To<Money>(RawValueConvert.From(Usd100)));
        Assert.Equal(new Money(7, Jpy), new Money(7, Jpy).ToRaw().As<Money>());
        Assert.Null(RawValue.From(5m).Unit);
        Assert.Null(RawValue.From("USD").Unit);                                                      // only decimals have a unit

        Assert.False(usd.TryCompareTo(brl, out _));                                                  // two currencies: no order
        Assert.True(usd.TryCompareTo(RawValue.From(50m), out var byAmount));                         // a plain number: by amount
        Assert.True(byAmount > 0);
        Assert.Equal(0, usd.CompareTo(new Money(100m, Currency.USD).ToRaw()));

        Assert.Equal(Hash(RawValue.Typed(Money.RawType, 100m)), Hash(brl));
        Assert.NotEqual(Hash(brl), Hash(usd));
        Assert.Equal("US$ 100,00".Replace("US$", "$"), usd.ToString(null, CultureInfo.GetCultureInfo("pt-BR")));
    }

    private static ulong Hash(RawValue value)
    {
        var hash = StableHash64.Create();
        value.AppendTo(ref hash);
        return hash.Finish();
    }

    public static TheoryData<string, string> RangeTexts => new()
    {
        { "BRL 10.00..BRL 20.00", "fixed BRL" },
        { "10.00..20.00", "field" },
        { "USD 100.00..", "fixed USD" },
        { ">USD 100.00", "fixed USD, excluded" },
        { "BRL -5.50..BRL 1234.50", "negative" },
        { "JPY 100..JPY 200|empty", "no minor unit" },
        { "..500.00", "field, high end" },
        { "100.00", "field, exactly" },
    };

    [Theory]
    [MemberData(nameof(RangeTexts))]
    public void Range_text_round_trips_with_and_without_currency(string text, string _)
    {
        var range = ValueRange<Money>.Parse(text, null);
        Assert.Equal(text, range.ToString());
        Assert.Equal(range, JsonSerializer.Deserialize<ValueRange<Money>>(JsonSerializer.Serialize(range)));
    }

    [Fact]
    public void Text_without_a_currency_is_the_field_currency()
    {
        Assert.Equal("BRL 10.00..BRL 20.00", ValueRange.Between(new Money(10), new Money(20)).ToString());
        Assert.Equal("10.00..20.00", ValueRange.Between(new Money(10), new Money(20)).InFieldPartition().ToString());
        Assert.Equal(ValueRange.AtLeast(new Money(100)).InFieldPartition(), ValueRange<Money>.Parse("100..", null));
        Assert.True(ValueRange<Money>.Parse("100..", null).Matches(new Money(150, Currency.EUR)));    // any currency by amount

        var usd = ValueRange.Between(new Money(10, Currency.USD), new Money(20, Currency.USD));
        Assert.Equal(usd, ValueRange<Money>.Parse("USD 10..20", null));                             // one end fixes both
        Assert.Equal(usd, ValueRange<Money>.Parse("10..USD 20", null));
        Assert.False(ValueRange<Money>.TryParse("BRL 10..USD 20", null, out _, out var problem));
        Assert.Equal(FilterProblem.IncomparableEnds, problem);
        Assert.False(ValueRange<Money>.TryParse("XX 10..", null, out _, out problem));
        Assert.Equal(FilterProblem.Malformed, problem);
    }

    [Fact]
    public void Json_spells_the_field_currency()
    {
        var field = ValueRange.AtLeast(new Money(100)).InFieldPartition();
        Assert.Equal("""{">=":100,"fieldPartition":true}""", JsonSerializer.Serialize(field));
        Assert.Equal("""{"==":100,"fieldPartition":true}""", JsonSerializer.Serialize(ValueRange.Exactly(new Money(100)).InFieldPartition()));
        Assert.Equal(field, JsonSerializer.Deserialize<ValueRange<Money>>("""{">=":100,"fieldPartition":true}"""));
        Assert.Equal(field, JsonSerializer.Deserialize<ValueRange<Money>>("""{">=":{"amount":100,"currency":"USD"},"fieldPartition":true}"""));
        Assert.Equal(ValueRange.AtLeast(new Money(100)), JsonSerializer.Deserialize<ValueRange<Money>>("""{">=":100}"""));   // Money's JSON: BRL
        Assert.Equal("100", JsonSerializer.Serialize(ValueRange.Exactly(new Money(100))));
        var e = Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<ValueRange<Money>>("""{"fieldPartition":true}"""));
        Assert.Equal(FilterProblem.Malformed, e.Problem);
        Assert.Throws<FilterJsonException>(() => JsonSerializer.Deserialize<ValueRange<Money>>("""{">=":1,"fieldPartition":"yes"}"""));
    }

    [Fact]
    public void Filter_specs_carry_the_currency_or_the_field()
    {
        var field = ValueRange.AtLeast(new Money(100)).InFieldPartition();
        var spec = field.ToFilterSpec("Total")!;
        Assert.Equal(FilterOperator.GreaterOrEqual, spec.Operator);
        Assert.Equal("100.00", spec.Value);
        Assert.True(ValueRange<Money>.TryFromFilterSpec(spec, out var back, out _));
        Assert.Equal(field, back);

        spec = ValueRange.AtLeast(Usd100).ToFilterSpec("Total")!;
        Assert.Equal("USD 100.00", spec.Value);
        Assert.True(ValueRange<Money>.TryFromFilterSpec(spec, out back, out _));
        Assert.Equal(ValueRange.AtLeast(Usd100), back);

        spec = ValueRange.Between(new Money(10), new Money(20)).ToFilterSpec("Total")!;
        Assert.Equal(["BRL 10.00", "BRL 20.00"], spec.Values);

        // What YFex.UI's grid sends for a money column: the amount, or Money's invariant currency text.
        foreach (var value in new[] { "100", "100.00", "R$100.00" })
        {
            Assert.True(ValueRange<Money>.TryFromFilterSpec(new FilterSpec("Total", FilterOperator.GreaterOrEqual) { Value = value }, out back, out _), value);
            Assert.Equal(field, back);
        }
    }

    [Fact]
    public void Money_ranges_in_any_currency_have_terms_and_stable_hashes()
    {
        var term = Assert.IsType<FilterTerm.Range>(ValueRange.AtLeast(Usd100).ToTerm());
        Assert.Equal("USD", term.Low.Unit);
        Assert.False(term.AnyPartition);
        Assert.Equal(Usd100, term.Low.As<Money>());

        var capture = new ArrayBufferWriter<byte>();
        var hash = StableHash64.Create(0, capture);
        ValueRange.AtLeast(Usd100).AppendTo(ref hash);
        Assert.Equal(System.IO.Hashing.XxHash64.HashToUInt64(capture.WrittenSpan), hash.Finish());
        Assert.Equal(GoldenUsdAtLeast100, Hash(ValueRange.AtLeast(Usd100)));
        Assert.NotEqual(Hash(ValueRange.AtLeast(new Money(100))), Hash(ValueRange.AtLeast(Usd100)));
    }

    // Golden: a change here changes persisted cache keys and saved-view hashes (FilterHash.FormatVersion).
    private const ulong GoldenUsdAtLeast100 = 1689637158184692824;

    private static ulong Hash<TFilter>(TFilter filter) where TFilter : struct, IFilter<TFilter, Money>
    {
        var hash = StableHash64.Create();
        filter.AppendTo(ref hash);
        return hash.Finish();
    }

    [Fact]
    public void Sets_write_each_currency_and_read_a_bare_amount_as_brl()
    {
        var prices = ValueSet.In(new Money(12.5m), Usd100);
        Assert.Equal("BRL 12.50,USD 100.00", prices.ToString());
        Assert.Equal(prices, ValueSet<Money>.Parse(prices.ToString(), null));
        Assert.Equal(ValueSet.In(new Money(5), new Money(1, Currency.USD)), ValueSet<Money>.Parse("5,USD 1", null));
        Assert.Equal(["BRL 12.50", "USD 100.00"], prices.ToFilterSpec("Price")!.Values);

        // Raw values go by currency, then amount, so the term and the hash do not depend on the order given.
        var term = Assert.IsType<FilterTerm.In>(ValueSet.In(Usd100, new Money(1), new Money(50, Currency.EUR)).ToTerm());
        Assert.Equal([new Money(1).ToRaw(), new Money(50, Currency.EUR).ToRaw(), Usd100.ToRaw()], term.Values.ToArray());
        Assert.Equal(Hash(ValueSet.In(Usd100, new Money(1))), Hash(ValueSet.In(new Money(1), Usd100)));
    }

    public sealed record Sale(int Id, Money Total);

    [Fact]
    public void Where_matches_the_field_currency_by_amount()
    {
        Sale[] sales = [new(1, new Money(50)), new(2, new Money(150, Currency.USD)), new(3, new Money(200, Jpy))];
        Assert.Equal([2, 3], sales.Where(ValueRange<Money>.Parse("100..", null), s => s.Total).Select(s => s.Id));
        Assert.Equal([2], sales.Where(ValueRange<Money>.Parse("USD 100..", null), s => s.Total).Select(s => s.Id));
    }
}
