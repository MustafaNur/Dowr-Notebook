using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

/// <summary>Açılış ekranı: oturumu yükler, kullanıcıyı doğru ekrana yönlendirir.</summary>
public sealed partial class StartupViewModel(
    SupabaseSettings settings,
    IAuthService auth,
    INavigationService navigation) : BaseViewModel
{
    [RelayCommand]
    private Task StartAsync() => RunAsync(async () =>
    {
        if (!settings.IsValid)
            throw new AppException(Strings.MissingSettings);

        await auth.InitializeAsync();
        await navigation.GoToStartAsync();
    });
}
