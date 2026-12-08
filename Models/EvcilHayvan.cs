using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Hayvan sahibine ait evcil hayvan (hasta)
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Ad { get; set; } = string.Empty;

        // Orn: Kedi, Kopek, Kus
        [Required]
        [MaxLength(50)]
        public string Tur { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Irk { get; set; }

        public DateTime? DogumTarihi { get; set; }

        [Required]
        [MaxLength(10)]
        public string Cinsiyet { get; set; } = string.Empty;

        // Kilogram cinsinden
        [Range(0.1, 150)]
        public double? Kilo { get; set; }

        // Foreign Key -> ApplicationUser (hayvan sahibi)
        [Required]
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }

        // Asi gecmisi (1 - N)
        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

        // Randevu gecmisi (1 - N)
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
