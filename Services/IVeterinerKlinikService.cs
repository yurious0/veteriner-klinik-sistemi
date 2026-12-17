using VeterinerKlinikSistemi.Models.Dtos;

namespace VeterinerKlinikSistemi.Services
{
    public record IsKuraliHatasi(string Alan, string Mesaj);

    public class ServiceSonuc<T>
    {
        public bool Basarili { get; init; }
        public T? Veri { get; init; }
        public List<IsKuraliHatasi> Hatalar { get; init; } = new();
        public string? HataMesaji => Hatalar.Count == 0 ? null : string.Join(" ", Hatalar.Select(h => h.Mesaj));

        public static ServiceSonuc<T> Basari(T veri) => new()
        {
            Basarili = true,
            Veri = veri
        };

        public static ServiceSonuc<T> Hata(string alan, string mesaj) => new()
        {
            Basarili = false,
            Hatalar = new List<IsKuraliHatasi> { new(alan, mesaj) }
        };

        public static ServiceSonuc<T> Hatalarla(List<IsKuraliHatasi> hatalar) => new()
        {
            Basarili = false,
            Hatalar = hatalar
        };
    }

    public interface IVeterinerKlinikService
    {
        Task<List<VeterinerDto>> GetVeterinerlerAsync(int? klinikId = null, bool sadeceAktif = true);

        Task<ServiceSonuc<List<UygunSaatDto>>> GetUygunSaatlerAsync(int hizmetId, DateTime tarih, int? veterinerId = null);

        Task<List<AsiKaydiDto>> GetAsiTakvimiAsync(string userId, string? hayvanAdi = null, int? evcilHayvanId = null);

        Task<bool> EvcilHayvanKullaniciyaAitMiAsync(string userId, int evcilHayvanId);

        Task<ServiceSonuc<RandevuDto>> RandevuOlusturAsync(
            string userId,
            int evcilHayvanId,
            int veterinerId,
            int hizmetId,
            DateTime tarih,
            TimeSpan baslangicSaati,
            string? sikayetNotu = null);

        Task<List<HizmetRaporDto>> GetHizmetRaporuAsync();
    }
}
