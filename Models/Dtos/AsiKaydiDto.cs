namespace VeterinerKlinikSistemi.Models.Dtos
{
    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string EvcilHayvanTuru { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime UygulamaTarihi { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string? Notlar { get; set; }
    }
}
