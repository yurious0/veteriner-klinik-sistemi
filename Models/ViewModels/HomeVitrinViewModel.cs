using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    // Ana sayfa vitrininde gosterilecek klinik, hizmet ve aktif veteriner verilerini tasiyan ViewModel
    public class HomeVitrinViewModel
    {
        public List<Klinik> Klinikler { get; set; } = new();
        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<Veteriner> Veterinerler { get; set; } = new();
    }
}
