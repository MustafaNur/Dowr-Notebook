using CeyizTakip.Core.Models;

namespace CeyizTakip.App.Services;

/// <summary>
/// Ürün ve kategoriler. Okuma her zaman cihazdaki kopyadan yapılır (anında, çevrimdışı da çalışır).
/// Yazma önce cihaza yapılır, sonra arka planda sunucuya gönderilir.
/// </summary>
public interface IItemService
{
    /// <summary>Yerel veri değişince tetiklenir (kendi değişikliğimiz ya da sunucudan gelen). Arka plan iş parçacığından gelebilir.</summary>
    event EventHandler? Changed;

    Task<IReadOnlyList<Category>> GetCategoriesAsync();

    /// <summary>Silinmemiş tüm ürünler.</summary>
    Task<IReadOnlyList<Item>> GetItemsAsync();

    Task<Item?> GetItemAsync(Guid id);

    /// <summary>Yeni ürün ekler ya da var olanı günceller (Id boşsa yeni).</summary>
    Task SaveItemAsync(Item item);

    /// <summary>Yumuşak silme: deleted_at doldurulur.</summary>
    Task DeleteItemAsync(Guid id);

    /// <summary>Alınacak ↔ alındı.</summary>
    Task ToggleStatusAsync(Guid id);

    /// <summary>
    /// Bekleyen yerel değişiklikleri gönderir, sonra sunucudaki yenilikleri çeker.
    /// Bağlantı yoksa hata fırlatır; yerel değişiklikler kaybolmaz, sonra tekrar denenir.
    /// </summary>
    Task SyncAsync();
}
