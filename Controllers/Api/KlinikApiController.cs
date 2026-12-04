using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

public record HizmetDto(int Id, int KlinikId, string KlinikAdi, string Ad, int SureDakika, decimal Ucret);
public record VeterinerDto(int Id, int KlinikId, string KlinikAdi, string AdSoyad, string UzmanlikAlani, string MesaiAraligi);
public record RandevuKontrolIstegi(int VeterinerId, int HizmetId, DateTime BaslangicZamani);
public record ApiRandevuOlusturIstegi(int EvcilHayvanId, int VeterinerId, int HizmetId, DateTime BaslangicZamani);
public record HizmetCiroRaporDto(int HizmetId, string HizmetAdi, int RandevuSayisi, decimal ToplamCiro);

[ApiController]
[Route("api/klinik")]
public class KlinikApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly KlinikIsServisi _isServisi;

    public KlinikApiController(ApplicationDbContext context, KlinikIsServisi isServisi)
    {
        _context = context;
        _isServisi = isServisi;
    }

    [HttpGet("hizmetler")]
    public async Task<ActionResult<IEnumerable<HizmetDto>>> HizmetleriGetir()
    {
        var liste = await _context.Hizmetler
            .Include(h => h.Klinik)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(
                h.Id,
                h.KlinikId,
                h.Klinik != null ? h.Klinik.Ad : string.Empty,
                h.Ad,
                h.SureDakika,
                h.Ucret))
            .ToListAsync();

        return Ok(liste);
    }

    [HttpGet("veterinerler")]
    public async Task<ActionResult<IEnumerable<VeterinerDto>>> VeterinerleriGetir()
    {
        var liste = await _context.Veterinerler
            .Include(v => v.Klinik)
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.KlinikId,
                v.Klinik != null ? v.Klinik.Ad : string.Empty,
                v.AdSoyad,
                v.UzmanlikAlani,
                $"{v.MesaiBaslangic:hh\\:mm} - {v.MesaiBitis:hh\\:mm}"))
            .ToListAsync();

        return Ok(liste);
    }

    [HttpGet("uygun-veterinerler")]
    public async Task<IActionResult> UygunVeterinerleriGetir([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
    {
        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
        {
            return NotFound(new { mesaj = "Hizmet bulunamadı." });
        }

        var kontrolTarihi = tarih.TimeOfDay == TimeSpan.Zero
            ? tarih.Date.AddHours(10)
            : tarih;

        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Where(v => v.KlinikId == hizmet.KlinikId)
            .ToListAsync();

        var uygunListe = new List<object>();
        foreach (var v in veterinerler)
        {
            var sonuc = await _isServisi.RandevuUygunlugunuKontrolEtAsync(v.Id, hizmet.Id, kontrolTarihi);
            if (sonuc.UygunMu)
            {
                uygunListe.Add(new
                {
                    v.Id,
                    v.AdSoyad,
                    v.UzmanlikAlani,
                    KlinikAdi = v.Klinik?.Ad ?? string.Empty,
                    KontrolZamani = kontrolTarihi,
                    sonuc.SureDakika,
                    sonuc.Ucret
                });
            }
        }

        return Ok(uygunListe);
    }

    [HttpGet("evcil-hayvan/{id:int}/asi-takvimi")]
    public async Task<IActionResult> AsiTakvimiGetir(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan == null)
        {
            return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });
        }

        var bugun = DateTime.Today;
        var gecmisAsilar = hayvan.AsiKayitlari
            .Where(a => a.YapildigiTarih.Date <= bugun)
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new { a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.Notlar })
            .ToList();

        var yaklasanDozlar = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new
            {
                a.Id,
                a.AsiAdi,
                a.SonrakiDozTarihi,
                GecikmisMi = a.SonrakiDozTarihi!.Value.Date < bugun
            })
            .ToList();

        return Ok(new
        {
            hayvan.Id,
            hayvan.Ad,
            hayvan.Tur,
            GecmisAsilar = gecmisAsilar,
            YaklasanDozlar = yaklasanDozlar
        });
    }

    [HttpGet("rapor/hizmet-ciro")]
    public async Task<ActionResult<IEnumerable<HizmetCiroRaporDto>>> HizmetCiroRaporu()
    {
        var rapor = await _context.Randevular
            .Include(r => r.Hizmet)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Hizmet != null)
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
            .Select(g => new HizmetCiroRaporDto(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Count(),
                g.Sum(x => x.Ucret)))
            .OrderByDescending(x => x.ToplamCiro)
            .ToListAsync();

        return Ok(rapor);
    }

    [HttpPost("musaitlik-kontrol")]
    public async Task<ActionResult<RandevuKontrolSonucu>> MusaitlikKontrolEt([FromBody] RandevuKontrolIstegi istek)
    {
        if (istek.VeterinerId <= 0 || istek.HizmetId <= 0)
        {
            return BadRequest(new { mesaj = "VeterinerId ve HizmetId pozitif olmalıdır." });
        }

        var sonuc = await _isServisi.RandevuUygunlugunuKontrolEtAsync(
            istek.VeterinerId,
            istek.HizmetId,
            istek.BaslangicZamani);

        return Ok(sonuc);
    }

    [HttpPost("randevu-olustur")]
    public async Task<IActionResult> RandevuOlustur([FromBody] ApiRandevuOlusturIstegi istek)
    {
        var hayvanVarMi = await _context.EvcilHayvanlar.AnyAsync(e => e.Id == istek.EvcilHayvanId);
        if (!hayvanVarMi)
        {
            return BadRequest(new { basarili = false, mesaj = "Geçersiz evcil hayvan ID." });
        }

        var kontrol = await _isServisi.RandevuUygunlugunuKontrolEtAsync(
            istek.VeterinerId,
            istek.HizmetId,
            istek.BaslangicZamani);

        if (!kontrol.UygunMu)
        {
            return Conflict(new { basarili = false, mesaj = kontrol.Mesaj });
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            VeterinerId = istek.VeterinerId,
            HizmetId = istek.HizmetId,
            BaslangicZamani = istek.BaslangicZamani,
            SureDakika = kontrol.SureDakika,
            Ucret = kontrol.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(HizmetleriGetir), new { id = randevu.Id }, new
        {
            basarili = true,
            randevuId = randevu.Id,
            sureDakika = randevu.SureDakika,
            ucret = randevu.Ucret,
            durum = randevu.Durum.ToString()
        });
    }
}
