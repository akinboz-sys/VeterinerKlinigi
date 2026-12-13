using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Herkese açık "Hekimlerimiz" sayfası. Sayfa yalnızca filtre seçeneklerini doldurur;
/// hekim listesi tarayıcıda jQuery ile REST API'den (GET /api/veterinerler) alınır.
/// </summary>
public class HekimlerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Uzmanliklar = await db.Uzmanliklar.AsNoTracking().OrderBy(u => u.Ad).Select(u => u.Ad).ToListAsync();
        ViewBag.Hizmetler = await db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Ad).ToListAsync();
        return View();
    }
}
