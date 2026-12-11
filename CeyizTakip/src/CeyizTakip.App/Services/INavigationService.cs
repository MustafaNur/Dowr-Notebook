namespace CeyizTakip.App.Services;

/// <summary>Sayfalar arası geçiş. ViewModel'ler Shell'e doğrudan bağlı kalmasın diye.</summary>
public interface INavigationService
{
    Task GoToLoginAsync();
    Task GoToPairingAsync();
    Task GoToSetupAsync();
    Task GoToMainAsync();

    /// <summary>Oturum ve çeyiz durumuna göre doğru ekrana gider (giriş → eşleşme → kurulum → ana sayfa).</summary>
    Task GoToStartAsync();
}
