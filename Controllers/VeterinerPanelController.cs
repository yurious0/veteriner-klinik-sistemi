using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    // Veteriner rolundeki kullanicilarin kendi randevularini yonettigi,
    // muayene notu girdigi ve asi kaydi ekledigi panel controller'i
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerPanelController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /VeterinerPanel
        // Giris yapan veterinerin kendi randevularini durum filtresine gore listeler
        public async Task<IActionResult> Index(string? durum = "Tumu")
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null)
            {
                return View("ProfilBulunamadi");
            }

            // Sadece bu veterinere ait randevulari iliskili tablolarla birlikte getir
            var tumRandevular = await _context.Randevular
                .Where(r => r.VeterinerId == veteriner.Id)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Hizmet)
                .ToListAsync();

            // Ozet sayilari (filtre butonlarindaki rozetler icin)
            ViewBag.Veteriner = veteriner;
            ViewBag.SeciliDurum = string.IsNullOrWhiteSpace(durum) ? "Tumu" : durum;
            ViewBag.ToplamSayi = tumRandevular.Count;
            ViewBag.BeklemedeSayi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Beklemede);
            ViewBag.OnaylandiSayi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Onaylandi);
            ViewBag.TamamlandiSayi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi);
            ViewBag.IptalSayi = tumRandevular.Count(r => r.Durum == RandevuDurumu.IptalEdildi);

            // Istege bagli durum filtresini uygula
            IEnumerable<Randevu> filtrelenmis = tumRandevular;
            if (!string.IsNullOrWhiteSpace(durum) && durum != "Tumu" &&
                Enum.TryParse<RandevuDurumu>(durum, out var seciliDurumEnum))
            {
                filtrelenmis = filtrelenmis.Where(r => r.Durum == seciliDurumEnum);
            }
            else
            {
                ViewBag.SeciliDurum = "Tumu";
            }

            // SQLite'da TimeSpan siralamasi desteklenmedigi icin siralamayi bellekte yapiyoruz
            var siraliRandevular = filtrelenmis
                .OrderByDescending(r => r.RandevuTarihi)
                .ThenBy(r => r.BaslangicSaati)
                .ToList();

            return View(siraliRandevular);
        }

        // POST: /VeterinerPanel/DurumGuncelle
        // Veterinerin yalnizca kendisine ait randevunun durumunu guncellemesini saglar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum, string? durum = null)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null)
            {
                return View("ProfilBulunamadi");
            }

            // Sadece Onaylandi, Tamamlandi veya IptalEdildi durumlarina gecise izin ver
            if (yeniDurum != RandevuDurumu.Onaylandi &&
                yeniDurum != RandevuDurumu.Tamamlandi &&
                yeniDurum != RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Geçersiz randevu durumu seçildi.";
                return RedirectToAction(nameof(Index), new { durum });
            }

            // Guvenlik: Randevu gercekten bu veterinere mi ait?
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Tamamlanmış veya iptal edilmiş bir randevunun durumu değiştirilemez.";
                return RedirectToAction(nameof(Index), new { durum });
            }

            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();

            var durumMetni = yeniDurum switch
            {
                RandevuDurumu.Onaylandi => "Onaylandı",
                RandevuDurumu.Tamamlandi => "Tamamlandı",
                RandevuDurumu.IptalEdildi => "İptal Edildi",
                _ => yeniDurum.ToString()
            };

            TempData["Basarili"] = $"{randevu.EvcilHayvan?.Ad ?? "Hasta"} için randevu durumu \"{durumMetni}\" olarak güncellendi.";
            return RedirectToAction(nameof(Index), new { durum });
        }

        // GET: /VeterinerPanel/MuayeneDetay/5
        // Secilen randevunun detayini, hayvan bilgilerini ve gecmis asi kayitlarini gosterir
        [HttpGet]
        public async Task<IActionResult> MuayeneDetay(int id)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null)
            {
                return View("ProfilBulunamadi");
            }

            var randevu = await _context.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.AsiKayitlari)
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (randevu.EvcilHayvan != null)
            {
                randevu.EvcilHayvan.AsiKayitlari = randevu.EvcilHayvan.AsiKayitlari
                    .OrderByDescending(a => a.UygulamaTarihi)
                    .ToList();
            }

            return View(randevu);
        }

        // POST: /VeterinerPanel/MuayeneDetay/5
        // Veterinerin muayene notunu kaydeder ve isterse randevuyu Tamamlandi yapar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneDetay(int id, string? veterinerNotu, bool tamamlandiOlarakIsaretle = false)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null)
            {
                return View("ProfilBulunamadi");
            }

            // Guvenlik: Randevu gercekten giris yapan veterinere mi ait?
            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null)
            {
                return NotFound();
            }

            var temizNot = string.IsNullOrWhiteSpace(veterinerNotu) ? null : veterinerNotu.Trim();
            if (temizNot != null && temizNot.Length > 500)
            {
                TempData["Hata"] = "Veteriner muayene notu en fazla 500 karakter olabilir.";
                return RedirectToAction(nameof(MuayeneDetay), new { id });
            }

            randevu.VeterinerNotu = temizNot;

            if (tamamlandiOlarakIsaretle && randevu.Durum != RandevuDurumu.IptalEdildi)
            {
                randevu.Durum = RandevuDurumu.Tamamlandi;
            }

            await _context.SaveChangesAsync();

            TempData["Basarili"] = tamamlandiOlarakIsaretle && randevu.Durum == RandevuDurumu.Tamamlandi
                ? "Muayene notu kaydedildi ve randevu Tamamlandı olarak işaretlendi."
                : "Muayene notu başarıyla kaydedildi.";

            return RedirectToAction(nameof(MuayeneDetay), new { id });
        }

        // GET: /VeterinerPanel/AsiEkle?evcilHayvanId=1&randevuId=5
        // Veterinerin randevusu bulunan bir evcil hayvan icin asi ekleme formunu acar
        [HttpGet]
        public async Task<IActionResult> AsiEkle(int evcilHayvanId, int? randevuId = null)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null)
            {
                return View("ProfilBulunamadi");
            }

            // Guvenlik: Bu veterinerin bu hayvanla en az bir randevusu olmali
            var yetkiliMi = await _context.Randevular
                .AnyAsync(r => r.VeterinerId == veteriner.Id && r.EvcilHayvanId == evcilHayvanId);

            if (!yetkiliMi)
            {
                TempData["Hata"] = "Yalnızca randevunuz bulunan evcil hayvanlar için aşı kaydı ekleyebilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

            if (hayvan == null)
            {
                return NotFound();
            }

            ViewBag.EvcilHayvan = hayvan;

            var model = new AsiKaydiEkleViewModel
            {
                EvcilHayvanId = hayvan.Id,
                RandevuId = randevuId,
                UygulamaTarihi = DateTime.Today
            };

            return View(model);
        }

        // POST: /VeterinerPanel/AsiEkle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(AsiKaydiEkleViewModel model)
        {
            var veteriner = await GirisYapanVeterineriGetirAsync();
            if (veteriner == null)
            {
                return View("ProfilBulunamadi");
            }

            // Guvenlik: Bu veterinerin bu hayvanla randevusu oldugunu tekrar dogrula
            var yetkiliMi = await _context.Randevular
                .AnyAsync(r => r.VeterinerId == veteriner.Id && r.EvcilHayvanId == model.EvcilHayvanId);

            if (!yetkiliMi)
            {
                TempData["Hata"] = "Bu evcil hayvan için aşı kaydı ekleme yetkiniz bulunmuyor.";
                return RedirectToAction(nameof(Index));
            }

            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .FirstOrDefaultAsync(e => e.Id == model.EvcilHayvanId);

            if (hayvan == null)
            {
                return NotFound();
            }

            // Is kurali: Sonraki doz tarihi girildiyse uygulama tarihinden once olamaz
            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value.Date < model.UygulamaTarihi.Date)
            {
                ModelState.AddModelError(nameof(model.SonrakiDozTarihi),
                    "Sonraki doz tarihi, uygulama tarihinden önce olamaz.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.EvcilHayvan = hayvan;
                return View(model);
            }

            var yeniAsi = new AsiKaydi
            {
                EvcilHayvanId = hayvan.Id,
                AsiAdi = model.AsiAdi.Trim(),
                UygulamaTarihi = model.UygulamaTarihi.Date,
                SonrakiDozTarihi = model.SonrakiDozTarihi?.Date,
                Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim()
            };

            _context.AsiKayitlari.Add(yeniAsi);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"{hayvan.Ad} için \"{yeniAsi.AsiAdi}\" aşı kaydı başarıyla eklendi.";

            // Eger bir randevu detayindan gelindiyse (ve randevu bu veterinere aitse) o detaya don
            if (model.RandevuId.HasValue)
            {
                var randevuVarMi = await _context.Randevular
                    .AnyAsync(r => r.Id == model.RandevuId.Value && r.VeterinerId == veteriner.Id);

                if (randevuVarMi)
                {
                    return RedirectToAction(nameof(MuayeneDetay), new { id = model.RandevuId.Value });
                }
            }

            // Aksi halde bu hayvanin bu veterinere ait son randevusunun detayina yonlendir
            var sonRandevu = await _context.Randevular
                .Where(r => r.VeterinerId == veteriner.Id && r.EvcilHayvanId == hayvan.Id)
                .OrderByDescending(r => r.RandevuTarihi)
                .FirstOrDefaultAsync();

            if (sonRandevu != null)
            {
                return RedirectToAction(nameof(MuayeneDetay), new { id = sonRandevu.Id });
            }

            return RedirectToAction(nameof(Index));
        }

        // ---------- Yardimci Metot ----------

        // Oturum acmis kullanicinin UserId bilgisinden eslesen Veteriner profilini bulur
        private async Task<Veteriner?> GirisYapanVeterineriGetirAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.ApplicationUserId == userId);
        }
    }
}
