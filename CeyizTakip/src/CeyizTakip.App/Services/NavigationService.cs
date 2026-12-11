namespace CeyizTakip.App.Services;

public sealed class NavigationService(IAuthService auth, ICoupleService couples) : INavigationService
{
    public Task GoToLoginAsync() => GoAsync($"//{Routes.Login}");
    public Task GoToPairingAsync() => GoAsync($"//{Routes.Pairing}");
    public Task GoToMainAsync() => GoAsync($"//{Routes.Main}");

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
    public const string Main = "main";
}
