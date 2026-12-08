using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Randevunun durumunu belirten enum
    public enum RandevuDurumu
    {
        Beklemede = 0,
        Onaylandi = 1,
        Tamamlandi = 2,
        IptalEdildi = 3
    }

    // Evcil hayvan icin veterinerden alinan randevu
    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public DateTime RandevuTarihi { get; set; }

        [Required]
        public TimeSpan BaslangicSaati { get; set; }

        [Required]
        public TimeSpan BitisSaati { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Beklemede;

        [MaxLength(500)]
        public string? SikayetNotu { get; set; }

        [MaxLength(500)]
        public string? VeterinerNotu { get; set; }

        // Foreign Key -> EvcilHayvan
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        // Foreign Key -> Veteriner
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // Foreign Key -> Hizmet
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
    }
}
