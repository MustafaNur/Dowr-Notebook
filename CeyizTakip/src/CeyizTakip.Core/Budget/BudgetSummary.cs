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

/// <summary>Ana sayfada öne çıkan alınacak ürün. <see cref="IsUrgent"/> = vurgulanmalı.</summary>
public sealed record FeaturedItem(Models.Item Item, bool IsUrgent);
