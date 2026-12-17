namespace VeterinerKlinikSistemi.Models.Dtos
{
    public class RandevuDto
    {
        public int Id { get; set; }
        public string RandevuTarihi { get; set; } = string.Empty;
        public string BaslangicSaati { get; set; } = string.Empty;
        public string BitisSaati { get; set; } = string.Empty;
        public string Durum { get; set; } = string.Empty;
        public string? SikayetNotu { get; set; }
        public string? VeterinerNotu { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public decimal Ucret { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
    }
}
