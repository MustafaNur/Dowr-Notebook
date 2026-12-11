using CeyizTakip.Core.Models;
using CeyizTakip.Core.Sync;

namespace CeyizTakip.Core.Tests;

public class RealtimeChangeFilterTests
{
    private static readonly Guid Me = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Partner = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void Items_OwnChange_IsSkipped()
        => Assert.False(RealtimeChangeFilter.ShouldSync(RealtimeTable.Items, Me, Me));

    [Fact]
    public void Items_PartnerChange_IsSynced()
        => Assert.True(RealtimeChangeFilter.ShouldSync(RealtimeTable.Items, Partner, Me));

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Items_UnknownUser_IsSynced(bool changedByKnown, bool meKnown)
        => Assert.True(RealtimeChangeFilter.ShouldSync(RealtimeTable.Items,
            changedByKnown ? Me : null, meKnown ? Me : null));

    [Fact]
    public void Items_EmptyGuid_IsSynced()
        => Assert.True(RealtimeChangeFilter.ShouldSync(RealtimeTable.Items, Guid.Empty, Guid.Empty));

    [Theory]
    [InlineData(RealtimeTable.Categories)]
    [InlineData(RealtimeTable.Couples)]
    public void OtherTables_AlwaysSynced(RealtimeTable table)
        => Assert.True(RealtimeChangeFilter.ShouldSync(table, Me, Me));

    private static Couple Sample() => new()
    {
        Id = Me,
        Name = "Ayşe & Can",
        WeddingDate = new DateOnly(2027, 6, 12),
        TotalBudget = 250_000m,
        InviteCode = "ABC123",
        UpdatedAt = DateTimeOffset.UnixEpoch
    };

    [Fact]
    public void Couple_NoPrevious_IsChanged()
        => Assert.True(RealtimeChangeFilter.HasCoupleChanged(null, Sample()));

    [Fact]
    public void Couple_SameValues_IsNotChanged()
    {
        var after = Sample();
        after.UpdatedAt = DateTimeOffset.UtcNow;   // yalnızca damga değişti
        Assert.False(RealtimeChangeFilter.HasCoupleChanged(Sample(), after));
    }

    [Fact]
    public void Couple_BudgetChanged_IsChanged()
    {
        var after = Sample();
        after.TotalBudget = 300_000m;
        Assert.True(RealtimeChangeFilter.HasCoupleChanged(Sample(), after));
    }

    [Fact]
    public void Couple_WeddingDateChanged_IsChanged()
    {
        var after = Sample();
        after.WeddingDate = new DateOnly(2027, 7, 1);
        Assert.True(RealtimeChangeFilter.HasCoupleChanged(Sample(), after));
    }

    [Fact]
    public void Couple_NameChanged_IsChanged()
    {
        var after = Sample();
        after.Name = "Ayşe & Mehmet";
        Assert.True(RealtimeChangeFilter.HasCoupleChanged(Sample(), after));
    }
}
