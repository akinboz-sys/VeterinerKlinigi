using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Her kullanıcıya en fazla bir veteriner kaydı bağlanabilir.
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithOne(k => k.Veteriner)
            .HasForeignKey<Veteriner>(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        // Çoka çok ilişkiler: ara tablolara Türkçe ad verilir.
        builder.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        builder.Entity<Uzmanlik>().HasIndex(u => u.Ad).IsUnique();

        // MCP anahtarıyla kullanıcı bulunurken kullanılır.
        builder.Entity<ApplicationUser>().HasIndex(k => k.McpAnahtarOzeti).IsUnique();

        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Enum'lar veritabanında okunabilir olsun diye metin olarak saklanır.
        builder.Entity<EvcilHayvan>().Property(e => e.Tur).HasConversion<string>().HasMaxLength(20);
        builder.Entity<Randevu>().Property(r => r.Durum).HasConversion<string>().HasMaxLength(20);

        // Geçmişte randevusu olan hekim veya hizmet silinemez.
        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Çakışma kontrolü hekim + tarih üzerinden sorgulandığı için indeks eklenir.
        builder.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
    }
}
