using CeyizTakip.Core.Models;

namespace CeyizTakip.Core.Sync;

/// <summary>Canlı eşitlemede dinlenen tablolar.</summary>
public enum RealtimeTable
{
    Items,
    Categories,
    Couples
}

/// <summary>
/// Realtime'dan gelen bir değişiklik için eşitleme gerekip gerekmediğine karar verir.
/// </summary>
public static class RealtimeChangeFilter
{
    /// <summary>
    /// Kendi yaptığımız değişikliğin geri yankısı için eşitleme yapılmaz: o satır zaten cihazdadır.
    /// Yalnızca <c>items</c> tablosunda kimin değiştirdiği (<c>updated_by</c>) bilinir; diğer tablolarda
    /// ve kim olduğu bilinmeyen durumda güvenli taraf seçilir ve eşitlenir.
    /// </summary>
    /// <param name="table">Değişen tablo.</param>
    /// <param name="changedBy">Değişikliği yapan kullanıcı (items.updated_by); bilinmiyorsa null.</param>
    /// <param name="currentUserId">Bu telefondaki kullanıcı.</param>
    public static bool ShouldSync(RealtimeTable table, Guid? changedBy, Guid? currentUserId)
    {
        if (table != RealtimeTable.Items)
            return true;

        bool isOwnEcho = changedBy is { } by && currentUserId is { } me && by != Guid.Empty && by == me;
        return !isOwnEcho;
    }

    /// <summary>
    /// Çeyizin ekranda görünen bilgileri (ad, düğün tarihi, bütçe, davet kodu) değişti mi?
    /// Ana sayfa ve Bütçe ekranı yalnızca değişiklik varsa yenilenir.
    /// </summary>
    public static bool HasCoupleChanged(Couple? before, Couple after) =>
        before is null
        || before.Id != after.Id
        || before.Name != after.Name
        || before.WeddingDate != after.WeddingDate
        || before.TotalBudget != after.TotalBudget
        || before.InviteCode != after.InviteCode;
}
