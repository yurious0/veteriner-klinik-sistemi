using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.Dtos
{
    public class RandevuOlusturApiRequest
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan ID giriniz.")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner ID giriniz.")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet ID giriniz.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
        public DateTime RandevuTarihi { get; set; }

        [Required(ErrorMessage = "Başlangıç saati zorunludur (HH:mm formatında).")]
        public string BaslangicSaati { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = "Şikayet notu en fazla 500 karakter olabilir.")]
        public string? SikayetNotu { get; set; }
    }
}
