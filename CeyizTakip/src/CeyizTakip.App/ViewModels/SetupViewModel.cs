using System.ComponentModel;
using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;
using CeyizTakip.Core.Templates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>
/// Kurulum: düğün tarihi, toplam bütçe ve hazır listeden ürün seçimi.
/// Kaydedilince çeyiz "kurulmuş" sayılır (wedding_date dolu) ve ana sayfaya geçilir.
/// </summary>
public sealed partial class SetupViewModel : BaseViewModel
{
    private readonly ICoupleService _couples;
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;
    private Guid? _coupleId;

    public SetupViewModel(ICoupleService couples, IAuthService auth, INavigationService navigation)
    {
        _couples = couples;
        _auth = auth;
        _navigation = navigation;

        // Varsayılan seçim: düşük öncelikliler hariç hepsi işaretli.
        Groups = TemplateCatalog.Default
            .Select(category => new TemplateGroup(category, category.Items.Select(item =>
                new TemplateChoice(category, item) { IsSelected = item.Priority != ItemPriority.Low })))
            .ToList();

        foreach (var choice in AllChoices)
            choice.PropertyChanged += OnChoiceChanged;

        SelectedCount = AllChoices.Count(c => c.IsSelected);
    }

    public IReadOnlyList<TemplateGroup> Groups { get; }

    private IEnumerable<TemplateChoice> AllChoices => Groups.SelectMany(g => g);

    public DateTime MinimumWeddingDate => DateTime.Today;

    [ObservableProperty]
    public partial DateTime? WeddingDate { get; set; } = DateTime.Today.AddMonths(6);

    [ObservableProperty]
    public partial string BudgetText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedCountText))]
    public partial int SelectedCount { get; set; }

    public string SelectedCountText => string.Format(Strings.SelectedCountFormat, SelectedCount);

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var couple = await _couples.GetMyCoupleAsync();
        if (couple is null || couple.WeddingDate is not null)
        {
            // Çeyiz yoksa eşleşmeye, eşi kurulumu bitirdiyse ana sayfaya gider.
            await _navigation.GoToStartAsync();
            return;
        }

        _coupleId = couple.Id;
    });

    [RelayCommand]
    private void SelectAll() => SetAll(true);

    [RelayCommand]
    private void SelectNone() => SetAll(false);

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (WeddingDate is not { } date)
            throw new AppException(Strings.WeddingDateRequired);
        if (date.Date < DateTime.Today)
            throw new AppException(Strings.WeddingDateInPast);
        if (!MoneyParser.TryParse(BudgetText, out var budget))
            throw new AppException(Strings.BudgetInvalid);

        var coupleId = _coupleId ?? throw new AppException(Strings.CoupleNotFound);
        var userId = _auth.CurrentUserId ?? throw new AppException(Strings.CoupleNotFound);

        var selected = AllChoices.Where(c => c.IsSelected).Select(c => (c.Category, c.Item));
        var (categories, items) = TemplateCatalog.CreateForCouple(coupleId, userId, selected, DateTimeOffset.UtcNow);

        await _couples.CompleteSetupAsync(coupleId, DateOnly.FromDateTime(date), budget, categories, items);
        await _navigation.GoToMainAsync();
    });

    private void SetAll(bool value)
    {
        foreach (var choice in AllChoices)
            choice.IsSelected = value;
    }

    private void OnChoiceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TemplateChoice.IsSelected))
            SelectedCount = AllChoices.Count(c => c.IsSelected);
    }
}
