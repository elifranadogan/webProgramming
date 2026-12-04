using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinerlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Klinikler = new SelectList(await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
        return View(new Veteriner
        {
            MesaiBaslangic = new TimeSpan(9, 0, 0),
            MesaiBitis = new TimeSpan(18, 0, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Veteriner veteriner)
    {
        if (veteriner.MesaiBitis <= veteriner.MesaiBaslangic)
        {
            ModelState.AddModelError(nameof(veteriner.MesaiBitis), "Mesai bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();

        ViewBag.Klinikler = new SelectList(await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", veteriner.KlinikId);
        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Veteriner veteriner)
    {
        if (id != veteriner.Id) return NotFound();

        if (veteriner.MesaiBitis <= veteriner.MesaiBaslangic)
        {
            ModelState.AddModelError(nameof(veteriner.MesaiBitis), "Mesai bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        _context.Update(veteriner);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner != null)
        {
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
