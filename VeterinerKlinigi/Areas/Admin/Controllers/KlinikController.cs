using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>Klinik bilgilerinin (ad, iletişim, çalışma saatleri) düzenlenmesi. Sistemde tek klinik vardır.</summary>
public class KlinikController(ApplicationDbContext db) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Duzenle()
    {
        var klinik = await db.Klinikler.AsNoTracking().FirstOrDefaultAsync() ?? new Klinik();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(Klinik model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var klinik = await db.Klinikler.FirstOrDefaultAsync();
        if (klinik is null)
        {
            klinik = new Klinik();
            db.Klinikler.Add(klinik);
        }

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres;
        klinik.Telefon = model.Telefon;
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;
        await db.SaveChangesAsync();

        BasariMesaji("Klinik bilgileri kaydedildi.");
        return RedirectToAction(nameof(Duzenle));
    }
}
