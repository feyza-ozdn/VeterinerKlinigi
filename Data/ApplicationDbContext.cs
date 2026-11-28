using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext(options)
{
    // Klinik ve hizmet tabloları
    public DbSet<Klinik> Klinikler { get; set; }
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri { get; set; }
    public DbSet<Hizmet> Hizmetler { get; set; }

    // Veteriner ve uzmanlık tabloları
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<Uzmanlik> Uzmanliklar { get; set; }
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklari { get; set; }
    public DbSet<VeterinerHizmet> VeterinerHizmetleri { get; set; }
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri { get; set; }

    // Hayvan ve sağlık kayıtları
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }

    // Randevu ve muayene kayıtları
    public DbSet<Randevu> Randevular { get; set; }
    public DbSet<MuayeneKaydi> MuayeneKayitlari { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Veteriner - Uzmanlık birleşik anahtarı
        builder.Entity<VeterinerUzmanlik>()
            .HasKey(x => new { x.VeterinerId, x.UzmanlikId });

        // Veteriner - Hizmet birleşik anahtarı
        builder.Entity<VeterinerHizmet>()
            .HasKey(x => new { x.VeterinerId, x.HizmetId });

        // Veteriner - Kullanıcı hesabı bire bir ilişkisi
        builder.Entity<Veteriner>()
            .HasOne(x => x.Kullanici)
            .WithOne()
            .HasForeignKey<Veteriner>(x => x.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Randevu - Muayene kaydı bire bir ilişkisi
        builder.Entity<MuayeneKaydi>()
            .HasOne(x => x.Randevu)
            .WithOne()
            .HasForeignKey<MuayeneKaydi>(x => x.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bir kliniğe aynı gün için tek çalışma saati kaydı
        builder.Entity<KlinikCalismaSaati>()
            .HasIndex(x => new { x.KlinikId, x.Gun })
            .IsUnique();

        // Uzmanlık adlarının tekrarını önleme
        builder.Entity<Uzmanlik>()
            .HasIndex(x => x.Ad)
            .IsUnique();

        // Randevu geçmişinin korunması
        builder.Entity<Randevu>()
            .HasOne(x => x.Veteriner)
            .WithMany()
            .HasForeignKey(x => x.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(x => x.Hizmet)
            .WithMany()
            .HasForeignKey(x => x.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(x => x.EvcilHayvan)
            .WithMany()
            .HasForeignKey(x => x.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        // Kullanıcının hayvan kayıtlarının korunması
        builder.Entity<EvcilHayvan>()
            .HasOne(x => x.Sahip)
            .WithMany()
            .HasForeignKey(x => x.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevu sorgularını hızlandırmak için indeks
        builder.Entity<Randevu>()
            .HasIndex(x => new
            {
                x.VeterinerId,
                x.BaslangicZamani,
                x.BitisZamani
            });
    }
}