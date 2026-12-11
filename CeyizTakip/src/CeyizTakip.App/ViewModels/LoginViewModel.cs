using CeyizTakip.App.Resources.Strings;
using CeyizTakip.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CeyizTakip.App.ViewModels;

public sealed partial class LoginViewModel(IAuthService auth, INavigationService navigation) : BaseViewModel
{
    public const int MinPasswordLength = 6;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(SubmitText), nameof(SwitchText))]
    public partial bool IsRegisterMode { get; set; }

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInfo))]
    public partial string? InfoMessage { get; set; }

    public bool HasInfo => !string.IsNullOrEmpty(InfoMessage);

    public string Title => IsRegisterMode ? Strings.RegisterTitle : Strings.LoginTitle;
    public string SubmitText => IsRegisterMode ? Strings.RegisterButton : Strings.LoginButton;
    public string SwitchText => IsRegisterMode ? Strings.SwitchToLogin : Strings.SwitchToRegister;

    [RelayCommand]
    private void ToggleMode()
    {
        IsRegisterMode = !IsRegisterMode;
        ErrorMessage = null;
        InfoMessage = null;
    }

    [RelayCommand]
    private Task SubmitAsync() => RunAsync(async () =>
    {
        InfoMessage = null;

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrEmpty(Password)
            || (IsRegisterMode && string.IsNullOrWhiteSpace(DisplayName)))
            throw new AppException(Strings.FillAllFields);

        if (IsRegisterMode && Password.Length < MinPasswordLength)
            throw new AppException(Strings.PasswordTooShort);

        if (IsRegisterMode)
        {
            var signedIn = await auth.SignUpAsync(Email, Password, DisplayName);
            if (!signedIn)
            {
                // Supabase'de e-posta onayı açıksa oturum hemen açılmaz.
                IsRegisterMode = false;
                InfoMessage = Strings.CheckEmailToConfirm;
                return;
            }
        }
        else
        {
            await auth.SignInAsync(Email, Password);
        }

        Password = string.Empty;
        await navigation.GoToStartAsync();
    });
}
