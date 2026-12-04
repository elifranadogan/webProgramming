using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize]
public class EvcilHayvanlarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly KlinikIsServisi _isServisi;
    private readonly IWebHostEnvironment _env;
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];

    public EvcilHayvanlarController(ApplicationDbContext context, KlinikIsServisi isServisi, IWebHostEnvironment env)
    {
        _context = context;
        _isServisi = isServisi;
        _env = env;
    }

    private string? AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminVeyaVeterinerMi => User.IsInRole("Admin") || User.IsInRole("Veteriner");

    private bool SahibiVeyaYetkiliMi(EvcilHayvan hayvan)
    {
        if (AdminVeyaVeterinerMi) return true;
        return !string.IsNullOrEmpty(AktifKullaniciId) && hayvan.SahipKullaniciId == AktifKullaniciId;
    }

    public async Task<IActionResult> Index()
    {
        IQueryable<EvcilHayvan> sorgu = _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari);

        if (!AdminVeyaVeterinerMi)
        {
            sorgu = sorgu.Where(e => e.SahipKullaniciId == AktifKullaniciId);
        }

        var liste = await sorgu.OrderBy(e => e.Ad).ToListAsync();
        var ozetler = new Dictionary<int, string>();

        foreach (var item in liste)
        {
            ozetler[item.Id] = await _isServisi.EvcilHayvanAsiOzetiOlusturAsync(item.Id);
        }

        ViewBag.AsiOzetleri = ozetler;
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
            .Include(e => e.Randevular.OrderByDescending(r => r.BaslangicZamani))
                .ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular)
                .ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan == null) return NotFound();
        if (!SahibiVeyaYetkiliMi(hayvan)) return Forbid();

        ViewBag.AsiOzeti = await _isServisi.EvcilHayvanAsiOzetiOlusturAsync(hayvan.Id);
        return View(hayvan);
    }

    public IActionResult Create()
    {
        return View(new EvcilHayvan { DogumTarihi = DateTime.Today.AddYears(-1), Kilo = 4.0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvcilHayvan hayvan, IFormFile? fotograf)
    {
        ModelState.Remove(nameof(EvcilHayvan.SahipKullaniciId));

        if (hayvan.DogumTarihi > DateTime.Today)
        {
            ModelState.AddModelError(nameof(hayvan.DogumTarihi), "Doğum tarihi bugünden büyük olamaz.");
        }

        if (!ModelState.IsValid)
        {
            return View(hayvan);
        }

        hayvan.SahipKullaniciId = AktifKullaniciId ?? string.Empty;

        if (fotograf != null && fotograf.Length > 0)
        {
            var yol = await FotografKaydetAsync(fotograf);
            if (yol == null)
            {
                ModelState.AddModelError(nameof(hayvan.FotografYolu), "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");
                return View(hayvan);
            }
            hayvan.FotografYolu = yol;
        }

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();
        if (!SahibiVeyaYetkiliMi(hayvan)) return Forbid();

        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvan formModel, IFormFile? fotograf)
    {
        if (id != formModel.Id) return NotFound();

        var mevcut = await _context.EvcilHayvanlar.FindAsync(id);
        if (mevcut == null) return NotFound();
        if (!SahibiVeyaYetkiliMi(mevcut)) return Forbid();

        ModelState.Remove(nameof(EvcilHayvan.SahipKullaniciId));

        if (formModel.DogumTarihi > DateTime.Today)
        {
            ModelState.AddModelError(nameof(formModel.DogumTarihi), "Doğum tarihi bugünden büyük olamaz.");
        }

        if (!ModelState.IsValid)
        {
            formModel.FotografYolu = mevcut.FotografYolu;
            return View(formModel);
        }

        mevcut.Ad = formModel.Ad;
        mevcut.Tur = formModel.Tur;
        mevcut.Irk = formModel.Irk;
        mevcut.DogumTarihi = formModel.DogumTarihi;
        mevcut.Kilo = formModel.Kilo;

        if (fotograf != null && fotograf.Length > 0)
        {
            var yol = await FotografKaydetAsync(fotograf);
            if (yol == null)
            {
                ModelState.AddModelError(nameof(formModel.FotografYolu), "Yalnızca .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");
                formModel.FotografYolu = mevcut.FotografYolu;
                return View(formModel);
            }
            mevcut.FotografYolu = yol;
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = mevcut.Id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();
        if (!SahibiVeyaYetkiliMi(hayvan)) return Forbid();

        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();
        if (!SahibiVeyaYetkiliMi(hayvan)) return Forbid();

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiEkle(int evcilHayvanId, string asiAdi, DateTime yapildigiTarih, DateTime? sonrakiDozTarihi, string? notlar)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
        if (hayvan == null) return NotFound();

        if (string.IsNullOrWhiteSpace(asiAdi))
        {
            TempData["Hata"] = "Aşı adı zorunludur.";
            return RedirectToAction(nameof(Details), new { id = evcilHayvanId });
        }

        if (sonrakiDozTarihi.HasValue && sonrakiDozTarihi.Value.Date < yapildigiTarih.Date)
        {
            TempData["Hata"] = "Sonraki doz tarihi, yapıldığı tarihten önce olamaz.";
            return RedirectToAction(nameof(Details), new { id = evcilHayvanId });
        }

        _context.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId,
            AsiAdi = asiAdi.Trim(),
            YapildigiTarih = yapildigiTarih.Date,
            SonrakiDozTarihi = sonrakiDozTarihi?.Date,
            Notlar = string.IsNullOrWhiteSpace(notlar) ? null : notlar.Trim()
        });

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Details), new { id = evcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiSil(int id)
    {
        var kayit = await _context.AsiKayitlari.FindAsync(id);
        if (kayit == null) return NotFound();

        var hayvanId = kayit.EvcilHayvanId;
        _context.AsiKayitlari.Remove(kayit);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Details), new { id = hayvanId });
    }

    private async Task<string?> FotografKaydetAsync(IFormFile fotograf)
    {
        var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti) || fotograf.Length > 5 * 1024 * 1024)
        {
            return null;
        }

        var klasor = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(klasor);

        var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
        var tamYol = Path.Combine(klasor, dosyaAdi);

        await using var stream = new FileStream(tamYol, FileMode.Create);
        await fotograf.CopyToAsync(stream);

        return $"/uploads/pets/{dosyaAdi}";
    }
}
