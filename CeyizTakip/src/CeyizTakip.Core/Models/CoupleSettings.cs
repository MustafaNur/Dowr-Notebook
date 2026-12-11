using CeyizTakip.Core.Budget;

namespace CeyizTakip.Core.Models;

/// <summary>Ayarlar ekranında düzenlenebilen çeyiz bilgileri (doğrulanmış).</summary>
public sealed record CoupleSettings(string Name, DateOnly WeddingDate, decimal TotalBudget);

/// <summary>Ayarlar ekranındaki doğrulama hataları; App bunları Türkçe metne çevirir.</summary>
public enum CoupleSettingsError
{
    None,
    NameRequired,
    NameTooLong,
    WeddingDateRequired,
    WeddingDateInPast,
    BudgetInvalid,
    BudgetTooLarge
}

/// <summary>Ayarlar ekranındaki ad / düğün tarihi / bütçe girişini doğrular.</summary>
public static class CoupleSettingsValidator
{
    public const int MaxNameLength = 60;

    /// <summary>Veritabanındaki numeric(12,2) sütununa sığan en büyük tutar.</summary>
    public const decimal MaxBudget = 9_999_999_999.99m;

    /// <param name="name">Çeyiz adı (baştaki/sondaki boşluklar atılır).</param>
    /// <param name="weddingDate">Seçilen düğün tarihi; boş olamaz.</param>
    /// <param name="budgetText">Yazılan bütçe (tr-TR); boşsa 0 sayılır, negatif olamaz.</param>
    /// <param name="today">Bugün (yerel tarih).</param>
    /// <param name="currentWeddingDate">
    /// Kayıtlı düğün tarihi. Düğün geçmişte kaldıysa ve tarih değiştirilmediyse
    /// diğer alanlar yine kaydedilebilsin diye geçmiş tarih yalnızca değiştirildiğinde reddedilir.
    /// </param>
    public static CoupleSettingsError Validate(
        string? name, DateOnly? weddingDate, string? budgetText,
        DateOnly today, DateOnly? currentWeddingDate,
        out CoupleSettings? settings)
    {
        settings = null;

        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            return CoupleSettingsError.NameRequired;
        if (trimmed.Length > MaxNameLength)
            return CoupleSettingsError.NameTooLong;

        if (weddingDate is not { } date)
            return CoupleSettingsError.WeddingDateRequired;
        if (date < today && date != currentWeddingDate)
            return CoupleSettingsError.WeddingDateInPast;

        if (!MoneyParser.TryParse(budgetText, out var budget))
            return CoupleSettingsError.BudgetInvalid;
        if (budget > MaxBudget)
            return CoupleSettingsError.BudgetTooLarge;

        settings = new CoupleSettings(trimmed, date, budget);
        return CoupleSettingsError.None;
    }
}
