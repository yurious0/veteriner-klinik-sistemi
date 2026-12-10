using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    // Giris, kayit, cikis ve yetkisiz erisim islemlerini yoneten controller
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        // Identity servisleri Dependency Injection ile gelir
        public AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        // ---------- GIRIS ----------

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kullanici adi olarak e-posta kullaniliyor
            var sonuc = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                return YonlendirAnaSayfayaVeyaReturnUrl(returnUrl);
            }

            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        // ---------- KAYIT ----------

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Ayni e-posta ile kayitli kullanici var mi?
            if (await _userManager.FindByEmailAsync(model.Email) != null)
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kayıtlı.");
                return View(model);
            }

            var kullanici = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.Telefon,
                AdSoyad = model.AdSoyad,
                Adres = model.Adres
            };

            var sonuc = await _userManager.CreateAsync(kullanici, model.Password);

            if (sonuc.Succeeded)
            {
                // Yeni kayit olan herkes "Musteri" rolunde baslar
                await _userManager.AddToRoleAsync(kullanici, "Musteri");

                // Kayittan sonra otomatik giris yap
                await _signInManager.SignInAsync(kullanici, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            // Identity'den gelen hatalari forma ekle
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            return View(model);
        }

        // ---------- CIKIS ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // ---------- YETKISIZ ERISIM ----------

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Guvenlik: sadece site ici (local) adreslere yonlendir (Open Redirect saldirisini onler)
        private IActionResult YonlendirAnaSayfayaVeyaReturnUrl(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }
    }
}
