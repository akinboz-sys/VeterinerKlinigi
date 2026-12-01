using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>Veteriner uzmanlık alanlarının yönetimi (CRUD).</summary>
public class UzmanliklarController(ApplicationDbContext db) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var uzmanliklar = await db.Uzmanliklar.AsNoTracking()
            .Include(u => u.Veterinerler).ThenInclude(v => v.Kullanici)
            .OrderBy(u => u.Ad)
            .ToListAsync();
        return View(uzmanliklar);
    }

    [HttpGet]
    public IActionResult Ekle() => View(new Uzmanlik());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Uzmanlik model)
    {
        await AyniAdKontroluAsync(model);
        if (!ModelState.IsValid)
            return View(model);

        db.Uzmanliklar.Add(new Uzmanlik { Ad = model.Ad.Trim() });
        await db.SaveChangesAsync();

        BasariMesaji($"'{model.Ad}' uzmanlık alanı eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var uzmanlik = await db.Uzmanliklar.FindAsync(id);
        return uzmanlik is null ? NotFound() : View(uzmanlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Uzmanlik model)
    {
        var uzmanlik = await db.Uzmanliklar.FindAsync(id);
        if (uzmanlik is null)
            return NotFound();

        model.Id = id;
        await AyniAdKontroluAsync(model);
        if (!ModelState.IsValid)
            return View(model);

        uzmanlik.Ad = model.Ad.Trim();
        await db.SaveChangesAsync();

        BasariMesaji($"Uzmanlık alanı '{uzmanlik.Ad}' olarak güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var uzmanlik = await db.Uzmanliklar.AsNoTracking()
            .Include(u => u.Veterinerler).ThenInclude(v => v.Kullanici)
            .FirstOrDefaultAsync(u => u.Id == id);
        return uzmanlik is null ? NotFound() : View(uzmanlik);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var uzmanlik = await db.Uzmanliklar.FindAsync(id);
        if (uzmanlik is null)
            return NotFound();

        // Hekimlerle olan bağlantılar (ara tablo kayıtları) EF Core tarafından otomatik silinir.
        db.Uzmanliklar.Remove(uzmanlik);
        await db.SaveChangesAsync();

        BasariMesaji($"'{uzmanlik.Ad}' uzmanlık alanı silindi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task AyniAdKontroluAsync(Uzmanlik model)
    {
        var ad = model.Ad?.Trim() ?? string.Empty;
        if (await db.Uzmanliklar.AnyAsync(u => u.Ad == ad && u.Id != model.Id))
            ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık alanı zaten kayıtlı.");
    }
}
