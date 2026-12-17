namespace VeterinerKlinikSistemi.Models.Dtos
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string? Biyografi { get; set; }
        public string MesaiBaslangic { get; set; } = string.Empty;
        public string MesaiBitis { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
    }
}
