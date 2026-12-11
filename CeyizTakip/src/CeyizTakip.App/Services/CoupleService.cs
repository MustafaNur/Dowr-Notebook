using System.Globalization;
using CeyizTakip.App.Data.Remote;
using CeyizTakip.App.Resources.Strings;
using CeyizTakip.Core.Models;

namespace CeyizTakip.App.Services;

/// <summary>
/// Çeyiz oluşturma ve davet koduyla katılma. Yazma işleri doğrudan tabloya değil,
/// sunucudaki create_couple / join_couple fonksiyonlarına yapılır (kurallar orada).
/// </summary>
public sealed class CoupleService(Supabase.Client client) : ICoupleService
{
    public async Task<Couple?> GetMyCoupleAsync()
    {
        // RLS sayesinde yalnızca kullanıcının üyesi olduğu çeyiz döner.
        var response = await client.From<CoupleRecord>().Limit(1).Get();
        return response.Model?.ToModel();
    }

    public async Task<Couple> CreateCoupleAsync(string name)
    {
        var record = await client.Rpc<CoupleRecord>("create_couple", new Dictionary<string, object?>
        {
            ["p_name"] = name.Trim()
        });
        return record?.ToModel() ?? throw new AppException(Strings.UnknownError);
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
        return record?.ToModel() ?? throw new AppException(Strings.UnknownError);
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
        return record?.ToModel() ?? throw new AppException(Strings.UnknownError);
    }
}
