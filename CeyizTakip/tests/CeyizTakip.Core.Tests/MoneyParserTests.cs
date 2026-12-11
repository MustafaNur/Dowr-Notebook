using CeyizTakip.Core.Budget;

namespace CeyizTakip.Core.Tests;

public class MoneyParserTests
{
    [Theory]
    [InlineData("150000", "150000")]
    [InlineData("150.000", "150000")]
    [InlineData("1.250,50", "1250.50")]
    [InlineData("1250,5", "1250.5")]
    [InlineData("₺ 300", "300")]
    [InlineData("300 TL", "300")]
    [InlineData(" 2 500 ", "2500")]
    public void TryParse_ValidTurkishAmounts(string input, string expected)
    {
        Assert.True(MoneyParser.TryParse(input, out var amount));
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("₺")]
    public void TryParse_EmptyMeansZero(string? input)
    {
        Assert.True(MoneyParser.TryParse(input, out var amount));
        Assert.Equal(0m, amount);
    }

    [Theory]
    [InlineData("-100")]
    [InlineData("abc")]
    [InlineData("10,555")]
    [InlineData("1,2,3")]
    public void TryParse_RejectsInvalid(string input)
    {
        Assert.False(MoneyParser.TryParse(input, out var amount));
        Assert.Equal(0m, amount);
    }
}
