using CeyizTakip.Core.Models;
using CeyizTakip.Core.Templates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>Kurulum ekranında hazır listedeki seçilebilir tek bir ürün.</summary>
public sealed partial class TemplateChoice(TemplateCategory category, TemplateItem item) : ObservableObject
{
    public TemplateCategory Category { get; } = category;
    public TemplateItem Item { get; } = item;

    public string Name => Item.Name;
    public string QuantityText => Item.Quantity > 1 ? $"× {Item.Quantity}" : string.Empty;
    public bool IsHighPriority => Item.Priority == ItemPriority.High;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Satırın herhangi bir yerine dokununca seçimi değiştirir.</summary>
    [RelayCommand]
    private void Toggle() => IsSelected = !IsSelected;
}

/// <summary>Bir kategori başlığı ve altındaki ürünler (gruplu liste için).</summary>
public sealed class TemplateGroup(TemplateCategory category, IEnumerable<TemplateChoice> choices)
    : List<TemplateChoice>(choices)
{
    public string Title { get; } = $"{category.Icon} {category.Name}";
}
