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
}
