using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    // Yonetim paneli ana sayfasi - sadece Admin rolu erisebilir
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin
        public async Task<IActionResult> Index()
        {
            // LINQ CountAsync ile her tablodaki kayit sayisini aliyoruz
            var model = new AdminDashboardViewModel
            {
                KlinikSayisi = await _context.Klinikler.CountAsync(),
                HizmetSayisi = await _context.Hizmetler.CountAsync(),
                VeterinerSayisi = await _context.Veterinerler.CountAsync(),
                EvcilHayvanSayisi = await _context.EvcilHayvanlar.CountAsync(),
                RandevuSayisi = await _context.Randevular.CountAsync(),
                BekleyenRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Beklemede)
            };

            return View(model);
        }

        // GET: /Admin/Randevular?durum=Beklemede&tarih=2026-12-15
        // Sistemdeki tum randevulari durum ve tarih filtresiyle listeler
        public async Task<IActionResult> Randevular(string? durum, DateTime? tarih)
        {
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Include(r => r.Hizmet)
                .AsQueryable();

            // Istege bagli durum filtresi
            if (!string.IsNullOrWhiteSpace(durum)
                && durum != "Tumu"
                && Enum.TryParse<RandevuDurumu>(durum, out var seciliDurum))
            {
                sorgu = sorgu.Where(r => r.Durum == seciliDurum);
            }

            // Istege bagli tarih filtresi
            if (tarih.HasValue)
            {
                var gunBaslangic = tarih.Value.Date;
                var gunBitis = gunBaslangic.AddDays(1);
                sorgu = sorgu.Where(r => r.RandevuTarihi >= gunBaslangic && r.RandevuTarihi < gunBitis);
            }

            var randevular = await sorgu.ToListAsync();

            // SQLite'da TimeSpan siralamasi desteklenmedigi icin tarih ve saate gore siralamayi bellekte yapiyoruz
            var siraliRandevular = randevular
                .OrderByDescending(r => r.RandevuTarihi)
                .ThenBy(r => r.BaslangicSaati)
                .ToList();

            ViewBag.SeciliDurum = string.IsNullOrWhiteSpace(durum) ? "Tumu" : durum;
            ViewBag.SeciliTarih = tarih?.ToString("yyyy-MM-dd");

            return View(siraliRandevular);
        }

        // POST: /Admin/RandevuIptal/5
        // Admin, tamamlanmamis veya iptal edilmemis bir randevuyu iptal edebilir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuIptal(int id, string? durum, DateTime? tarih)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Tamamlanmış veya zaten iptal edilmiş bir randevu iptal edilemez.";
                return RedirectToAction(nameof(Randevular), new { durum, tarih = tarih?.ToString("yyyy-MM-dd") });
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"{randevu.EvcilHayvan?.Ad ?? "Hasta"} için {randevu.RandevuTarihi:dd.MM.yyyy} " +
                                   $"({randevu.BaslangicSaati:hh\\:mm} - {randevu.BitisSaati:hh\\:mm}) tarihli randevu iptal edildi.";

            return RedirectToAction(nameof(Randevular), new { durum, tarih = tarih?.ToString("yyyy-MM-dd") });
        }
    }
}
