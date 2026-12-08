using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Veteriner klinigi bilgileri
    public class Klinik
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Ad { get; set; } = string.Empty;

        [Required]
        [MaxLength(250)]
        public string Adres { get; set; } = string.Empty;

        [Required]
        [Phone]
        public string Telefon { get; set; } = string.Empty;

        // Orn: 09:00
        public TimeSpan AcilisSaati { get; set; }

        // Orn: 19:00
        public TimeSpan KapanisSaati { get; set; }

        // Klinigin sundugu hizmetler (1 - N)
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

        // Klinikte calisan veterinerler (1 - N)
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
