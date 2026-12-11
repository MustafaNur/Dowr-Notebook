using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace CeyizTakip.App.Data.Remote;

/// <summary>Supabase "items" satırı.</summary>
[Table("items")]
public sealed class ItemRecord : BaseModel
{
    // Id'yi uygulama üretir (çevrimdışı eklenebilsin diye), bu yüzden gönderilir.
    [PrimaryKey("id", true)]
    public Guid Id { get; set; }

    [Column("couple_id")]
    public Guid CoupleId { get; set; }

    [Column("category_id")]
    public Guid? CategoryId { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("quantity")]
    public int Quantity { get; set; } = 1;

    [Column("estimated_price")]
    public decimal? EstimatedPrice { get; set; }

    [Column("actual_price")]
    public decimal? ActualPrice { get; set; }

    [Column("status")]
    public string Status { get; set; } = "to_buy";

    [Column("priority")]
    public string Priority { get; set; } = "normal";

    /// <summary>"yyyy-MM-dd" (Postgres date).</summary>
    [Column("needed_by")]
    public string? NeededBy { get; set; }

    [Column("note")]
    public string? Note { get; set; }

    // Aşağıdakileri sunucu doldurur (varsayılan değer + trigger); gönderilmez.
    // created_by gönderilmediği için eşin eklediği ürünü güncellerken de
    // "created_by = auth.uid()" ekleme kuralına takılmayız.
    [Column("created_by", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public Guid CreatedBy { get; set; }

    [Column("updated_by", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public Guid? UpdatedBy { get; set; }

    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTimeOffset CreatedAt { get; set; }

    [Column("updated_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTimeOffset UpdatedAt { get; set; }

    [Column("deleted_at")]
    public DateTimeOffset? DeletedAt { get; set; }
}
