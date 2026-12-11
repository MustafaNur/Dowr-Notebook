using System.Text.Json;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace CeyizTakip.App.Services;

/// <summary>
/// Supabase oturumunu (token'ları) telefonun güvenli deposunda saklar.
/// Böylece uygulama kapanıp açılınca tekrar giriş gerekmez.
/// </summary>
/// <remarks>
/// Supabase bu arayüzü senkron çağırır, SecureStorage ise yalnızca async çalışır.
/// Bu yüzden oturum açılışta <see cref="PreloadAsync"/> ile önceden okunur,
/// <see cref="LoadSession"/> bellekteki kopyayı döner.
/// </remarks>
public sealed class SecureStorageSessionHandler : IGotrueSessionPersistence<Session>
{
    private const string Key = "supabase.session";
    private Session? _cached;

    public async Task PreloadAsync()
    {
        var json = await SecureStorage.Default.GetAsync(Key);
        if (string.IsNullOrEmpty(json))
            return;

        try
        {
            _cached = JsonSerializer.Deserialize<Session>(json);
        }
        catch (JsonException)
        {
            DestroySession();
        }
    }

    public Session? LoadSession() => _cached;

    public void SaveSession(Session session)
    {
        _cached = session;
        _ = SaveAsync(JsonSerializer.Serialize(session));
    }

    public void DestroySession()
    {
        _cached = null;
        SecureStorage.Default.Remove(Key);
    }

    private static async Task SaveAsync(string json)
    {
        try
        {
            await SecureStorage.Default.SetAsync(Key, json);
        }
        catch (Exception ex)
        {
            // Kaydedilemezse kullanıcı bir sonraki açılışta tekrar giriş yapar; uygulama çökmesin.
            System.Diagnostics.Debug.WriteLine($"Oturum kaydedilemedi: {ex.Message}");
        }
    }
}
