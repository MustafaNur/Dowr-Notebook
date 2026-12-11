using System.Globalization;

namespace CeyizTakip.Core.Budget;

/// <summary>TL tutarlarıyla ilgili küçük yardımcılar.</summary>
public static class Money
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Ekranda gösterim: 1250 → "₺1.250,00".</summary>
    public static string Format(decimal amount) => amount.ToString("C2", Turkish);

    /// <summary>Özet kartlarında kısa gösterim, kuruşsuz: 86450.75 → "₺86.451".</summary>
    public static string FormatWhole(decimal amount) =>
        decimal.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("C0", Turkish);

    /// <summary>Düzenleme kutusunda gösterim: 1250.5 → "1.250,50" (sembolsüz).</summary>
    public static string FormatPlain(decimal amount) => amount.ToString("N2", Turkish);

    /// <summary>
    /// Kuruşa çevirir. Yerel SQLite decimal'i double olarak sakladığı için
    /// tutarlar cihazda tam sayı kuruş olarak tutulur (kayıpsız).
    /// </summary>
    public static long ToKurus(decimal amount) =>
        (long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);

    public static decimal FromKurus(long kurus) => kurus / 100m;

    public static long? ToKurus(decimal? amount) => amount is { } a ? ToKurus(a) : null;

    public static decimal? FromKurus(long? kurus) => kurus is { } k ? FromKurus(k) : null;
}
