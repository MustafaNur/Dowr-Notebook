using CeyizTakip.Core.Models;

namespace CeyizTakip.Core.Tests;

public class DbValuesTests
{
    [Fact]
    public void EnumsRoundTrip()
    {
        foreach (var s in Enum.GetValues<ItemStatus>()) Assert.Equal(s, DbValues.ParseStatus(s.ToDb()));
        foreach (var p in Enum.GetValues<ItemPriority>()) Assert.Equal(p, DbValues.ParsePriority(p.ToDb()));
        foreach (var r in Enum.GetValues<MemberRole>()) Assert.Equal(r, DbValues.ParseRole(r.ToDb()));
    }

    [Fact]
    public void ToDb_MatchesDatabaseText()
    {
        Assert.Equal("to_buy", ItemStatus.ToBuy.ToDb());
        Assert.Equal("high", ItemPriority.High.ToDb());
        Assert.Equal("partner", MemberRole.Partner.ToDb());
    }

    [Fact]
    public void Parse_UnknownValue_Throws()
        => Assert.Throws<ArgumentException>(() => DbValues.ParseStatus("lost"));
}
