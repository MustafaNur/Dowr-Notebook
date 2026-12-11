using System.Globalization;
using CeyizTakip.App.Data;
using CeyizTakip.App.Data.Local;
using CeyizTakip.App.Data.Remote;
using CeyizTakip.App.Resources.Strings;
using CeyizTakip.Core.Models;
using CeyizTakip.Core.Sync;

namespace CeyizTakip.App.Services;

/// <summary>
/// Çeyiz oluşturma, davet koduyla katılma ve kurulum. Yazma işleri doğrudan tabloya değil,
/// sunucudaki create_couple / join_couple / complete_setup fonksiyonlarına yapılır (kurallar orada).
/// Sunucudan gelen çeyiz cihaza da kaydedilir; ekranlar çevrimdışıyken oradan okur.
/// </summary>
public sealed class CoupleService(Supabase.Client client, LocalDatabase local) : ICoupleService
{
    public event EventHandler? Changed;

    public async Task<Couple?> GetMyCoupleAsync()
    {
        // RLS sayesinde yalnızca kullanıcının üyesi olduğu çeyiz döner.
        var response = await client.From<CoupleRecord>().Limit(1).Get();
        return await CacheAsync(response.Model);
    }

    public async Task<Couple?> GetCachedCoupleAsync()
    {
        var db = await local.GetAsync();
        var row = await db.Table<LocalCouple>().FirstOrDefaultAsync();
        return row is null ? null : Mappers.ToModel(row);
    }

    public async Task<Couple> CreateCoupleAsync(string name)
    {
        var record = await client.Rpc<CoupleRecord>("create_couple", new Dictionary<string, object?>
        {
            ["p_name"] = name.Trim()
        });
        return await CacheAsync(record) ?? throw new AppException(Strings.UnknownError);
    }

    public async Task<Couple> JoinCoupleAsync(string inviteCode)
    {
        var code = InviteCode.Normalize(inviteCode);
        if (code is null)
            throw new AppException(Strings.InviteCodeInvalidFormat);

        var record = await client.Rpc<CoupleRecord>("join_couple", new Dictionary<string, object?>
        {
            ["code"] = code
        });
        return await CacheAsync(record) ?? throw new AppException(Strings.UnknownError);
    }

    public async Task<Couple> CompleteSetupAsync(Guid coupleId, DateOnly weddingDate, decimal totalBudget,
        IReadOnlyCollection<Category> categories, IReadOnlyCollection<Item> items)
    {
        // Anahtar adları SQL'deki jsonb_to_recordset sütunlarıyla aynı olmalı.
        var categoryRows = categories.Select(c => new Dictionary<string, object?>
        {
            ["id"] = c.Id,
            ["name"] = c.Name,
            ["icon"] = c.Icon,
            ["sort_order"] = c.SortOrder
        }).ToList();

        var itemRows = items.Select(i => new Dictionary<string, object?>
        {
            ["id"] = i.Id,
            ["category_id"] = i.CategoryId,
            ["name"] = i.Name,
            ["quantity"] = i.Quantity,
            ["priority"] = i.Priority.ToDb()
        }).ToList();

        var record = await client.Rpc<CoupleRecord>("complete_setup", new Dictionary<string, object?>
        {
            ["p_couple_id"] = coupleId,
            ["p_wedding_date"] = weddingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["p_total_budget"] = totalBudget,
            ["p_categories"] = categoryRows,
            ["p_items"] = itemRows
        });
        return await CacheAsync(record) ?? throw new AppException(Strings.UnknownError);
    }

    public async Task<Couple> UpdateCoupleAsync(Guid coupleId, string name, DateOnly weddingDate, decimal totalBudget)
    {
        // Doğrudan tabloya yazılır: authenticated rolünün yalnızca bu üç sütunda UPDATE yetkisi var,
        // couples_update RLS kuralı yalnızca üyesi olunan çeyize izin verir, updated_at'i trigger yeniler.
        // Set(...) yalnızca verilen sütunları gönderir (tüm satırı göndermek yetki hatası verirdi).
        var response = await client.From<CoupleRecord>()
            .Where(c => c.Id == coupleId)
            .Set(c => c.Name, name)
            .Set(c => c.WeddingDate!, weddingDate.ToDateTime(TimeOnly.MinValue))
            .Set(c => c.TotalBudget, totalBudget)
            .Update();

        // Satır dönmediyse RLS izin vermedi (üye değiliz) ya da çeyiz yok.
        return await CacheAsync(response.Model) ?? throw new AppException(Strings.CoupleNotFound);
    }

    /// <summary>Sunucudan gelen çeyizi cihaza yazar (tek satır tutulur).</summary>
    private async Task<Couple?> CacheAsync(CoupleRecord? record)
    {
        if (record is null)
            return null;

        var couple = record.ToModel();
        var before = await GetCachedCoupleAsync();
        var db = await local.GetAsync();
        await db.RunInTransactionAsync(tran =>
        {
            tran.DeleteAll<LocalCouple>();
            tran.Insert(Mappers.ToLocal(couple));
        });

        // Yalnızca ekranda görünen bir bilgi değiştiyse haber ver (gereksiz yenileme olmasın).
        if (RealtimeChangeFilter.HasCoupleChanged(before, couple))
            Changed?.Invoke(this, EventArgs.Empty);
        return couple;
    }
}
