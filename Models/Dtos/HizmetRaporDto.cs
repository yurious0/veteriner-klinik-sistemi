namespace VeterinerKlinikSistemi.Models.Dtos
{
    public class HizmetRaporDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public decimal BirimUcret { get; set; }
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}
