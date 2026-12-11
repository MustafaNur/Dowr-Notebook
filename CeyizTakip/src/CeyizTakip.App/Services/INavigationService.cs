namespace CeyizTakip.App.Services;

/// <summary>Sayfalar arası geçiş. ViewModel'ler Shell'e doğrudan bağlı kalmasın diye.</summary>
public interface INavigationService
{
    Task GoToLoginAsync();
    Task GoToPairingAsync();
    Task GoToMainAsync();

    /// <summary>Oturum ve çeyiz durumuna göre doğru ekrana gider.</summary>
    Task GoToStartAsync();
}
