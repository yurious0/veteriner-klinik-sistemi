using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Evcil hayvana uygulanan asi kaydi
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        [Required]
        public DateTime UygulamaTarihi { get; set; }

        public DateTime? SonrakiDozTarihi { get; set; }

        [MaxLength(300)]
        public string? Notlar { get; set; }

        // Foreign Key -> EvcilHayvan
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
    }
}
