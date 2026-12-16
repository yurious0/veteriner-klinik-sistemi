# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** B241210073
* **Adı Soyadı:** Poyraz Efe Özcan
* **Ders Grubu:** B
* **GitHub Bağlantısı:** https://github.com/yurious0/veteriner-klinik-sistemi

---

## Proje Hakkında ve Temel Özellikler

Bu proje, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10)** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemidir**.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ile mesai saatlerini, hayvan sahiplerinin evcil hayvanlarını, aşı takvimlerini ve randevu süreçlerini rol bazlı yetkilendirme ve sahiplik kontrolleriyle güvenli bir şekilde yönetmeyi sağlar.

### Rol Bazlı Kullanım Senaryoları

* **Ziyaretçi (Giriş Yapmamış Kullanıcı)**
  * Ana sayfa vitrini üzerinden aktif klinikleri, çalışma saatlerini, sunulan hizmetleri (süre ve ücret bilgileriyle) ve aktif veteriner hekim kadrosunu inceleyebilir.
  * Sisteme yeni müşteri olarak kayıt olabilir veya mevcut hesabıyla giriş yapabilir.

* **Müşteri (`Musteri`)**
  * Yalnızca kendisine ait evcil hayvanları ekleyebilir, güncelleyebilir, silebilir (randevu geçmişi yoksa) ve detay sayfasından aşı takvimi ile randevu geçmişini görüntüleyebilir.
  * Aktif veteriner hekimler ve hizmetler arasından seçim yaparak yeni randevu oluşturabilir. Randevu oluşturulurken geçmiş tarih/saat, veteriner mesai saati, klinik çalışma saati ve mevcut randevularla saat çakışması (overlapping) kontrolleri otomatik olarak uygulanır.
  * Kendi evcil hayvanlarına ait, henüz tamamlanmamış veya iptal edilmemiş randevuları iptal edebilir.

* **Veteriner Hekim (`Veteriner`)**
  * Veteriner paneli üzerinden yalnızca kendisine ait randevuları durum filtresiyle (`Tümü`, `Beklemede`, `Onaylandı`, `Tamamlandı`, `İptal Edildi`) listeleyebilir.
  * Randevuların durumunu güncelleyebilir (onaylama, tamamlama, iptal etme).
  * Muayene detay sayfasında hastanın bilgilerini ve geçmiş aşı kayıtlarını inceleyebilir, veteriner muayene notu kaydedebilir ve tek adımda randevuyu tamamlandı olarak işaretleyebilir.
  * Randevusu bulunan evcil hayvanlar için yeni aşı kaydı (aşı adı, uygulama tarihi, sonraki doz tarihi ve notlar) ekleyebilir.

* **Admin (`Admin`)**
  * Yönetim paneli ana sayfasında (Dashboard) sistemdeki toplam klinik, hizmet, veteriner, evcil hayvan, randevu ve onay bekleyen randevu sayılarını takip edebilir.
  * Klinik, Hizmet ve Veteriner hekim kayıtları üzerinde tam CRUD (listeleme, ekleme, güncelleme, silme) işlemlerini gerçekleştirebilir; veteriner eklerken mevcut kullanıcı bağlayabilir veya doğrudan yeni veteriner hesabı oluşturabilir.
  * Sistemdeki tüm randevuları durum ve tarih filtresiyle görüntüleyebilir, tamamlanmamış randevuları iptal edebilir.

---

## Kullanılan Teknolojiler

* **ASP.NET Core MVC (.NET 10)** & **C#**
* **Entity Framework Core 10** (Code First, Migrations & LINQ)
* **ASP.NET Core Identity** (Rol Bazlı Yetkilendirme ve Cookie Tabanlı Kimlik Doğrulama)
* **SQLite** (Gömülü İlişkisel Veritabanı)
* **Bootstrap 5**, HTML5, CSS3, JavaScript, jQuery

---

## Veritabanı Varlıkları ve İlişkiler

Uygulama veritabanı `ApplicationDbContext` (`IdentityDbContext<ApplicationUser>`) üzerinden aşağıdaki temel varlıklarla modellenmiştir:

