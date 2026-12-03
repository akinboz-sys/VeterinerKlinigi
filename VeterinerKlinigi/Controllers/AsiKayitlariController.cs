using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Üyenin kendi evcil hayvanlarına aşı kaydı eklemesi, düzenlemesi ve silmesi.
/// Liste, evcil hayvanın detay sayfasında gösterilir.
/// </summary>
[Authorize(Roles = Roller.Uye)]
public class AsiKayitlariController(EvcilHayvanServisi servis) : Controller
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await servis.SahibinHayvaniAsync(hayvanId, KullaniciId);
        if (hayvan is null)
            return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi
        {
            EvcilHayvanId = hayvanId,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int hayvanId, AsiKaydi model)
    {
        var hayvan = await servis.SahibinHayvaniAsync(hayvanId, KullaniciId);
        if (hayvan is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            model.EvcilHayvanId = hayvanId;
            return View(model);
        }

        await servis.AsiEkleAsync(hayvanId, KullaniciId, model);
        TempData["Mesaj"] = $"{hayvan.Ad} için {model.AsiAdi} kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = hayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var asi = await servis.SahibinAsiKaydiAsync(id, KullaniciId);
        if (asi is null)
            return NotFound();

        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydi model)
    {
        var asi = await servis.SahibinAsiKaydiAsync(id, KullaniciId);
        if (asi is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
            model.Id = id;
            model.EvcilHayvanId = asi.EvcilHayvanId;
            return View(model);
        }

        await servis.AsiGuncelleAsync(id, KullaniciId, model);
        TempData["Mesaj"] = $"{model.AsiAdi} kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var silinen = await servis.AsiSilAsync(id, KullaniciId);
        if (silinen is null)
            return NotFound();

        TempData["Mesaj"] = $"{silinen.AsiAdi} kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = silinen.EvcilHayvanId });
    }
}
