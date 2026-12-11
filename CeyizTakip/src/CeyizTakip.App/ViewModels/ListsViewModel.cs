using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CeyizTakip.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>
/// Listeler: üstte "Alınacaklar / Alınanlar" sekmeleri, altta kategoriye göre gruplu ürünler.
/// Veri cihazdaki kopyadan okunur; aşağı çekince sunucuyla eşitlenir.
/// </summary>
public sealed partial class ListsViewModel(IItemService items, INavigationService navigation) : BaseViewModel
{
    private IReadOnlyList<Item> _items = [];
    private IReadOnlyList<Category> _categories = [];
    private bool _initialSyncDone;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowToBuy), nameof(EmptyText))]
    public partial bool ShowBought { get; set; }

    public bool ShowToBuy => !ShowBought;

    [ObservableProperty]
    public partial IReadOnlyList<ItemGroup> Groups { get; set; } = [];

    [ObservableProperty]
    public partial string ToBuyTabText { get; set; } = string.Format(Strings.ToBuyTabFormat, 0);

    [ObservableProperty]
    public partial string BoughtTabText { get; set; } = string.Format(Strings.BoughtTabFormat, 0);

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    public string EmptyText => ShowBought ? Strings.EmptyBought : Strings.EmptyToBuy;

    /// <summary>Sayfa görünürken çağrılır: yerel veriyi gösterir, ilk seferde arka planda eşitler.</summary>
    public async Task OnAppearingAsync()
    {
        items.Changed += OnItemsChanged;
        await LoadAsync();

        if (!_initialSyncDone)
        {
            _initialSyncDone = true;
            await SyncAsync(showError: false);
        }
    }

    public void OnDisappearing() => items.Changed -= OnItemsChanged;

    partial void OnShowBoughtChanged(bool value) => Rebuild();

    [RelayCommand]
    private void SelectToBuy() => ShowBought = false;

    [RelayCommand]
    private void SelectBought() => ShowBought = true;

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            await SyncAsync(showError: true);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    // RunAsync kullanılmaz: o, iş sürerken gelen çağrıları atlar; burada her dokunuş işlenmeli.
    [RelayCommand]
    private async Task ToggleStatusAsync(ItemRow row)
    {
        try
        {
            await items.ToggleStatusAsync(row.Id);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            ErrorMessage = ErrorMessages.From(ex);
        }
    }

    [RelayCommand]
    private Task OpenItemAsync(ItemRow row) => navigation.GoToItemAsync(row.Id);

    [RelayCommand]
    private Task AddItemAsync() => navigation.GoToItemAsync(null);

    private async Task SyncAsync(bool showError)
    {
        try
        {
            ErrorMessage = null;
            await items.SyncAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            if (showError)
                ErrorMessage = Strings.SyncFailed;
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            _categories = await items.GetCategoriesAsync();
            _items = await items.GetItemsAsync();
            Rebuild();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            ErrorMessage = ErrorMessages.From(ex);
        }
    }

    private void OnItemsChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());

    private void Rebuild()
    {
        var toBuy = _items.Count(i => i.Status == ItemStatus.ToBuy);
        ToBuyTabText = string.Format(Strings.ToBuyTabFormat, toBuy);
        BoughtTabText = string.Format(Strings.BoughtTabFormat, _items.Count - toBuy);

        var status = ShowBought ? ItemStatus.Bought : ItemStatus.ToBuy;
        var visible = _items.Where(i => i.Status == status);

        // Alınacaklarda: yaklaşan son tarih önce, sonra öncelik, sonra ad.
        var ordered = ShowBought
            ? visible.OrderBy(i => i.Name, StringComparer.Create(TurkishCulture, true))
            : visible
                .OrderBy(i => i.NeededBy ?? DateOnly.MaxValue)
                .ThenBy(i => i.Priority)   // High, Normal, Low
                .ThenBy(i => i.Name, StringComparer.Create(TurkishCulture, true));

        var categoryById = _categories.ToDictionary(c => c.Id);
        Groups = ordered
            .GroupBy(i => i.CategoryId is { } id && categoryById.ContainsKey(id) ? id : (Guid?)null)
            .OrderBy(g => g.Key is { } id ? categoryById[id].SortOrder : int.MaxValue)
            .Select(g => new ItemGroup(
                g.Key is { } id ? $"{categoryById[id].Icon} {categoryById[id].Name}".Trim() : Strings.Uncategorized,
                g.Select(i => new ItemRow(i))))
            .ToList();

        IsEmpty = Groups.Count == 0;
    }

    private static readonly System.Globalization.CultureInfo TurkishCulture =
        System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
}
