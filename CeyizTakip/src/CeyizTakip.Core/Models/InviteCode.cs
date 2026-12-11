namespace CeyizTakip.Core.Models;

/// <summary>6 karakterlik davet kodu kuralları (sunucudaki '^[A-Z0-9]{6}$' kontrolüyle aynı).</summary>
public static class InviteCode
{
    public const int Length = 6;

    /// <summary>
    /// Kullanıcının yazdığı kodu düzenler: boşlukları atar, büyük harfe çevirir.
    /// Geçerli değilse null döner.
    /// </summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var code = new string(input.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
        return code.Length == Length && code.All(char.IsAsciiLetterOrDigit) ? code : null;
    }
}
