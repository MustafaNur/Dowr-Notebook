# CLAUDE.md — Çeyiz Takip Uygulaması

Bu dosya, bu depoda çalışan Claude (ve geliştiriciler) için projenin amacını, kararlarını ve kurallarını anlatır.

## 1. Proje özeti

Evlenecek çiftlerin çeyizlerini birlikte takip edip bütçe oluşturabildiği bir **mobil uygulama**.

- İki eş **aynı listeyi kendi telefonlarından** görür; ikisi de ürün ekleyip çıkarabilir, değişiklik diğer telefonda anında görünür.
- Uygulama **düğün tarihine göre şekillenir**: geri sayım, kalan süreye göre aylık harcama hedefi, tarihi yaklaşan ürünlerin öne çıkması.
- Listeler (alınanlar / alınacaklar) her zaman tek dokunuşla görünür olmalıdır.

## 2. İlk sürüm (MVP) kapsamı

**Var:**
1. Kayıt / giriş (e-posta + şifre)
2. Eşleşme: bir eş "çeyiz" oluşturur, 6 haneli davet kodu paylaşır, diğeri kodla katılır
3. Düğün tarihi ve toplam bütçe girişi
4. Hazır çeyiz şablon listesi (kategorilere göre), kullanıcı istediğini ekler
5. Çeyiz listesi (alınanlar) ve alınacaklar listesi
6. Ürün ekle / düzenle / sil: ad, kategori, adet, tahmini fiyat, gerçek fiyat, durum, öncelik, not
7. Bütçe ekranı: toplam, harcanan, planlanan, kalan; kategori bazında dağılım
8. Ana sayfa: düğüne kalan gün, bütçe özeti, öne çıkan alınacaklar
9. Çevrimdışı görüntüleme (yerel kopya), bağlantı gelince eşitleme

**Yok (sonraki sürümler):** fotoğraf, mağaza/link takibi, bildirimler, ikiden fazla üye, aile üyeleri, Google/Apple ile giriş, dışa aktarma (PDF/Excel), çoklu dil.

## 3. Teknoloji

| Katman | Seçim | Not |
|---|---|---|
| Uygulama | **.NET MAUI**, .NET 10 (LTS) | Android öncelikli, iOS da derlenebilir olsun |
| Mimari | MVVM, `CommunityToolkit.Mvvm` | `[ObservableProperty]`, `[RelayCommand]` |
| UI yardımcıları | `CommunityToolkit.Maui` | |
| Sunucu | **Supabase** (Postgres + Auth + Realtime) | NuGet: `Supabase` (eski `supabase-csharp` değil) |
| Yerel depolama | `sqlite-net-pcl` | Çevrimdışı önbellek |
| Gizli bilgiler | `SecureStorage` | Oturum token'ı |
| Test | xUnit | İş mantığı (bütçe, tarih hesapları) |

Sürüm yükseltmeleri (ör. .NET 11) yalnızca kullanıcı isterse yapılır.

## 4. Klasör yapısı

```
CeyizTakip/
├── CeyizTakip.slnx               # .NET 10'un yeni çözüm dosyası biçimi
├── src/
│   ├── CeyizTakip.App/            # MAUI projesi
│   │   ├── Views/                 # XAML sayfaları
│   │   ├── ViewModels/
│   │   ├── Services/              # AuthService, SyncService, ItemService...
│   │   ├── Data/                  # Yerel SQLite
│   │   ├── Resources/
│   │   └── MauiProgram.cs         # DI kayıtları
│   └── CeyizTakip.Core/           # Saf C#: modeller, hesaplamalar, şablon liste
│       ├── Models/
│       ├── Budget/                # BudgetCalculator
│       └── Templates/             # Hazır çeyiz listesi (JSON)
├── tests/
│   └── CeyizTakip.Core.Tests/
└── supabase/
    └── migrations/                # SQL şema, RLS, fonksiyonlar
```

İş mantığı `Core` projesinde kalır, MAUI'ye bağımlı olmaz; böylece test edilebilir.

