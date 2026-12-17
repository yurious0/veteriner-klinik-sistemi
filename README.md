# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** B241210073
* **Adı Soyadı:** Poyraz Efe Özcan
* **Ders Grubu:** B
* **GitHub Bağlantısı:** https://github.com/yurious0/veteriner-klinik-sistemi

---

## Proje Hakkında ve Temel Özellikler

Bu proje, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemidir**.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ile mesai saatlerini, hayvan sahiplerinin evcil hayvanlarını, aşı takvimlerini ve randevu süreçlerini rol bazlı yetkilendirme ve sahiplik kontrolleriyle güvenli bir şekilde yönetmeyi sağlar. Tüm iş kuralları ortak bir **Service Layer** (`IVeterinerKlinikService` / `VeterinerKlinikService`) üzerinde toplanarak **MVC**, **REST API** ve **MCP Server** katmanları tarafından ortaklaşa kullanılır.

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
  * Sistemdeki tüm randevuları durum ve tarih filtresiyle görüntüleyebilir, tamamlanmamış randevuları iptal edebilir ve REST API üzerinden hizmet bazlı ciro/randevu raporlarını alabilir.

---

## Kullanılan Teknolojiler

* **ASP.NET Core MVC & Web API (.NET 10 LTS)** & **C#**
* **Ortak Service Layer** (`IVeterinerKlinikService` / `VeterinerKlinikService`) ve **DTO** (`Models/Dtos/`) mimarisi
* **Entity Framework Core 10** (Code First, Migrations & LINQ `GroupBy` raporlama)
* **ASP.NET Core Identity** (Rol Bazlı Yetkilendirme ve Cookie Tabanlı Kimlik Doğrulama)
* **Model Context Protocol (`ModelContextProtocol.AspNetCore`)** — Streamable HTTP tabanlı MCP Sunucusu
* **SQLite** (Gömülü İlişkisel Veritabanı)
* **Bootstrap 5**, HTML5, CSS3, JavaScript, jQuery

---

## Veritabanı Modeli (ER Diyagramı)

