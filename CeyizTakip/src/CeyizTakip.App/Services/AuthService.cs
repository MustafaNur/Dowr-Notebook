using CeyizTakip.App.Data.Local;
using Supabase.Gotrue;

namespace CeyizTakip.App.Services;

public sealed class AuthService(
    Supabase.Client client,
    SecureStorageSessionHandler sessionHandler,
    LocalDatabase local) : IAuthService
{
    private bool _initialized;

    public bool IsSignedIn => client.Auth.CurrentSession?.AccessToken is not null;

    public Guid? CurrentUserId =>
        Guid.TryParse(client.Auth.CurrentUser?.Id, out var id) ? id : null;

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        await sessionHandler.PreloadAsync();
        await client.InitializeAsync();   // kayıtlı oturumu yükler, gerekirse token'ı yeniler
        _initialized = true;
    }

    public async Task SignInAsync(string email, string password)
    {
        await client.Auth.SignIn(email.Trim(), password);
    }

    public async Task<bool> SignUpAsync(string email, string password, string displayName)
    {
        var options = new SignUpOptions
        {
            // handle_new_user() trigger'ı bu değeri profiles.display_name'e yazar
            Data = new Dictionary<string, object> { ["display_name"] = displayName.Trim() }
        };

        var state = await client.Auth.SignUpAsync(Constants.SignUpType.Email, email.Trim(), password, options);
        return state.Session?.AccessToken is not null;
    }

    public async Task SignOutAsync()
    {
        // Önce yerel kopya silinir: sonra bu telefonda başka biri giriş yaparsa eski listeyi görmesin.
        // (Gönderilmemiş değişiklikler de silinir; çıkış bunu kabul etmek demektir.)
        await local.ClearAsync();
        await client.Auth.SignOut();
    }
}
