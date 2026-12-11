namespace CeyizTakip.App.Services;

public sealed class NavigationService(
    IAuthService auth,
    ICoupleService couples,
    IRealtimeService realtime) : INavigationService
{
    public Task GoToLoginAsync() => GoAsync($"//{Routes.Login}");
    public Task GoToPairingAsync() => GoAsync($"//{Routes.Pairing}");
    public Task GoToSetupAsync() => GoAsync($"//{Routes.Setup}");

    public Task GoToMainAsync()
    {
        // Ana ekrana gelindiyse giriş yapılmış ve çeyiz kurulmuş demektir: canlı eşitlemeyi başlat.
        // Beklenmez; bağlantı arka planda kurulur, hata fırlatmaz.
        _ = realtime.StartAsync();
        return GoAsync($"//{Routes.Main}");
    }

    public Task GoToListsAsync() => GoAsync($"//{Routes.Main}/{Routes.Lists}");

    public Task GoToItemAsync(Guid? id) =>
        GoAsync(id is { } value ? $"{Routes.Item}?id={value}" : Routes.Item);

    public Task GoBackAsync() => GoAsync("..");

    public async Task GoToStartAsync()
    {
        if (!auth.IsSignedIn)
        {
            await GoToLoginAsync();
            return;
        }

        var couple = await couples.GetMyCoupleAsync();
        if (couple is null)
            await GoToPairingAsync();
        else if (couple.WeddingDate is null)   // kurulum henüz yapılmamış
            await GoToSetupAsync();
        else
            await GoToMainAsync();
    }

    private static Task GoAsync(string route) =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(route));
}

/// <summary>AppShell.xaml'daki rota adları.</summary>
public static class Routes
{
    public const string Startup = "startup";
    public const string Login = "login";
    public const string Pairing = "pairing";
    public const string Setup = "setup";
    public const string Main = "main";
    public const string Lists = "lists";

    /// <summary>Sekmelerin üstüne açılan ürün detayı (AppShell.xaml.cs'te kayıtlı).</summary>
    public const string Item = "item";
}
