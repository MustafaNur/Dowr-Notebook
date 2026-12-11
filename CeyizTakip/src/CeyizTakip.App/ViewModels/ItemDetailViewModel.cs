using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>Seçim kutusunda bir kategori. Picker metni ToString'den alır.</summary>
public sealed record CategoryOption(Guid? Id, string Title)
{
    public override string ToString() => Title;
}

/// <summary>Seçim kutusunda bir öncelik.</summary>
public sealed record PriorityOption(ItemPriority Value, string Title)
{
    public override string ToString() => Title;
}

/// <summary>
/// Ürün detayı: yeni ürün ekleme, düzenleme ve silme.
/// Açılırken "id" parametresi gelirse düzenleme, gelmezse yeni ürün.
/// </summary>
public sealed partial class ItemDetailViewModel(
    IItemService items,
    INavigationService navigation,
    IDialogService dialogs) : BaseViewModel, IQueryAttributable
{
    private Item? _original;

    public IReadOnlyList<PriorityOption> Priorities { get; } =
    [
        new(ItemPriority.High, Strings.PriorityHigh),
        new(ItemPriority.Normal, Strings.PriorityNormal),
        new(ItemPriority.Low, Strings.PriorityLow)
    ];

    [ObservableProperty]
    public partial IReadOnlyList<CategoryOption> Categories { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsExisting))]
    public partial bool IsNew { get; set; } = true;

    public bool IsExisting => !IsNew;

    [ObservableProperty]
    public partial string PageTitle { get; set; } = Strings.NewItemTitle;

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial CategoryOption? SelectedCategory { get; set; }

    [ObservableProperty]
    public partial double Quantity { get; set; } = 1;   // Stepper double ister; kaydederken int'e çevrilir

    [ObservableProperty]
    public partial string EstimatedPriceText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ActualPriceText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsBought { get; set; }

    [ObservableProperty]
    public partial PriorityOption? SelectedPriority { get; set; }

    [ObservableProperty]
    public partial bool HasNeededBy { get; set; }

    [ObservableProperty]
    public partial DateTime? NeededBy { get; set; } = DateTime.Today.AddMonths(1);

    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;

    public string QuantityText => ((int)Quantity).ToString();

    partial void OnQuantityChanged(double value) => OnPropertyChanged(nameof(QuantityText));

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Guid? id = query.TryGetValue("id", out var value) && Guid.TryParse(value?.ToString(), out var parsed)
            ? parsed
            : null;
        LoadCommand.Execute(id);
    }

    [RelayCommand]
    private Task LoadAsync(Guid? id) => RunAsync(async () =>
    {
        var categories = await items.GetCategoriesAsync();
        Categories = categories
            .Select(c => new CategoryOption(c.Id, $"{c.Icon} {c.Name}".Trim()))
            .Append(new CategoryOption(null, Strings.Uncategorized))
            .ToList();

        if (id is null)
        {
            IsNew = true;
            PageTitle = Strings.NewItemTitle;
            SelectedPriority = Priorities[1];
            SelectedCategory = Categories[0];
            return;
        }

        _original = await items.GetItemAsync(id.Value) ?? throw new AppException(Strings.ItemNotFound);
        IsNew = false;
        PageTitle = Strings.EditItemTitle;
        Name = _original.Name;
        SelectedCategory = Categories.FirstOrDefault(c => c.Id == _original.CategoryId) ?? Categories[^1];
        Quantity = _original.Quantity;
        EstimatedPriceText = _original.EstimatedPrice is { } est ? Money.FormatPlain(est) : string.Empty;
        ActualPriceText = _original.ActualPrice is { } act ? Money.FormatPlain(act) : string.Empty;
        IsBought = _original.Status == ItemStatus.Bought;
        SelectedPriority = Priorities.First(p => p.Value == _original.Priority);
        HasNeededBy = _original.NeededBy is not null;
        if (_original.NeededBy is { } date)
            NeededBy = date.ToDateTime(TimeOnly.MinValue);
        Note = _original.Note ?? string.Empty;
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        var name = Name.Trim();
        if (name.Length == 0)
            throw new AppException(Strings.ItemNameRequired);

        var quantity = (int)Quantity;
        if (quantity < 1)
            throw new AppException(Strings.QuantityInvalid);

        if (!MoneyParser.TryParse(EstimatedPriceText, out var estimated) ||
            !MoneyParser.TryParse(ActualPriceText, out var actual))
            throw new AppException(Strings.PriceInvalid);

        // Düzenlemede eski nesne kopyalanır; böylece oluşturma bilgileri korunur.
        var item = _original ?? new Item();
        item.Name = name;
        item.CategoryId = SelectedCategory?.Id;
        item.Quantity = quantity;
        // Boş kutu = fiyat girilmemiş (0 değil).
        item.EstimatedPrice = string.IsNullOrWhiteSpace(EstimatedPriceText) ? null : estimated;
        item.ActualPrice = string.IsNullOrWhiteSpace(ActualPriceText) ? null : actual;
        item.Status = IsBought ? ItemStatus.Bought : ItemStatus.ToBuy;
        item.Priority = SelectedPriority?.Value ?? ItemPriority.Normal;
        item.NeededBy = HasNeededBy && NeededBy is { } d ? DateOnly.FromDateTime(d) : null;
        item.Note = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim();

        await items.SaveItemAsync(item);
        await navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task DeleteAsync() => RunAsync(async () =>
    {
        if (_original is null)
            return;

        var confirmed = await dialogs.ConfirmAsync(Strings.DeleteItemTitle,
            string.Format(Strings.DeleteItemMessage, _original.Name), Strings.Delete, Strings.Cancel);
        if (!confirmed)
            return;

        await items.DeleteItemAsync(_original.Id);
        await navigation.GoBackAsync();
    });
}
