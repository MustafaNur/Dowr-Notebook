using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace CeyizTakip.App.Data.Remote;

/// <summary>Supabase "categories" satırı.</summary>
[Table("categories")]
public sealed class CategoryRecord : BaseModel
{
    // Id'yi uygulama üretir (çevrimdışı eklenebilsin diye), bu yüzden gönderilir.
    [PrimaryKey("id", true)]
    public Guid Id { get; set; }

    [Column("couple_id")]
    public Guid CoupleId { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("icon")]
    public string? Icon { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    // Sunucu yönetir (trigger), gönderilmez.
    [Column("updated_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTimeOffset UpdatedAt { get; set; }

    [Column("deleted_at")]
    public DateTimeOffset? DeletedAt { get; set; }
}
