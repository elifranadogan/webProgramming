using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class KliniklerController : Controller
{
    private readonly ApplicationDbContext _context;

    public KliniklerController(ApplicationDbContext context)
    {
        _context = context;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var klinikler = await _context.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .ToListAsync();
        return View(klinikler);
    }

    public IActionResult Create()
    {
        return View(new Klinik());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Klinik klinik)
    {
        if (klinik.KapanisSaati <= klinik.AcilisSaati)
        {
            ModelState.AddModelError(nameof(klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        _context.Klinikler.Add(klinik);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Klinik klinik)
    {
        if (id != klinik.Id) return NotFound();

        if (klinik.KapanisSaati <= klinik.AcilisSaati)
        {
            ModelState.AddModelError(nameof(klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        _context.Update(klinik);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik != null)
        {
            _context.Klinikler.Remove(klinik);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
