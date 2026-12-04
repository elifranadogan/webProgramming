using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data;

public class UygulamaKullanicisi : IdentityUser
{
    public string? AdSoyad { get; set; }
}

public class ApplicationDbContext : IdentityDbContext<UygulamaKullanicisi, IdentityRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Hizmet>()
            .Property(h => h.Ucret)
            .HasColumnType("decimal(10,2)");

        builder.Entity<Randevu>()
            .Property(r => r.Ucret)
            .HasColumnType("decimal(10,2)");

        builder.Entity<Klinik>()
            .HasMany(k => k.Hizmetler)
            .WithOne(h => h.Klinik)
            .HasForeignKey(h => h.KlinikId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Klinik>()
            .HasMany(k => k.Veterinerler)
            .WithOne(v => v.Klinik)
            .HasForeignKey(v => v.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<EvcilHayvan>()
            .HasMany(e => e.AsiKayitlari)
            .WithOne(a => a.EvcilHayvan)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<EvcilHayvan>()
            .HasMany(e => e.Randevular)
            .WithOne(r => r.EvcilHayvan)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Veteriner>()
            .HasMany(v => v.Randevular)
            .WithOne(r => r.Veteriner)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Hizmet>()
            .HasMany(h => h.Randevular)
            .WithOne(r => r.Hizmet)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
