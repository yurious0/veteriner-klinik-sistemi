namespace VeterinerKlinikSistemi.Models.Dtos
{
    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Tarih { get; set; } = string.Empty;
        public string BaslangicSaati { get; set; } = string.Empty;
        public string BitisSaati { get; set; } = string.Empty;
    }
}
