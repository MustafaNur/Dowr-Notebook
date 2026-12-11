namespace CeyizTakip.App.Services;

/// <summary>Kullanıcıya olduğu gibi gösterilebilecek Türkçe hata mesajı taşır.</summary>
public sealed class AppException(string message, Exception? inner = null) : Exception(message, inner);
