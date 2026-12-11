using CeyizTakip.Core.Sync;

namespace CeyizTakip.Core.Tests;

public class DebouncerTests
{
    /// <summary>Elle ilerletilen bekleme: Release çağrılana kadar bekleme bitmez.</summary>
    private sealed class ManualWait
    {
        private readonly List<TaskCompletionSource> _waits = [];

        public int Count => _waits.Count;

        public Task Wait(TimeSpan delay, CancellationToken ct)
        {
            var tcs = new TaskCompletionSource();
            ct.Register(() => tcs.TrySetCanceled(ct));
            _waits.Add(tcs);
            return tcs.Task;
        }

        public void ReleaseAll()
        {
            foreach (var w in _waits.ToList())
                w.TrySetResult();
        }
    }

    private static (Debouncer debouncer, ManualWait wait, Func<int> calls) Create(Func<Task>? action = null,
        Action<Exception>? onError = null)
    {
        var wait = new ManualWait();
        int count = 0;
        var debouncer = new Debouncer(TimeSpan.FromSeconds(1), async () =>
        {
            count++;
            if (action is not null)
                await action();
        }, onError, wait.Wait);
        return (debouncer, wait, () => count);
    }

    [Fact]
    public void SingleTrigger_RunsOnceAfterWait()
    {
        var (debouncer, wait, calls) = Create();

        debouncer.Trigger();
        Assert.Equal(0, calls());
        Assert.True(debouncer.IsPending);

        wait.ReleaseAll();
        Assert.Equal(1, calls());
        Assert.False(debouncer.IsPending);
    }

    [Fact]
    public void BurstOfTriggers_RunsOnlyOnce()
    {
        var (debouncer, wait, calls) = Create();

        debouncer.Trigger();
        debouncer.Trigger();
        debouncer.Trigger();
        Assert.Equal(3, wait.Count);

        wait.ReleaseAll();
        Assert.Equal(1, calls());
    }

    [Fact]
    public void Cancel_PreventsRun()
    {
        var (debouncer, wait, calls) = Create();

        debouncer.Trigger();
        debouncer.Cancel();
        wait.ReleaseAll();

        Assert.Equal(0, calls());
        Assert.False(debouncer.IsPending);
    }

    [Fact]
    public void TriggerAfterRun_RunsAgain()
    {
        var (debouncer, wait, calls) = Create();

        debouncer.Trigger();
        wait.ReleaseAll();
        debouncer.Trigger();
        wait.ReleaseAll();

        Assert.Equal(2, calls());
    }

    [Fact]
    public void ActionError_IsReportedAndDoesNotStopLaterRuns()
    {
        Exception? reported = null;
        bool fail = true;
        var (debouncer, wait, calls) = Create(
            action: () => fail ? throw new InvalidOperationException("bağlantı yok") : Task.CompletedTask,
            onError: ex => reported = ex);

        debouncer.Trigger();
        wait.ReleaseAll();
        Assert.IsType<InvalidOperationException>(reported);

        fail = false;
        debouncer.Trigger();
        wait.ReleaseAll();
        Assert.Equal(2, calls());
    }

    [Fact]
    public async Task RealDelay_CoalescesBurst()
    {
        int count = 0;
        var done = new TaskCompletionSource();
        var debouncer = new Debouncer(TimeSpan.FromMilliseconds(100), () =>
        {
            Interlocked.Increment(ref count);
            done.TrySetResult();
            return Task.CompletedTask;
        });

        for (int i = 0; i < 5; i++)
            debouncer.Trigger();

        await done.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(300);   // ikinci bir çalıştırma olmadığını görmek için
        Assert.Equal(1, count);
    }
}
