using CeyizTakip.Core.Models;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace CeyizTakip.App.Data.Remote;

/// <summary>
/// Supabase'deki "couples" tablosunun satırı. Core modelini Supabase'e bağımlı
/// yapmamak için ayrı tutulur ve <see cref="ToModel"/> ile çevrilir.
/// </summary>
[Table("couples")]
public sealed class CoupleRecord : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("wedding_date")]
    public DateTime? WeddingDate { get; set; }

    [Column("total_budget")]
    public decimal TotalBudget { get; set; }

    [Column("invite_code")]
    public string InviteCode { get; set; } = string.Empty;

    [Column("created_by")]
    public Guid CreatedBy { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }

    public Couple ToModel() => new()
    {
        Id = Id,
        Name = Name,
        WeddingDate = WeddingDate is { } d ? DateOnly.FromDateTime(d) : null,
        TotalBudget = TotalBudget,
        InviteCode = InviteCode,
        CreatedBy = CreatedBy,
        CreatedAt = CreatedAt,
        UpdatedAt = UpdatedAt
    };
}
