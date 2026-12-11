using CeyizTakip.Core.Budget;

namespace CeyizTakip.Core.Tests;

public class MoneyTests
{
    [Theory]
    [InlineData("1250", "₺1.250,00")]
    [InlineData("0", "₺0,00")]
    [InlineData("250000.5", "₺250.000,50")]
    public void Format_UsesTurkishCurrency(string amount, string expected)
        => Assert.Equal(expected, Money.Format(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("86450", "₺86.450")]
    [InlineData("86450.5", "₺86.451")]   // yarım kuruş yukarı yuvarlanır
    [InlineData("0.4", "₺0")]
    [InlineData("-1500", "-₺1.500")]
    public void FormatWhole_HasNoKurus(string amount, string expected)
        => Assert.Equal(expected, Money.FormatWhole(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void FormatPlain_HasNoSymbol_AndRoundTripsThroughParser()
    {
        var text = Money.FormatPlain(1250.5m);
        Assert.Equal("1.250,50", text);
        Assert.True(MoneyParser.TryParse(text, out var parsed));
        Assert.Equal(1250.5m, parsed);
    }

    [Theory]
    [InlineData("1250.50", 125050)]
    [InlineData("0.01", 1)]
    [InlineData("9999999999.99", 999999999999)]   // numeric(12,2) üst sınırı
    [InlineData("0.005", 1)]                       // yuvarlama yukarı
    public void ToKurus_IsExact(string amount, long expected)
        => Assert.Equal(expected, Money.ToKurus(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Kurus_RoundTrip_KeepsValue()
    {
        Assert.Equal(1250.50m, Money.FromKurus(Money.ToKurus(1250.50m)));
        Assert.Null(Money.ToKurus((decimal?)null));
        Assert.Null(Money.FromKurus((long?)null));
    }
}
