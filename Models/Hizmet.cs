using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikSistemi.Models
{
    // Klinigin sundugu hizmetler (Muayene, Asi, Kisirlastirma, Bakim vb.)
    public class Hizmet
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Ad { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Aciklama { get; set; }

        // Hizmetin suresi (dakika)
        [Range(10, 240)]
        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 50000)]
        public decimal Ucret { get; set; }

        // Foreign Key -> Klinik
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }
    }
}
