using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikSistemi.Models
{
    // Sisteme giris yapan kullanicilar (Admin, Veteriner, Hayvan Sahibi)
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Adres { get; set; }

        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        // Hayvan sahibi ise sahip oldugu evcil hayvanlar (1 - N)
        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();

        // Veteriner rolundeki kullanicinin hekim profili (1 - 1)
        public Veteriner? VeterinerProfili { get; set; }
    }
}
