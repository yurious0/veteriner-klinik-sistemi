using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    // Veteriner klinigi bilgileri
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [MaxLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [MaxLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Adres")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        // Orn: 09:00
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Açılış Saati")]
        public TimeSpan AcilisSaati { get; set; }

        // Orn: 19:00
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [DataType(DataType.Time)]
        [Display(Name = "Kapanış Saati")]
        public TimeSpan KapanisSaati { get; set; }

        // Klinigin sundugu hizmetler (1 - N)
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

        // Klinikte calisan veterinerler (1 - N)
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
