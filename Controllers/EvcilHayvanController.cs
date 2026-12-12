using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    // Musteri rolundeki kullanicilarin kendi evcil hayvanlarini yonettigi controller
    [Authorize(Roles = "Musteri")]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        // Formlarda kullanilacak sabit tur ve cinsiyet secenekleri
        private static readonly string[] Turler = { "Kedi", "Köpek", "Kuş", "Tavşan", "Diğer" };
        private static readonly string[] Cinsiyetler = { "Dişi", "Erkek" };

        public EvcilHayvanController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /EvcilHayvan
        // Sadece giris yapan musterinin kendi evcil hayvanlarini listeler
        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);

            var hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == currentUserId)
                .Include(e => e.AsiKayitlari)
                .Include(e => e.Randevular)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            return View(hayvanlar);
        }

        // GET: /EvcilHayvan/Details/5
        // Hayvanin genel bilgilerini, asi takvimini ve randevu gecmisini gosterir
        public async Task<IActionResult> Details(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            var hayvan = await _context.EvcilHayvanlar
                .Where(e => e.Id == id && e.SahipId == currentUserId)
                .Include(e => e.AsiKayitlari.OrderByDescending(a => a.UygulamaTarihi))
                .Include(e => e.Randevular.OrderByDescending(r => r.RandevuTarihi))
                    .ThenInclude(r => r.Veteriner)
                .Include(e => e.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .FirstOrDefaultAsync();

            if (hayvan == null)
            {
                return NotFound();
            }

            return View(hayvan);
        }

        // GET: /EvcilHayvan/Create
        public IActionResult Create()
        {
            ListeleriHazirla();
            return View(new EvcilHayvan());
        }

        // POST: /EvcilHayvan/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EvcilHayvan hayvan)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Challenge();
            }

            // Guvenlik: SahipId formdan alinmaz, dogrudan oturum acmis kullanicidan atanir
            hayvan.SahipId = currentUserId;
            ModelState.Remove(nameof(EvcilHayvan.SahipId));

            DogumTarihiniKontrolEt(hayvan);

            if (!ModelState.IsValid)
            {
                ListeleriHazirla(hayvan.Tur, hayvan.Cinsiyet);
                return View(hayvan);
            }

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{hayvan.Ad}\" başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /EvcilHayvan/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == currentUserId);

            if (hayvan == null)
            {
                return NotFound();
            }

            ListeleriHazirla(hayvan.Tur, hayvan.Cinsiyet);
            return View(hayvan);
        }

        // POST: /EvcilHayvan/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EvcilHayvan formModel)
        {
            if (id != formModel.Id)
            {
                return NotFound();
            }

            var currentUserId = _userManager.GetUserId(User);

            // Guvenlik: Sadece giris yapan musterinin kendi kaydi guncellenebilir
            var mevcutHayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == currentUserId);

            if (mevcutHayvan == null)
            {
                return NotFound();
            }

            // SahipId formdan gonderilmedigi icin dogrulamadan cikarilir
            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            DogumTarihiniKontrolEt(formModel);

            if (!ModelState.IsValid)
            {
                ListeleriHazirla(formModel.Tur, formModel.Cinsiyet);
                return View(formModel);
            }

            // Sadece musterinin duzenleyebilecegi alanlari guncelle (SahipId degistirilemez)
            mevcutHayvan.Ad = formModel.Ad;
            mevcutHayvan.Tur = formModel.Tur;
            mevcutHayvan.Irk = formModel.Irk;
            mevcutHayvan.DogumTarihi = formModel.DogumTarihi;
            mevcutHayvan.Cinsiyet = formModel.Cinsiyet;
            mevcutHayvan.Kilo = formModel.Kilo;

            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{mevcutHayvan.Ad}\" bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /EvcilHayvan/Delete/5 (silme onay sayfasi)
        public async Task<IActionResult> Delete(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            var hayvan = await _context.EvcilHayvanlar
                .Where(e => e.Id == id && e.SahipId == currentUserId)
                .Include(e => e.Randevular)
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync();

            if (hayvan == null)
            {
                return NotFound();
            }

            // Onay sayfasinda kullaniciyi bilgilendirmek icin aktif randevu kontrolu
            ViewBag.AktifRandevuVar = hayvan.Randevular.Any(r =>
                r.Durum == RandevuDurumu.Beklemede || r.Durum == RandevuDurumu.Onaylandi);

            return View(hayvan);
        }

        // POST: /EvcilHayvan/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var currentUserId = _userManager.GetUserId(User);

            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == currentUserId);

            if (hayvan == null)
            {
                return NotFound();
            }

            // Aktif veya onay bekleyen randevusu varsa silmeye izin verme
            bool aktifRandevuVar = await _context.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == id &&
                (r.Durum == RandevuDurumu.Beklemede || r.Durum == RandevuDurumu.Onaylandi));

            if (aktifRandevuVar)
            {
                TempData["Hata"] = $"\"{hayvan.Ad}\" için aktif veya onay bekleyen randevu bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            // Veritabaninda Randevu -> EvcilHayvan iliskisi Restrict oldugu icin gecmis randevu varsa da engelle
            if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            {
                TempData["Hata"] = $"\"{hayvan.Ad}\" adına kayıtlı geçmiş randevular bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{hayvan.Ad}\" silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- Yardimci metotlar ----------

        // Tur ve Cinsiyet secim listelerini hazirlar
        private void ListeleriHazirla(string? seciliTur = null, string? seciliCinsiyet = null)
        {
            ViewBag.Turler = new SelectList(Turler, seciliTur);
            ViewBag.Cinsiyetler = new SelectList(Cinsiyetler, seciliCinsiyet);
        }

        // Dogum tarihi bugunden ileri bir tarih olamaz
        private void DogumTarihiniKontrolEt(EvcilHayvan hayvan)
        {
            if (hayvan.DogumTarihi.HasValue && hayvan.DogumTarihi.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi bugünden ileri bir tarih olamaz.");
            }
        }
    }
}
