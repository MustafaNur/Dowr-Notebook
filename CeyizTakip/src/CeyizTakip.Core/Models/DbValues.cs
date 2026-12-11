namespace CeyizTakip.Core.Models;

/// <summary>Enum değerlerini veritabanındaki metinlere çevirir ('to_buy', 'high' ...).</summary>
public static class DbValues
{
    public static string ToDb(this ItemStatus value) => value switch
    {
        ItemStatus.ToBuy => "to_buy",
        ItemStatus.Bought => "bought",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static string ToDb(this ItemPriority value) => value switch
    {
        ItemPriority.High => "high",
        ItemPriority.Normal => "normal",
        ItemPriority.Low => "low",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static string ToDb(this MemberRole value) => value switch
    {
        MemberRole.Owner => "owner",
        MemberRole.Partner => "partner",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static ItemStatus ParseStatus(string value) => value switch
    {
        "to_buy" => ItemStatus.ToBuy,
        "bought" => ItemStatus.Bought,
        _ => throw new ArgumentException($"Bilinmeyen durum: {value}", nameof(value))
    };

    public static ItemPriority ParsePriority(string value) => value switch
    {
        "high" => ItemPriority.High,
        "normal" => ItemPriority.Normal,
        "low" => ItemPriority.Low,
        _ => throw new ArgumentException($"Bilinmeyen öncelik: {value}", nameof(value))
    };

    public static MemberRole ParseRole(string value) => value switch
    {
        "owner" => MemberRole.Owner,
        "partner" => MemberRole.Partner,
        _ => throw new ArgumentException($"Bilinmeyen rol: {value}", nameof(value))
    };
}