## 5. Veri modeli

```
profiles      id (auth.users.id), display_name, created_at
couples       id, name, wedding_date, total_budget, invite_code (unique), created_by, created_at
couple_members couple_id, user_id, role ('owner' | 'partner'), joined_at   -- PK (couple_id, user_id)
categories    id, couple_id, name, icon, sort_order, updated_at, deleted_at
items         id, couple_id, category_id, name, quantity,
              estimated_price, actual_price,
              status ('to_buy' | 'bought'),
              priority ('high' | 'normal' | 'low'),
              needed_by (date, boş olabilir), note,
              created_by, updated_by, created_at, updated_at, deleted_at
```

Kurallar:
- Para birimi **TL**, `numeric(12,2)` / C# `decimal`. Asla `double` kullanma.
- Silme **yumuşak silme**dir (`deleted_at`); eşitleme için gerekli.
- `updated_at` her güncellemede trigger ile yenilenir; çakışmada **son yazan kazanır**.
- Bir çiftin en fazla 2 üyesi olur.

## 6. Güvenlik (Supabase)

- Tüm tablolarda **Row Level Security açık**.
- Kullanıcı yalnızca üyesi olduğu `couple_id` satırlarını okuyup yazabilir:
  `couple_id in (select couple_id from couple_members where user_id = auth.uid())`
- Çift oluşturma `create_couple(...)` fonksiyonuyla yapılır (kodu üretir, çağıranı `owner` yapar).
- Davet koduyla katılma doğrudan tablo yazımıyla değil, `join_couple(code text)` adlı `security definer` SQL fonksiyonu ile yapılır; fonksiyon üye sayısını (en fazla 2) kontrol eder.
- Uygulamada yalnızca **anon key** bulunur. `service_role` anahtarı asla koda, depoya veya uygulamaya girmez.
- Supabase URL ve anon key `appsettings` benzeri bir dosyadan okunur; gerçek değerler `.gitignore`'dadır, depoda `*.example` şablonu bulunur.

## 7. Eşitleme

- Açılışta: yerel SQLite'tan hemen göster, arka planda Supabase'den çek.
- Canlı: Supabase Realtime ile `items` ve `couples` tablosundaki `couple_id` filtreli değişiklikler dinlenir.
- Çevrimdışı yapılan değişiklikler yerel "bekleyen işlemler" kuyruğuna yazılır, bağlantı gelince sırayla gönderilir.
- Ekranlar veriyi her zaman yerel depodan okur; servisler yerel depoyu günceller.

## 8. Düğün tarihine göre hesaplamalar (`CeyizTakip.Core/Budget`)

- `KalanGun = wedding_date - bugün`
- `Harcanan = Σ actual_price × quantity` (status = bought; actual_price boşsa estimated_price)
- `Planlanan = Σ estimated_price × quantity` (status = to_buy)
- `Kalan = total_budget - Harcanan`
- `AylıkHedef = Kalan / max(1, kalan ay sayısı)`
- `Planlanan > Kalan` ise bütçe aşımı uyarısı gösterilir.
- Öne çıkan alınacaklar: önce `needed_by` yaklaşanlar, sonra `priority = high`. Düğüne 30 günden az kaldıysa yüksek öncelikli alınmamış ürünler ana sayfada vurgulanır.

Bu fonksiyonların hepsinin birim testi olmalıdır.

## 9. Ekranlar

1. **Giriş / Kayıt**
2. **Eşleşme**: "Yeni çeyiz oluştur" veya "Davet koduyla katıl"
3. **Kurulum**: düğün tarihi, bütçe, şablondan kategori/ürün seçimi
4. **Ana sayfa**: geri sayım, bütçe kartı, öne çıkan alınacaklar
5. **Listeler**: üstte "Alınacaklar / Alınanlar" sekmeleri, kategoriye göre gruplu; tek dokunuşla durum değiştirme
6. **Ürün detayı**: ekle / düzenle / sil
7. **Bütçe**: özet + kategori dağılımı
8. **Ayarlar**: düğün tarihi, bütçe, davet kodunu gösterme, çıkış

