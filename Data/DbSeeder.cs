using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data
{
    // Uygulama ilk calistiginda veritabanina ornek verileri ekleyen sinif
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            // Servisleri kullanabilmek icin yeni bir scope olusturuyoruz
            using var scope = serviceProvider.CreateScope();

            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Bekleyen migration'lari uygula (veritabani yoksa olusturur)
            await context.Database.MigrateAsync();

            // ---------- 1) Roller ----------
            string[] roller = { "Admin", "Veteriner", "Musteri" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // ---------- 2) Kullanicilar ----------
            // Eski varsayilan admin hesabi (admin@klinik.com) varsa kaldirilir
            var eskiAdmin = await userManager.FindByEmailAsync("admin@klinik.com");
            if (eskiAdmin != null)
            {
                await userManager.DeleteAsync(eskiAdmin);
            }

            var admin = await KullaniciOlustur(userManager, "b241210073@sakarya.edu.tr", "sau", "Sistem Yoneticisi", "Admin");
            // Mevcut veritabaninda eski "saü" sifresi kaldiysa yeni "sau" sifresine guncelle
            if (await userManager.CheckPasswordAsync(admin, "saü"))
            {
                await userManager.ChangePasswordAsync(admin, "saü", "sau");
            }
            var vetKullanici = await KullaniciOlustur(userManager, "vet@klinik.com", "Vet123", "Dr. Ayse Yilmaz", "Veteriner");
            var musteri = await KullaniciOlustur(userManager, "musteri@klinik.com", "Musteri123", "Mehmet Demir", "Musteri");

            // Klinik verisi daha once eklendiyse tekrar ekleme
            if (await context.Klinikler.AnyAsync())
            {
                return;
            }

            // ---------- 3) Klinik ----------
            var klinik = new Klinik
            {
                Ad = "Sakarya Pati Veteriner Kliniği",
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 123 45 67",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };
            context.Klinikler.Add(klinik);

            // ---------- 4) Hizmetler ----------
            var muayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel saglik kontrolu", SureDakika = 30, Ucret = 500, Klinik = klinik };
            var karmaAsi = new Hizmet { Ad = "Karma Aşı", Aciklama = "Yillik karma asi uygulamasi", SureDakika = 20, Ucret = 750, Klinik = klinik };
            var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Kisirlastirma operasyonu", SureDakika = 120, Ucret = 4000, Klinik = klinik };
            var disBakimi = new Hizmet { Ad = "Diş Bakımı", Aciklama = "Dis tasi temizligi ve agiz bakimi", SureDakika = 45, Ucret = 1200, Klinik = klinik };
            context.Hizmetler.AddRange(muayene, karmaAsi, kisirlastirma, disBakimi);

            // ---------- 5) Veterinerler ----------
            // Bu veteriner vet@klinik.com hesabina baglidir
            var vet1 = new Veteriner
            {
                AdSoyad = "Dr. Ayse Yilmaz",
                UzmanlikAlani = "Dahiliye",
                Biyografi = "Kedi ve kopek ic hastaliklari uzmani.",
                MesaiBaslangic = new TimeSpan(9, 0, 0),
                MesaiBitis = new TimeSpan(17, 0, 0),
                Klinik = klinik,
                ApplicationUserId = vetKullanici.Id
            };
            var vet2 = new Veteriner
            {
                AdSoyad = "Dr. Can Kaya",
                UzmanlikAlani = "Cerrahi",
                Biyografi = "Kisirlastirma ve yumusak doku cerrahisi.",
                MesaiBaslangic = new TimeSpan(11, 0, 0),
                MesaiBitis = new TimeSpan(19, 0, 0),
                Klinik = klinik
            };
            context.Veterinerler.AddRange(vet1, vet2);

            // ---------- 6) Evcil Hayvanlar (musteriye ait) ----------
            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Van Kedisi",
                Cinsiyet = "Dişi",
                DogumTarihi = new DateTime(2022, 5, 10),
                Kilo = 4.2,
                SahipId = musteri.Id
            };
            var karabas = new EvcilHayvan
            {
                Ad = "Karabaş",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                Cinsiyet = "Erkek",
                DogumTarihi = new DateTime(2020, 3, 15),
                Kilo = 28.5,
                SahipId = musteri.Id
            };
            context.EvcilHayvanlar.AddRange(pamuk, karabas);

            // ---------- 7) Asi Kayitlari ----------
            var bugun = DateTime.Today;
            context.AsiKayitlari.AddRange(
                new AsiKaydi { AsiAdi = "Karma Aşı", UygulamaTarihi = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6), EvcilHayvan = pamuk },
                new AsiKaydi { AsiAdi = "Kuduz Aşısı", UygulamaTarihi = bugun.AddMonths(-3), SonrakiDozTarihi = bugun.AddMonths(9), EvcilHayvan = karabas }
            );

            // ---------- 8) Randevular ----------
            context.Randevular.AddRange(
                // Gecmiste tamamlanmis bir randevu
                new Randevu
                {
                    RandevuTarihi = bugun.AddDays(-10),
                    BaslangicSaati = new TimeSpan(10, 0, 0),
                    BitisSaati = new TimeSpan(10, 30, 0),
                    Durum = RandevuDurumu.Tamamlandi,
                    SikayetNotu = "Istahsizlik",
                    VeterinerNotu = "Genel durumu iyi, vitamin onerildi.",
                    EvcilHayvan = pamuk,
                    Veteriner = vet1,
                    Hizmet = muayene
                },
                // Gelecekte onay bekleyen bir randevu
                new Randevu
                {
                    RandevuTarihi = bugun.AddDays(3),
                    BaslangicSaati = new TimeSpan(14, 0, 0),
                    BitisSaati = new TimeSpan(14, 45, 0),
                    Durum = RandevuDurumu.Beklemede,
                    SikayetNotu = "Agiz kokusu",
                    EvcilHayvan = karabas,
                    Veteriner = vet2,
                    Hizmet = disBakimi
                }
            );

            // Tum degisiklikleri tek seferde veritabanina kaydet
            await context.SaveChangesAsync();
        }

        // Kullanici yoksa olusturur ve rolunu atar; varsa mevcut kullaniciyi dondurur
        private static async Task<ApplicationUser> KullaniciOlustur(
            UserManager<ApplicationUser> userManager,
            string email, string sifre, string adSoyad, string rol)
        {
            var kullanici = await userManager.FindByEmailAsync(email);
            if (kullanici != null)
            {
                return kullanici;
            }

            kullanici = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                AdSoyad = adSoyad
            };

            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new Exception($"{email} kullanicisi olusturulamadi: {hatalar}");
            }

            await userManager.AddToRoleAsync(kullanici, rol);
            return kullanici;
        }
    }
}
