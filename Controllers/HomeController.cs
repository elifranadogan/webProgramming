using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;

namespace VeterinerKlinikSistemi.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.KlinikSayisi = await _context.Klinikler.CountAsync();
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
        ViewBag.EvcilHayvanSayisi = await _context.EvcilHayvanlar.CountAsync();
        ViewBag.RandevuSayisi = await _context.Randevular.CountAsync();
        return View();
    }
}
