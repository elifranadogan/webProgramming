using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data;

public static class SeedVerileri
{
    public static async Task BaslatAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        string[] roller = ["Admin", "Veteriner", "Uye"];
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // Öğrenci numaranı NUMARAN yerine yaz (şifre: sau)
        var adminEmail = "b241210064@sakarya.edu.tr";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new UygulamaKullanicisi
            {
                UserName = adminEmail,
                Email = adminEmail,
                AdSoyad = "Sistem Yöneticisi",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(adminUser, "sau");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        var vetEmail = "vet1@klinik.local";
        var vetUser = await userManager.FindByEmailAsync(vetEmail);
        if (vetUser == null)
        {
            vetUser = new UygulamaKullanicisi
            {
                UserName = vetEmail,
                Email = vetEmail,
                AdSoyad = "Dr. Ahmet Kaya",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(vetUser, "vet123");
            await userManager.AddToRoleAsync(vetUser, "Veteriner");
        }

        var uyeEmail = "uye1@klinik.local";
        var uyeUser = await userManager.FindByEmailAsync(uyeEmail);
        if (uyeUser == null)
        {
            uyeUser = new UygulamaKullanicisi
            {
                UserName = uyeEmail,
                Email = uyeEmail,
                AdSoyad = "Ayşe Demir",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(uyeUser, "uye123");
            await userManager.AddToRoleAsync(uyeUser, "Uye");
        }

        if (!await context.Klinikler.AnyAsync())
        {
            var klinik = new Klinik
            {
                Ad = "Pati Dostu Veteriner Kliniği",
                Adres = "Serdivan / Sakarya",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };
            context.Klinikler.Add(klinik);
            await context.SaveChangesAsync();

            var muayene = new Hizmet
            {
                KlinikId = klinik.Id,
                Ad = "Genel Muayene",
                Aciklama = "Fiziksel kontrol ve genel sağlık değerlendirmesi",
                SureDakika = 30,
                Ucret = 750
            };
            var asi = new Hizmet
            {
                KlinikId = klinik.Id,
                Ad = "Aşı Uygulaması",
                Aciklama = "Koruyucu aşı uygulaması ve kayıt işlemi",
                SureDakika = 20,
                Ucret = 600
            };
            var dis = new Hizmet
            {
                KlinikId = klinik.Id,
                Ad = "Diş Temizliği",
                Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı",
                SureDakika = 60,
                Ucret = 1800
            };
            context.Hizmetler.AddRange(muayene, asi, dis);

            var veteriner = new Veteriner
            {
                KlinikId = klinik.Id,
                UygulamaKullaniciId = vetUser.Id,
                AdSoyad = "Dr. Ahmet Kaya",
                UzmanlikAlani = "Küçük Hayvan & İç Hastalıkları",
                MesaiBaslangic = new TimeSpan(9, 0, 0),
                MesaiBitis = new TimeSpan(18, 0, 0)
            };
            context.Veterinerler.Add(veteriner);
            await context.SaveChangesAsync();

            var pamuk = new EvcilHayvan
            {
                SahipKullaniciId = uyeUser.Id,
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = new DateTime(2024, 5, 10),
                Kilo = 4.2
            };
            context.EvcilHayvanlar.Add(pamuk);
            await context.SaveChangesAsync();

            context.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = pamuk.Id,
                AsiAdi = "Karma Aşı",
                YapildigiTarih = DateTime.Today.AddMonths(-6),
                SonrakiDozTarihi = DateTime.Today.AddDays(15),
                Notlar = "İlk doz sorunsuz uygulandı"
            });

            context.Randevular.Add(new Randevu
            {
                EvcilHayvanId = pamuk.Id,
                HizmetId = muayene.Id,
                VeterinerId = veteriner.Id,
                BaslangicZamani = DateTime.Today.AddDays(1).AddHours(10),
                SureDakika = muayene.SureDakika,
                Ucret = muayene.Ucret,
                Durum = RandevuDurumu.Bekliyor
            });

            await context.SaveChangesAsync();
        }
    }
}
