namespace CeyizTakip.Core.Models;

/// <summary>Bir çeyiz (iki eşin ortak listesi).</summary>
public class Couple
{
    public const int MaxMembers = 2;

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly? WeddingDate { get; set; }
    /// <summary>Toplam bütçe (TL).</summary>
    public decimal TotalBudget { get; set; }
    /// <summary>6 karakterlik davet kodu.</summary>
    public string InviteCode { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
