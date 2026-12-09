using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data
{
    // Uygulamanin veritabani baglami.
    // IdentityDbContext sayesinde kullanici, rol vb. Identity tablolari da otomatik olusur.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Her DbSet veritabaninda bir tabloyu temsil eder
        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarinin yapilandirmasi icin once base metot cagrilmali
            base.OnModelCreating(builder);

            // Klinik (1) -> Hizmet (N)
            // Klinik silinirse hizmetleri de silinir
            builder.Entity<Hizmet>()
                .HasOne(h => h.Klinik)
                .WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);

            // Klinik (1) -> Veteriner (N)
            // Klinik silinirse veterinerleri de silinir
            builder.Entity<Veteriner>()
                .HasOne(v => v.Klinik)
                .WithMany(k => k.Veterinerler)
                .HasForeignKey(v => v.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);

            // ApplicationUser (1) -> Veteriner (1)
            // Kullanici hesabi silinirse veteriner kaydi kalir, sadece baglanti kopar
            builder.Entity<Veteriner>()
                .HasOne(v => v.ApplicationUser)
                .WithOne(u => u.VeterinerProfili)
                .HasForeignKey<Veteriner>(v => v.ApplicationUserId)
                .OnDelete(DeleteBehavior.SetNull);

            // ApplicationUser (1) -> EvcilHayvan (N)
            // Hayvan sahibi silinirse hayvanlari da silinir
            builder.Entity<EvcilHayvan>()
                .HasOne(e => e.Sahip)
                .WithMany(u => u.EvcilHayvanlar)
                .HasForeignKey(e => e.SahipId)
                .OnDelete(DeleteBehavior.Cascade);

            // EvcilHayvan (1) -> AsiKaydi (N)
            // Hayvan silinirse asi kayitlari da silinir
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.EvcilHayvan)
                .WithMany(e => e.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // ---- Randevu tablosu: 3 farkli iliski ----
            // Randevu birden fazla tabloya bagli oldugu icin coklu cascade yollari
            // olusmamasi adina hepsinde Restrict kullaniyoruz.
            // Yani randevusu olan bir hayvan, veteriner veya hizmet dogrudan silinemez.

            // EvcilHayvan (1) -> Randevu (N)
            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany(e => e.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            // Veteriner (1) -> Randevu (N)
            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Hizmet (1) -> Randevu (N)
            // Hizmet sinifinda Randevular listesi olmadigi icin WithMany() bos birakildi
            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
