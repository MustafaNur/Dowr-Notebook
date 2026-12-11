using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;

namespace CeyizTakip.Core.Tests;

public class BudgetCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static Item NewItem(
        ItemStatus status = ItemStatus.ToBuy, decimal? est = null, decimal? act = null, int qty = 1,
        ItemPriority priority = ItemPriority.Normal, DateOnly? neededBy = null, string name = "Ürün",
        bool deleted = false, Guid? categoryId = null) => new()
    {
        Id = Guid.NewGuid(), Name = name, Status = status, EstimatedPrice = est, ActualPrice = act,
        Quantity = qty, Priority = priority, NeededBy = neededBy, CategoryId = categoryId,
        DeletedAt = deleted ? DateTimeOffset.UtcNow : null
    };

    // --- Kalan gün ---

    [Theory]
    [InlineData(2026, 12, 11, 0)]
    [InlineData(2026, 12, 12, 1)]
    [InlineData(2027, 1, 10, 30)]
    [InlineData(2026, 12, 1, -10)]
    public void DaysUntilWedding_ReturnsDayDifference(int y, int m, int d, int expected)
        => Assert.Equal(expected, BudgetCalculator.DaysUntilWedding(new DateOnly(y, m, d), Today));

    // --- Kalan ay ---

    [Theory]
    [InlineData(2027, 6, 11, 6)]   // tam 6 ay
    [InlineData(2027, 6, 10, 5)]   // 6 aya 1 gün eksik
    [InlineData(2027, 6, 30, 6)]
    [InlineData(2026, 12, 31, 0)]  // aynı ay içinde
    [InlineData(2026, 11, 1, 0)]   // geçmiş tarih
    [InlineData(2026, 12, 11, 0)]  // bugün
    public void MonthsUntilWedding_CountsFullCalendarMonths(int y, int m, int d, int expected)
        => Assert.Equal(expected, BudgetCalculator.MonthsUntilWedding(new DateOnly(y, m, d), Today));

    [Fact]
    public void MonthsUntilWedding_HandlesMonthEnd()
        // 31 Ocak + 1 ay = 28 Şubat; 28 Şubat'taki düğün için 1 tam ay sayılır
        => Assert.Equal(1, BudgetCalculator.MonthsUntilWedding(new DateOnly(2027, 2, 28), new DateOnly(2027, 1, 31)));

    // --- Harcanan ---

    [Fact]
    public void Spent_UsesActualPriceTimesQuantity_ForBoughtItems()
    {
        var items = new[]
        {
            NewItem(ItemStatus.Bought, est: 100m, act: 120m, qty: 2), // 240
            NewItem(ItemStatus.Bought, est: 50m, act: null, qty: 3),   // gerçek yok → 150
            NewItem(ItemStatus.Bought, est: null, act: null),          // 0
            NewItem(ItemStatus.ToBuy, est: 999m),                      // sayılmaz
            NewItem(ItemStatus.Bought, act: 1000m, deleted: true)      // silinmiş → sayılmaz
        };
        Assert.Equal(390m, BudgetCalculator.Spent(items));
    }

    // --- Planlanan ---

    [Fact]
    public void Planned_UsesEstimatedPriceTimesQuantity_ForToBuyItems()
    {
        var items = new[]
        {
            NewItem(ItemStatus.ToBuy, est: 1250.50m, qty: 2), // 2501.00
            NewItem(ItemStatus.ToBuy, est: null),             // 0
            NewItem(ItemStatus.Bought, est: 500m, act: 400m), // sayılmaz
            NewItem(ItemStatus.ToBuy, est: 300m, deleted: true)
        };
        Assert.Equal(2501.00m, BudgetCalculator.Planned(items));
    }

    [Fact]
    public void Remaining_IsBudgetMinusSpent_AndCanBeNegative()
    {
        var items = new[] { NewItem(ItemStatus.Bought, act: 60_000m) };
        Assert.Equal(-10_000m, BudgetCalculator.Remaining(50_000m, items));
    }

    // --- Aylık hedef ---

    [Theory]
    [InlineData(60000, 6, 10000)]
    [InlineData(10000, 3, 3333.33)]
    [InlineData(5000, 0, 5000)]    // ay 0 ise 1 kabul edilir
    [InlineData(-100, 4, 0)]       // bütçe aşılmışsa hedef 0
    public void MonthlyTarget_DividesRemainingByMonths(decimal remaining, int months, decimal expected)
        => Assert.Equal(expected, BudgetCalculator.MonthlyTarget(remaining, months));

    [Theory]
    [InlineData(1000, 999, true)]
    [InlineData(1000, 1000, false)]
    [InlineData(0, -5, true)]
    public void IsOverBudget_WhenPlannedExceedsRemaining(decimal planned, decimal remaining, bool expected)
        => Assert.Equal(expected, BudgetCalculator.IsOverBudget(planned, remaining));

    // --- Özet ---

    [Fact]
    public void Summarize_CombinesAllValues()
    {
        var couple = new Couple { TotalBudget = 100_000m, WeddingDate = new DateOnly(2027, 6, 11) };
        var items = new[]
        {
            NewItem(ItemStatus.Bought, act: 40_000m),
            NewItem(ItemStatus.ToBuy, est: 70_000m)
        };

        var s = BudgetCalculator.Summarize(couple, items, Today);

        Assert.Equal(40_000m, s.Spent);
        Assert.Equal(70_000m, s.Planned);
        Assert.Equal(60_000m, s.Remaining);
        Assert.Equal(182, s.DaysUntilWedding);
        Assert.Equal(6, s.MonthsRemaining);
        Assert.Equal(10_000m, s.MonthlyTarget);
        Assert.True(s.IsOverBudget);
    }

    [Fact]
    public void Summarize_WithoutWeddingDate_HasNoDays()
    {
        var s = BudgetCalculator.Summarize(new Couple { TotalBudget = 1000m }, [], Today);
        Assert.Null(s.DaysUntilWedding);
        Assert.Equal(1000m, s.MonthlyTarget);
        Assert.False(s.IsOverBudget);
    }

    // --- Kategori dağılımı ---

    [Fact]
    public void ByCategory_GroupsAndSortsByTotal()
    {
        Guid kitchen = Guid.NewGuid(), bath = Guid.NewGuid();
        var items = new[]
        {
            NewItem(ItemStatus.Bought, act: 100m, categoryId: bath),
            NewItem(ItemStatus.Bought, act: 500m, categoryId: kitchen),
            NewItem(ItemStatus.ToBuy, est: 300m, categoryId: kitchen),
            NewItem(ItemStatus.ToBuy, est: 9999m, categoryId: bath, deleted: true)
        };

        var result = BudgetCalculator.ByCategory(items);

        Assert.Equal(2, result.Count);
        Assert.Equal(new CategoryTotal(kitchen, 500m, 300m), result[0]);
        Assert.Equal(new CategoryTotal(bath, 100m, 0m), result[1]);
    }

    // --- Bütçe çubuğu yüzdeleri ---

    [Theory]
    [InlineData(250000, 86450, 121300, 35, 48, 17)]   // tasarımdaki örnek
    [InlineData(1000, 0, 0, 0, 0, 100)]               // hiç harcama yok
    [InlineData(1000, 1000, 0, 100, 0, 0)]            // tamamı harcandı
    [InlineData(1000, 600, 600, 60, 40, 0)]           // planlanan taşıyor: boş 0, planlanan kırpılır
    [InlineData(1000, 1500, 200, 100, 0, 0)]          // harcanan bile taşıyor
    [InlineData(1000, 333, 333, 33, 34, 33)]          // yuvarlama sonrası toplam yine 100
    public void Split_PercentagesAlwaysSumTo100(
        decimal total, decimal spent, decimal planned, int expSpent, int expPlanned, int expFree)
    {
        var split = BudgetCalculator.Split(total, spent, planned);

        Assert.Equal(new BudgetSplit(expSpent, expPlanned, expFree), split);
        Assert.Equal(100, split.SpentPercent + split.PlannedPercent + split.FreePercent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Split_WithoutBudget_IsAllZero(decimal total)
        => Assert.Equal(new BudgetSplit(0, 0, 0), BudgetCalculator.Split(total, 100m, 100m));

    // --- Kategori çubuğu ölçeği ---

    [Fact]
    public void CategoryScale_IsTotalBudget_WhenNoCategoryExceedsIt()
        => Assert.Equal(1000m, BudgetCalculator.CategoryScale(1000m,
            [new CategoryTotal(null, 300m, 200m), new CategoryTotal(null, 100m, 0m)]));

    [Fact]
    public void CategoryScale_IsLargestCategory_WhenItExceedsBudget()
        => Assert.Equal(1500m, BudgetCalculator.CategoryScale(1000m,
            [new CategoryTotal(null, 1000m, 500m)]));

    [Fact]
    public void CategoryScale_WithoutBudget_IsLargestCategory_OrZero()
    {
        Assert.Equal(400m, BudgetCalculator.CategoryScale(0m, [new CategoryTotal(null, 400m, 0m)]));
        Assert.Equal(0m, BudgetCalculator.CategoryScale(0m, []));
    }

    // --- Öne çıkan alınacaklar ---

    [Fact]
    public void FeaturedToBuy_OrdersByNeededByThenPriority()
    {
        var items = new[]
        {
            NewItem(name: "Normal tarihsiz"),
            NewItem(name: "Yüksek tarihsiz", priority: ItemPriority.High),
            NewItem(name: "Geç tarih", neededBy: Today.AddDays(60)),
            NewItem(name: "Yakın tarih", neededBy: Today.AddDays(5)),
            NewItem(ItemStatus.Bought, name: "Alınmış", neededBy: Today),
            NewItem(name: "Silinmiş", neededBy: Today, deleted: true)
        };

        var result = BudgetCalculator.FeaturedToBuy(items, new DateOnly(2027, 6, 1), Today);

        Assert.Equal(
            ["Yakın tarih", "Geç tarih", "Yüksek tarihsiz", "Normal tarihsiz"],
            result.Select(f => f.Item.Name));
        Assert.All(result, f => Assert.False(f.IsUrgent)); // düğün uzak
    }

    [Fact]
    public void FeaturedToBuy_WeddingWithin30Days_HighPriorityIsUrgentAndFirst()
    {
        var items = new[]
        {
            NewItem(name: "Tarihli normal", neededBy: Today.AddDays(2)),
            NewItem(name: "Yüksek", priority: ItemPriority.High)
        };

        var result = BudgetCalculator.FeaturedToBuy(items, Today.AddDays(29), Today);

        Assert.Equal("Yüksek", result[0].Item.Name);
        Assert.True(result[0].IsUrgent);
        Assert.False(result[1].IsUrgent);
    }

    [Fact]
    public void FeaturedToBuy_Exactly30Days_NotUrgent()
    {
        var items = new[] { NewItem(priority: ItemPriority.High) };
        var result = BudgetCalculator.FeaturedToBuy(items, Today.AddDays(30), Today);
        Assert.False(result[0].IsUrgent);
    }

    [Fact]
    public void FeaturedToBuy_RespectsMaxCount()
    {
        var items = Enumerable.Range(0, 10).Select(i => NewItem(name: $"Ürün {i}"));
        Assert.Equal(3, BudgetCalculator.FeaturedToBuy(items, null, Today, maxCount: 3).Count);
    }

    // --- Tamamlanma ---

    [Fact]
    public void CompletionOf_CountsBoughtItems_IgnoringDeletedAndQuantity()
    {
        var items = new[]
        {
            NewItem(ItemStatus.Bought, qty: 5),
            NewItem(ItemStatus.Bought),
            NewItem(ItemStatus.ToBuy),
            NewItem(ItemStatus.ToBuy),
            NewItem(ItemStatus.ToBuy),
            NewItem(ItemStatus.ToBuy),
            NewItem(ItemStatus.Bought, deleted: true)
        };
        var result = BudgetCalculator.CompletionOf(items);

        Assert.Equal(2, result.Bought);
        Assert.Equal(6, result.Total);
        Assert.Equal(33, result.Percent);   // 33,3 → aşağı yuvarlanır
    }

    [Fact]
    public void CompletionOf_EmptyList_IsZeroPercent()
        => Assert.Equal(0, BudgetCalculator.CompletionOf([]).Percent);

    [Fact]
    public void CompletionOf_AllBought_IsHundredPercent()
        => Assert.Equal(100, BudgetCalculator.CompletionOf([NewItem(ItemStatus.Bought)]).Percent);

    [Fact]
    public void ProgressByCategory_GroupsAndOrdersByItemCount()
    {
        var kitchen = Guid.NewGuid();
        var bedroom = Guid.NewGuid();
        var items = new[]
        {
            NewItem(ItemStatus.Bought, categoryId: bedroom),
            NewItem(ItemStatus.Bought, categoryId: kitchen),
            NewItem(ItemStatus.ToBuy, categoryId: kitchen),
            NewItem(ItemStatus.ToBuy, categoryId: kitchen),
            NewItem(ItemStatus.ToBuy, categoryId: kitchen, deleted: true),
            NewItem(ItemStatus.ToBuy)   // kategorisiz
        };
        var result = BudgetCalculator.ProgressByCategory(items);

        Assert.Equal(3, result.Count);
        Assert.Equal(new CategoryProgress(kitchen, 1, 3), result[0]);
        Assert.Contains(new CategoryProgress(bedroom, 1, 1), result);
        Assert.Contains(new CategoryProgress(null, 0, 1), result);
    }
}
