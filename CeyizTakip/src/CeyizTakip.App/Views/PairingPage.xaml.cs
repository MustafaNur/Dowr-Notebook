using CeyizTakip.App.ViewModels;

namespace CeyizTakip.App.Views;

public partial class PairingPage : ContentPage
{
    public PairingPage(PairingViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
