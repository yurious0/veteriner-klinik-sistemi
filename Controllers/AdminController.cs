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
    }
}
