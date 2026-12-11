using System.Globalization;
using CeyizTakip.App.Resources.Strings;
using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;

namespace CeyizTakip.App.ViewModels;

/// <summary>Listede bir ürün satırı: gösterime hazır metinler.</summary>
public sealed class ItemRow(Item item)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public Guid Id => item.Id;
    public string Name => item.Name;
    public bool IsBought => item.Status == ItemStatus.Bought;
    public bool IsHighPriority => item.Priority == ItemPriority.High && !IsBought;

    /// <summary>Dairenin içindeki işaret.</summary>
    public string CheckMark => IsBought ? "✓" : string.Empty;

    public string QuantityText => item.Quantity > 1 ? $"× {item.Quantity}" : string.Empty;

    /// <summary>Alındıysa ödenen (yoksa tahmini), alınmadıysa tahmini toplam fiyat.</summary>
    public string PriceText
    {
        get
        {
            var unit = IsBought ? item.ActualPrice ?? item.EstimatedPrice : item.EstimatedPrice;
            return unit is { } price ? Money.Format(price * item.Quantity) : string.Empty;
        }
    }

    public string NeededByText => item.NeededBy is { } date && !IsBought
        ? string.Format(Strings.NeededByFormat, date.ToString("d MMMM", Turkish))
        : string.Empty;

    public bool HasNeededBy => NeededByText.Length > 0;
}

/// <summary>Kategori başlığı ve altındaki ürünler.</summary>
public sealed class ItemGroup(string title, IEnumerable<ItemRow> rows) : List<ItemRow>(rows)
{
    public string Title { get; } = title;
}
