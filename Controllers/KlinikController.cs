using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    // Klinik CRUD islemleri - sadece Admin rolu erisebilir
    [Authorize(Roles = "Admin")]
    public class KlinikController : Controller
    {
        private readonly ApplicationDbContext _context;

        public KlinikController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Klinik
        public async Task<IActionResult> Index()
        {
            // Her klinigin hizmet ve veteriner sayisini gosterebilmek icin Include kullaniyoruz
            var klinikler = await _context.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .OrderBy(k => k.Ad)
                .ToListAsync();

            return View(klinikler);
        }

        // GET: /Klinik/Create
        public IActionResult Create()
        {
            // Formda varsayilan calisma saatleri gorunsun
            var klinik = new Klinik
            {
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };
            return View(klinik);
        }

        // POST: /Klinik/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Klinik klinik)
        {
            SaatleriKontrolEt(klinik);

            if (!ModelState.IsValid)
            {
                return View(klinik);
            }

            _context.Klinikler.Add(klinik);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{klinik.Ad}\" kliniği eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Klinik/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }
            return View(klinik);
        }

        // POST: /Klinik/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Klinik klinik)
        {
            if (id != klinik.Id)
            {
                return NotFound();
            }

            SaatleriKontrolEt(klinik);

            if (!ModelState.IsValid)
            {
                return View(klinik);
            }

            _context.Klinikler.Update(klinik);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{klinik.Ad}\" kliniği güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Klinik/Delete/5 (silme onay sayfasi)
        public async Task<IActionResult> Delete(int id)
        {
            var klinik = await _context.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return NotFound();
            }
            return View(klinik);
        }

        // POST: /Klinik/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }

            // Klinik silinince hizmetleri ve veterinerleri de silinir (Cascade).
            // Ancak bunlara bagli randevu varsa silmeye izin vermiyoruz.
            bool randevusuVar = await _context.Randevular
                .AnyAsync(r => r.Veteriner!.KlinikId == id || r.Hizmet!.KlinikId == id);

            if (randevusuVar)
            {
                TempData["Hata"] = $"\"{klinik.Ad}\" kliniğine bağlı randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Klinikler.Remove(klinik);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{klinik.Ad}\" kliniği silindi.";
            return RedirectToAction(nameof(Index));
        }

        // Kapanis saati acilis saatinden sonra olmali
        private void SaatleriKontrolEt(Klinik klinik)
        {
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                ModelState.AddModelError(nameof(klinik.KapanisSaati), "Kapanış saati, açılış saatinden sonra olmalıdır.");
            }
        }
    }
}
