using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using YFex.Filters;

namespace YFex.Benchmarks;

public enum SaleStatus { Open, Paid, Canceled, Draft }

public readonly record struct Sale(decimal Total, DateOnly Day, int StoreId, Money Price, SaleStatus Status, string Customer, int? Items);

/// <summary>What the filter-record generator writes for <c>SalesSearch(Total, Day, StoreId)</c>: one <c>Matches</c> per parameter.</summary>
public readonly record struct SalesFilter(ValueRange<decimal> Total, ValueRange<DateOnly> Day, ValueRange<int> StoreId)
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Matches(in Sale row) => Total.Matches(row.Total) && Day.Matches(row.Day) && StoreId.Matches(row.StoreId);
}

/// <summary>
/// Per-row cost of the core filters against the condition a developer writes by hand (filters 09 §3, 07 FL-P1). Each
/// category's baseline is the hand-written loop. Gate: the <c>ValueRange</c> categories (decimal, money, money field
/// currency, three fields, one of three) within 10 % of the baseline, medians over two runs, 0 B. Sets, text, the
/// nullable field and the <c>Where</c> extension are measured for the record, without a gate.
/// </summary>
[MemoryDiagnoser]
[CategoriesColumn, GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class FilterMatchesBenchmarks
{
    private Sale[] _rows = null!;
    private decimal _low, _high;
    private DateOnly _from, _to;
    private int _storeLow, _storeHigh;
    private Money _priceLow, _priceHigh;
    private Currency _currency;

    private ValueRange<decimal> _total;
    private ValueRange<Money> _price, _priceField;
    private SalesFilter _three, _oneOfThree;
    private ValueSet<int> _stores;
    private ValueSet<SaleStatus> _statuses;
    private TextMatch _customer;
    private ValueRange<int> _items;

    [GlobalSetup]
    public void Setup()
    {
        var random = new Random(42);
        string[] names = ["Ana Silva", "João Souza", "Maria Silvana", "Pedro Santos", "Lúcia Oliveira", "José da Silva"];
        _rows = new Sale[100_000];
        for (var i = 0; i < _rows.Length; i++)
            _rows[i] = new Sale(
                Math.Round((decimal)(random.NextDouble() * 1000), 2),
                new DateOnly(2026, 1, 1).AddDays(random.Next(365)),
                random.Next(1, 40),
                new Money(Math.Round((decimal)(random.NextDouble() * 1000), 2), random.Next(10) == 0 ? Currency.USD : Currency.BRL),
                (SaleStatus)random.Next(4),
                names[random.Next(names.Length)],
                random.Next(5) == 0 ? null : random.Next(1, 20));

        (_low, _high) = (100m, 500m);
        (_from, _to) = (new DateOnly(2026, 3, 1), new DateOnly(2026, 8, 31));
        (_storeLow, _storeHigh) = (5, 30);
        _currency = Currency.BRL;
        (_priceLow, _priceHigh) = (new Money(100m), new Money(500m));

        _total = ValueRange.Above(_low).AtMost(_high);
        _price = ValueRange.Above(_priceLow).AtMost(_priceHigh);
        _priceField = _price.InFieldPartition();
        _three = new SalesFilter(_total, ValueRange.Between(_from, _to), ValueRange.Between(_storeLow, _storeHigh));
        _oneOfThree = new SalesFilter(_total, default, default);
        _stores = ValueSet.In(5, 12, 30);
        _statuses = ValueSet.In(SaleStatus.Open, SaleStatus.Paid);
        _customer = TextMatch.Contains("silva");
        _items = ValueRange.AtLeast(10);

        // Every pair must count the same rows, or the comparison means nothing.
        Same(Decimal_HandWritten(), Decimal_ValueRange(), "decimal");
        Same(Money_HandWritten(), Money_ValueRange(), "money");
        Same(MoneyField_HandWritten(), MoneyField_ValueRange(), "money field currency");
        Same(Three_HandWritten(), Three_Record(), "three fields");
        Same(OneOfThree_HandWritten(), OneOfThree_Record(), "one of three");
        Same(IntSet_HandWritten(), IntSet_ValueSet(), "int set");
        Same(EnumSet_HandWritten(), EnumSet_ValueSet(), "enum set");
        Same(Nullable_HandWritten(), Nullable_Matches(), "nullable");
        Same(Linq_HandWritten(), Linq_WhereExtension(), "linq");
    }

    private static void Same(int a, int b, string what)
    {
        if (a != b || a == 0) throw new InvalidOperationException($"{what}: hand-written {a}, filter {b}");
    }

    [Benchmark(Baseline = true), BenchmarkCategory("decimal")]
    public int Decimal_HandWritten()
    {
        var count = 0; var rows = _rows; var (low, high) = (_low, _high);
        for (var i = 0; i < rows.Length; i++) { ref readonly var s = ref rows[i]; if (s.Total > low && s.Total <= high) count++; }
        return count;
    }

    [Benchmark, BenchmarkCategory("decimal")]
    public int Decimal_ValueRange()
    {
        var count = 0; var rows = _rows; var range = _total;
        for (var i = 0; i < rows.Length; i++) if (range.Matches(rows[i].Total)) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("money")]
    public int Money_HandWritten()
    {
        var count = 0; var rows = _rows; var (low, high, currency) = (_priceLow.Amount, _priceHigh.Amount, _currency);
        for (var i = 0; i < rows.Length; i++)
        {
            ref readonly var s = ref rows[i];
            if (s.Price.Currency == currency && s.Price.Amount > low && s.Price.Amount <= high) count++;
        }
        return count;
    }

    [Benchmark, BenchmarkCategory("money")]
    public int Money_ValueRange()
    {
        var count = 0; var rows = _rows; var range = _price;
        for (var i = 0; i < rows.Length; i++) if (range.Matches(rows[i].Price)) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("money field currency")]
    public int MoneyField_HandWritten()
    {
        var count = 0; var rows = _rows; var (low, high) = (_priceLow.Amount, _priceHigh.Amount);
        for (var i = 0; i < rows.Length; i++) { ref readonly var s = ref rows[i]; if (s.Price.Amount > low && s.Price.Amount <= high) count++; }
        return count;
    }

    [Benchmark, BenchmarkCategory("money field currency")]
    public int MoneyField_ValueRange()
    {
        var count = 0; var rows = _rows; var range = _priceField;
        for (var i = 0; i < rows.Length; i++) if (range.Matches(rows[i].Price)) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("three fields")]
    public int Three_HandWritten()
    {
        var count = 0; var rows = _rows;
        var (low, high, from, to, sLow, sHigh) = (_low, _high, _from, _to, _storeLow, _storeHigh);
        for (var i = 0; i < rows.Length; i++)
        {
            ref readonly var s = ref rows[i];
            if (s.Total > low && s.Total <= high && s.Day >= from && s.Day <= to && s.StoreId >= sLow && s.StoreId <= sHigh) count++;
        }
        return count;
    }

    [Benchmark, BenchmarkCategory("three fields")]
    public int Three_Record()
    {
        var count = 0; var rows = _rows; var filter = _three;
        for (var i = 0; i < rows.Length; i++) if (filter.Matches(in rows[i])) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("one of three")]
    public int OneOfThree_HandWritten()
    {
        var count = 0; var rows = _rows; var (low, high) = (_low, _high);
        for (var i = 0; i < rows.Length; i++) { ref readonly var s = ref rows[i]; if (s.Total > low && s.Total <= high) count++; }
        return count;
    }

    [Benchmark, BenchmarkCategory("one of three")]
    public int OneOfThree_Record()
    {
        var count = 0; var rows = _rows; var filter = _oneOfThree;
        for (var i = 0; i < rows.Length; i++) if (filter.Matches(in rows[i])) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("int set (no gate)")]
    public int IntSet_HandWritten()
    {
        var count = 0; var rows = _rows;
        for (var i = 0; i < rows.Length; i++) { var store = rows[i].StoreId; if (store == 5 || store == 12 || store == 30) count++; }
        return count;
    }

    [Benchmark, BenchmarkCategory("int set (no gate)")]
    public int IntSet_ValueSet()
    {
        var count = 0; var rows = _rows; var set = _stores;
        for (var i = 0; i < rows.Length; i++) if (set.Matches(rows[i].StoreId)) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("enum set (no gate)")]
    public int EnumSet_HandWritten()
    {
        var count = 0; var rows = _rows;
        for (var i = 0; i < rows.Length; i++) { var status = rows[i].Status; if (status is SaleStatus.Open or SaleStatus.Paid) count++; }
        return count;
    }

    [Benchmark, BenchmarkCategory("enum set (no gate)")]
    public int EnumSet_ValueSet()
    {
        var count = 0; var rows = _rows; var set = _statuses;
        for (var i = 0; i < rows.Length; i++) if (set.Matches(rows[i].Status)) count++;
        return count;
    }

    // Not the same answer: ignoring case is not folding accents. It shows the cost of folding each row value.
    [Benchmark(Baseline = true), BenchmarkCategory("text contains (no gate)")]
    public int Text_IgnoreCase()
    {
        var count = 0; var rows = _rows;
        for (var i = 0; i < rows.Length; i++) if (rows[i].Customer.Contains("silva", StringComparison.OrdinalIgnoreCase)) count++;
        return count;
    }

    [Benchmark, BenchmarkCategory("text contains (no gate)")]
    public int Text_TextMatch()
    {
        var count = 0; var rows = _rows; var text = _customer;
        for (var i = 0; i < rows.Length; i++) if (text.Matches(rows[i].Customer)) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("nullable field (no gate)")]
    public int Nullable_HandWritten()
    {
        var count = 0; var rows = _rows;
        for (var i = 0; i < rows.Length; i++) if (rows[i].Items is { } items && items >= 10) count++;
        return count;
    }

    [Benchmark, BenchmarkCategory("nullable field (no gate)")]
    public int Nullable_Matches()
    {
        var count = 0; var rows = _rows; var range = _items;
        for (var i = 0; i < rows.Length; i++) if (range.Matches(rows[i].Items)) count++;
        return count;
    }

    [Benchmark(Baseline = true), BenchmarkCategory("linq (no gate)")]
    public int Linq_HandWritten()
    {
        var (low, high) = (_low, _high);
        return _rows.Where(s => s.Total > low && s.Total <= high).Count();
    }

    [Benchmark, BenchmarkCategory("linq (no gate)")]
    public int Linq_WhereExtension() => _rows.Where(_total, s => s.Total).Count();
}
