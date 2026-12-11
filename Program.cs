using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

var builder = WebApplication.CreateBuilder(args);

// 1) Veritabani: appsettings.json'daki baglanti cumlesi ile SQLite kullan
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// 2) Identity: kullanici ve rol yonetimi
// Test/sunum kolayligi icin sifre kurallari basitlestirildi (en az 3 karakter, admin sifresi: "saü")
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// 3) Cookie ayarlari: giris yapmamis kullanici Login'e, yetkisi olmayan kullanici AccessDenied'a yonlendirilir
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddControllersWithViews(options =>
{
    // Model binding (veri donusturme) hata mesajlarini Turkcelestir
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanı sayı olmalıdır.");
});

var app = builder.Build();

// 4) Uygulama acilirken veritabanini hazirla ve ornek verileri ekle
await DbSeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// 5) Kultur ayari: Turkce kultur, ancak ondalik ayirici nokta (HTML number input ile uyumlu, orn: 750.50)
var kultur = new CultureInfo("tr-TR");
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = ",";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = ",";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = new List<CultureInfo> { kultur },
    SupportedUICultures = new List<CultureInfo> { kultur }
});

app.UseRouting();

// Once kimlik dogrulama (kim?), sonra yetkilendirme (ne yapabilir?)
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
