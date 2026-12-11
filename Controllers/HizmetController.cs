using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    // Hizmet CRUD islemleri - sadece Admin rolu erisebilir
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HizmetController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Hizmet
        public async Task<IActionResult> Index()
        {
            // Klinik adini da gosterebilmek icin Include ile Klinik tablosunu birlestiriyoruz
            var hizmetler = await _context.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Klinik!.Ad)
                .ThenBy(h => h.Ad)
                .ToListAsync();

            return View(hizmetler);
        }

        // GET: /Hizmet/Create
        public async Task<IActionResult> Create()
        {
            await KlinikListesiniHazirla();
            return View(new Hizmet { SureDakika = 30 });
        }

        // POST: /Hizmet/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Hizmet hizmet)
        {
            if (!ModelState.IsValid)
            {
                await KlinikListesiniHazirla(hizmet.KlinikId);
                return View(hizmet);
            }

            _context.Hizmetler.Add(hizmet);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmet/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            await KlinikListesiniHazirla(hizmet.KlinikId);
            return View(hizmet);
        }

        // POST: /Hizmet/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Hizmet hizmet)
        {
            if (id != hizmet.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await KlinikListesiniHazirla(hizmet.KlinikId);
                return View(hizmet);
            }

            _context.Hizmetler.Update(hizmet);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{hizmet.Ad}\" hizmeti güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmet/Delete/5 (silme onay sayfasi)
        public async Task<IActionResult> Delete(int id)
        {
            var hizmet = await _context.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        // POST: /Hizmet/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            // Randevu tablosunda Restrict iliskisi var: randevusu olan hizmet silinemez
            if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
            {
                TempData["Hata"] = $"\"{hizmet.Ad}\" hizmetine ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
            return RedirectToAction(nameof(Index));
        }

        // Formdaki "Klinik" acilir listesi (dropdown) icin verileri hazirlar
        private async Task KlinikListesiniHazirla(int? seciliKlinikId = null)
        {
            var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliKlinikId);
        }
    }
}