* **`ApplicationUser`:** ASP.NET Core Identity `IdentityUser` sınıfını genişletir (`AdSoyad`, `Adres`). Müşterilerin evcil hayvanlarına ve veteriner kullanıcıların hekim profiline bağlanır.
* **`Klinik`:** Klinik adı, adresi, telefonu ile açılış ve kapanış saatlerini tutar.
* **`Hizmet`:** Kliniğin sunduğu hizmetlerin adını, açıklamasını, süresini (dakika) ve ücretini tutar.
* **`Veteriner`:** Veteriner hekimin ad-soyad, uzmanlık alanı, biyografi, mesai saatleri ve aktiflik durumunu tutar; bir kliniğe ve isteğe bağlı olarak bir `ApplicationUser` hesabına bağlıdır.
* **`EvcilHayvan`:** Hayvanın adı, türü, ırkı, doğum tarihi, cinsiyeti, kilosu ve sahip (`ApplicationUser`) bilgisini tutar.
* **`AsiKaydi`:** Evcil hayvana uygulanan aşının adını, uygulama tarihini, sonraki doz tarihini ve notlarını tutar.
* **`Randevu`:** Randevu tarihi, başlangıç/bitiş saatleri, durumu (`Beklemede`, `Onaylandi`, `Tamamlandi`, `IptalEdildi`), müşteri şikayet notu ve veteriner muayene notunu tutar.

### Temel İlişkiler

| İlişki | Tip | Silme Davranışı |
| :--- | :--- | :--- |
| `Klinik` → `Hizmet` | 1 - N | `Cascade` |
| `Klinik` → `Veteriner` | 1 - N | `Cascade` |
| `ApplicationUser` → `Veteriner` | 1 - 1 | `SetNull` |
| `ApplicationUser` → `EvcilHayvan` | 1 - N | `Cascade` |
| `EvcilHayvan` → `AsiKaydi` | 1 - N | `Cascade` |
| `EvcilHayvan` → `Randevu` | 1 - N | `Restrict` |
| `Veteriner` → `Randevu` | 1 - N | `Restrict` |
| `Hizmet` → `Randevu` | 1 - N | `Restrict` |

---

## Kurulum ve Çalıştırma Adımları

### Gereksinimler

* [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Adımlar

1. **Projeyi klonlayın:**
   ```bash
   git clone https://github.com/yurious0/veteriner-klinik-sistemi.git
   cd veteriner-klinik-sistemi
   ```

2. **Bağımlılıkları yükleyin:**
   ```bash
   dotnet restore
   ```

3. **Uygulamayı çalıştırın:**
   ```bash
   dotnet run
   ```

4. Terminalde belirtilen yerel adres (ör. `https://localhost:xxxx` veya `http://localhost:xxxx`) üzerinden uygulamayı tarayıcıda açın.

### Otomatik Veritabanı ve Başlangıç Verisi (Seed) Yapısı

Proje çalıştırıldığında `Program.cs` içerisinde `DbSeeder.SeedAsync` metodu otomatik olarak devreye girer:

* `context.Database.MigrateAsync()` çağrısı ile SQLite veritabanı (`veteriner_klinik.db`) yoksa oluşturulur ve bekleyen tüm EF Core migration'ları uygulanır.
* `Admin`, `Veteriner` ve `Musteri` rolleri ile varsayılan test hesapları otomatik olarak oluşturulur.
* Veritabanında henüz klinik kaydı yoksa örnek klinik (`Sakarya Pati Veteriner Kliniği`), 4 hizmet, 2 veteriner hekim, 2 evcil hayvan, 2 aşı kaydı ve 2 randevu (biri geçmiş/tamamlanmış, biri gelecek/beklemede) otomatik olarak eklenir.

---

## Test / Demo Hesapları

Uygulamayı tüm rollerle doğrudan test etmek için aşağıdaki hazır hesapları kullanabilirsiniz:

| Rol | E-posta | Şifre | Açıklama |
| :--- | :--- | :--- | :--- |
| **Admin** | `b241210073@sakarya.edu.tr` | `saü` | Sistem Yöneticisi (Yönetim Paneli, CRUD ve tüm randevular) |
| **Veteriner** | `vet@klinik.com` | `Vet123` | Dr. Ayse Yilmaz — Dahiliye (Veteriner Paneli, muayene notu ve aşı kaydı) |
| **Müşteri** | `musteri@klinik.com` | `Musteri123` | Mehmet Demir (Örnek evcil hayvanlar, aşı takvimi ve randevu alma) |
