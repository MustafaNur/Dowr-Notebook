using CeyizTakip.Core.Models;

namespace CeyizTakip.Core.Budget;

/// <summary>
/// Bütçe ve düğün tarihi hesapları (CLAUDE.md §8).
/// "Bugün" dışarıdan verilir; böylece testlerde sabit bir tarih kullanılabilir.
/// Silinmiş ürünler (DeletedAt dolu) hesaba katılmaz.
/// </summary>
public static class BudgetCalculator
{
    /// <summary>Düğüne bu kadar günden az kaldıysa yüksek öncelikli ürünler vurgulanır.</summary>
    public const int UrgentDaysThreshold = 30;

    /// <summary>Düğüne kalan gün. Tarih geçmişse negatif olur.</summary>
    public static int DaysUntilWedding(DateOnly weddingDate, DateOnly today)
        => weddingDate.DayNumber - today.DayNumber;

    /// <summary>
    /// Düğüne kalan tam ay sayısı (takvim ayı). Tarih geçmişse 0.
    /// Örnek: 11 Ara → 11 Haz = 6, 11 Ara → 10 Haz = 5.
    /// </summary>
    public static int MonthsUntilWedding(DateOnly weddingDate, DateOnly today)
    {
        if (weddingDate <= today) return 0;
        int months = (weddingDate.Year - today.Year) * 12 + weddingDate.Month - today.Month;
        if (today.AddMonths(months) > weddingDate) months--;
        return Math.Max(0, months);
    }

    /// <summary>Harcanan = Σ (gerçek fiyat, yoksa tahmini) × adet; yalnızca alınanlar.</summary>
    public static decimal Spent(IEnumerable<Item> items)
        => Active(items)
            .Where(i => i.Status == ItemStatus.Bought)
            .Sum(i => (i.ActualPrice ?? i.EstimatedPrice ?? 0m) * i.Quantity);

    /// <summary>Planlanan = Σ tahmini fiyat × adet; yalnızca alınacaklar.</summary>
    public static decimal Planned(IEnumerable<Item> items)
        => Active(items)
            .Where(i => i.Status == ItemStatus.ToBuy)
            .Sum(i => (i.EstimatedPrice ?? 0m) * i.Quantity);

    /// <summary>Kalan = toplam bütçe - harcanan (negatif olabilir).</summary>
    public static decimal Remaining(decimal totalBudget, IEnumerable<Item> items)
        => totalBudget - Spent(items);

