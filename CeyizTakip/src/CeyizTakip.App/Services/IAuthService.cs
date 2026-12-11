namespace CeyizTakip.App.Services;

public interface IAuthService
{
    /// <summary>Kayıtlı oturumu yükler ve Supabase istemcisini hazırlar. Açılışta bir kez çağrılır.</summary>
    Task InitializeAsync();

    bool IsSignedIn { get; }
    Guid? CurrentUserId { get; }

    Task SignInAsync(string email, string password);

    /// <summary>Kayıt olur. E-posta onayı gerekiyorsa false döner (oturum açılmaz).</summary>
    Task<bool> SignUpAsync(string email, string password, string displayName);

    Task SignOutAsync();
}
