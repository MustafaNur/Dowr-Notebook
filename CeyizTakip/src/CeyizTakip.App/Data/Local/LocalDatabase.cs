using SQLite;

namespace CeyizTakip.App.Data.Local;

/// <summary>
/// Cihazdaki SQLite veritabanı. Bağlantı ilk kullanımda açılır ve tablolar oluşturulur.
/// Ekranlar veriyi her zaman buradan okur; servisler burayı günceller.
/// </summary>
public sealed class LocalDatabase
{
    private const string FileName = "ceyiz.db3";
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    public async Task<SQLiteAsyncConnection> GetAsync()
    {
        if (_connection is not null)
            return _connection;

        await _initLock.WaitAsync();
        try
        {
            if (_connection is null)
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, FileName);
                var connection = new SQLiteAsyncConnection(path,
                    SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
                await connection.CreateTablesAsync<LocalCouple, LocalCategory, LocalItem, SyncState>();
                _connection = connection;
            }
            return _connection;
        }
        finally
        {
            _initLock.Release();
        }
    }

    /// <summary>Çıkışta tüm yerel veriyi siler (başka bir kullanıcı giriş yaparsa görmesin).</summary>
    public async Task ClearAsync()
    {
        var db = await GetAsync();
        await db.RunInTransactionAsync(tran =>
        {
            tran.DeleteAll<LocalItem>();
            tran.DeleteAll<LocalCategory>();
            tran.DeleteAll<LocalCouple>();
            tran.DeleteAll<SyncState>();
        });
    }
}
