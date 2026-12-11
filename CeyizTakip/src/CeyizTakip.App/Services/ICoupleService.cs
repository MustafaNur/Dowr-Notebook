using CeyizTakip.Core.Models;

namespace CeyizTakip.App.Services;

public interface ICoupleService
{
    /// <summary>Kullanıcının üyesi olduğu çeyiz; yoksa null (eşleşme ekranına gidilir).</summary>
    Task<Couple?> GetMyCoupleAsync();

    /// <summary>Yeni çeyiz oluşturur; kullanıcı 'owner' olur ve davet kodu üretilir.</summary>
    Task<Couple> CreateCoupleAsync(string name);

    /// <summary>Davet koduyla eşin çeyizine katılır.</summary>
    Task<Couple> JoinCoupleAsync(string inviteCode);
}
