using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

/// <summary>Üyenin randevu alması, randevularını görmesi ve iptal etmesi.</summary>
[Authorize(Roles = Roller.Uye)]
public class RandevularController(
    RandevuServisi randevular,
    EvcilHayvanServisi hayvanlar,
    ApplicationDbContext db) : Controller
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var liste = await randevular.SahibinRandevulariAsync(KullaniciId);
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Al(int? hayvanId, int? hizmetId)
    {
        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = hayvanId,
            HizmetId = hizmetId,
            Tarih = DateOnly.FromDateTime(DateTime.Today)
        };
        await SecenekleriDoldurAsync(model);

        if (model.Hayvanlar.Count == 0)
        {
            TempData["Hata"] = "Randevu almak için önce bir evcil hayvan ekleyin.";
            return RedirectToAction("Ekle", "EvcilHayvanlar");
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            var baslangic = model.Tarih!.Value.ToDateTime(model.Saat!.Value);
            var sonuc = await randevular.RandevuOlusturAsync(
                KullaniciId, model.EvcilHayvanId!.Value, model.HizmetId!.Value, model.VeterinerId!.Value, baslangic, model.SahipNotu);

            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = $"Randevu talebiniz alındı ({baslangic:d MMMM yyyy HH:mm}). Hekim onayladığında durumu 'Onaylandı' olacak.";
                return RedirectToAction(nameof(Index));
            }

            // Çakışma veya müsaitlik sorunu: nedeni kullanıcıya gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji!);
        }

        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    /// <summary>
    /// Randevu sayfasındaki jQuery kodunun çağırdığı uç: seçilen hizmet ve gün için boş hekim/saatler (JSON).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var saatler = await randevular.UygunSaatleriGetirAsync(hizmetId, tarih);
        var hekimler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new
            {
                veterinerId = g.Key.VeterinerId,
                veterinerAdi = g.Key.VeterinerAdi,
                saatler = g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()
            });
        return Json(hekimler);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevular.SahipIptalEtAsync(id, KullaniciId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = $"{sonuc.Deger!.EvcilHayvan?.Ad} için {sonuc.Deger.BaslangicZamani:d MMMM HH:mm} randevusu iptal edildi.";
        else
            TempData["Hata"] = sonuc.HataMesaji;

        return RedirectToAction(nameof(Index));
    }

    private async Task SecenekleriDoldurAsync(RandevuAlViewModel model)
    {
        model.Hayvanlar = await hayvanlar.SahibinHayvanlariAsync(KullaniciId);
        // Yalnızca en az bir hekimin verdiği aktif hizmetler listelenir.
        model.Hizmetler = await db.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif && h.Veterinerler.Any())
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }
}
