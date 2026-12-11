using CeyizTakip.App.Data.Local;
using CeyizTakip.App.Services;
using CeyizTakip.App.ViewModels;
using CeyizTakip.App.Views;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;

namespace CeyizTakip.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                // Başlıklar: Cormorant Garamond (serif). Gövde: DM Sans.
                // Her kalınlık ayrı adla kayıtlı; stillerde FontAttributes="Bold" yerine bu adlar kullanılır.
                fonts.AddFont("CormorantGaramond-Medium.ttf", "SerifMedium");
                fonts.AddFont("CormorantGaramond-SemiBold.ttf", "SerifSemiBold");
                fonts.AddFont("CormorantGaramond-Bold.ttf", "SerifBold");
                fonts.AddFont("DMSans-Regular.ttf", "Sans");
                fonts.AddFont("DMSans-Medium.ttf", "SansMedium");
                fonts.AddFont("DMSans-SemiBold.ttf", "SansSemiBold");
                fonts.AddFont("DMSans-Bold.ttf", "SansBold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        RegisterServices(builder.Services);
        RegisterPages(builder.Services);

        return builder.Build();
    }

    private static void RegisterServices(IServiceCollection services)
    {
        var settings = SupabaseSettings.Load();
        services.AddSingleton(settings);

        services.AddSingleton<SecureStorageSessionHandler>();
        services.AddSingleton(sp => new Supabase.Client(
            // Ayar yoksa geçersiz ama zararsız bir adres verilir; açılış ekranı uyarı gösterir.
            settings.IsValid ? settings.Url : "https://ayar-eksik.invalid",
            settings.IsValid ? settings.PublishableKey : "ayar-eksik",
            new Supabase.SupabaseOptions
            {
                AutoRefreshToken = true,
                // Realtime'a giriş yapılıp çeyiz bilinince RealtimeService bağlanır (açılışta değil).
                AutoConnectRealtime = false,
                SessionHandler = sp.GetRequiredService<SecureStorageSessionHandler>()
            }));

        services.AddSingleton<LocalDatabase>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<ICoupleService, CoupleService>();
        services.AddSingleton<IItemService, ItemService>();
        services.AddSingleton<IRealtimeService, RealtimeService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<INavigationService, NavigationService>();
    }

    private static void RegisterPages(IServiceCollection services)
    {
        services.AddSingleton<AppShell>();

        services.AddTransient<StartupPage>();
        services.AddTransient<StartupViewModel>();
        services.AddTransient<LoginPage>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<PairingPage>();
        services.AddTransient<PairingViewModel>();
        services.AddTransient<SetupPage>();
        services.AddTransient<SetupViewModel>();

        services.AddTransient<HomePage>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<ListsPage>();
        services.AddTransient<ListsViewModel>();
        services.AddTransient<ItemDetailPage>();
        services.AddTransient<ItemDetailViewModel>();
        services.AddTransient<BudgetPage>();
        services.AddTransient<BudgetViewModel>();
        services.AddTransient<SettingsPage>();
        services.AddTransient<SettingsViewModel>();
    }
}
