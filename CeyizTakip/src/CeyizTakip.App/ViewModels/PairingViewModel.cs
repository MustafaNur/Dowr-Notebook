using CeyizTakip.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>Eşleşme: yeni çeyiz oluştur ya da eşin davet koduyla katıl.</summary>
public sealed partial class PairingViewModel(
    ICoupleService couples,
    IAuthService auth,
    INavigationService navigation) : BaseViewModel
{
    [ObservableProperty]
    public partial string CoupleName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InviteCode { get; set; } = string.Empty;

    [RelayCommand]
    private Task CreateAsync() => RunAsync(async () =>
    {
        await couples.CreateCoupleAsync(CoupleName);
        await navigation.GoToStartAsync();   // yeni çeyiz → kurulum ekranı
    });

    [RelayCommand]
    private Task JoinAsync() => RunAsync(async () =>
    {
        await couples.JoinCoupleAsync(InviteCode);
        await navigation.GoToStartAsync();   // eşi kurulumu bitirdiyse ana sayfa, yoksa kurulum
    });

    [RelayCommand]
    private Task SignOutAsync() => RunAsync(async () =>
    {
        await auth.SignOutAsync();
        await navigation.GoToLoginAsync();
    });
}
