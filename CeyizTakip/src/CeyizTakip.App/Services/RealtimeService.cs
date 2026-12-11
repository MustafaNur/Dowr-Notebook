using System.Diagnostics;
using System.Net.WebSockets;
using CeyizTakip.App.Data.Remote;
using CeyizTakip.Core.Sync;
using Supabase.Realtime;
using Supabase.Realtime.PostgresChanges;
using static Supabase.Realtime.Constants;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;

namespace CeyizTakip.App.Services;

/// <summary>
/// items, categories ve couples tablolarındaki bu çeyize ait değişiklikleri dinler.
/// <list type="bullet">
/// <item>Haber gelince kısa bir beklemeden sonra (art arda gelenler birleşir) tek bir SyncAsync yapılır.</item>
/// <item>Kendi değişikliğimizin geri yankısı (items.updated_by = biz) eşitleme başlatmaz.</item>
/// <item>RLS Realtime'da da geçerlidir: sunucu yalnızca kullanıcının okuyabildiği satırların haberini gönderir.
///       couple_id filtresi yalnızca gereksiz trafiği azaltır, güvenlik RLS'tedir.</item>
/// <item>Bağlantı koparsa kütüphane kendisi yeniden bağlanır; yeniden açılınca bir kez eşitlenir.
///       İlk bağlantı kurulamazsa (çevrimdışı) artan aralıklarla yeniden denenir.</item>
/// </list>
/// </summary>
public sealed class RealtimeService : IRealtimeService
{
    private static readonly TimeSpan DebounceDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan[] RetryDelays =
        [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(60)];

    private readonly Supabase.Client _client;
    private readonly ICoupleService _couples;
    private readonly Debouncer _sync;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private bool _wanted;        // StartAsync çağrıldı, StopAsync çağrılmadı
    private bool _paused;        // uygulama arka planda
    private RealtimeChannel? _channel;
    private bool _connectionDropped;
    private CancellationTokenSource? _retry;

