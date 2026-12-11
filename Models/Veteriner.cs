using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Klinikte calisan veteriner hekim
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [MaxLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        // Orn: Cerrahi, Dahiliye, Egzotik Hayvanlar
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [MaxLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Biyografi")]
        public string? Biyografi { get; set; }

        // Musaitlik (mesai) saatleri
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Mesai Başlangıç")]
        public TimeSpan MesaiBaslangic { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Mesai Bitiş")]
        public TimeSpan MesaiBitis { get; set; }

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        // Foreign Key -> Klinik
        [Required(ErrorMessage = "Lütfen bir klinik seçiniz.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik seçiniz.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // Foreign Key -> ApplicationUser (veterinerin giris hesabi, 1 - 1)
        [Display(Name = "Giriş Hesabı")]
        public string? ApplicationUserId { get; set; }
        public ApplicationUser? ApplicationUser { get; set; }

        // Veterinere ait randevular (1 - N)
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
