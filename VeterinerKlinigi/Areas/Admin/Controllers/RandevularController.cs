using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Controllers;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Admin: tüm randevuları filtreleyerek görür, onaylar/reddeder (temel sınıftan),
/// randevunun hekimini ve saatini değiştirir veya randevuyu siler.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RandevularController(RandevuServisi randevular, ApplicationDbContext db)
    : RandevuYonetimiControllerBase(randevular)
{
    public async Task<IActionResult> Index(RandevuDurumu? durum, int? veterinerId, DateOnly? tarih)
    {
        var model = new RandevuListesiViewModel
        {
            Durum = durum,
            VeterinerId = veterinerId,
            Tarih = tarih,
            Randevular = await Randevular.YonetimRandevulariAsync(Kullanici, durum, veterinerId, tarih),
            Veterinerler = await db.Veterinerler.AsNoTracking()
                .Include(v => v.Kullanici)
                .OrderBy(v => v.Kullanici!.AdSoyad)
                .ToListAsync()
        };
        return View(model);
    }

    // ---------------- Düzenle ----------------

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await Randevular.YonetilebilirRandevuAsync(id, Kullanici);
        if (randevu is null)
            return NotFound();
        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
        {
            TempData["Hata"] = $"Yalnızca bekleyen veya onaylanmış randevular düzenlenebilir (şu anki durum: {randevu.Durum.Ad()}).";
            return RedirectToAction(nameof(Index));
        }

        var model = new RandevuDuzenleViewModel
        {
            Randevu = randevu,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Saat = TimeOnly.FromDateTime(randevu.BaslangicZamani),
            SahipNotu = randevu.SahipNotu
        };
        await HekimleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuDuzenleViewModel model)
    {
        var randevu = await Randevular.YonetilebilirRandevuAsync(id, Kullanici);
        if (randevu is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            // Çakışma ve müsaitlik kuralları, randevu oluşturmadaki ile aynı servis metodunda kontrol edilir.
            var sonuc = await Randevular.GuncelleAsync(
                id, model.VeterinerId!.Value, model.Tarih!.Value.ToDateTime(model.Saat!.Value), model.SahipNotu);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = $"{randevu.EvcilHayvan?.Ad} randevusu {sonuc.Deger!.BaslangicZamani:d MMMM yyyy HH:mm} olarak güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji!);
        }

        model.Randevu = randevu;
        await HekimleriDoldurAsync(model);
        return View(model);
    }

    // ---------------- Sil ----------------

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await Randevular.YonetilebilirRandevuAsync(id, Kullanici);
        return randevu is null ? NotFound() : View(randevu);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await Randevular.SilAsync(id);
        if (!sonuc.Basarili)
            return NotFound();

        TempData["Mesaj"] = $"{sonuc.Deger!.EvcilHayvan?.Ad} – {sonuc.Deger.BaslangicZamani:d MMMM HH:mm} randevusu silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Hekim listesinde yalnızca randevudaki hizmeti verebilen hekimler gösterilir.</summary>
    private async Task HekimleriDoldurAsync(RandevuDuzenleViewModel model)
    {
        model.Veterinerler = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Where(v => v.Hizmetler.Any(h => h.Id == model.Randevu.HizmetId))
            .OrderBy(v => v.Kullanici!.AdSoyad)
            .ToListAsync();
    }
}