Uygulama veritabanı `ApplicationDbContext` (`IdentityDbContext<ApplicationUser>`) üzerinden aşağıdaki varlıklar ve ilişkilerle modellenmiştir:

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string UserName
        string Email
        string AdSoyad
        string Adres
        datetime KayitTarihi
    }

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        timespan AcilisSaati
        timespan KapanisSaati
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }

    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Biyografi
        timespan MesaiBaslangic
        timespan MesaiBitis
        bool AktifMi
        int KlinikId FK
        string ApplicationUserId FK
    }

    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        string Cinsiyet
        double Kilo
        string SahipId FK
    }

    AsiKaydi {
        int Id PK
        string AsiAdi
        datetime UygulamaTarihi
        datetime SonrakiDozTarihi
        string Notlar
        int EvcilHayvanId FK
    }

    Randevu {
        int Id PK
        datetime RandevuTarihi
        timespan BaslangicSaati
        timespan BitisSaati
        int Durum
        string SikayetNotu
        string VeterinerNotu
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }

    Klinik ||--o{ Hizmet : "sunar (Cascade)"
    Klinik ||--o{ Veteriner : "calistirir (Cascade)"
    ApplicationUser |o--o| Veteriner : "hekim profili (SetNull)"
    ApplicationUser ||--o{ EvcilHayvan : "sahiptir (Cascade)"
    EvcilHayvan ||--o{ AsiKaydi : "asilari (Cascade)"
    EvcilHayvan ||--o{ Randevu : "randevulari (Restrict)"
    Veteriner ||--o{ Randevu : "muayeneleri (Restrict)"
    Hizmet ||--o{ Randevu : "uygulanan hizmet (Restrict)"
```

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

## REST API Uçları

REST API uçları `Controllers/Api/KlinikApiController.cs` üzerinde `/api/v1` öneki ile sunulur. Doğrudan veritabanı entity'leri yerine `Models/Dtos/` altındaki DTO sınıfları (`VeterinerDto`, `UygunSaatDto`, `AsiKaydiDto`, `HizmetRaporDto`, `RandevuOlusturApiRequest`, `RandevuDto`) kullanılır ve tüm iş kuralları `IVeterinerKlinikService` üzerinden yürütülür.

| HTTP Metodu | Uç Nokta (Endpoint) | Yetki | Durum Kodları | Açıklama |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/veterinerler` | Herkese Açık | `200 OK` | Aktif veteriner hekimleri listeler (`?klinikId=&sadeceAktif=true`). |
| `GET` | `/api/v1/uygun-saatler?hizmetId=...&tarih=YYYY-MM-DD` | Herkese Açık | `200 OK`, `400 BadRequest` | Seçilen hizmet ve tarih için boş hekim ve saat aralıklarını hesaplar. |
| `GET` | `/api/v1/raporlar/hizmetler` | `Admin` | `200 OK`, `401`, `403` | LINQ `GroupBy` ile hizmet türüne göre randevu sayısı ve toplam ciroyu döner. |
| `GET` | `/api/v1/evcil-hayvanlar/{id}/asilar` | Oturum Açmış Kullanıcı | `200 OK`, `401`, `404 NotFound` | Sahiplik kontrolüyle ilgili evcil hayvanın geçmiş ve yaklaşan aşılarını döner. |
| `POST` | `/api/v1/randevular` | `Musteri` | `201 Created`, `400 BadRequest`, `401`, `403` | İş kurallarını (mesai, klinik saati, çakışma, sahiplik) doğrulayarak `Bekliyor` durumunda randevu oluşturur. |

### Örnek `curl` ve JSON İstek / Cevapları

**1. Uygun Saatleri Sorgulama (`GET /api/v1/uygun-saatler`):**
```bash
curl -k "https://localhost:5001/api/v1/uygun-saatler?hizmetId=1&tarih=2026-12-25"
```

```json
[
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ayse Yilmaz",
    "uzmanlikAlani": "Dahiliye",
    "klinikId": 1,
    "klinikAdi": "Sakarya Pati Veteriner Kliniği",
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "sureDakika": 30,
    "ucret": 500.00,
    "tarih": "2026-12-25",
    "baslangicSaati": "09:00",
    "bitisSaati": "09:30"
  }
]
```

**2. Yeni Randevu Oluşturma (`POST /api/v1/randevular` — Müşteri oturum çerezi ile):**
```bash
curl -k -X POST "https://localhost:5001/api/v1/randevular" \
  -H "Content-Type: application/json" \
  -b cookies.txt \
  -d '{
    "evcilHayvanId": 1,
    "veterinerId": 1,
    "hizmetId": 1,
    "randevuTarihi": "2026-12-25",
    "baslangicSaati": "10:00",
    "sikayetNotu": "Yıllık genel kontrol"
  }'
```

Başarılı yanıt (`201 Created`):
```json
{
  "id": 3,
  "randevuTarihi": "2026-12-25",
  "baslangicSaati": "10:00",
  "bitisSaati": "10:30",
  "durum": "Bekliyor",
  "sikayetNotu": "Yıllık genel kontrol",
  "veterinerNotu": null,
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "veterinerId": 1,
  "veterinerAdSoyad": "Dr. Ayse Yilmaz",
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "ucret": 500.00,
  "klinikAdi": "Sakarya Pati Veteriner Kliniği"
}
```

**3. Hizmet Bazlı Ciro Raporu (`GET /api/v1/raporlar/hizmetler` — Admin oturumu ile):**
```bash
curl -k "https://localhost:5001/api/v1/raporlar/hizmetler" -b admin_cookies.txt
```

```json
[
  {
    "hizmetId": 4,
    "hizmetAdi": "Diş Bakımı",
    "klinikAdi": "Sakarya Pati Veteriner Kliniği",
    "birimUcret": 1200.00,
    "randevuSayisi": 1,
    "toplamCiro": 1200.00
  },
  {
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "klinikAdi": "Sakarya Pati Veteriner Kliniği",
    "birimUcret": 500.00,
    "randevuSayisi": 1,
    "toplamCiro": 500.00
  }
]
```

---

## MCP Araçları (Model Context Protocol)

Uygulama, `ModelContextProtocol.AspNetCore` paketi aracılığıyla `/mcp` ucunda yetkilendirilmiş (`RequireAuthorization`) bir **Streamable HTTP MCP Server** sunar. Yapay zeka asistanları doğrudan veritabanına erişmeden, yalnızca yetkili MCP araçları ve ortak Service Layer üzerinden işlem yapar.

### Mimari Akış

```text
AI Assistant  ──►  MCP Server (/mcp)  ──►  Service Layer (IVeterinerKlinikService)  ──►  Database (SQLite / EF Core)
```

### Tanımlı MCP Araçları (`Mcp/VeterinerMcpTools.cs`)

| Araç Adı | Parametreler | Açıklama |
| :--- | :--- | :--- |
| `uygun_saatler` | `hizmetId: int`, `tarih: string (YYYY-MM-DD)` | Belirtilen hizmet ve tarih için boş olan aktif veteriner hekimleri ve uygun saat aralıklarını listeler. |
| `asi_takvimi` | `hayvanAdi: string` | Oturum açmış kullanıcının belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını (sahiplik filtresiyle) döndürür. |
| `randevu_olustur` | `evcilHayvanId: int`, `veterinerId: int`, `hizmetId: int`, `tarih: string`, `baslangicSaati: string`, `sikayetNotu?: string` | Oturum açmış müşteri adına `Bekliyor` durumunda yeni randevu oluşturur; saat çakışması veya mesai dışı durumlarda nedenini detaylı olarak açıklar. |

### MCP Inspector ile Test Adımları

1. Uygulamayı yerel ortamda başlatın:
   ```bash
   dotnet run
   ```
2. Tarayıcıdan veya `curl` ile test hesabına (`musteri@klinik.com` / `Musteri123`) giriş yaparak `.AspNetCore.Identity.Application` oturum çerezini (Cookie) alın.
3. **MCP Inspector** aracını başlatın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
4. Inspector arayüzünde:
   * **Transport Type:** `Streamable HTTP` seçin.
   * **URL:** `https://localhost:<port>/mcp` (veya `http://localhost:<port>/mcp`) adresini girin.
   * **Custom Headers:** `Cookie: .AspNetCore.Identity.Application=<oturum-cerezi>` başlığını ekleyin ve **Connect** butonuna tıklayın.
5. **Tools** sekmesinden `uygun_saatler`, `asi_takvimi` ve `randevu_olustur` araçlarını listeleyip örnek parametrelerle çalıştırarak JSON çıktılarını doğrulayın.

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
| **Admin** | `b241210073@sakarya.edu.tr` | `sau` | Sistem Yöneticisi (Yönetim Paneli, CRUD, tüm randevular ve REST API hizmet raporu) |
| **Veteriner** | `vet@klinik.com` | `Vet123` | Dr. Ayse Yilmaz — Dahiliye (Veteriner Paneli, muayene notu ve aşı kaydı) |
| **Müşteri** | `musteri@klinik.com` | `Musteri123` | Mehmet Demir (Örnek evcil hayvanlar, aşı takvimi, randevu alma, REST API & MCP araçları) |

---

## Ekran Görüntüleri

Uygulamanın temel ekranlarına ait görüntüler `docs/screenshots/` dizininde yer almaktadır:

* **Ana Sayfa Vitrini:**
  ![Ana Sayfa](docs/screenshots/anasayfa.png)

* **Müşteri Randevu Oluşturma Ekranı:**
  ![Randevu Oluştur](docs/screenshots/randevu-olustur.png)

* **Evcil Hayvan ve Aşı Takvimi:**
  ![Aşı Takvimi](docs/screenshots/asi-takvimi.png)

* **Veteriner Hekim Paneli:**
  ![Veteriner Paneli](docs/screenshots/veteriner-paneli.png)

* **Admin Yönetim Paneli (Dashboard):**
  ![Admin Paneli](docs/screenshots/admin-paneli.png)

* **MCP Inspector Test Ekranı:**
  ![MCP Inspector](docs/screenshots/mcp-inspector.png)
