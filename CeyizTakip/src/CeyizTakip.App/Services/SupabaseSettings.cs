using System.Reflection;
using System.Text.Json;

namespace CeyizTakip.App.Services;

/// <summary>Supabase bağlantı bilgileri (appsettings.json içinden okunur).</summary>
public sealed class SupabaseSettings
{
    public string Url { get; init; } = string.Empty;

    /// <summary>
    /// Uygulamaya gömülmesi güvenli olan "publishable" anahtar (eski projelerde "anon key").
    /// service_role / secret anahtarı ASLA buraya yazılmaz.
    /// </summary>
    public string PublishableKey { get; init; } = string.Empty;

    public bool IsValid =>
        Uri.TryCreate(Url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
        && !string.IsNullOrWhiteSpace(PublishableKey)
        && !Url.Contains("PROJE-KIMLIGI", StringComparison.Ordinal);

    private const string ResourceName = "CeyizTakip.App.appsettings.json";

    /// <summary>Gömülü appsettings.json dosyasını okur. Dosya yoksa boş ayar döner.</summary>
    public static SupabaseSettings Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
        if (stream is null)
            return new SupabaseSettings();

        using var doc = JsonDocument.Parse(stream);
        if (!doc.RootElement.TryGetProperty("Supabase", out var section))
            return new SupabaseSettings();

        return section.Deserialize<SupabaseSettings>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? new SupabaseSettings();
    }
}
