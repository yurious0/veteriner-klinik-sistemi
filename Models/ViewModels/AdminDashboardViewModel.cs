namespace VeterinerKlinikSistemi.Models.ViewModels
{
    // Admin Dashboard ekraninda gosterilen sistem ozeti
    public class AdminDashboardViewModel
    {
        public int KlinikSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public int VeterinerSayisi { get; set; }
        public int EvcilHayvanSayisi { get; set; }
        public int RandevuSayisi { get; set; }
        public int BekleyenRandevuSayisi { get; set; }
    }
}
