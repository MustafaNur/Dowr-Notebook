using CeyizTakip.Core.Models;

namespace CeyizTakip.Core.Tests;

public class CoupleInitialsTests
{
    [Theory]
    [InlineData("Ayşe & Can", "A&C")]
    [InlineData("ayşe&can", "A&C")]
    [InlineData("İrem ve Ömer", "İ&Ö")]
    [InlineData("ilkay + ozan", "İ&O")]   // Türkçe büyük harf: i → İ
    [InlineData("Ayşe", "A")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    [InlineData("Ali & Veli & Ayşe", "A&V")]
    public void From_TakesFirstLetterOfEachName(string? name, string expected)
        => Assert.Equal(expected, CoupleInitials.From(name));
}
