using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>
/// Ayarlar: çeyiz adı, düğün tarihi ve toplam bütçeyi düzenler, davet kodunu gösterir, çıkış yapar.
/// Kaydetme yalnızca çevrimiçiyken yapılır (çeyiz bilgisi için bekleyen işlem kuyruğu yok).
/// </summary>
public sealed partial class SettingsViewModel(
    ICoupleService couples,
    IAuthService auth,
    IRealtimeService realtime,
    INavigationService navigation) : BaseViewModel
{
    private static readonly TimeSpan CopiedDisplayTime = TimeSpan.FromSeconds(2);

    /// <summary>Ekrana son yüklenen (kayıtlı) çeyiz; "değişiklik var mı" buna göre bulunur.</summary>
    private Couple? _couple;

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>Kartta gösterilen ad (kayıtlı olan; yazılırken değişmez).</summary>
    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Initials { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InviteCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? WeddingDate { get; set; }

    [ObservableProperty]
    public partial string BudgetText { get; set; } = string.Empty;

    /// <summary>Düğün tarihi bugünden önce seçilemez; kayıtlı tarih geçmişteyse o da seçilebilir kalır.</summary>
    [ObservableProperty]
    public partial DateTime MinimumWeddingDate { get; set; } = DateTime.Today;

    [ObservableProperty]
    public partial bool HasChanges { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSuccess))]
    public partial string? SuccessMessage { get; set; }

    public bool HasSuccess => !string.IsNullOrEmpty(SuccessMessage);

    [ObservableProperty]
    public partial string CopyText { get; set; } = Strings.Copy;

    // ------------------------------------------------------------------ yaşam döngüsü

    /// <summary>Sayfa görünürken: cihazdaki çeyizi gösterir, eşin değişikliklerini dinler.</summary>
    public async Task OnAppearingAsync()
    {
        couples.Changed += OnCoupleChanged;
        SuccessMessage = null;
        await RunAsync(async () => Show(await couples.GetCachedCoupleAsync(), force: true));
    }

    public void OnDisappearing() => couples.Changed -= OnCoupleChanged;

    /// <summary>
    /// Eş tarihi / bütçeyi değiştirdi (ya da kendi kaydımız). Kullanıcı bir şey yazıyorsa
    /// yazdığı ezilmez; yalnızca kart (ad, davet kodu) yenilenir.
    /// </summary>
    private void OnCoupleChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var couple = await couples.GetCachedCoupleAsync();
            Show(couple, force: !HasChanges);
        });

    private void Show(Couple? couple, bool force)
    {
        if (couple is null)
            return;

        DisplayName = couple.Name;
        Initials = CoupleInitials.From(couple.Name);
        InviteCode = couple.InviteCode;
        if (!force)
            return;

        _couple = couple;
        var date = couple.WeddingDate?.ToDateTime(TimeOnly.MinValue);
        MinimumWeddingDate = date is { } d && d < DateTime.Today ? d : DateTime.Today;
        Name = couple.Name;
        WeddingDate = date;
        BudgetText = couple.TotalBudget == 0 ? string.Empty : Money.FormatPlain(couple.TotalBudget);
        UpdateHasChanges();
    }

    // ------------------------------------------------------------------ düzenleme

    partial void OnNameChanged(string value) => UpdateHasChanges();
    partial void OnWeddingDateChanged(DateTime? value) => UpdateHasChanges();
    partial void OnBudgetTextChanged(string value) => UpdateHasChanges();

    private void UpdateHasChanges()
    {
        if (_couple is null)
        {
            HasChanges = false;
            return;
        }

        // Bütçe metni okunamıyorsa "değişti" sayılır: Kaydet'e basınca hata mesajı görünsün.
        bool budgetChanged = !MoneyParser.TryParse(BudgetText, out var budget) || budget != _couple.TotalBudget;
        DateOnly? date = WeddingDate is { } d ? DateOnly.FromDateTime(d) : null;

        HasChanges = Name.Trim() != _couple.Name || date != _couple.WeddingDate || budgetChanged;
        if (HasChanges)
            SuccessMessage = null;
    }

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        SuccessMessage = null;
        var couple = _couple ?? throw new AppException(Strings.CoupleNotFound);

        DateOnly? date = WeddingDate is { } d ? DateOnly.FromDateTime(d) : null;
        var error = CoupleSettingsValidator.Validate(Name, date, BudgetText,
            DateOnly.FromDateTime(DateTime.Today), couple.WeddingDate, out var settings);
        if (error != CoupleSettingsError.None)
            throw new AppException(ToMessage(error));

        // Bekleyen işlem kuyruğu yok: çevrimdışıyken kaydetmek yerine açıkça söyle.
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new AppException(Strings.SettingsOffline);

        var saved = await couples.UpdateCoupleAsync(couple.Id, settings!.Name, settings.WeddingDate, settings.TotalBudget);
        Show(saved, force: true);
        SuccessMessage = Strings.SettingsSaved;
    });

    [RelayCommand]
    private void Revert()
    {
        ErrorMessage = null;
        Show(_couple, force: true);
    }

    private static string ToMessage(CoupleSettingsError error) => error switch
    {
        CoupleSettingsError.NameRequired => Strings.CoupleNameRequired,
        CoupleSettingsError.NameTooLong => Strings.CoupleNameTooLong,
        CoupleSettingsError.WeddingDateRequired => Strings.WeddingDateRequired,
        CoupleSettingsError.WeddingDateInPast => Strings.WeddingDateInPast,
        CoupleSettingsError.BudgetInvalid => Strings.BudgetInvalid,
        CoupleSettingsError.BudgetTooLarge => Strings.BudgetTooLarge,
        _ => Strings.UnknownError
    };

    // ------------------------------------------------------------------ davet kodu ve çıkış

    [RelayCommand]
    private async Task CopyInviteCodeAsync()
    {
        if (string.IsNullOrEmpty(InviteCode))
            return;

        await Clipboard.Default.SetTextAsync(InviteCode);
        CopyText = Strings.Copied;
        await Task.Delay(CopiedDisplayTime);
        CopyText = Strings.Copy;
    }

    [RelayCommand]
    private Task SignOutAsync() => RunAsync(async () =>
    {
        // Önce abonelik kapanır: yerel kopya silinirken araya bir eşitleme girmesin.
        await realtime.StopAsync();
        await auth.SignOutAsync();
        await navigation.GoToLoginAsync();
    });
}
