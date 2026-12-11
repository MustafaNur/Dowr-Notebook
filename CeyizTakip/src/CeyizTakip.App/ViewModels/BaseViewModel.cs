using CeyizTakip.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CeyizTakip.App.ViewModels;

public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; set; }

    public bool IsNotBusy => !IsBusy;
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>İşi "meşgul" durumunda çalıştırır, hatayı Türkçe mesaja çevirip ekranda gösterir.</summary>
    protected async Task RunAsync(Func<Task> action)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            ErrorMessage = ErrorMessages.From(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
