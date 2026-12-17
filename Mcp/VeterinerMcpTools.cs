using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpTools
    {
        private static readonly JsonSerializerOptions JsonAyarlari = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly IVeterinerKlinikService _klinikService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VeterinerMcpTools(
            IVeterinerKlinikService klinikService,
            IHttpContextAccessor httpContextAccessor)
        {
            _klinikService = klinikService;
            _httpContextAccessor = httpContextAccessor;
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirtilen hizmet ve tarih (YYYY-MM-DD) için o gün boş olan veteriner hekim ve saat aralıklarını listeler.")]
        public async Task<string> UygunSaatlerAsync(
            [Description("Hizmet ID (ör. 1: Genel Muayene, 2: Karma Aşı)")] int hizmetId,
            [Description("Tarih (YYYY-MM-DD formatında, ör. 2026-12-20)")] string tarih)
        {
            if (hizmetId <= 0)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçerli bir hizmetId değeri girilmelidir."
                }, JsonAyarlari);
            }

            if (!DateTime.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Tarih YYYY-MM-DD formatında olmalıdır (ör. 2026-12-20)."
                }, JsonAyarlari);
            }

            var sonuc = await _klinikService.GetUygunSaatlerAsync(hizmetId, secilenTarih);
            if (!sonuc.Basarili)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = sonuc.HataMesaji
                }, JsonAyarlari);
            }

            var saatler = sonuc.Veri!;
            return JsonSerializer.Serialize(new
            {
                basarili = true,
                tarih = secilenTarih.ToString("yyyy-MM-dd"),
                toplamUygunAralik = saatler.Count,
                uygunSaatler = saatler
            }, JsonAyarlari);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Oturum açmış kullanıcının belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını döndürür.")]
        public async Task<string> AsiTakvimiAsync(
            [Description("Evcil hayvan adı (ör. Pamuk, Karabaş)")] string hayvanAdi)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Bu işlemi gerçekleştirmek için oturum açmış olmanız gerekmektedir."
                }, JsonAyarlari);
            }

            var asilar = await _klinikService.GetAsiTakvimiAsync(userId, hayvanAdi: hayvanAdi);
            if (asilar.Count == 0)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = true,
                    mesaj = $"'{hayvanAdi}' adına sahip evcil hayvanınız için aşı kaydı bulunamadı.",
                    asilar = Array.Empty<object>()
                }, JsonAyarlari);
            }

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                toplamKayit = asilar.Count,
                asilar
            }, JsonAyarlari);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Oturum açmış müşteri adına Bekliyor durumunda yeni randevu oluşturur. Çakışma veya iş kuralı ihlali varsa nedenini açıklar.")]
        public async Task<string> RandevuOlusturAsync(
            [Description("Evcil hayvan ID")] int evcilHayvanId,
            [Description("Veteriner hekim ID")] int veterinerId,
            [Description("Hizmet ID")] int hizmetId,
            [Description("Randevu tarihi (YYYY-MM-DD formatında)")] string tarih,
            [Description("Başlangıç saati (HH:mm formatında, ör. 10:30)")] string baslangicSaati,
            [Description("İsteğe bağlı şikayet notu")] string? sikayetNotu = null)
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Randevu oluşturmak için oturum açmış olmanız gerekmektedir."
                }, JsonAyarlari);
            }

            if (user == null || !user.IsInRole("Musteri"))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Randevu oluşturma aracı yalnızca Müşteri (Musteri) rolündeki kullanıcılar tarafından kullanılabilir."
                }, JsonAyarlari);
            }

            if (!DateTime.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Tarih YYYY-MM-DD formatında olmalıdır (ör. 2026-12-20)."
                }, JsonAyarlari);
            }

            string[] saatFormatlari = { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss" };
            if (!TimeSpan.TryParseExact(baslangicSaati?.Trim(), saatFormatlari, CultureInfo.InvariantCulture, out var parsedSaat))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Başlangıç saati HH:mm formatında olmalıdır (ör. 10:30)."
                }, JsonAyarlari);
            }

            var sonuc = await _klinikService.RandevuOlusturAsync(
                userId,
                evcilHayvanId,
                veterinerId,
                hizmetId,
                secilenTarih,
                parsedSaat,
                sikayetNotu);

            if (!sonuc.Basarili)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = sonuc.HataMesaji,
                    hatalar = sonuc.Hatalar
                }, JsonAyarlari);
            }

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                mesaj = "Randevu 'Bekliyor' durumunda başarıyla oluşturuldu.",
                randevu = sonuc.Veri
            }, JsonAyarlari);
        }

        private string? GetCurrentUserId()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        }
    }
}
