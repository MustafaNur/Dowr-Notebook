namespace CeyizTakip.Core.Models;

/// <summary>Kullanıcı profili. <see cref="Id"/> = Supabase auth.users.id.</summary>
public class Profile
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
