namespace CeyizTakip.Core.Budget;

/// <summary>Bütçe ekranı ve ana sayfa için özet.</summary>
public sealed record BudgetSummary(
    decimal TotalBudget,
    decimal Spent,
    decimal Planned,
    decimal Remaining,
    int? DaysUntilWedding,
    int MonthsRemaining,
    decimal MonthlyTarget,
    bool IsOverBudget);

/// <summary>Bir kategorinin harcanan ve planlanan tutarı.</summary>
public sealed record CategoryTotal(Guid? CategoryId, decimal Spent, decimal Planned)
{
    public decimal Total => Spent + Planned;
}

/// <summary>Toplam bütçenin yüzde dağılımı (toplamı 100, bütçe yoksa hepsi 0).</summary>
public sealed record BudgetSplit(int SpentPercent, int PlannedPercent, int FreePercent);

/// <summary>Ana sayfada öne çıkan alınacak ürün. <see cref="IsUrgent"/> = vurgulanmalı.</summary>
public sealed record FeaturedItem(Models.Item Item, bool IsUrgent);

/// <summary>Çeyizin tamamlanma durumu: alınan ürün sayısı / toplam ürün sayısı.</summary>
public sealed record Completion(int Bought, int Total)
{
    /// <summary>Yüzde (0–100, aşağı yuvarlanır). Hiç ürün yoksa 0.</summary>
    public int Percent => Total == 0 ? 0 : Bought * 100 / Total;
}

/// <summary>Bir kategorideki alınan / toplam ürün sayısı.</summary>
public sealed record CategoryProgress(Guid? CategoryId, int Bought, int Total);
