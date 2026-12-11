using CeyizTakip.App.Services;
using CeyizTakip.App.Views;

namespace CeyizTakip.App;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Sekmelerde olmayan, üstüne açılan sayfalar
        Routing.RegisterRoute(Routes.Item, typeof(ItemDetailPage));
    }
}
