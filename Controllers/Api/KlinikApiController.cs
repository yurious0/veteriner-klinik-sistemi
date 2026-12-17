using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models.Dtos;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api
{
    [ApiController]
    [Route("api/v1")]
    public class KlinikApiController : ControllerBase
    {
        private readonly IVeterinerKlinikService _klinikService;

        public KlinikApiController(IVeterinerKlinikService klinikService)
        {
            _klinikService = klinikService;
        }

        // GET /api/v1/veterinerler?klinikId=1&sadeceAktif=true
        [HttpGet("veterinerler")]
        [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<VeterinerDto>>> GetVeterinerler(
            [FromQuery] int? klinikId = null,
            [FromQuery] bool sadeceAktif = true)
        {
            var veterinerler = await _klinikService.GetVeterinerlerAsync(klinikId, sadeceAktif);
            return Ok(veterinerler);
        }

        // GET /api/v1/uygun-saatler?hizmetId=1&tarih=2026-12-20&veterinerId=1
        [HttpGet("uygun-saatler")]
        [ProducesResponseType(typeof(List<UygunSaatDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<List<UygunSaatDto>>> GetUygunSaatler(
            [FromQuery] int hizmetId,
            [FromQuery] string? tarih,
            [FromQuery] int? veterinerId = null)
        {
            if (hizmetId <= 0)
            {
                return BadRequest(new { message = "Geçerli bir hizmetId parametresi gereklidir." });
            }

            if (string.IsNullOrWhiteSpace(tarih) ||
                !DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            {
                return BadRequest(new { message = "Tarih parametresi YYYY-MM-DD formatında olmalıdır (ör. 2026-12-20)." });
            }

            var sonuc = await _klinikService.GetUygunSaatlerAsync(hizmetId, secilenTarih, veterinerId);
            if (!sonuc.Basarili)
            {
                return BadRequest(new { message = sonuc.HataMesaji, errors = sonuc.Hatalar });
            }

            return Ok(sonuc.Veri);
        }

        // GET /api/v1/raporlar/hizmetler
        [HttpGet("raporlar/hizmetler")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(List<HizmetRaporDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<HizmetRaporDto>>> GetHizmetRaporu()
        {
            var rapor = await _klinikService.GetHizmetRaporuAsync();
            return Ok(rapor);
        }

        // GET /api/v1/evcil-hayvanlar/{id}/asilar
        [HttpGet("evcil-hayvanlar/{id:int}/asilar")]
        [Authorize]
        [ProducesResponseType(typeof(List<AsiKaydiDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<AsiKaydiDto>>> GetEvcilHayvanAsilari(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "Oturum bilgisi doğrulanamadı." });
            }

            var sahipMi = await _klinikService.EvcilHayvanKullaniciyaAitMiAsync(userId, id);
            if (!sahipMi)
            {
                return NotFound(new { message = "Evcil hayvan bulunamadı veya bu kayda erişim yetkiniz yok." });
            }

            var asilar = await _klinikService.GetAsiTakvimiAsync(userId, evcilHayvanId: id);
            return Ok(asilar);
        }

        // POST /api/v1/randevular
        [HttpPost("randevular")]
        [Authorize(Roles = "Musteri")]
        [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<RandevuDto>> RandevuOlustur([FromBody] RandevuOlusturApiRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "Oturum bilgisi doğrulanamadı." });
            }

            string[] saatFormatlari = { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss" };
            if (!TimeSpan.TryParseExact(request.BaslangicSaati?.Trim(), saatFormatlari, CultureInfo.InvariantCulture, out var baslangicSaati))
            {
                return BadRequest(new { message = "Başlangıç saati HH:mm formatında olmalıdır (ör. 10:30)." });
            }

            var sonuc = await _klinikService.RandevuOlusturAsync(
                userId,
                request.EvcilHayvanId,
                request.VeterinerId,
                request.HizmetId,
                request.RandevuTarihi,
                baslangicSaati,
                request.SikayetNotu);

            if (!sonuc.Basarili)
            {
                return BadRequest(new { message = sonuc.HataMesaji, errors = sonuc.Hatalar });
            }

            var randevu = sonuc.Veri!;
            return Created($"/api/v1/randevular/{randevu.Id}", randevu);
        }
    }
}
