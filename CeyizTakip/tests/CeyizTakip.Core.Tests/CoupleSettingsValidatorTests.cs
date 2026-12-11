using CeyizTakip.Core.Models;

namespace CeyizTakip.Core.Tests;

public class CoupleSettingsValidatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);
    private static readonly DateOnly Future = new(2027, 6, 11);

    [Fact]
    public void Valid_ReturnsTrimmedSettings()
    {
        var error = CoupleSettingsValidator.Validate("  Ayşe & Can ", Future, "250.000", Today, null, out var settings);

        Assert.Equal(CoupleSettingsError.None, error);
        Assert.Equal(new CoupleSettings("Ayşe & Can", Future, 250_000m), settings);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyName_IsRejected(string? name)
    {
        var error = CoupleSettingsValidator.Validate(name, Future, "1", Today, null, out var settings);

        Assert.Equal(CoupleSettingsError.NameRequired, error);
        Assert.Null(settings);
    }

    [Fact]
    public void TooLongName_IsRejected()
    {
        var name = new string('a', CoupleSettingsValidator.MaxNameLength + 1);
        Assert.Equal(CoupleSettingsError.NameTooLong,
            CoupleSettingsValidator.Validate(name, Future, "1", Today, null, out _));
    }

    [Fact]
    public void MissingDate_IsRejected() =>
        Assert.Equal(CoupleSettingsError.WeddingDateRequired,
            CoupleSettingsValidator.Validate("A & B", null, "1", Today, Future, out _));

    [Fact]
    public void Today_IsAllowed() =>
        Assert.Equal(CoupleSettingsError.None,
            CoupleSettingsValidator.Validate("A & B", Today, "1", Today, Future, out _));

    [Fact]
    public void NewPastDate_IsRejected() =>
        Assert.Equal(CoupleSettingsError.WeddingDateInPast,
            CoupleSettingsValidator.Validate("A & B", Today.AddDays(-1), "1", Today, Future, out _));

    [Fact]
    public void UnchangedPastDate_IsAllowed()
    {
        // Düğün geçmişte kaldı; kullanıcı yalnızca bütçeyi değiştiriyor.
        var past = Today.AddDays(-10);
        Assert.Equal(CoupleSettingsError.None,
            CoupleSettingsValidator.Validate("A & B", past, "5.000", Today, past, out _));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("-250.000")]
    [InlineData("abc")]
    [InlineData("1,999")]
    public void InvalidOrNegativeBudget_IsRejected(string text) =>
        Assert.Equal(CoupleSettingsError.BudgetInvalid,
            CoupleSettingsValidator.Validate("A & B", Future, text, Today, null, out _));

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    public void EmptyOrZeroBudget_IsZero(string text)
    {
        Assert.Equal(CoupleSettingsError.None,
            CoupleSettingsValidator.Validate("A & B", Future, text, Today, null, out var settings));
        Assert.Equal(0m, settings!.TotalBudget);
    }

    [Fact]
    public void BudgetAboveDatabaseLimit_IsRejected() =>
        Assert.Equal(CoupleSettingsError.BudgetTooLarge,
            CoupleSettingsValidator.Validate("A & B", Future, "10.000.000.000", Today, null, out _));

    [Fact]
    public void BudgetAtDatabaseLimit_IsAllowed() =>
        Assert.Equal(CoupleSettingsError.None,
            CoupleSettingsValidator.Validate("A & B", Future, "9.999.999.999,99", Today, null, out _));
}
