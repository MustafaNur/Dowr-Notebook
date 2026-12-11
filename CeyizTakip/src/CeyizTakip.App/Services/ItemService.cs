using CeyizTakip.App.Data;
using CeyizTakip.App.Data.Local;
using CeyizTakip.App.Data.Remote;
using CeyizTakip.App.Resources.Strings;
using CeyizTakip.Core.Models;
using Supabase.Postgrest.Interfaces;
using static Supabase.Postgrest.Constants;

namespace CeyizTakip.App.Services;

/// <summary>
/// Ürün/kategori deposu. Eşitleme mantığı (CLAUDE.md §7):
/// <list type="number">
/// <item>Yazma cihaza yapılır ve satır "bekliyor" (IsDirty) olarak işaretlenir.</item>
/// <item>Gönderme: bekleyen satırlar upsert edilir (önce kategoriler, sonra ürünler — yabancı anahtar sırası).</item>
/// <item>Çekme: son çekilen updated_at'ten yeni satırlar alınır; cihazda bekleyen değişikliği olan satırın üzerine yazılmaz.</item>
/// </list>
/// Çakışmada son yazan kazanır: updated_at'i sunucu trigger'ı belirler.
/// </summary>
public sealed class ItemService(
    Supabase.Client client,
    LocalDatabase local,
    ICoupleService couples,
    IAuthService auth) : IItemService
{
    private const string ItemsStampKey = "items.pulled_until";
    private const string CategoriesStampKey = "categories.pulled_until";

    // Saatler tam aynı olmayabilir ve uzun süren bir işlem daha önceki bir zamanla kaydedilebilir;
    // bu yüzden biraz geriden çekilir. Aynı satırın tekrar gelmesi zararsızdır.
    private static readonly TimeSpan PullOverlap = TimeSpan.FromMinutes(2);

    private readonly SemaphoreSlim _syncLock = new(1, 1);

    public event EventHandler? Changed;

    // ------------------------------------------------------------------ okuma

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync()
    {
        var coupleId = await RequireCoupleIdAsync();
        var db = await local.GetAsync();
        var rows = await db.Table<LocalCategory>()
            .Where(c => c.CoupleId == coupleId && c.DeletedAt == null)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
        return rows.Select(Mappers.ToModel).ToList();
    }

    public async Task<IReadOnlyList<Item>> GetItemsAsync()
    {
        var coupleId = await RequireCoupleIdAsync();
        var db = await local.GetAsync();
        var rows = await db.Table<LocalItem>()
            .Where(i => i.CoupleId == coupleId && i.DeletedAt == null)
            .ToListAsync();
        return rows.Select(Mappers.ToModel).ToList();
    }

    public async Task<Item?> GetItemAsync(Guid id)
    {
        var db = await local.GetAsync();
        var row = await db.FindAsync<LocalItem>(id);
        return row is null || row.DeletedAt is not null ? null : Mappers.ToModel(row);
    }

    // ------------------------------------------------------------------ yazma

    public async Task SaveItemAsync(Item item)
    {
        var coupleId = await RequireCoupleIdAsync();
        var db = await local.GetAsync();
        var now = DateTimeOffset.UtcNow;

        if (item.Id == Guid.Empty)
            item.Id = Guid.NewGuid();

        var existing = await db.FindAsync<LocalItem>(item.Id);
        item.CoupleId = coupleId;
        item.UpdatedBy = auth.CurrentUserId;
        item.UpdatedAt = now;   // geçici; sunucu kendi saatini yazar
        if (existing is null)
        {
            item.CreatedBy = auth.CurrentUserId ?? Guid.Empty;
            item.CreatedAt = now;
        }
        else
        {
            item.CreatedBy = existing.CreatedBy;
            item.CreatedAt = existing.CreatedAt;
        }

        var row = Mappers.ToLocal(item);
        row.IsDirty = true;
        row.LocalVersion = (existing?.LocalVersion ?? 0) + 1;
        await db.InsertOrReplaceAsync(row);

        OnChanged();
        SyncInBackground();
    }

    public async Task DeleteItemAsync(Guid id)
    {
        if (await UpdateLocalItemAsync(id, row => row.DeletedAt = DateTimeOffset.UtcNow))
            SyncInBackground();
    }

    public async Task ToggleStatusAsync(Guid id)
    {
        var changed = await UpdateLocalItemAsync(id, row =>
            row.Status = row.Status == ItemStatus.Bought.ToDb() ? ItemStatus.ToBuy.ToDb() : ItemStatus.Bought.ToDb());
        if (changed)
            SyncInBackground();
    }

    private async Task<bool> UpdateLocalItemAsync(Guid id, Action<LocalItem> change)
    {
        var db = await local.GetAsync();
        var row = await db.FindAsync<LocalItem>(id);
        if (row is null)
            return false;

        change(row);
        row.UpdatedBy = auth.CurrentUserId;
        row.UpdatedAt = DateTimeOffset.UtcNow;
        row.IsDirty = true;
        row.LocalVersion++;
        await db.UpdateAsync(row);

        OnChanged();
        return true;
    }

    // ------------------------------------------------------------------ eşitleme

    public async Task SyncAsync()
    {
        await _syncLock.WaitAsync();
        try
        {
            var couple = await couples.GetCachedCoupleAsync();
            if (couple is null)
                return;

            await PushAsync();
            // Çiftin kendisini de tazele (düğün tarihi / bütçe eşi tarafından değişmiş olabilir).
            await couples.GetMyCoupleAsync();
            var pulled = await PullCategoriesAsync(couple.Id) | await PullItemsAsync(couple.Id);
            if (pulled)
                OnChanged();
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private void SyncInBackground() => _ = Task.Run(async () =>
    {
        try
        {
            await SyncAsync();
        }
        catch (Exception ex)
        {
            // Çevrimdışıyız ya da sunucu hata verdi: değişiklik cihazda "bekliyor" olarak kalır,
            // bir sonraki eşitlemede (yenile / açılış) tekrar gönderilir.
            System.Diagnostics.Debug.WriteLine($"Arka plan eşitlemesi başarısız: {ex.Message}");
        }
    });

    private async Task PushAsync()
    {
        var db = await local.GetAsync();

        var categories = await db.Table<LocalCategory>().Where(c => c.IsDirty).ToListAsync();
        if (categories.Count > 0)
        {
            await client.From<CategoryRecord>().Upsert(categories.Select(Mappers.ToRecord).ToList());
            foreach (var c in categories)
                await db.ExecuteAsync("UPDATE categories SET IsDirty = 0 WHERE Id = ? AND LocalVersion = ?", c.Id, c.LocalVersion);
        }

        var items = await db.Table<LocalItem>().Where(i => i.IsDirty).ToListAsync();
        if (items.Count > 0)
        {
            await client.From<ItemRecord>().Upsert(items.Select(Mappers.ToRecord).ToList());
            // Gönderim sırasında satır tekrar değiştiyse (LocalVersion arttıysa) işaret kalır, sonra yine gönderilir.
            foreach (var i in items)
                await db.ExecuteAsync("UPDATE items SET IsDirty = 0 WHERE Id = ? AND LocalVersion = ?", i.Id, i.LocalVersion);
        }
    }

    private async Task<bool> PullCategoriesAsync(Guid coupleId)
    {
        var db = await local.GetAsync();
        var since = await GetStampAsync(CategoriesStampKey);

        IPostgrestTable<CategoryRecord> query = client.From<CategoryRecord>()
            .Filter("couple_id", Operator.Equals, coupleId.ToString());
        if (since is { } s)
            query = query.Filter("updated_at", Operator.GreaterThan, ToFilterText(s - PullOverlap));
        var response = await query.Order("updated_at", Ordering.Ascending).Get();

        var changed = false;
        foreach (var record in response.Models)
        {
            var existing = await db.FindAsync<LocalCategory>(record.Id);
            if (existing is { IsDirty: true } || existing?.UpdatedAt == record.UpdatedAt)
                continue;   // cihazdaki bekleyen değişiklik önce gönderilecek / zaten güncel

            var row = Mappers.ToLocal(record);
            row.LocalVersion = existing?.LocalVersion ?? 0;
            await db.InsertOrReplaceAsync(row);
            changed = true;
        }

        if (response.Models.Count > 0)
            await SetStampAsync(CategoriesStampKey, response.Models.Max(r => r.UpdatedAt));
        return changed;
    }

    private async Task<bool> PullItemsAsync(Guid coupleId)
    {
        var db = await local.GetAsync();
        var since = await GetStampAsync(ItemsStampKey);

        IPostgrestTable<ItemRecord> query = client.From<ItemRecord>()
            .Filter("couple_id", Operator.Equals, coupleId.ToString());
        if (since is { } s)
            query = query.Filter("updated_at", Operator.GreaterThan, ToFilterText(s - PullOverlap));
        var response = await query.Order("updated_at", Ordering.Ascending).Get();

        var changed = false;
        foreach (var record in response.Models)
        {
            var existing = await db.FindAsync<LocalItem>(record.Id);
            if (existing is { IsDirty: true } || existing?.UpdatedAt == record.UpdatedAt)
                continue;

            var row = Mappers.ToLocal(record);
            row.LocalVersion = existing?.LocalVersion ?? 0;
            await db.InsertOrReplaceAsync(row);
            changed = true;
        }

        if (response.Models.Count > 0)
            await SetStampAsync(ItemsStampKey, response.Models.Max(r => r.UpdatedAt));
        return changed;
    }

    // ------------------------------------------------------------------ yardımcılar

    private async Task<Guid> RequireCoupleIdAsync() =>
        (await couples.GetCachedCoupleAsync())?.Id ?? throw new AppException(Strings.CoupleNotFound);

    private async Task<DateTimeOffset?> GetStampAsync(string key)
    {
        var db = await local.GetAsync();
        return (await db.FindAsync<SyncState>(key))?.Value;
    }

    private async Task SetStampAsync(string key, DateTimeOffset value)
    {
        var db = await local.GetAsync();
        await db.InsertOrReplaceAsync(new SyncState { Key = key, Value = value });
    }

    /// <summary>Adres çubuğunda sorun çıkarmasın diye "+00:00" yerine "Z" ile UTC metin.</summary>
    private static string ToFilterText(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", System.Globalization.CultureInfo.InvariantCulture);

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