Alt menü (TabBar): Ana sayfa · Listeler · Bütçe · Ayarlar.

## 10. Kod kuralları

- Arayüz metinleri **Türkçe**; kod, sınıf ve değişken adları **İngilizce**.
- Türkçe metinler tek bir kaynak dosyada (`Resources/Strings`) tutulur.
- `async/await` kullan, `.Result` / `.Wait()` kullanma.
- Servisler arayüz üzerinden (`IItemService`) DI ile verilir.
- Para gösterimi `tr-TR` kültürüyle (`₺1.250,00`).
- Tarihler veritabanında UTC, ekranda yerel saat.

## 11. Komutlar

```bash
dotnet workload install maui
dotnet build
dotnet build -t:Run -f net10.0-android     # Android emülatör/cihazda çalıştır
dotnet test tests/CeyizTakip.Core.Tests
```

İlk kurulum (bir kez):
1. Supabase'de proje aç, `supabase/migrations/` içindeki SQL'i SQL Editor'de çalıştır.
2. `src/CeyizTakip.App/appsettings.example.json` dosyasını aynı klasöre `appsettings.json` adıyla kopyala.
3. Supabase panelindeki **Project URL** ve **Publishable key** değerlerini yaz. (`secret` / `service_role` anahtarını asla yazma.)

## 11.0 MAUI skill'leri

- MAUI işlerinde `.claude/skills/` altındaki resmî `dotnet/skills` skill'leri uygulanır: `maui-theming` (açık/koyu tema), `maui-data-binding`, `maui-collectionview`, `maui-shell-navigation`, `maui-dependency-injection`, `maui-app-lifecycle`, `maui-safe-area`, `dotnet-maui-doctor` (ortam sorunları; kurulum komutlarını kullanıcıya sormadan çalıştırma).
- Kaynak ve lisans: `.claude/skills/KAYNAK.md`.

## 11.1 Supabase kuralları

- Supabase işlerinde `supabase` ve `supabase-postgres-best-practices` skill'leri uygulanır.
- Yardımcı / `security definer` fonksiyonlar API'ye kapalı `private` şemasında durur. Uygulamanın çağırdığı RPC'ler (`create_couple`, `join_couple`) `public`'tedir ve içinde `auth.uid()` kontrolü vardır.
- RLS'de `auth.uid()` ve yardımcı fonksiyonlar `(select ...)` içinde çağrılır: `couple_id in (select private.user_couple_ids())`.
- Tablo yetkileri açıkça `grant` ile verilir; `anon` hiçbir tabloya erişemez, `DELETE` yetkisi yoktur.
- Her yabancı anahtar sütununun indeksi olur.
- Supabase C# kütüphanesi (v8.17+) `System.Text.Json` kullanır; Newtonsoft eklenmez.

## 12. Yol haritası

1. **Veri modeli ve hazır liste**: `Core` modelleri, şablon JSON, Supabase şeması + RLS + `join_couple`
2. **İskelet**: MAUI projesi, DI, Supabase bağlantısı, giriş ve eşleşme
3. **Ekranlar**: listeler, ürün detayı, bütçe, ana sayfa, canlı eşitleme, çevrimdışı önbellek
4. **Test ve yayın**: iki telefonla ortak test, Google Play iç test kanalı, ardından yayın

## 13. Claude için çalışma notları

- Kullanıcı C# biliyor ama MAUI ve Supabase'de yeni. Açıklamaları **kısa, net ve Türkçe** yap.
- Her adımda çalışan, derlenebilir küçük parçalar üret; büyük değişiklikleri bölerek yap.
- Yeni NuGet paketi eklemeden önce nedenini bir cümleyle söyle.
- MVP kapsamı dışındaki özellikleri kullanıcı istemeden ekleme.
- Gizli anahtarları asla commit etme.
