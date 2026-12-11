using System.Net.Http;
using System.Text.Json;
using CeyizTakip.App.Resources.Strings;
using Supabase.Gotrue.Exceptions;
using AuthReason = Supabase.Gotrue.Exceptions.FailureHint.Reason;
using Supabase.Postgrest.Exceptions;

namespace CeyizTakip.App.Services;

/// <summary>Supabase hatalarını kullanıcıya gösterilecek Türkçe mesajlara çevirir.</summary>
public static class ErrorMessages
{
    public static string From(Exception ex) => ex switch
    {
        AppException app => app.Message,
        GotrueException auth => FromAuth(auth),
        PostgrestException db => FromDatabase(db),
        HttpRequestException => Strings.NetworkError,
        TaskCanceledException => Strings.NetworkError,
        _ => Strings.UnknownError
    };

    private static string FromAuth(GotrueException ex)
    {
        // Kayıtta zayıf şifre de "şifre hatası" nedenine düşer; önce Supabase'in hata koduna bakılır.
        if (ex.ErrorCode == "weak_password")
            return Strings.PasswordTooShort;

        return ex.Reason switch
        {
            AuthReason.UserBadLogin or AuthReason.UserBadPassword => Strings.InvalidCredentials,
            AuthReason.UserEmailNotConfirmed => Strings.EmailNotConfirmed,
            // Ör. test.com gibi gerçek olmayan alan adları Supabase tarafından reddedilir.
            AuthReason.UserBadEmailAddress => Strings.EmailAddressInvalid,
            AuthReason.UserAlreadyRegistered => Strings.EmailAlreadyRegistered,
            AuthReason.UserTooManyRequests => Strings.TooManyRequests,
            AuthReason.Offline or AuthReason.NetworkError or AuthReason.CloudflareNetworkError => Strings.NetworkError,
            _ => Strings.UnknownError
        };
    }

    /// <summary>
    /// SQL fonksiyonlarımız (create_couple, join_couple) Türkçe "raise exception" mesajı döner;
    /// o mesaj JSON gövdesindeki "message" alanındadır.
    /// </summary>
    private static string FromDatabase(PostgrestException ex)
    {
        try
        {
            using var body = JsonDocument.Parse(ex.Content ?? string.Empty);
            var code = Read(body.RootElement, "code");
            var message = Read(body.RootElement, "message");
            // Yalnızca kendi fonksiyonlarımızın kodlarındaki mesajları göster;
            // Postgres'in İngilizce iç hataları kullanıcıya gitmesin.
            return code is "P0001" or "P0002" or "28000" && !string.IsNullOrWhiteSpace(message)
                ? message
                : Strings.UnknownError;
        }
        catch (JsonException)
        {
            return Strings.UnknownError;
        }
    }

    private static string? Read(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            ? value.ToString()
            : null;
}
