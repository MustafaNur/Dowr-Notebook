using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>
/// Bütçe ekranı: toplam bütçe ve dağılım çubuğu, dört özet kutusu, bütçe durumu notu, kategori dağılımı.
/// Veri cihazdaki kopyadan okunur; ürünler değişince ekran kendiliğinden yenilenir.
/// </summary>
public sealed partial class BudgetViewModel(
    ICoupleService couples,
    IItemService items) : BaseViewModel
{
    private Couple? _couple;

    // ----- Toplam bütçe kartı -----

    [ObservableProperty]
    public partial string TotalBudgetText { get; set; } = Money.FormatWhole(0);

    [ObservableProperty]
    public partial GridLength SpentWidth { get; set; } = new(0, GridUnitType.Star);

    [ObservableProperty]
    public partial GridLength PlannedWidth { get; set; } = new(0, GridUnitType.Star);

    [ObservableProperty]
    public partial GridLength FreeWidth { get; set; } = new(1, GridUnitType.Star);

    [ObservableProperty]
    public partial string SpentPercentText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PlannedPercentText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FreePercentText { get; set; } = string.Empty;

    // ----- Özet kutuları -----

    [ObservableProperty]
    public partial string SpentText { get; set; } = Money.FormatWhole(0);

    [ObservableProperty]
    public partial string PlannedText { get; set; } = Money.FormatWhole(0);

    [ObservableProperty]
    public partial string RemainingText { get; set; } = Money.FormatWhole(0);

    [ObservableProperty]
    public partial bool IsRemainingNegative { get; set; }

    [ObservableProperty]
    public partial string MonthsLeftText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MonthlyTargetText { get; set; } = Money.FormatWhole(0);

    // ----- Durum notu: yalnızca biri görünür -----

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverBudget), nameof(IsWithinBudget))]
    public partial string? OverBudgetText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWithinBudget))]
    public partial bool IsBudgetMissing { get; set; }

    public bool IsOverBudget => OverBudgetText is not null;
    public bool IsWithinBudget => !IsOverBudget && !IsBudgetMissing;

    // ----- Kategori dağılımı -----

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCategories), nameof(IsCategoriesEmpty))]
    public partial IReadOnlyList<BudgetCategoryRow> Categories { get; set; } = [];

    public bool HasCategories => Categories.Count > 0;
    public bool IsCategoriesEmpty => !HasCategories;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    /// <summary>Sayfa görünürken çağrılır: yerel veriyi gösterir ve değişiklikleri dinler.</summary>
    public async Task OnAppearingAsync()
    {
        items.Changed += OnItemsChanged;
        couples.Changed += OnCoupleChanged;
        // Bütçe veya düğün tarihi başka ekranda değişmiş olabilir: her açılışta yeniden oku.
        _couple = await couples.GetCachedCoupleAsync() ?? _couple;
        await LoadAsync();
    }

    public void OnDisappearing()
    {
        items.Changed -= OnItemsChanged;
        couples.Changed -= OnCoupleChanged;
    }

    /// <summary>Aşağı çekince: çeyiz bilgisini ve ürünleri sunucudan çeker.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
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
            ErrorMessage = Strings.SyncFailed;
        }
        finally
        {
            IsRefreshing = false;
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
        var summary = BudgetCalculator.Summarize(couple, allItems, today);

        // Toplam bütçe kartı
        TotalBudgetText = Money.FormatWhole(summary.TotalBudget);
        var split = BudgetCalculator.Split(summary.TotalBudget, summary.Spent, summary.Planned);
        bool hasBudget = summary.TotalBudget > 0;
        SpentWidth = new GridLength(split.SpentPercent, GridUnitType.Star);
        PlannedWidth = new GridLength(split.PlannedPercent, GridUnitType.Star);
        FreeWidth = new GridLength(hasBudget ? split.FreePercent : 1, GridUnitType.Star);
        SpentPercentText = Percent(split.SpentPercent);
        PlannedPercentText = Percent(split.PlannedPercent);
        FreePercentText = Percent(split.FreePercent);

        // Özet kutuları
        SpentText = Money.FormatWhole(summary.Spent);
        PlannedText = Money.FormatWhole(summary.Planned);
        RemainingText = Money.FormatWhole(summary.Remaining);
        IsRemainingNegative = summary.Remaining < 0;
        MonthsLeftText = summary.MonthsRemaining > 0
            ? string.Format(Strings.BudgetMonthsLeftFormat, summary.MonthsRemaining)
            : string.Empty;
        MonthlyTargetText = Money.FormatWhole(summary.MonthlyTarget);

        // Durum notu
        IsBudgetMissing = !hasBudget;
        OverBudgetText = hasBudget && summary.IsOverBudget
            ? string.Format(Strings.OverBudgetFormat, Money.FormatWhole(summary.Planned - summary.Remaining))
            : null;

        // Kategori dağılımı: tutarı olan kategoriler, büyükten küçüğe
        var totals = BudgetCalculator.ByCategory(allItems).Where(t => t.Total > 0).ToList();
        decimal scale = BudgetCalculator.CategoryScale(summary.TotalBudget, totals);
        var categoryById = categories.ToDictionary(c => c.Id);
        Categories = totals
            .Select(t => t.CategoryId is { } id && categoryById.TryGetValue(id, out var c)
                ? new BudgetCategoryRow(c.Icon ?? "📦", c.Name, t, scale)
                : new BudgetCategoryRow("📦", Strings.Uncategorized, t, scale))
            .ToList();
    }

    private static string Percent(int value) => string.Format(Strings.PercentFormat, value);
}
