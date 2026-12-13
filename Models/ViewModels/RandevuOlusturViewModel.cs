using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    // Musterinin yeni randevu olustururken doldurdugu form modeli
    public class RandevuOlusturViewModel
    {
        [Required(ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
        [Display(Name = "Veteriner Hekim")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Lütfen bir hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateTime RandevuTarihi { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç Saati")]
        public TimeSpan BaslangicSaati { get; set; } = new TimeSpan(9, 0, 0);

        [MaxLength(500, ErrorMessage = "Şikayet notu en fazla {1} karakter olabilir.")]
        [Display(Name = "Şikayet / Not (Opsiyonel)")]
        public string? SikayetNotu { get; set; }
    }
}
