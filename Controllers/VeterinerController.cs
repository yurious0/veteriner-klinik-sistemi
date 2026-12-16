using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    // Veteriner CRUD islemleri - sadece Admin rolu erisebilir
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Veteriner
        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.ApplicationUser)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            return View(veterinerler);
        }

        // GET: /Veteriner/Create
        public async Task<IActionResult> Create()
        {
            await ListeleriHazirla();
            var veteriner = new Veteriner
            {
                MesaiBaslangic = new TimeSpan(9, 0, 0),
                MesaiBitis = new TimeSpan(17, 0, 0),
                AktifMi = true
            };
            return View(veteriner);
        }

        // POST: /Veteriner/Create
        // Giris hesabi icin 3 secenek var:
        //   1) Hesapsiz kayit (ikisi de bos)
        //   2) Mevcut bir kullaniciyi secme (ApplicationUserId)
        //   3) Yeni hesap olusturma (yeniHesapEmail + yeniHesapSifre)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Veteriner veteriner, string? yeniHesapEmail, string? yeniHesapSifre)
        {
            MesaiSaatleriniKontrolEt(veteriner);

            bool yeniHesapIsteniyor = !string.IsNullOrWhiteSpace(yeniHesapEmail);
            bool mevcutHesapSecildi = !string.IsNullOrEmpty(veteriner.ApplicationUserId);

            if (yeniHesapIsteniyor && mevcutHesapSecildi)
            {
                ModelState.AddModelError(string.Empty, "Mevcut bir hesap seçin veya yeni hesap oluşturun; ikisini birlikte yapamazsınız.");
            }

            if (yeniHesapIsteniyor)
            {
                await YeniHesapBilgileriniKontrolEt(yeniHesapEmail!, yeniHesapSifre);
            }

            if (mevcutHesapSecildi)
            {
                bool baskasinaBagli = await _context.Veterinerler
                    .AnyAsync(v => v.ApplicationUserId == veteriner.ApplicationUserId);
                if (baskasinaBagli)
                {
                    ModelState.AddModelError(nameof(veteriner.ApplicationUserId), "Bu hesap başka bir veterinere bağlı.");
                }
            }

            if (!ModelState.IsValid)
            {
                await ListeleriHazirla(veteriner.KlinikId, veteriner.ApplicationUserId);
                ViewData["YeniHesapEmail"] = yeniHesapEmail;
                return View(veteriner);
            }

            // 3) Yeni giris hesabi olustur
            if (yeniHesapIsteniyor)
            {
                var kullanici = new ApplicationUser
                {
                    UserName = yeniHesapEmail,
                    Email = yeniHesapEmail,
                    EmailConfirmed = true,
                    AdSoyad = veteriner.AdSoyad
                };

                var sonuc = await _userManager.CreateAsync(kullanici, yeniHesapSifre!);
                if (!sonuc.Succeeded)
                {
                    foreach (var hata in sonuc.Errors)
                    {
                        ModelState.AddModelError(string.Empty, hata.Description);
                    }
                    await ListeleriHazirla(veteriner.KlinikId);
                    ViewData["YeniHesapEmail"] = yeniHesapEmail;
                    return View(veteriner);
                }

                veteriner.ApplicationUserId = kullanici.Id;
            }

            // Bagli hesap varsa "Veteriner" rolune sahip oldugundan emin ol
            await VeterinerRolunuVer(veteriner.ApplicationUserId);

            _context.Veterinerler.Add(veteriner);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{veteriner.AdSoyad}\" eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veteriner/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }

            await ListeleriHazirla(veteriner.KlinikId, veteriner.ApplicationUserId, veteriner.Id);
            return View(veteriner);
        }

        // POST: /Veteriner/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Veteriner veteriner)
        {
            if (id != veteriner.Id)
            {
                return NotFound();
            }

            MesaiSaatleriniKontrolEt(veteriner);

            // Secilen hesap baska bir veterinere bagli mi?
            if (!string.IsNullOrEmpty(veteriner.ApplicationUserId))
            {
                bool baskasinaBagli = await _context.Veterinerler
                    .AnyAsync(v => v.ApplicationUserId == veteriner.ApplicationUserId && v.Id != veteriner.Id);
                if (baskasinaBagli)
                {
                    ModelState.AddModelError(nameof(veteriner.ApplicationUserId), "Bu hesap başka bir veterinere bağlı.");
                }
            }

            if (!ModelState.IsValid)
            {
                await ListeleriHazirla(veteriner.KlinikId, veteriner.ApplicationUserId, veteriner.Id);
                return View(veteriner);
            }

            await VeterinerRolunuVer(veteriner.ApplicationUserId);

            _context.Veterinerler.Update(veteriner);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{veteriner.AdSoyad}\" güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veteriner/Delete/5 (silme onay sayfasi)
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.ApplicationUser)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }
            return View(veteriner);
        }

        // POST: /Veteriner/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }

            // Randevu tablosunda Restrict iliskisi var: randevusu olan veteriner silinemez
            if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["Hata"] = $"\"{veteriner.AdSoyad}\" adına kayıtlı randevular olduğu için silinemez. " +
                                   "Bunun yerine düzenleme ekranından pasif hale getirebilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            // Not: Veteriner kaydi silinir, bagli giris hesabi (ApplicationUser) silinmez
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = $"\"{veteriner.AdSoyad}\" silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- Yardimci metotlar ----------

        // Klinik ve kullanici acilir listelerini (dropdown) hazirlar
        private async Task ListeleriHazirla(int? seciliKlinikId = null, string? seciliKullaniciId = null, int? veterinerId = null)
        {
            var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliKlinikId);

            // Admin hesaplari veteriner olarak baglanamaz
            var adminIdleri = (await _userManager.GetUsersInRoleAsync("Admin")).Select(u => u.Id).ToList();

            // Henuz hicbir veterinere bagli olmayan hesaplar + (duzenlemede) bu veterinerin kendi hesabi
            var kullanicilar = await _context.Users
                .Where(u => !adminIdleri.Contains(u.Id))
                .Where(u => u.VeterinerProfili == null || u.VeterinerProfili.Id == veterinerId)
                .OrderBy(u => u.Email)
                .Select(u => new { u.Id, Gorunen = u.AdSoyad + " (" + u.Email + ")" })
                .ToListAsync();

            ViewBag.Kullanicilar = new SelectList(kullanicilar, "Id", "Gorunen", seciliKullaniciId);
        }

        // Mesai bitisi, mesai baslangicindan sonra olmali
        private void MesaiSaatleriniKontrolEt(Veteriner veteriner)
        {
            if (veteriner.MesaiBitis <= veteriner.MesaiBaslangic)
            {
                ModelState.AddModelError(nameof(veteriner.MesaiBitis), "Mesai bitişi, mesai başlangıcından sonra olmalıdır.");
            }
        }

        // Yeni hesap icin e-posta ve sifre kontrolleri
        private async Task YeniHesapBilgileriniKontrolEt(string email, string? sifre)
        {
            if (!new EmailAddressAttribute().IsValid(email))
            {
                ModelState.AddModelError("yeniHesapEmail", "Geçerli bir e-posta adresi giriniz.");
            }
            else if (await _userManager.FindByEmailAsync(email) != null)
            {
                ModelState.AddModelError("yeniHesapEmail", "Bu e-posta adresi zaten kayıtlı.");
            }

            if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 3)
            {
                ModelState.AddModelError("yeniHesapSifre", "Şifre en az 3 karakter olmalıdır.");
            }
        }

        // Bagli kullanici "Veteriner" rolunde degilse rolu ekler
        private async Task VeterinerRolunuVer(string? kullaniciId)
        {
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return;
            }

            var kullanici = await _userManager.FindByIdAsync(kullaniciId);
            if (kullanici != null && !await _userManager.IsInRoleAsync(kullanici, "Veteriner"))
            {
                await _userManager.AddToRoleAsync(kullanici, "Veteriner");
            }
        }
    }
}
