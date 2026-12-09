using YFex.Cryptography;
using YFex.Diagnostics;
using YFex.Installations;

namespace YFex.Tests.Values;

/// <summary>VO-P3: core types that implement the marker by hand (primitive values ⚑VO16).</summary>
public sealed class CorePrimitiveValueTests
{
    [Fact]
    public void Guid_ids_round_trip_through_the_marker()
    {
        Guid g = Guid.CreateVersion7();
        ReadBack<KeyId, Guid>(g).Should().Be(g);
        ReadBack<InstallationId, Guid>(g).Should().Be(g);
        KeyId.From(g).Should().Be(new KeyId(g));
        InstallationId.From(g).Should().Be(new InstallationId(g));
    }

    [Theory]
    [InlineData("47.5", 1)]
    [InlineData("47.5000", 4)]
    [InlineData("10", 0)]
    [InlineData("-3.25", 2)]
    public void Percentual_From_keeps_the_decimal_scale(string text, int places)
    {
        decimal stored = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        Percentual p = Percentual.From(stored);
        p.DecimalPlaces.Should().Be(places);
        p.ToString().Should().Be(text);
        ValueOf<Percentual, decimal>(p).Scale.Should().Be((byte)places);
    }

    [Fact]
    public void Percentual_Value_reads_back_equal_also_when_rounding_dropped_trailing_zeros()
    {
        // Math.Round keeps 47.5 at scale 1 although the instance has 2 places.
        Percentual p = Percentual.FromPercentage(47.5m, 2);
        p.ToPercentageValue().Scale.Should().Be(1);

        decimal stored = ValueOf<Percentual, decimal>(p);
        stored.Should().Be(47.50m);
        stored.Scale.Should().Be(2);
        Percentual.From(stored).Should().Be(p);
    }

    [Fact]
    public void Hand_written_log_writers_win_over_the_marker_default()
    {
        Span<byte> buffer = stackalloc byte[256];
        var w = new LogWriter(buffer);
        Guid g = Guid.CreateVersion7();
        w.Write(0, InstallationId.From(g));
        w.Write(1, KeyId.From(g));

        var r = new LogFieldReader(w.Written);
        r.TryRead(out LogField installation).Should().BeTrue();
        installation.Kind.Should().Be(LogValueKind.Guid);
        r.TryRead(out LogField key).Should().BeTrue();
        key.Kind.Should().Be(LogValueKind.Text);
        key.GetText(out _).ToString().Should().Be(g.ToString("D"));
    }

    private static T ReadBack<TSelf, T>(T stored) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
        => TSelf.From(stored).Value;

    private static T ValueOf<TSelf, T>(TSelf value) where TSelf : struct, IPrimitiveValue<TSelf, T> where T : notnull, IEquatable<T>
        => value.Value;
}
