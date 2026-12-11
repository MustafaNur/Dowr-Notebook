namespace CeyizTakip.App.Services;

/// <summary>Onay kutusu gibi diyaloglar. ViewModel'ler sayfaya doğrudan bağlı kalmasın diye.</summary>
public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message, string accept, string cancel);
}

public sealed class DialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        MainThread.InvokeOnMainThreadAsync(() =>
            Shell.Current.DisplayAlertAsync(title, message, accept, cancel));
}
