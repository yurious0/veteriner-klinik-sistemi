using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Dtos;

namespace VeterinerKlinikSistemi.Services
{
    public class VeterinerKlinikService : IVeterinerKlinikService
    {
        private readonly ApplicationDbContext _context;

        public VeterinerKlinikService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<VeterinerDto>> GetVeterinerlerAsync(int? klinikId = null, bool sadeceAktif = true)
        {
            var sorgu = _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .AsQueryable();

            if (sadeceAktif)
            {
                sorgu = sorgu.Where(v => v.AktifMi);
            }

            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
            }

            var veterinerler = await sorgu
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            return veterinerler.Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                Biyografi = v.Biyografi,
                MesaiBaslangic = SaatFormatla(v.MesaiBaslangic),
                MesaiBitis = SaatFormatla(v.MesaiBitis),
                AktifMi = v.AktifMi,
                KlinikId = v.KlinikId,
                KlinikAdi = v.Klinik?.Ad ?? string.Empty
            }).ToList();
        }

        public async Task<ServiceSonuc<List<UygunSaatDto>>> GetUygunSaatlerAsync(int hizmetId, DateTime tarih, int? veterinerId = null)
        {
            if (tarih.Date < DateTime.Today)
            {
                return ServiceSonuc<List<UygunSaatDto>>.Hata("tarih", "Geçmiş bir tarih için uygun saat sorgulanamaz.");
            }

            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet == null)
            {
                return ServiceSonuc<List<UygunSaatDto>>.Hata("hizmetId", "Seçilen hizmet bulunamadı.");
            }

            var vetSorgu = _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .Where(v => v.AktifMi && v.KlinikId == hizmet.KlinikId);

            if (veterinerId.HasValue)
            {
                vetSorgu = vetSorgu.Where(v => v.Id == veterinerId.Value);
            }

            var veterinerler = await vetSorgu
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            if (veterinerId.HasValue && veterinerler.Count == 0)
            {
                return ServiceSonuc<List<UygunSaatDto>>.Hata("veterinerId", "Seçilen veteriner hekim bulunamadı, aktif değil veya bu hizmetin kliniğinde görev yapmıyor.");
            }

            var gunBaslangic = tarih.Date;
            var gunBitis = gunBaslangic.AddDays(1);
            var vetIdList = veterinerler.Select(v => v.Id).ToList();

            var ayniGunRandevulari = await _context.Randevular
                .AsNoTracking()
                .Where(r => vetIdList.Contains(r.VeterinerId)
                         && r.RandevuTarihi >= gunBaslangic
                         && r.RandevuTarihi < gunBitis
                         && r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            var uygunSaatler = new List<UygunSaatDto>();
            var hizmetSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);
            var aralikAdimi = TimeSpan.FromMinutes(30);
            var simdi = DateTime.Now;

            foreach (var vet in veterinerler)
            {
                var klinikAcilis = vet.Klinik?.AcilisSaati ?? vet.MesaiBaslangic;
                var klinikKapanis = vet.Klinik?.KapanisSaati ?? vet.MesaiBitis;

                var efektifBaslangic = vet.MesaiBaslangic > klinikAcilis ? vet.MesaiBaslangic : klinikAcilis;
                var efektifBitis = vet.MesaiBitis < klinikKapanis ? vet.MesaiBitis : klinikKapanis;

                var vetRandevulari = ayniGunRandevulari
                    .Where(r => r.VeterinerId == vet.Id)
                    .ToList();

                for (var baslangic = efektifBaslangic; baslangic.Add(hizmetSuresi) <= efektifBitis; baslangic = baslangic.Add(aralikAdimi))
                {
                    var bitis = baslangic.Add(hizmetSuresi);

                    // Bugun icin gecmis saatleri atla
                    if (gunBaslangic.Add(baslangic) <= simdi)
                    {
                        continue;
                    }

                    var cakisiyorMu = vetRandevulari.Any(mevcut =>
                        baslangic < mevcut.BitisSaati && bitis > mevcut.BaslangicSaati);

                    if (!cakisiyorMu)
                    {
                        uygunSaatler.Add(new UygunSaatDto
                        {
                            VeterinerId = vet.Id,
                            VeterinerAdSoyad = vet.AdSoyad,
                            UzmanlikAlani = vet.UzmanlikAlani,
                            KlinikId = vet.KlinikId,
                            KlinikAdi = vet.Klinik?.Ad ?? string.Empty,
                            HizmetId = hizmet.Id,
                            HizmetAdi = hizmet.Ad,
                            SureDakika = hizmet.SureDakika,
                            Ucret = hizmet.Ucret,
                            Tarih = gunBaslangic.ToString("yyyy-MM-dd"),
                            BaslangicSaati = SaatFormatla(baslangic),
                            BitisSaati = SaatFormatla(bitis)
                        });
                    }
                }
            }

            return ServiceSonuc<List<UygunSaatDto>>.Basari(uygunSaatler);
        }

        public async Task<bool> EvcilHayvanKullaniciyaAitMiAsync(string userId, int evcilHayvanId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            return await _context.EvcilHayvanlar
                .AsNoTracking()
                .AnyAsync(e => e.Id == evcilHayvanId && e.SahipId == userId);
        }

        public async Task<List<AsiKaydiDto>> GetAsiTakvimiAsync(string userId, string? hayvanAdi = null, int? evcilHayvanId = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new List<AsiKaydiDto>();
            }

            var sorgu = _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);

            if (evcilHayvanId.HasValue)
            {
                sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
            }

            var kayitlar = await sorgu
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();

            // Turkce karakter duyarli / buyuk-kucuk harf bagimsiz hayvan adi filtresi
            if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                var aranan = hayvanAdi.Trim();
                kayitlar = kayitlar
                    .Where(a => a.EvcilHayvan != null &&
                                a.EvcilHayvan.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
                    .ToList();
            }

            var bugun = DateTime.Today;

            return kayitlar.Select(a =>
            {
                string durum;
                if (!a.SonrakiDozTarihi.HasValue)
                {
                    durum = "Tamamlandı";
                }
                else if (a.SonrakiDozTarihi.Value.Date < bugun)
                {
                    durum = "Gecikmiş";
                }
                else
                {
                    durum = "Yaklaşan";
                }

                return new AsiKaydiDto
                {
                    Id = a.Id,
                    EvcilHayvanId = a.EvcilHayvanId,
                    EvcilHayvanAdi = a.EvcilHayvan?.Ad ?? string.Empty,
                    EvcilHayvanTuru = a.EvcilHayvan?.Tur ?? string.Empty,
                    AsiAdi = a.AsiAdi,
                    UygulamaTarihi = a.UygulamaTarihi,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Durum = durum,
                    Notlar = a.Notlar
                };
            }).ToList();
        }

        public async Task<ServiceSonuc<RandevuDto>> RandevuOlusturAsync(
            string userId,
            int evcilHayvanId,
            int veterinerId,
            int hizmetId,
            DateTime tarih,
            TimeSpan baslangicSaati,
            string? sikayetNotu = null)
        {
            var hatalar = new List<IsKuraliHatasi>();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceSonuc<RandevuDto>.Hata("User", "Kullanıcı kimliği doğrulanamadı.");
            }

            // 1) Sahiplik Kontrolu: Secilen evcil hayvan giris yapan musteriye ait mi?
            var evcilHayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == userId);

            if (evcilHayvan == null)
            {
                hatalar.Add(new IsKuraliHatasi("EvcilHayvanId",
                    "Seçilen evcil hayvan size ait değil veya bulunamadı."));
            }

            // Aktif veteriner ve klinik bilgisi
            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == veterinerId && v.AktifMi);

            if (veteriner == null)
            {
                hatalar.Add(new IsKuraliHatasi("VeterinerId",
                    "Seçilen veteriner hekim bulunamadı veya şu anda aktif değil."));
            }

            // Hizmet bilgisi
            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet == null)
            {
                hatalar.Add(new IsKuraliHatasi("HizmetId",
                    "Seçilen hizmet bulunamadı."));
            }

            // 2) Gecmis Tarih/Saat Kontrolu
            var randevuTarihSaat = tarih.Date.Add(baslangicSaati);
            if (randevuTarihSaat <= DateTime.Now)
            {
                hatalar.Add(new IsKuraliHatasi("BaslangicSaati",
                    "Geçmiş bir tarih veya saat için randevu oluşturulamaz."));
            }

            TimeSpan bitisSaati = TimeSpan.Zero;
            if (veteriner != null && hizmet != null)
            {
                // Klinik uyumu kontrolu
                if (veteriner.KlinikId != hizmet.KlinikId)
                {
                    hatalar.Add(new IsKuraliHatasi("HizmetId",
                        "Seçilen hizmet, seçilen veteriner hekimin çalıştığı kliniğe ait değil."));
                }

                // Bitis saati = BaslangicSaati + Hizmet suresi (dakika)
                bitisSaati = baslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

                // 3) Veteriner Mesai Saatleri Kontrolu
                if (baslangicSaati < veteriner.MesaiBaslangic || bitisSaati > veteriner.MesaiBitis)
                {
                    hatalar.Add(new IsKuraliHatasi("BaslangicSaati",
                        $"Seçilen saat aralığı ({SaatFormatla(baslangicSaati)} - {SaatFormatla(bitisSaati)}), " +
                        $"{veteriner.AdSoyad} mesai saatleri ({SaatFormatla(veteriner.MesaiBaslangic)} - {SaatFormatla(veteriner.MesaiBitis)}) dışındadır."));
                }

                // 4) Klinik Calisma Saatleri Kontrolu
                if (veteriner.Klinik != null &&
                    (baslangicSaati < veteriner.Klinik.AcilisSaati || bitisSaati > veteriner.Klinik.KapanisSaati))
                {
                    hatalar.Add(new IsKuraliHatasi("BaslangicSaati",
                        $"Seçilen saat aralığı ({SaatFormatla(baslangicSaati)} - {SaatFormatla(bitisSaati)}), " +
                        $"{veteriner.Klinik.Ad} çalışma saatleri ({SaatFormatla(veteriner.Klinik.AcilisSaati)} - {SaatFormatla(veteriner.Klinik.KapanisSaati)}) dışındadır."));
                }

                // 5) Randevu Cakisma Kontrolu (Overlapping Check)
                var gunBaslangic = tarih.Date;
                var gunBitis = gunBaslangic.AddDays(1);

                var ayniGunRandevulari = await _context.Randevular
                    .Where(r => r.VeterinerId == veteriner.Id
                             && r.RandevuTarihi >= gunBaslangic
                             && r.RandevuTarihi < gunBitis
                             && r.Durum != RandevuDurumu.IptalEdildi)
                    .ToListAsync();

                var cakisanRandevu = ayniGunRandevulari.FirstOrDefault(mevcut =>
                    baslangicSaati < mevcut.BitisSaati && bitisSaati > mevcut.BaslangicSaati);

                if (cakisanRandevu != null)
                {
                    hatalar.Add(new IsKuraliHatasi("BaslangicSaati",
                        $"{veteriner.AdSoyad} seçilen tarihte {SaatFormatla(cakisanRandevu.BaslangicSaati)} - {SaatFormatla(cakisanRandevu.BitisSaati)} " +
                        $"saatleri arasında doludur. Lütfen farklı bir saat seçiniz."));
                }
            }

            if (hatalar.Count > 0)
            {
                return ServiceSonuc<RandevuDto>.Hatalarla(hatalar);
            }

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvan!.Id,
                VeterinerId = veteriner!.Id,
                HizmetId = hizmet!.Id,
                RandevuTarihi = tarih.Date,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati,
                SikayetNotu = string.IsNullOrWhiteSpace(sikayetNotu) ? null : sikayetNotu.Trim(),
                Durum = RandevuDurumu.Beklemede
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            var dto = new RandevuDto
            {
                Id = yeniRandevu.Id,
                RandevuTarihi = yeniRandevu.RandevuTarihi.ToString("yyyy-MM-dd"),
                BaslangicSaati = SaatFormatla(yeniRandevu.BaslangicSaati),
                BitisSaati = SaatFormatla(yeniRandevu.BitisSaati),
                Durum = "Bekliyor",
                SikayetNotu = yeniRandevu.SikayetNotu,
                VeterinerNotu = yeniRandevu.VeterinerNotu,
                EvcilHayvanId = evcilHayvan.Id,
                EvcilHayvanAdi = evcilHayvan.Ad,
                VeterinerId = veteriner.Id,
                VeterinerAdSoyad = veteriner.AdSoyad,
                HizmetId = hizmet.Id,
                HizmetAdi = hizmet.Ad,
                Ucret = hizmet.Ucret,
                KlinikAdi = veteriner.Klinik?.Ad ?? string.Empty
            };

            return ServiceSonuc<RandevuDto>.Basari(dto);
        }

        public async Task<List<HizmetRaporDto>> GetHizmetRaporuAsync()
        {
            // SQLite decimal Sum kisitlamasi nedeniyle yalin veriyi cekip LINQ GroupBy ile topluyoruz
            var randevular = await _context.Randevular
                .AsNoTracking()
                .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Hizmet != null)
                .Select(r => new
                {
                    r.HizmetId,
                    HizmetAdi = r.Hizmet!.Ad,
                    KlinikAdi = r.Hizmet.Klinik != null ? r.Hizmet.Klinik.Ad : string.Empty,
                    r.Hizmet.Ucret
                })
                .ToListAsync();

            var rapor = randevular
                .GroupBy(r => new { r.HizmetId, r.HizmetAdi, r.KlinikAdi, r.Ucret })
                .Select(g => new HizmetRaporDto
                {
                    HizmetId = g.Key.HizmetId,
                    HizmetAdi = g.Key.HizmetAdi,
                    KlinikAdi = g.Key.KlinikAdi,
                    BirimUcret = g.Key.Ucret,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(x => x.Ucret)
                })
                .OrderByDescending(r => r.ToplamCiro)
                .ThenByDescending(r => r.RandevuSayisi)
                .ToList();

            return rapor;
        }

        private static string SaatFormatla(TimeSpan saat)
        {
            return $"{(int)saat.TotalHours:00}:{saat.Minutes:00}";
        }
    }
}
