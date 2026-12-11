using SQLite;

namespace CeyizTakip.App.Data.Local;

// Cihazdaki SQLite tabloları (çevrimdışı kopya).
// Kurallar:
// - Para "kuruş" olarak long tutulur (SQLite decimal'i double'a çevirir, kayıplı olur).
// - Tarih (gün) "yyyy-MM-dd" metni, zaman damgaları DateTimeOffset (UTC tick).
// - IsDirty: sunucuya henüz gönderilmemiş yerel değişiklik ("bekleyen işlem").
//   LocalVersion: gönderim sırasında satır yeniden değişirse işaret yanlışlıkla silinmesin diye.

[Table("couple")]
public sealed class LocalCouple
{
    [PrimaryKey] public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? WeddingDate { get; set; }
    public long TotalBudgetKurus { get; set; }
    public string InviteCode { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

[Table("categories")]
public sealed class LocalCategory
{
    [PrimaryKey] public Guid Id { get; set; }
    [Indexed] public Guid CoupleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    [Indexed] public bool IsDirty { get; set; }
    public long LocalVersion { get; set; }
}

[Table("items")]
public sealed class LocalItem
{
    [PrimaryKey] public Guid Id { get; set; }
    [Indexed] public Guid CoupleId { get; set; }
    public Guid? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public long? EstimatedPriceKurus { get; set; }
    public long? ActualPriceKurus { get; set; }
    public string Status { get; set; } = "to_buy";
    public string Priority { get; set; } = "normal";
    public string? NeededBy { get; set; }
    public string? Note { get; set; }
    public Guid CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    [Indexed] public bool IsDirty { get; set; }
    public long LocalVersion { get; set; }
}

/// <summary>Eşitleme durumu (ör. en son çekilen updated_at).</summary>
[Table("sync_state")]
public sealed class SyncState
{
    [PrimaryKey] public string Key { get; set; } = string.Empty;
    public DateTimeOffset Value { get; set; }
}
