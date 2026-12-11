using CeyizTakip.Core.Models;

namespace CeyizTakip.App.Services;

public interface ICoupleService
{
    /// <summary>
    /// Cihazdaki çeyiz bilgisi (ad, düğün tarihi, bütçe, davet kodu) değişince tetiklenir;
    /// ör. eş bütçeyi değiştirdiğinde. Arka plan iş parçacığından gelebilir.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>Kullanıcının üyesi olduğu çeyiz; yoksa null (eşleşme ekranına gidilir).</summary>
    Task<Couple?> GetMyCoupleAsync();

    /// <summary>Cihazda kayıtlı son çeyiz (sunucuya gitmez, çevrimdışı çalışır).</summary>
    Task<Couple?> GetCachedCoupleAsync();

    /// <summary>Yeni çeyiz oluşturur; kullanıcı 'owner' olur ve davet kodu üretilir.</summary>
    Task<Couple> CreateCoupleAsync(string name);

    /// <summary>Davet koduyla eşin çeyizine katılır.</summary>
    Task<Couple> JoinCoupleAsync(string inviteCode);

    /// <summary>
    /// Kurulumu tamamlar: düğün tarihi ve bütçeyi kaydeder, şablondan seçilen
    /// kategori ve ürünleri ekler. Hepsi sunucuda tek işlemde yapılır.
    /// </summary>
    Task<Couple> CompleteSetupAsync(Guid coupleId, DateOnly weddingDate, decimal totalBudget,
        IReadOnlyCollection<Category> categories, IReadOnlyCollection<Item> items);

    /// <summary>
    /// Ayarlar'dan çeyiz adı, düğün tarihi ve toplam bütçeyi günceller (çevrimiçi olmalı).
    /// Başarılı olunca cihazdaki kopya yenilenir ve <see cref="Changed"/> tetiklenir.
    /// </summary>
    Task<Couple> UpdateCoupleAsync(Guid coupleId, string name, DateOnly weddingDate, decimal totalBudget);
}
