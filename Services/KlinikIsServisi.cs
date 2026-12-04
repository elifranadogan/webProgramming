using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Services;

public record RandevuKontrolSonucu(
    bool UygunMu,
    string Mesaj,
    int SureDakika = 0,
    decimal Ucret = 0m
);

public class KlinikIsServisi
{
    private readonly ApplicationDbContext _context;

    public KlinikIsServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RandevuKontrolSonucu> RandevuUygunlugunuKontrolEtAsync(
        int veterinerId,
        int hizmetId,
        DateTime baslangicZamani,
        int? haricTutulanRandevuId = null)
    {
        if (baslangicZamani <= DateTime.Now)
        {
            return new RandevuKontrolSonucu(false, "Randevu başlangıç zamanı gelecekte olmalıdır.");
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner == null || veteriner.Klinik == null)
        {
            return new RandevuKontrolSonucu(false, "Seçilen veteriner hekim veya klinik bulunamadı.");
        }

        var hizmet = await _context.Hizmetler
            .FirstOrDefaultAsync(h => h.Id == hizmetId && h.KlinikId == veteriner.KlinikId);

        if (hizmet == null)
        {
            return new RandevuKontrolSonucu(false, "Seçilen hizmet bu kliniğe ait değil veya bulunamadı.");
        }

        var bitisZamani = baslangicZamani.AddMinutes(hizmet.SureDakika);
        var basSaat = baslangicZamani.TimeOfDay;
        var bitSaat = bitisZamani.TimeOfDay;

        if (bitisZamani.Date != baslangicZamani.Date)
        {
            return new RandevuKontrolSonucu(false, "Randevu aynı gün içinde tamamlanmalıdır.");
        }

        if (basSaat < veteriner.Klinik.AcilisSaati || bitSaat > veteriner.Klinik.KapanisSaati)
        {
            return new RandevuKontrolSonucu(
                false,
                $"Seçilen saat klinik çalışma saatleri ({veteriner.Klinik.AcilisSaati:hh\\:mm} - {veteriner.Klinik.KapanisSaati:hh\\:mm}) dışındadır.");
        }

        if (basSaat < veteriner.MesaiBaslangic || bitSaat > veteriner.MesaiBitis)
        {
            return new RandevuKontrolSonucu(
                false,
                $"Seçilen saat {veteriner.AdSoyad} mesai saatleri ({veteriner.MesaiBaslangic:hh\\:mm} - {veteriner.MesaiBitis:hh\\:mm}) dışındadır.");
        }

        var mevcutRandevular = await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId
                     && r.Durum != RandevuDurumu.Reddedildi
                     && r.BaslangicZamani.Date == baslangicZamani.Date
                     && (!haricTutulanRandevuId.HasValue || r.Id != haricTutulanRandevuId.Value))
            .ToListAsync();

        foreach (var r in mevcutRandevular)
        {
            var rBas = r.BaslangicZamani;
            var rBit = r.BaslangicZamani.AddMinutes(r.SureDakika);

            bool cakismaVar = baslangicZamani < rBit && bitisZamani > rBas;
            if (cakismaVar)
            {
                return new RandevuKontrolSonucu(
                    false,
                    $"Bu saat aralığında {veteriner.AdSoyad} için başka bir randevu ({rBas:HH:mm} - {rBit:HH:mm}) bulunuyor.");
            }
        }

        return new RandevuKontrolSonucu(
            true,
            "Randevu saati uygun.",
            hizmet.SureDakika,
            hizmet.Ucret
        );
    }

    public async Task<string> EvcilHayvanAsiOzetiOlusturAsync(int evcilHayvanId)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan == null)
        {
            return "Evcil hayvan kaydı bulunamadı.";
        }

        if (hayvan.AsiKayitlari.Count == 0)
        {
            return $"{hayvan.Ad} ({hayvan.Tur}) için kayıtlı aşı bulunmuyor.";
        }

        var gecikmisler = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date < DateTime.Today)
            .ToList();

        var yaklasanlar = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue
                     && a.SonrakiDozTarihi.Value.Date >= DateTime.Today
                     && a.SonrakiDozTarihi.Value.Date <= DateTime.Today.AddDays(30))
            .ToList();

        return $"{hayvan.Ad}: Toplam {hayvan.AsiKayitlari.Count} aşı kaydı, {gecikmisler.Count} gecikmiş doz, 30 gün içinde {yaklasanlar.Count} yaklaşan doz var.";
    }
}
