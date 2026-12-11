using System.Globalization;

namespace CeyizTakip.Core.Models;

/// <summary>Çeyiz adından baş harfler: "Ayşe &amp; Can" → "A&amp;C", "Ayşe ve Can" → "A&amp;C", "Ayşe" → "A".</summary>
public static class CoupleInitials
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] Separators = ["&", "+", " ve ", " Ve ", " VE ", ","];

    public static string From(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        var letters = name
            .Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.FirstOrDefault(char.IsLetter))
            .Where(c => c != default)
            .Take(2)
            .Select(c => char.ToUpper(c, Turkish))
            .ToList();

        return string.Join("&", letters);
    }
}
