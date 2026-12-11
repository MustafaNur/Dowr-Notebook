namespace CeyizTakip.App.Services;

/// <summary>
/// Canlı eşitleme (Supabase Realtime): eşin yaptığı değişiklikler birkaç saniye içinde bu telefona gelir.
/// Bir değişiklik haberi gelince satır doğrudan yazılmaz; <see cref="IItemService.SyncAsync"/> çağrılır.
/// Hiçbir metot hata fırlatmaz: bağlantı sorunları kayda geçer, sonra yeniden denenir.
/// </summary>
public interface IRealtimeService
{
    /// <summary>Giriş yapılmış ve çeyiz biliniyorsa dinlemeye başlar. Tekrar çağrılması zararsızdır.</summary>
    Task StartAsync();

    /// <summary>Aboneliği kapatır (çıkış ya da çeyizden ayrılma). Yeniden <see cref="StartAsync"/> çağrılana kadar dinlenmez.</summary>
    Task StopAsync();

    /// <summary>Uygulama arka plana gitti: bağlantıyı kapatır.</summary>
    Task PauseAsync();

    /// <summary>Uygulama öne geldi: (başlatılmışsa) yeniden bağlanır ve bir kez eşitler.</summary>
    Task ResumeAsync();
}
