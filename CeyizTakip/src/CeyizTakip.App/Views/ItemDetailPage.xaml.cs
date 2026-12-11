using CeyizTakip.App.ViewModels;

namespace CeyizTakip.App.Views;

public partial class ItemDetailPage : ContentPage
{
    public ItemDetailPage(ItemDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;   // Shell "id" parametresini IQueryAttributable ile ViewModel'e verir
    }
}
