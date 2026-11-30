using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;

namespace VeterinerKlinigi.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    /// <summary>Ana sayfa: klinik bilgisi, aktif hizmetler ve hekimler.</summary>
    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await db.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            Hizmetler = await db.Hizmetler.AsNoTracking()
                .Where(h => h.Aktif)
                .OrderBy(h => h.Ad)
                .ToListAsync(),
            Veterinerler = await db.Veterinerler.AsNoTracking()
                .Include(v => v.Kullanici)
                .Include(v => v.Uzmanliklar)
                .OrderBy(v => v.Kullanici!.AdSoyad)
                .ToListAsync()
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
