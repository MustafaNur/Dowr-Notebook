namespace CeyizTakip.App.Services;

/// <summary>Sayfalar arası geçiş. ViewModel'ler Shell'e doğrudan bağlı kalmasın diye.</summary>
public interface INavigationService
{
    Task GoToLoginAsync();
    Task GoToPairingAsync();
    Task GoToSetupAsync();
    Task GoToMainAsync();

    /// <summary>Alt menüde "Listeler" sekmesine geçer.</summary>
    Task GoToListsAsync();

    /// <summary>Ürün detayını açar. id boşsa yeni ürün.</summary>
    Task GoToItemAsync(Guid? id);

    /// <summary>Bir önceki sayfaya döner.</summary>
    Task GoBackAsync();

    /// <summary>Oturum ve çeyiz durumuna göre doğru ekrana gider (giriş → eşleşme → kurulum → ana sayfa).</summary>
    Task GoToStartAsync();
}
