using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>Kliniğin sunduğu hizmetlerin yönetimi (CRUD).</summary>
public class HizmetlerController(ApplicationDbContext db) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.AsNoTracking()
            .Include(h => h.Veterinerler).ThenInclude(v => v.Kullanici)
            .OrderByDescending(h => h.Aktif).ThenBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    [HttpGet]
    public IActionResult Ekle() => View(new Hizmet { SureDakika = 30 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Hizmet model)
    {
        await AyniAdKontroluAsync(model);
        if (!ModelState.IsValid)
            return View(model);

        db.Hizmetler.Add(new Hizmet
        {
            Ad = model.Ad.Trim(),
            Aciklama = model.Aciklama,
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            Aktif = model.Aktif
        });
        await db.SaveChangesAsync();

        BasariMesaji($"'{model.Ad}' hizmeti eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Hizmet model)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        model.Id = id;
        await AyniAdKontroluAsync(model);
        if (!ModelState.IsValid)
            return View(model);

        // Yalnızca formdaki alanlar güncellenir (overposting'e karşı).
        hizmet.Ad = model.Ad.Trim();
        hizmet.Aciklama = model.Aciklama;
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        hizmet.Aktif = model.Aktif;
        await db.SaveChangesAsync();

        BasariMesaji($"'{hizmet.Ad}' hizmeti güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
            return NotFound();

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        // Randevusu olan hizmet silinirse geçmiş kayıtlar bozulur; bunun yerine pasif yapılmalı.
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            HataMesaji($"'{hizmet.Ad}' hizmetine ait randevular olduğu için silinemez. Hizmeti pasif yapabilirsiniz.");
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();

        BasariMesaji($"'{hizmet.Ad}' hizmeti silindi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task AyniAdKontroluAsync(Hizmet model)
    {
        var ad = model.Ad?.Trim() ?? string.Empty;
        if (await db.Hizmetler.AnyAsync(h => h.Ad == ad && h.Id != model.Id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adla kayıtlı bir hizmet zaten var.");
    }
}
