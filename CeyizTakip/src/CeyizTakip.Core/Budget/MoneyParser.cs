using System.Globalization;

namespace CeyizTakip.Core.Budget;

/// <summary>
/// Kullanıcının yazdığı TL tutarını okur. Türkçe yazım kuralları geçerlidir:
/// nokta binlik ayırıcı, virgül kuruş ayırıcı ("150.000", "1.250,50", "₺ 300").
/// </summary>
public static class MoneyParser
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Boş metin 0 kabul edilir. Negatif, 2'den fazla kuruş basamağı veya bozuk metin geçersizdir.</summary>
    public static bool TryParse(string? text, out decimal amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(text))
            return true;

        var cleaned = text.Replace("₺", string.Empty).Replace("TL", string.Empty, StringComparison.OrdinalIgnoreCase);
        cleaned = new string(cleaned.Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (cleaned.Length == 0)
            return true;

        if (!decimal.TryParse(cleaned, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, Turkish, out var value))
            return false;

        if (value < 0 || decimal.Round(value, 2) != value)
            return false;

        amount = value;
        return true;
    }
}
