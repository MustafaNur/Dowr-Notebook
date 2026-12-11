using CeyizTakip.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>Ayarlar (iskelet): davet kodunu gösterir ve çıkış yapar. Tarih/bütçe 3. adımda.</summary>
public sealed partial class SettingsViewModel(
    ICoupleService couples,
    IAuthService auth,
    INavigationService navigation) : BaseViewModel
{
    [ObservableProperty]
    public partial string CoupleName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InviteCode { get; set; } = string.Empty;

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var couple = await couples.GetMyCoupleAsync();
        CoupleName = couple?.Name ?? string.Empty;
        InviteCode = couple?.InviteCode ?? string.Empty;
    });

    [RelayCommand]
    private Task SignOutAsync() => RunAsync(async () =>
    {
        await auth.SignOutAsync();
        await navigation.GoToLoginAsync();
    });
}
