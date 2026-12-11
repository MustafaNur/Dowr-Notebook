using CeyizTakip.App.Services;

namespace CeyizTakip.App;

public partial class App : Application
{
    private readonly AppShell _shell;
    private readonly IRealtimeService _realtime;

    public App(AppShell shell, IRealtimeService realtime)
    {
        InitializeComponent();
        _shell = shell;
        _realtime = realtime;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_shell);

        // Arka planda canlı bağlantı tutulmaz (pil ve Free paket bağlantı sınırı).
        // Handler'lar beklemez: Android'de yaşam döngüsü olayları hızlı bitmeli.
        window.Stopped += (_, _) => _ = _realtime.PauseAsync();
        window.Destroying += (_, _) => _ = _realtime.PauseAsync();   // Android geri tuşu Stopped'ı atlayabilir
        // Resumed ilk açılışta tetiklenmez; ilk bağlantıyı ana ekrana geçiş başlatır.
        window.Resumed += (_, _) => _ = _realtime.ResumeAsync();

        return window;
    }
}
