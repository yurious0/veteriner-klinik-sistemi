using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    // Veterinerin muayene ettigi evcil hayvana yeni asi kaydi eklerken kullandigi form modeli
    public class AsiKaydiEkleViewModel
    {
        public int EvcilHayvanId { get; set; }

        // Asi ekleme islemi bir randevu detayindan baslatildiysa geri donus icin saklanir
        public int? RandevuId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [MaxLength(100, ErrorMessage = "Aşı adı en fazla {1} karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Uygulama Tarihi")]
        public DateTime UygulamaTarihi { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi (Opsiyonel)")]
        public DateTime? SonrakiDozTarihi { get; set; }

        [MaxLength(300, ErrorMessage = "Notlar en fazla {1} karakter olabilir.")]
        [Display(Name = "Notlar (Opsiyonel)")]
        public string? Notlar { get; set; }
    }
}