    public RealtimeService(Supabase.Client client, ICoupleService couples, IItemService items)
    {
        _client = client;
        _couples = couples;
        _sync = new Debouncer(DebounceDelay, items.SyncAsync,
            ex => Debug.WriteLine($"Canlı eşitleme: SyncAsync başarısız: {ex.Message}"));

        _client.Realtime.AddStateChangedHandler(OnSocketStateChanged);
        _client.Auth.AddStateChangedListener(OnAuthStateChanged);
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    // ------------------------------------------------------------------ dış API

    public Task StartAsync()
    {
        _wanted = true;
        // Ana sayfa açılışta zaten eşitliyor; burada ayrıca eşitleme yapılmaz.
        return ConnectAsync(attempt: 0, syncAfterConnect: false);
    }

    public async Task StopAsync()
    {
        _wanted = false;
        await DisconnectAsync();
    }

    public async Task PauseAsync()
    {
        _paused = true;
        await DisconnectAsync();
    }

    public Task ResumeAsync()
    {
        _paused = false;
        // Arka plandayken kaçırılan değişiklikler için bir kez eşitlenir.
        return ConnectAsync(attempt: 0, syncAfterConnect: true);
    }

    // ------------------------------------------------------------------ bağlanma / kapanma

    private async Task ConnectAsync(int attempt, bool syncAfterConnect)
    {
        await _lock.WaitAsync();
        try
        {
            CancelRetry();
            if (!_wanted || _paused || _channel is not null)
                return;

            var token = _client.Auth.CurrentSession?.AccessToken;
            var couple = await _couples.GetCachedCoupleAsync();
            if (token is null || couple is null)
                return;   // giriş yok ya da çeyiz yok: dinlenecek bir şey yok

            await _client.Realtime.ConnectAsync();
            // RLS için kullanıcının JWT'si; anon anahtarla abone olunursa hiçbir satır gelmez.
            _client.Realtime.SetAuth(token);

            var id = couple.Id.ToString();
            var channel = _client.Realtime.Channel($"couple-{id}");
            channel.OnPostgresChange((_, change) => OnPostgresChange(RealtimeTable.Items, change),
                ListenType.All, new PostgresChangesFilter { Table = "items", Filter = $"couple_id=eq.{id}" });
            channel.OnPostgresChange((_, change) => OnPostgresChange(RealtimeTable.Categories, change),
                ListenType.All, new PostgresChangesFilter { Table = "categories", Filter = $"couple_id=eq.{id}" });
            channel.OnPostgresChange((_, change) => OnPostgresChange(RealtimeTable.Couples, change),
                ListenType.All, new PostgresChangesFilter { Table = "couples", Filter = $"id=eq.{id}" });

            await channel.Subscribe();
            _channel = channel;
            _connectionDropped = false;
            Debug.WriteLine("Canlı eşitleme: abone olundu.");

            if (syncAfterConnect || attempt > 0)
                _sync.Trigger();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Canlı eşitleme: bağlanılamadı ({attempt + 1}. deneme): {ex.Message}");
            CloseConnection();
            ScheduleRetry(attempt + 1);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task DisconnectAsync()
    {
        await _lock.WaitAsync();
        try
        {
            CancelRetry();
            _sync.Cancel();
            CloseConnection();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Kanalları kaldırır ve soketi kapatır. Kilit altında çağrılır; hata fırlatmaz.</summary>
    private void CloseConnection()
    {
        _channel = null;   // önce: kapanış olayı "koptu" sayılmasın
        _connectionDropped = false;
        try
        {
            _client.Realtime.RemoveAll();
            _client.Realtime.Disconnect(WebSocketCloseStatus.NormalClosure, "Uygulama bağlantıyı kapattı");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Canlı eşitleme: kapatılırken hata: {ex.Message}");
        }
    }

    private void ScheduleRetry(int attempt)
    {
        if (!_wanted || _paused)
            return;

        var cts = new CancellationTokenSource();
        _retry = cts;
        var delay = RetryDelays[Math.Min(attempt - 1, RetryDelays.Length - 1)];
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delay, cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            await ConnectAsync(attempt, syncAfterConnect: true);
        });
    }

    private void CancelRetry()
    {
        _retry?.Cancel();
        _retry = null;
    }

    // ------------------------------------------------------------------ olaylar

    private void OnPostgresChange(RealtimeTable table, PostgresChangesResponse change)
    {
        Guid? changedBy = null;
        if (table == RealtimeTable.Items)
        {
            try
            {
                changedBy = change.Model<ItemRecord>()?.UpdatedBy;
            }
            catch (Exception ex)
            {
                // Okunamazsa güvenli taraf: eşitle.
                Debug.WriteLine($"Canlı eşitleme: satır okunamadı: {ex.Message}");
            }
        }

        Guid? me = Guid.TryParse(_client.Auth.CurrentUser?.Id, out var userId) ? userId : null;
        if (RealtimeChangeFilter.ShouldSync(table, changedBy, me))
            _sync.Trigger();
    }

    private void OnSocketStateChanged(object sender, SocketState state)
    {
        if (_channel is null)
            return;   // bilerek kapattık ya da henüz bağlanmadık

        switch (state)
        {
            case SocketState.Close or SocketState.Error or SocketState.Reconnect:
                _connectionDropped = true;
                break;
            case SocketState.Open when _connectionDropped:
                // Kütüphane yeniden bağlandı ve kanala yeniden katıldı; aradaki değişiklikleri çek.
                _connectionDropped = false;
                Debug.WriteLine("Canlı eşitleme: bağlantı geri geldi, eşitleniyor.");
                _sync.Trigger();
                break;
        }
    }

    private void OnAuthStateChanged(object sender, Supabase.Gotrue.Constants.AuthState state)
    {
        if (state == Supabase.Gotrue.Constants.AuthState.SignedOut)
        {
            _ = StopAsync();
            return;
        }

        // Token yenilendiyse Realtime'a da yenisini ver (eskisinin süresi dolunca abonelik düşmesin).
        var token = _client.Auth.CurrentSession?.AccessToken;
        if (token is not null && _channel is not null)
        {
            try
            {
                _client.Realtime.SetAuth(token);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Canlı eşitleme: token güncellenemedi: {ex.Message}");
            }
        }
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        // İnternet geri geldi ve bağlı değiliz: beklemeden dene.
        if (e.NetworkAccess == NetworkAccess.Internet && _wanted && !_paused && _channel is null)
            _ = ConnectAsync(attempt: 1, syncAfterConnect: true);
    }
}
