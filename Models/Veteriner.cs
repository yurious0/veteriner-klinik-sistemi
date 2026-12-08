using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Klinikte calisan veteriner hekim
    public class Veteriner
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        // Orn: Cerrahi, Dahiliye, Egzotik Hayvanlar
        [Required]
        [MaxLength(100)]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Biyografi { get; set; }

        // Musaitlik (mesai) saatleri
        public TimeSpan MesaiBaslangic { get; set; }
        public TimeSpan MesaiBitis { get; set; }

        public bool AktifMi { get; set; } = true;

        // Foreign Key -> Klinik
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // Foreign Key -> ApplicationUser (veterinerin giris hesabi, 1 - 1)
        public string? ApplicationUserId { get; set; }
        public ApplicationUser? ApplicationUser { get; set; }

        // Veterinere ait randevular (1 - N)
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
