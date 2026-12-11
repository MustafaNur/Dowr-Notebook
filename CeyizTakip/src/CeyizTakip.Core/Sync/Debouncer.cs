namespace CeyizTakip.Core.Sync;

/// <summary>
/// Art arda gelen tetiklemeleri birleştirir: son tetiklemeden sonra <c>delay</c> kadar sessizlik olunca
/// işi bir kez çalıştırır. Bekleme sırasında gelen her yeni tetikleme beklemeyi baştan başlatır.
/// İş parçacığı güvenlidir (Realtime olayları arka plan iş parçacığından gelir).
/// </summary>
/// <remarks>
/// Çalışmakta olan iş iptal edilmez; o sırada gelen tetikleme yeni bir bekleme başlatır.
/// İşin kendisi aynı anda iki kez çalışmaya karşı korunmalıdır (ItemService.SyncAsync kilitlidir).
/// </remarks>
public sealed class Debouncer
{
    private readonly TimeSpan _delay;
    private readonly Func<Task> _action;
    private readonly Action<Exception>? _onError;
    private readonly Func<TimeSpan, CancellationToken, Task> _wait;
    private readonly Lock _gate = new();
    private CancellationTokenSource? _pending;

    /// <param name="delay">Son tetiklemeden sonra beklenecek süre.</param>
    /// <param name="action">Çalıştırılacak iş.</param>
    /// <param name="onError">İş hata verirse çağrılır; hata dışarı sızmaz.</param>
    /// <param name="wait">Bekleme fonksiyonu; testlerde elle ilerletilen bir bekleme verilir.</param>
    public Debouncer(TimeSpan delay, Func<Task> action, Action<Exception>? onError = null,
        Func<TimeSpan, CancellationToken, Task>? wait = null)
    {
        _delay = delay;
        _action = action;
        _onError = onError;
        _wait = wait ?? Task.Delay;
    }

    /// <summary>Bekleyen bir çalıştırma var mı?</summary>
    public bool IsPending
    {
        get { lock (_gate) return _pending is not null; }
    }

    /// <summary>Beklemeyi (yeniden) başlatır.</summary>
    public void Trigger()
    {
        CancellationTokenSource cts;
        lock (_gate)
        {
            _pending?.Cancel();
            cts = _pending = new CancellationTokenSource();
        }
        _ = RunAsync(cts);
    }

    /// <summary>Bekleyen çalıştırmayı iptal eder (çalışmakta olanı durdurmaz).</summary>
    public void Cancel()
    {
        lock (_gate)
        {
            _pending?.Cancel();
            _pending = null;
        }
    }

    private async Task RunAsync(CancellationTokenSource cts)
    {
        try
        {
            await _wait(_delay, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        lock (_gate)
        {
            // Bu arada yeni bir tetikleme ya da iptal geldiyse bu çalıştırma geçersizdir.
            if (!ReferenceEquals(_pending, cts))
                return;
            _pending = null;
        }

        try
        {
            await _action();
        }
        catch (Exception ex)
        {
            _onError?.Invoke(ex);
        }
    }
}
