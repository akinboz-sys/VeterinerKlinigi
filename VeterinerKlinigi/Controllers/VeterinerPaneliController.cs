using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Veteriner paneli: hekim yalnızca kendi randevularını görür, onaylar/reddeder
/// ve saati gelen randevuya muayene notu girerek randevuyu tamamlar.
/// </summary>
[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPaneliController(RandevuServisi randevular, ApplicationDbContext db)
    : RandevuYonetimiControllerBase(randevular)
{
    public async Task<IActionResult> Index()
    {
        // Servis, veteriner için yalnızca kendi randevularını döndürür.
        var tumu = await Randevular.YonetimRandevulariAsync(Kullanici);
        return View(tumu);
    }

    [HttpGet]
    public async Task<IActionResult> Muayene(int id)
    {
        var randevu = await Randevular.YonetilebilirRandevuAsync(id, Kullanici);
        if (randevu is null)
            return NotFound();

        await GecmisMuayeneleriYukleAsync(randevu);
        return View(new MuayeneViewModel { Randevu = randevu, MuayeneNotu = randevu.MuayeneNotu });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Muayene(int id, [Bind(nameof(MuayeneViewModel.MuayeneNotu))] MuayeneViewModel model)
    {
        var randevu = await Randevular.YonetilebilirRandevuAsync(id, Kullanici);
        if (randevu is null)
            return NotFound();

        ModelState.Remove(nameof(MuayeneViewModel.Randevu));
        if (ModelState.IsValid)
        {
            var sonuc = await Randevular.MuayeneNotuKaydetAsync(id, Kullanici.Id, model.MuayeneNotu);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = $"{randevu.EvcilHayvan?.Ad} muayene notu kaydedildi; randevu tamamlandı.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji!);
        }

        model.Randevu = randevu;
        await GecmisMuayeneleriYukleAsync(randevu);
        return View(model);
    }

    /// <summary>Hekime, aynı hayvanın önceki tamamlanmış muayenelerini de gösterir.</summary>
    private async Task GecmisMuayeneleriYukleAsync(Randevu randevu)
    {
        ViewBag.GecmisMuayeneler = await db.Randevular.AsNoTracking()
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
            .Where(r => r.EvcilHayvanId == randevu.EvcilHayvanId
                        && r.Id != randevu.Id
                        && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.BaslangicZamani)
            .Take(10)
            .ToListAsync();
    }
}
