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
    public const string EmailAddressInvalid = "Bu e-posta adresi kabul edilmedi. Gerçek, kullandığınız bir e-posta adresi yazın.";
    public const string EmailAlreadyRegistered = "Bu e-postayla zaten bir hesap var. Giriş yapmayı deneyin.";
    public const string TooManyRequests = "Çok fazla deneme yapıldı. Birkaç dakika bekleyip tekrar deneyin.";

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

    // Ana sayfa
    public const string Greeting = "Merhaba,";
    public const string DaysLeftPrefix = "Düğüne ";
    public const string DaysLeftFormat = "{0} gün";
    public const string DaysLeftSuffix = " kaldı";
    public const string WeddingIsToday = "Bugün düğün günü!";
    public const string WeddingPassed = "Mutluluklar! Düğün tarihi geçti.";
    public const string WeddingDateMissing = "Düğün tarihi girilmedi";
    public const string CompletionHeader = "Çeyiz tamamlanma durumu";
    public const string CompletionPercentFormat = "%{0}";
    public const string CompletionDone = "tamamlandı";
    public const string CompletionCountFormat = "{0} / {1} ürün alındı";
    public const string BudgetLabel = "Bütçe: ";
    public const string MonthlyTargetFormat = "Ayda {0}";
    public const string OverBudgetFormat = "Alınacakların tahmini tutarı kalan bütçeyi {0} aşıyor.";
    public const string CategoriesHeader = "Kategoriler";
    public const string SeeAll = "Tümü";
    public const string CategoryCountFormat = "{0}/{1}";
    public const string FeaturedHeader = "Öne çıkan alınacaklar";
    public const string FeaturedEmpty = "Alınacak ürün kalmadı. Tebrikler!";
    public const string ItemDaysLeftFormat = "{0} gün kaldı";
    public const string ItemDueToday = "Bugün";
    public const string ItemOverdue = "Gecikti";
    public const string UrgentBadge = "Acil";

    // Bütçe
    public const string BudgetTotalHeader = "Toplam bütçe";
    public const string BudgetSpent = "Harcanan";
    public const string BudgetPlanned = "Planlanan";
    public const string BudgetRemaining = "Kalan";
    public const string BudgetFree = "Boş";
    public const string BudgetMonthlyTarget = "Aylık hedef";
    public const string BudgetMonthsLeftFormat = " · {0} ay";
    public const string BudgetWithinNote = "Planlanan harcama kalan bütçenin içinde.";
    public const string BudgetByCategoryHeader = "Kategori dağılımı";
    public const string BudgetNotSet = "Toplam bütçe girilmedi. Ayarlar'dan ekleyebilirsiniz.";
    public const string BudgetCategoriesEmpty = "Fiyatı girilmiş ürün yok. Ürünlere tahmini fiyat ekledikçe dağılım burada görünür.";
    public const string PercentFormat = "%{0}";

    // Listeler
    public const string ToBuyTabFormat = "Alınacaklar ({0})";
    public const string BoughtTabFormat = "Alınanlar ({0})";
    public const string AddItem = "Ekle";
    public const string Uncategorized = "Diğer";
    public const string EmptyToBuy = "Alınacak ürün kalmadı. Yeni ürün eklemek için \"Ekle\"ye dokunun.";
    public const string EmptyBought = "Henüz alınan ürün yok. Bir ürünü aldığınızda yanındaki daireye dokunun.";
    public const string NeededByFormat = "Son tarih: {0}";
    public const string SyncFailed = "Eşitlenemedi. Değişiklikleriniz telefonda saklandı, bağlantı gelince gönderilecek.";

    // Ürün detayı
    public const string NewItemTitle = "Yeni ürün";
    public const string EditItemTitle = "Ürünü düzenle";
    public const string ItemName = "Ürün adı";
    public const string Category = "Kategori";
    public const string Quantity = "Adet";
    public const string EstimatedPrice = "Tahmini birim fiyat (₺)";
    public const string ActualPrice = "Ödenen birim fiyat (₺)";
    public const string PricePlaceholder = "ör. 1.250";
    public const string IsBought = "Alındı";
    public const string Priority = "Öncelik";
    public const string PriorityHigh = "Yüksek";
    public const string PriorityNormal = "Normal";
    public const string PriorityLow = "Düşük";
    public const string HasNeededBy = "Son tarih belirle";
    public const string NeededBy = "En geç ne zaman alınmalı";
    public const string Note = "Not";
    public const string Save = "Kaydet";
    public const string Delete = "Sil";
    public const string Cancel = "Vazgeç";
    public const string DeleteItemTitle = "Ürünü sil";
    public const string DeleteItemMessage = "\"{0}\" listeden silinsin mi?";
    public const string ItemNameRequired = "Ürün adını yazın.";
    public const string QuantityInvalid = "Adet en az 1 olmalı.";
    public const string PriceInvalid = "Fiyatı rakamla yazın (ör. 1.250 veya 1.250,50).";
    public const string ItemNotFound = "Ürün bulunamadı; silinmiş olabilir.";

    // Ayarlar
    public const string InviteCodeLabel = "Davet kodu";
    public const string InviteCodeHint = "Eşiniz bu kodla çeyize katılabilir.";
    public const string SignOut = "Çıkış yap";
    public const string Copy = "Kopyala";
    public const string Copied = "Kopyalandı";
    public const string SettingsCoupleSection = "Çeyiz";
    public const string SettingsName = "Çeyiz adı";
    public const string SettingsNamePlaceholder = "ör. Ayşe & Can";
    public const string SettingsSaved = "Kaydedildi. Eşinizin telefonunda da birkaç saniye içinde görünür.";
    public const string SettingsOffline = "İnternet bağlantısı yok. Düğün tarihi ve bütçe yalnızca çevrimiçiyken kaydedilebilir.";
    public const string CoupleNameRequired = "Çeyiz adını yazın.";
    public const string CoupleNameTooLong = "Çeyiz adı en fazla 60 karakter olabilir.";
    public const string BudgetTooLarge = "Bütçe çok büyük; en fazla ₺9.999.999.999,99 olabilir.";

    // Hatalar
    public const string NetworkError = "Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.";
    public const string UnknownError = "Beklenmeyen bir hata oluştu.";
    public const string MissingSettings = "Supabase ayarları bulunamadı. appsettings.json dosyasını ekleyin (bkz. appsettings.example.json).";
}
