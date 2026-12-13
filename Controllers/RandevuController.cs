using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    // Musteri rolundeki kullanicilarin randevu aldigi ve kendi randevularini yonettigi controller
    [Authorize(Roles = "Musteri")]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RandevuController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Randevu
        // Giris yapan musterinin kendi evcil hayvanlarina ait tum randevulari listeler
        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);

            var randevular = await _context.Randevular
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == currentUserId)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Include(r => r.Hizmet)
                .ToListAsync();

            // SQLite'da TimeSpan siralamasi desteklenmedigi icin tarih ve saat siralamasini bellekte yapiyoruz
            var siraliRandevular = randevular
                .OrderByDescending(r => r.RandevuTarihi)
                .ThenByDescending(r => r.BaslangicSaati)
                .ToList();

            return View(siraliRandevular);
        }

        // GET: /Randevu/Create
        public async Task<IActionResult> Create()
        {
            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Challenge();
            }

            var model = new RandevuOlusturViewModel
            {
                RandevuTarihi = DateTime.Today,
                BaslangicSaati = new TimeSpan(9, 0, 0)
            };

            await FormVerileriniHazirlaAsync(currentUserId, model);
            return View(model);
        }

        // POST: /Randevu/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RandevuOlusturViewModel model)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Challenge();
            }

            // Temel form dogrulamasi (DataAnnotations)
            if (!ModelState.IsValid)
            {
                await FormVerileriniHazirlaAsync(currentUserId, model);
                return View(model);
            }

            // 1) Sahiplik Kontrolu: Secilen evcil hayvan gercekten giris yapan musteriye ait mi?
            var evcilHayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == model.EvcilHayvanId && e.SahipId == currentUserId);

            if (evcilHayvan == null)
            {
                ModelState.AddModelError(nameof(model.EvcilHayvanId),
                    "Seçilen evcil hayvan size ait değil veya bulunamadı.");
            }

            // Secilen veteriner (aktif olmali) ve klinik bilgisi
            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == model.VeterinerId && v.AktifMi);

            if (veteriner == null)
            {
                ModelState.AddModelError(nameof(model.VeterinerId),
                    "Seçilen veteriner hekim bulunamadı veya şu anda aktif değil.");
            }

            // Secilen hizmet bilgisi (SureDakika degeri bitis saatini hesaplamak icin gerekli)
            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(h => h.Id == model.HizmetId);

            if (hizmet == null)
            {
                ModelState.AddModelError(nameof(model.HizmetId),
                    "Seçilen hizmet bulunamadı.");
            }

            // 2) Gecmis Tarih/Saat Kontrolu
            var randevuTarihSaat = model.RandevuTarihi.Date.Add(model.BaslangicSaati);
            if (randevuTarihSaat <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(model.BaslangicSaati),
                    "Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
            }

            // Veteriner ve hizmet bulunduysa saat bazli is kurallarini kontrol et
            TimeSpan bitisSaati = TimeSpan.Zero;
            if (veteriner != null && hizmet != null)
            {
                // Bitis saati = BaslangicSaati + Hizmet suresi (dakika)
                bitisSaati = model.BaslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

                // 3) Veteriner Mesai Saatleri Kontrolu
                if (model.BaslangicSaati < veteriner.MesaiBaslangic || bitisSaati > veteriner.MesaiBitis)
                {
                    ModelState.AddModelError(nameof(model.BaslangicSaati),
                        $"Seçilen saat aralığı ({SaatFormatla(model.BaslangicSaati)} - {SaatFormatla(bitisSaati)}), " +
                        $"{veteriner.AdSoyad} mesai saatleri ({SaatFormatla(veteriner.MesaiBaslangic)} - {SaatFormatla(veteriner.MesaiBitis)}) dışındadır.");
                }

                // 4) Klinik Calisma Saatleri Kontrolu
                if (veteriner.Klinik != null &&
                    (model.BaslangicSaati < veteriner.Klinik.AcilisSaati || bitisSaati > veteriner.Klinik.KapanisSaati))
                {
                    ModelState.AddModelError(nameof(model.BaslangicSaati),
                        $"Seçilen saat aralığı ({SaatFormatla(model.BaslangicSaati)} - {SaatFormatla(bitisSaati)}), " +
                        $"{veteriner.Klinik.Ad} çalışma saatleri ({SaatFormatla(veteriner.Klinik.AcilisSaati)} - {SaatFormatla(veteriner.Klinik.KapanisSaati)}) dışındadır.");
                }

                // 5) Randevu Cakisma Kontrolu (Overlapping Check)
                // Ayni veterinerin ayni gundeki iptal edilmemis randevularini getir
                var gunBaslangic = model.RandevuTarihi.Date;
                var gunBitis = gunBaslangic.AddDays(1);

                var ayniGunRandevulari = await _context.Randevular
                    .Where(r => r.VeterinerId == veteriner.Id
                             && r.RandevuTarihi >= gunBaslangic
                             && r.RandevuTarihi < gunBitis
                             && r.Durum != RandevuDurumu.IptalEdildi)
                    .ToListAsync();

                // Zaman araligi kesisim kurali: yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic
                var cakisanRandevu = ayniGunRandevulari.FirstOrDefault(mevcut =>
                    model.BaslangicSaati < mevcut.BitisSaati && bitisSaati > mevcut.BaslangicSaati);

                if (cakisanRandevu != null)
                {
                    ModelState.AddModelError(nameof(model.BaslangicSaati),
                        $"{veteriner.AdSoyad} seçilen tarihte {SaatFormatla(cakisanRandevu.BaslangicSaati)} - {SaatFormatla(cakisanRandevu.BitisSaati)} " +
                        $"saatleri arasında doludur. Lütfen farklı bir saat seçiniz.");
                }
            }

            // Herhangi bir is kurali ihlali varsa formu hata mesajlariyla tekrar goster
            if (!ModelState.IsValid)
            {
                await FormVerileriniHazirlaAsync(currentUserId, model);
                return View(model);
            }

            // Tum kontroller gecti -> Randevuyu Beklemede durumuyla kaydet
            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvan!.Id,
                VeterinerId = veteriner!.Id,
                HizmetId = hizmet!.Id,
                RandevuTarihi = model.RandevuTarihi.Date,
                BaslangicSaati = model.BaslangicSaati,
                BitisSaati = bitisSaati,
                SikayetNotu = string.IsNullOrWhiteSpace(model.SikayetNotu) ? null : model.SikayetNotu.Trim(),
                Durum = RandevuDurumu.Beklemede
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"{evcilHayvan.Ad} için {yeniRandevu.RandevuTarihi:dd.MM.yyyy} " +
                                   $"{SaatFormatla(yeniRandevu.BaslangicSaati)} - {SaatFormatla(yeniRandevu.BitisSaati)} " +
                                   $"saatleri arasında randevunuz oluşturuldu.";

            return RedirectToAction(nameof(Index));
        }

        // POST: /Randevu/IptalEt/5
        // Musterinin yalnizca kendi hayvanina ait, henuz tamamlanmamis veya iptal edilmemis randevusunu iptal eder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan != null && r.EvcilHayvan.SahipId == currentUserId);

            if (randevu == null)
            {
                return NotFound();
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Tamamlanmış veya zaten iptal edilmiş bir randevu iptal edilemez.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"{randevu.EvcilHayvan!.Ad} için {randevu.RandevuTarihi:dd.MM.yyyy} " +
                                   $"({SaatFormatla(randevu.BaslangicSaati)} - {SaatFormatla(randevu.BitisSaati)}) tarihli randevunuz iptal edildi.";

            return RedirectToAction(nameof(Index));
        }

        // ---------- Yardimci Metotlar ----------

        // Dropdown seceneklerini ve yardimci bilgi listelerini ViewBag'e yukler
        private async Task FormVerileriniHazirlaAsync(string currentUserId, RandevuOlusturViewModel? model = null)
        {
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == currentUserId)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            var veterinerler = await _context.Veterinerler
                .Where(v => v.AktifMi)
                .Include(v => v.Klinik)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            var hizmetler = await _context.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.EvcilHayvanVar = hayvanlar.Any();

            ViewBag.EvcilHayvanlar = new SelectList(
                hayvanlar.Select(e => new { e.Id, Metin = $"{e.Ad} ({e.Tur})" }),
                "Id", "Metin", model?.EvcilHayvanId);

            ViewBag.Veterinerler = new SelectList(
                veterinerler.Select(v => new
                {
                    v.Id,
                    Metin = $"{v.AdSoyad} - {v.UzmanlikAlani} (Mesai: {SaatFormatla(v.MesaiBaslangic)}-{SaatFormatla(v.MesaiBitis)})"
                }),
                "Id", "Metin", model?.VeterinerId);

            ViewBag.Hizmetler = new SelectList(
                hizmetler.Select(h => new
                {
                    h.Id,
                    Metin = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} ₺)"
                }),
                "Id", "Metin", model?.HizmetId);

            // Create sayfasindaki yardimci bilgi karti icin tam listeler
            ViewBag.VeterinerListesi = veterinerler;
            ViewBag.HizmetListesi = hizmetler;
        }

        // TimeSpan degerini 24 saati assa bile guvenli sekilde HH:mm formatina cevirir
        private static string SaatFormatla(TimeSpan saat)
        {
            return $"{(int)saat.TotalHours:00}:{saat.Minutes:00}";
        }
    }
}
