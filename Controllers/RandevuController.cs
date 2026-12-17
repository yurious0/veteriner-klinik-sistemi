using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers
{
    // Musteri rolundeki kullanicilarin randevu aldigi ve kendi randevularini yonettigi controller
    [Authorize(Roles = "Musteri")]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IVeterinerKlinikService _klinikService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IVeterinerKlinikService klinikService)
        {
            _context = context;
            _userManager = userManager;
            _klinikService = klinikService;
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

            // Tum is kurallari (sahiplik, gecmis tarih, mesai, klinik saati, cakisma) ortak Service Layer'da kontrol edilir
            var sonuc = await _klinikService.RandevuOlusturAsync(
                currentUserId,
                model.EvcilHayvanId!.Value,
                model.VeterinerId!.Value,
                model.HizmetId!.Value,
                model.RandevuTarihi,
                model.BaslangicSaati,
                model.SikayetNotu);

            if (!sonuc.Basarili)
            {
                foreach (var hata in sonuc.Hatalar)
                {
                    ModelState.AddModelError(hata.Alan, hata.Mesaj);
                }

                await FormVerileriniHazirlaAsync(currentUserId, model);
                return View(model);
            }

            var olusturulan = sonuc.Veri!;
            TempData["Basarili"] = $"{olusturulan.EvcilHayvanAdi} için {model.RandevuTarihi.Date:dd.MM.yyyy} " +
                                   $"{olusturulan.BaslangicSaati} - {olusturulan.BitisSaati} " +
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
