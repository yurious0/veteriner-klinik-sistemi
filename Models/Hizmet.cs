using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikSistemi.Models
{
    // Klinigin sundugu hizmetler (Muayene, Asi, Kisirlastirma, Bakim vb.)
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [MaxLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        // Hizmetin suresi (dakika)
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Range(10, 240, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dk)")]
        public int SureDakika { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 50000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
        [Display(Name = "Ücret (₺)")]
        public decimal Ucret { get; set; }

        // Foreign Key -> Klinik
        [Required(ErrorMessage = "Lütfen bir klinik seçiniz.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik seçiniz.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }
    }
}
