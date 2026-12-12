using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Hayvan sahibine ait evcil hayvan (hasta)
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [MaxLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Evcil Hayvan Adı")]
        public string Ad { get; set; } = string.Empty;

        // Orn: Kedi, Kopek, Kus
        [Required(ErrorMessage = "Lütfen bir tür seçiniz.")]
        [MaxLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [MaxLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime? DogumTarihi { get; set; }

        [Required(ErrorMessage = "Lütfen cinsiyet seçiniz.")]
        [MaxLength(10)]
        [Display(Name = "Cinsiyet")]
        public string Cinsiyet { get; set; } = string.Empty;

        // Kilogram cinsinden
        [Range(0.1, 150, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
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
