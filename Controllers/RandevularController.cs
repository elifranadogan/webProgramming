using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly KlinikIsServisi _isServisi;

    public RandevularController(ApplicationDbContext context, KlinikIsServisi isServisi)
    {
        _context = context;
        _isServisi = isServisi;
    }

    private string? AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminMi => User.IsInRole("Admin");
    private bool VeterinerMi => User.IsInRole("Veteriner");

    private async Task<bool> RandevuErisimYetkisiVarMiAsync(Randevu randevu)
    {
        if (AdminMi) return true;

        var kullaniciId = AktifKullaniciId;
        if (string.IsNullOrEmpty(kullaniciId)) return false;

        if (VeterinerMi)
        {
            var vetId = await _context.Veterinerler
                .Where(v => v.UygulamaKullaniciId == kullaniciId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();

            if (vetId.HasValue && randevu.VeterinerId == vetId.Value)
                return true;
        }

        return randevu.EvcilHayvan?.SahipKullaniciId == kullaniciId;
    }

    public async Task<IActionResult> Index()
    {
        IQueryable<Randevu> sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner);

        if (!AdminMi)
        {
            var kullaniciId = AktifKullaniciId ?? string.Empty;
            if (VeterinerMi)
            {
                var vetId = await _context.Veterinerler
                    .Where(v => v.UygulamaKullaniciId == kullaniciId)
                    .Select(v => (int?)v.Id)
                    .FirstOrDefaultAsync();

                sorgu = vetId.HasValue
                    ? sorgu.Where(r => r.VeterinerId == vetId.Value || r.EvcilHayvan!.SahipKullaniciId == kullaniciId)
                    : sorgu.Where(r => r.EvcilHayvan!.SahipKullaniciId == kullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipKullaniciId == kullaniciId);
            }
        }

        var liste = await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();
        if (!await RandevuErisimYetkisiVarMiAsync(randevu)) return Forbid();

        return View(randevu);
    }

    public async Task<IActionResult> Create()
    {
        await FormListeleriniYukleAsync();
        return View(new Randevu { BaslangicZamani = DateTime.Today.AddDays(1).AddHours(10) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Randevu randevu)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(randevu.EvcilHayvanId);
        if (hayvan == null)
        {
            ModelState.AddModelError(nameof(randevu.EvcilHayvanId), "Geçersiz evcil hayvan seçimi.");
        }
        else if (!AdminMi && hayvan.SahipKullaniciId != AktifKullaniciId)
        {
            return Forbid();
        }

        var kontrol = await _isServisi.RandevuUygunlugunuKontrolEtAsync(
            randevu.VeterinerId,
            randevu.HizmetId,
            randevu.BaslangicZamani);

        if (!kontrol.UygunMu)
        {
            ModelState.AddModelError(string.Empty, kontrol.Mesaj);
        }

        if (!ModelState.IsValid)
        {
            await FormListeleriniYukleAsync(randevu.EvcilHayvanId, randevu.HizmetId, randevu.VeterinerId);
            return View(randevu);
        }

        randevu.SureDakika = kontrol.SureDakika;
        randevu.Ucret = kontrol.Ucret;
        randevu.Durum = RandevuDurumu.Bekliyor;
        randevu.MuayeneNotu = null;

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu durum, string? muayeneNotu)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        if (!AdminMi && VeterinerMi)
        {
            var vetId = await _context.Veterinerler
                .Where(v => v.UygulamaKullaniciId == AktifKullaniciId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();

            if (!vetId.HasValue || randevu.VeterinerId != vetId.Value)
            {
                return Forbid();
            }
        }

        randevu.Durum = durum;
        if (!string.IsNullOrWhiteSpace(muayeneNotu))
        {
            randevu.MuayeneNotu = muayeneNotu.Trim();
        }

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Randevu durumu ve muayene notu güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();
        if (!await RandevuErisimYetkisiVarMiAsync(randevu)) return Forbid();

        return View(randevu);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();
        if (!await RandevuErisimYetkisiVarMiAsync(randevu)) return Forbid();

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Randevu kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FormListeleriniYukleAsync(int? seciliHayvanId = null, int? seciliHizmetId = null, int? seciliVeterinerId = null)
    {
        IQueryable<EvcilHayvan> hayvanSorgu = _context.EvcilHayvanlar;
        if (!AdminMi)
        {
            hayvanSorgu = hayvanSorgu.Where(e => e.SahipKullaniciId == AktifKullaniciId);
        }

        ViewBag.EvcilHayvanlar = new SelectList(
            await hayvanSorgu.OrderBy(e => e.Ad).ToListAsync(),
            "Id",
            "Ad",
            seciliHayvanId);

        ViewBag.Hizmetler = new SelectList(
            await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync(),
            "Id",
            "Ad",
            seciliHizmetId);

        ViewBag.Veterinerler = new SelectList(
            await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(),
            "Id",
            "AdSoyad",
            seciliVeterinerId);
    }
}