    /// <summary>Aylık hedef = kalan / max(1, kalan ay). Kalan negatifse 0. Kuruşa yuvarlanır.</summary>
    public static decimal MonthlyTarget(decimal remaining, int monthsRemaining)
    {
        if (remaining <= 0) return 0m;
        return Math.Round(remaining / Math.Max(1, monthsRemaining), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Planlanan, kalan bütçeyi aşıyor mu?</summary>
    public static bool IsOverBudget(decimal planned, decimal remaining) => planned > remaining;

    /// <summary>Tüm özet tek seferde.</summary>
    public static BudgetSummary Summarize(Couple couple, IEnumerable<Item> items, DateOnly today)
    {
        var list = items as IReadOnlyCollection<Item> ?? items.ToList();
        decimal spent = Spent(list);
        decimal planned = Planned(list);
        decimal remaining = couple.TotalBudget - spent;

        int? days = couple.WeddingDate is { } w ? DaysUntilWedding(w, today) : null;
        int months = couple.WeddingDate is { } wd ? MonthsUntilWedding(wd, today) : 0;

        return new BudgetSummary(
            couple.TotalBudget,
            spent,
            planned,
            remaining,
            days,
            months,
            MonthlyTarget(remaining, months),
            IsOverBudget(planned, remaining));
    }

    /// <summary>Kategori bazında harcanan/planlanan dağılımı (toplamı büyükten küçüğe).</summary>
    public static IReadOnlyList<CategoryTotal> ByCategory(IEnumerable<Item> items)
        => Active(items)
            .GroupBy(i => i.CategoryId)
            .Select(g => new CategoryTotal(g.Key, Spent(g), Planned(g)))
            .OrderByDescending(c => c.Total)
            .ToList();

    /// <summary>
    /// Toplam bütçenin harcanan / planlanan / boş yüzdeleri (bütçe kartındaki çubuk).
    /// Toplamları her zaman 100'dür; bütçe aşılırsa önce boş, sonra planlanan payı küçülür.
    /// Bütçe girilmemişse (≤ 0) hepsi 0.
    /// </summary>
    public static BudgetSplit Split(decimal totalBudget, decimal spent, decimal planned)
    {
        if (totalBudget <= 0) return new BudgetSplit(0, 0, 0);

        int spentPercent = PercentOf(spent, totalBudget);
        int usedPercent = Math.Max(spentPercent, PercentOf(spent + Math.Max(0m, planned), totalBudget));
        return new BudgetSplit(spentPercent, usedPercent - spentPercent, 100 - usedPercent);
    }

    /// <summary>
    /// Kategori çubuklarının ölçeği: toplam bütçe; ama bir kategori bütçeyi aşıyorsa o kategorinin tutarı.
    /// Böylece hiçbir çubuk taşmaz. Hiç tutar yoksa 0.
    /// </summary>
    public static decimal CategoryScale(decimal totalBudget, IEnumerable<CategoryTotal> categories)
        => Math.Max(Math.Max(0m, totalBudget), categories.Select(c => c.Total).DefaultIfEmpty(0m).Max());

    /// <summary>part / whole, 0–100 arasına sıkıştırılmış ve en yakın tama yuvarlanmış yüzde.</summary>
    private static int PercentOf(decimal part, decimal whole)
        => (int)Math.Clamp(Math.Round(part * 100m / whole, MidpointRounding.AwayFromZero), 0m, 100m);

    /// <summary>Tamamlanma: alınan ürün sayısı / toplam (silinmişler hariç; adet değil ürün sayılır).</summary>
    public static Completion CompletionOf(IEnumerable<Item> items)
    {
        var list = Active(items).ToList();
        return new Completion(list.Count(i => i.Status == ItemStatus.Bought), list.Count);
    }

    /// <summary>Kategori bazında alınan / toplam ürün sayısı. Sıra: kategorideki ürün sayısı çoktan aza.</summary>
    public static IReadOnlyList<CategoryProgress> ProgressByCategory(IEnumerable<Item> items)
        => Active(items)
            .GroupBy(i => i.CategoryId)
            .Select(g => new CategoryProgress(g.Key, g.Count(i => i.Status == ItemStatus.Bought), g.Count()))
            .OrderByDescending(c => c.Total)
            .ToList();

    /// <summary>
    /// Öne çıkan alınacaklar: önce tarihi (NeededBy) yakın olanlar, sonra yüksek öncelikliler.
    /// Düğüne 30 günden az kaldıysa yüksek öncelikli ürünler <see cref="FeaturedItem.IsUrgent"/> olur ve en üste çıkar.
    /// </summary>
    public static IReadOnlyList<FeaturedItem> FeaturedToBuy(
        IEnumerable<Item> items, DateOnly? weddingDate, DateOnly today, int maxCount = 5)
    {
        bool weddingIsNear = weddingDate is { } w
            && DaysUntilWedding(w, today) is >= 0 and < UrgentDaysThreshold;

        return Active(items)
            .Where(i => i.Status == ItemStatus.ToBuy)
            .Select(i => new FeaturedItem(i, weddingIsNear && i.Priority == ItemPriority.High))
            .OrderByDescending(f => f.IsUrgent)              // acil olanlar en üstte
            .ThenBy(f => f.Item.NeededBy is null)            // tarihi olanlar önce
            .ThenBy(f => f.Item.NeededBy)                    // en yakın tarih önce
            .ThenBy(f => f.Item.Priority)                    // High < Normal < Low
            .ThenBy(f => f.Item.Name, TurkishComparer)
            .Take(maxCount)
            .ToList();
    }

    private static readonly StringComparer TurkishComparer =
        StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), ignoreCase: true);

    private static IEnumerable<Item> Active(IEnumerable<Item> items) => items.Where(i => !i.IsDeleted);
}
