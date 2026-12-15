// Veritabanı ile konuşan sınıf. Her DbSet bir tabloya karşılık gelir.
// IdentityDbContext'ten türediği için kullanıcı, rol vb. Identity tabloları da otomatik oluşur.
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public class UygulamaDbContext : IdentityDbContext<Kullanici>
    {
        public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options)
        {
        }

        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<MusaitlikSaati> MusaitlikSaatleri { get; set; }
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }
        public DbSet<AcilUyari> AcilUyarilar { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarının ayarları için önce base çağrılmalı
            base.OnModelCreating(builder);

            // Para alanları: SQLite'ın kendine ait decimal tipi yok, bu ayar orada bir şey değiştirmez.
            // Yine de yazıyoruz ki ileride SQL Server'a geçilirse "toplam 10 hane, virgülden sonra 2 hane" olsun.
            builder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
            builder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
            builder.Entity<EvcilHayvan>().Property(h => h.Kilo).HasPrecision(6, 2);

            // Bir kullanıcı hesabı en fazla bir hekime bağlanabilir (bire-bir ilişki)
            builder.Entity<Veteriner>()
                .HasOne(v => v.Kullanici)
                .WithOne()
                .HasForeignKey<Veteriner>(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);

            // Randevusu olan hizmet veya hekim silinemesin; geçmiş randevular ve raporlar bozulmasın.
            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .OnDelete(DeleteBehavior.Restrict);

            // MCP anahtarıyla kullanıcı aranır (McpAnahtarMiddleware): iki kişi aynı anahtara sahip olamasın,
            // arama da hızlı olsun. Anahtarı olmayanlar (NULL) birden fazla olabilir; SQLite benzersizlikte NULL'ları saymaz.
            builder.Entity<Kullanici>()
                .HasIndex(k => k.McpAnahtari)
                .IsUnique();

            // Uyarıyı gören kullanıcı silinirse uyarı kaydı silinmesin, sadece "kim gördü" bilgisi boşalsın
            builder.Entity<AcilUyari>()
                .HasOne(u => u.GorenKullanici)
                .WithMany()
                .HasForeignKey(u => u.GorenKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);

            // Not: Veteriner <-> Hizmet çoka-çok ilişkisi için ayar yazmıyoruz.
            // İki tarafta da List<> olduğu için EF Core "HizmetVeteriner" ara tablosunu kendisi oluşturur.
        }
    }
}
