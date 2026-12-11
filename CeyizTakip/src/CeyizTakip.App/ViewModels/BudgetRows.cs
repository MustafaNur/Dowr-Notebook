using CeyizTakip.Core.Budget;

namespace CeyizTakip.App.ViewModels;

/// <summary>
/// Bütçe ekranındaki kategori satırı: simge, ad, toplam tutar ve iki renkli çubuk.
/// Çubuk genişlikleri Grid sütunlarına "yıldız" oranı olarak verilir (harcanan · planlanan · boş).
/// </summary>
public sealed class BudgetCategoryRow(string icon, string name, CategoryTotal total, decimal scale)
{
    public string Icon { get; } = icon;
    public string Name { get; } = name;
    public string TotalText { get; } = Money.FormatWhole(total.Total);

    public GridLength SpentWidth { get; } = Star(total.Spent, scale);
    public GridLength PlannedWidth { get; } = Star(total.Planned, scale);
    public GridLength RestWidth { get; } = Star(Math.Max(0m, scale - total.Total), scale, fallback: 1);

    private static GridLength Star(decimal part, decimal scale, double fallback = 0)
        => new(scale > 0 ? (double)(part / scale) : fallback, GridUnitType.Star);
}
