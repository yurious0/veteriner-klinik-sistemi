using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Ziyaretcilere acik ana sayfa vitrini: klinikler, hizmetler ve aktif veteriner hekimler
    public async Task<IActionResult> Index()
    {
        var model = new HomeVitrinViewModel
        {
            Klinikler = await _context.Klinikler
                .OrderBy(k => k.Ad)
                .ToListAsync(),

            Hizmetler = await _context.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Ad)
                .ToListAsync(),

            Veterinerler = await _context.Veterinerler
                .Where(v => v.AktifMi)
                .Include(v => v.Klinik)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
