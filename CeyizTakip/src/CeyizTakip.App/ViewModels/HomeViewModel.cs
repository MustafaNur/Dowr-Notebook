using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>
/// Ana sayfa: düğüne kalan gün, tamamlanma durumu, bütçe özeti, kategoriler ve öne çıkan alınacaklar.
/// Veri cihazdaki kopyadan okunur; ilk açılışta arka planda sunucuyla eşitlenir.
/// </summary>
public sealed partial class HomeViewModel(
    ICoupleService couples,
    IItemService items,
    INavigationService navigation) : BaseViewModel
{
    private Couple? _couple;
    private bool _initialSyncDone;

    [ObservableProperty]
    public partial string CoupleName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Initials { get; set; } = string.Empty;

    // Geri sayım hapı: "Düğüne " + "182 gün" (kalın) + " kaldı". Gün yoksa yalnızca ön ek gösterilir.
    [ObservableProperty]
    public partial string CountdownPrefix { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CountdownValue { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CountdownSuffix { get; set; } = string.Empty;

    /// <summary>Gösterge için 0–1 arası oran.</summary>
    [ObservableProperty]
    public partial double CompletionRatio { get; set; }

    [ObservableProperty]
    public partial string CompletionPercentText { get; set; } = string.Format(Strings.CompletionPercentFormat, 0);

    [ObservableProperty]
    public partial string CompletionCountText { get; set; } = string.Format(Strings.CompletionCountFormat, 0, 0);

    [ObservableProperty]
    public partial string SpentText { get; set; } = Money.FormatWhole(0);

    [ObservableProperty]
    public partial string TotalBudgetText { get; set; } = Money.FormatWhole(0);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMonthlyTarget))]
    public partial string? MonthlyTargetText { get; set; }

    public bool HasMonthlyTarget => MonthlyTargetText is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverBudget))]
    public partial string? OverBudgetText { get; set; }

    public bool IsOverBudget => OverBudgetText is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCategories))]
    public partial IReadOnlyList<CategoryTile> Categories { get; set; } = [];

    public bool HasCategories => Categories.Count > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFeatured), nameof(IsFeaturedEmpty))]
    public partial IReadOnlyList<FeaturedRow> Featured { get; set; } = [];

    public bool HasFeatured => Featured.Count > 0;
    public bool IsFeaturedEmpty => !HasFeatured;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    /// <summary>Sayfa görünürken çağrılır: yerel veriyi gösterir, ilk seferde arka planda eşitler.</summary>
    public async Task OnAppearingAsync()
    {
        items.Changed += OnItemsChanged;
        couples.Changed += OnCoupleChanged;
        // Düğün tarihi / bütçe sayfa kapalıyken değişmiş olabilir: her açılışta cihazdan yeniden oku.
        _couple = await couples.GetCachedCoupleAsync() ?? _couple;
        await LoadAsync();

        if (!_initialSyncDone)
        {
            _initialSyncDone = true;
            await SyncAsync(showError: false);
        }
    }

    public void OnDisappearing()
    {
        items.Changed -= OnItemsChanged;
        couples.Changed -= OnCoupleChanged;
    }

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

    [RelayCommand]
    private Task OpenItemAsync(FeaturedRow row) => navigation.GoToItemAsync(row.Id);

    [RelayCommand]
    private Task AddItemAsync() => navigation.GoToItemAsync(null);

    [RelayCommand]
    private Task OpenListsAsync() => navigation.GoToListsAsync();

    /// <summary>Çeyiz bilgisini (tarih, bütçe) ve ürünleri sunucudan çeker.</summary>
    private async Task SyncAsync(bool showError)
    {
        try
        {
            ErrorMessage = null;
            _couple = await couples.GetMyCoupleAsync() ?? _couple;
            await items.SyncAsync();
            await LoadAsync();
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
            _couple ??= await couples.GetCachedCoupleAsync();
            var categories = await items.GetCategoriesAsync();
            var allItems = await items.GetItemsAsync();
            Rebuild(categories, allItems, DateOnly.FromDateTime(DateTime.Now));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            ErrorMessage = ErrorMessages.From(ex);
        }
    }

    private void OnItemsChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());

    /// <summary>Eş düğün tarihini ya da bütçeyi değiştirdi: yeni değerlerle yeniden çiz.</summary>
    private void OnCoupleChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            _couple = await couples.GetCachedCoupleAsync() ?? _couple;
            await LoadAsync();
        });

    private void Rebuild(IReadOnlyList<Category> categories, IReadOnlyList<Item> allItems, DateOnly today)
    {
        var couple = _couple ?? new Couple();

        // Başlık
        CoupleName = couple.Name;
        Initials = CoupleInitials.From(couple.Name);

        // Geri sayım
        var summary = BudgetCalculator.Summarize(couple, allItems, today);
        (CountdownPrefix, CountdownValue, CountdownSuffix) = summary.DaysUntilWedding switch
        {
            null => (Strings.WeddingDateMissing, string.Empty, string.Empty),
            < 0 => (Strings.WeddingPassed, string.Empty, string.Empty),
            0 => (Strings.WeddingIsToday, string.Empty, string.Empty),
            int days => (Strings.DaysLeftPrefix, string.Format(Strings.DaysLeftFormat, days), Strings.DaysLeftSuffix)
        };

        // Tamamlanma
        var completion = BudgetCalculator.CompletionOf(allItems);
        CompletionRatio = completion.Total == 0 ? 0 : (double)completion.Bought / completion.Total;
        CompletionPercentText = string.Format(Strings.CompletionPercentFormat, completion.Percent);
        CompletionCountText = string.Format(Strings.CompletionCountFormat, completion.Bought, completion.Total);

        // Bütçe
        SpentText = Money.FormatWhole(summary.Spent);
        TotalBudgetText = Money.FormatWhole(summary.TotalBudget);
        MonthlyTargetText = summary.MonthlyTarget > 0
            ? string.Format(Strings.MonthlyTargetFormat, Money.FormatWhole(summary.MonthlyTarget))
            : null;
        OverBudgetText = summary.IsOverBudget
            ? string.Format(Strings.OverBudgetFormat, Money.FormatWhole(summary.Planned - summary.Remaining))
            : null;

        // Kategoriler
        var categoryById = categories.ToDictionary(c => c.Id);
        Categories = BudgetCalculator.ProgressByCategory(allItems)
            .Select(p => p.CategoryId is { } id && categoryById.TryGetValue(id, out var c)
                ? new CategoryTile(c.Icon ?? string.Empty, c.Name, p)
                : new CategoryTile("📦", Strings.Uncategorized, p))
            .ToList();

        // Öne çıkan alınacaklar
        Featured = BudgetCalculator.FeaturedToBuy(allItems, couple.WeddingDate, today)
            .Select(f => new FeaturedRow(
                f,
                f.Item.CategoryId is { } id && categoryById.TryGetValue(id, out var c) ? c.Icon ?? "📦" : "📦",
                today))
            .ToList();
    }
}
