namespace CeyizTakip.App.Resources.Strings;

/// <summary>
/// Arayüzdeki tüm Türkçe metinler. XAML'de {x:Static s:Strings.Ad} ile kullanılır.
/// </summary>
public static class Strings
{
    public const string AppName = "Çeyiz Takip";
    public const string Loading = "Yükleniyor...";
    public const string Ok = "Tamam";
    public const string Error = "Hata";
    public const string Retry = "Tekrar dene";

    // Sekmeler
    public const string TabHome = "Ana sayfa";
    public const string TabLists = "Listeler";
    public const string TabBudget = "Bütçe";
    public const string TabSettings = "Ayarlar";
    public const string ComingSoon = "Bu ekran bir sonraki adımda hazırlanacak.";

    // Giriş / kayıt
    public const string LoginTitle = "Giriş yap";
    public const string RegisterTitle = "Hesap oluştur";
    public const string Email = "E-posta";
    public const string Password = "Şifre";
    public const string DisplayName = "Adınız";
    public const string LoginButton = "Giriş yap";
    public const string RegisterButton = "Kayıt ol";
    public const string SwitchToRegister = "Hesabın yok mu? Kayıt ol";
    public const string SwitchToLogin = "Zaten hesabın var mı? Giriş yap";
    public const string FillAllFields = "Lütfen tüm alanları doldurun.";
    public const string PasswordTooShort = "Şifre en az 6 karakter olmalı.";
    public const string CheckEmailToConfirm = "Kayıt tamam. E-postanıza gelen bağlantıyla hesabınızı onaylayıp giriş yapın.";
    public const string InvalidCredentials = "E-posta veya şifre hatalı.";
    public const string EmailNotConfirmed = "E-posta adresiniz henüz onaylanmamış.";

    // Eşleşme
    public const string PairingTitle = "Çeyizinizi bağlayın";
    public const string PairingIntro = "Eşinizle aynı listeyi görmek için biriniz yeni çeyiz oluşturur, diğeri davet koduyla katılır.";
    public const string CreateCoupleHeader = "Yeni çeyiz oluştur";
    public const string CoupleName = "Çeyiz adı (ör. Ayşe & Mehmet)";
    public const string CreateCoupleButton = "Oluştur";
    public const string JoinCoupleHeader = "Davet koduyla katıl";
    public const string InviteCode = "6 haneli davet kodu";
    public const string JoinCoupleButton = "Katıl";
    public const string InviteCodeInvalidFormat = "Davet kodu 6 harf/rakamdan oluşmalı.";

    // Kurulum
    public const string SetupTitle = "Çeyizinizi hazırlayalım";
    public const string SetupIntro = "Düğün tarihinizi ve bütçenizi girin, hazır listeden almak istediklerinizi seçin. Hepsini daha sonra değiştirebilirsiniz.";
    public const string WeddingDate = "Düğün tarihi";
    public const string TotalBudget = "Toplam bütçe (₺)";
    public const string TotalBudgetPlaceholder = "ör. 250.000";
    public const string TemplateHeader = "Hazır çeyiz listesi";
    public const string TemplateHint = "İşaretli ürünler alınacaklar listenize eklenir.";
    public const string SelectAll = "Tümünü seç";
    public const string SelectNone = "Hiçbirini seçme";
    public const string SelectedCountFormat = "{0} ürün seçildi";
    public const string FinishSetup = "Kaydet ve başla";
    public const string BudgetInvalid = "Bütçeyi rakamla yazın (ör. 250.000 veya 1.250,50).";
    public const string WeddingDateRequired = "Lütfen düğün tarihini seçin.";
    public const string WeddingDateInPast = "Düğün tarihi bugünden önce olamaz.";
    public const string CoupleNotFound = "Çeyiz bulunamadı. Lütfen tekrar giriş yapın.";
    public const string PriorityHighBadge = "Öncelikli";

    // Ayarlar
    public const string InviteCodeLabel = "Davet kodu";
    public const string InviteCodeHint = "Eşiniz bu kodla çeyize katılabilir.";
    public const string SignOut = "Çıkış yap";

    // Hatalar
    public const string NetworkError = "Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.";
    public const string UnknownError = "Beklenmeyen bir hata oluştu.";
    public const string MissingSettings = "Supabase ayarları bulunamadı. appsettings.json dosyasını ekleyin (bkz. appsettings.example.json).";
}
