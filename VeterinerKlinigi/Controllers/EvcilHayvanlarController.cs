using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Üyenin (hayvan sahibinin) kendi evcil hayvanlarını yönettiği sayfalar.
/// Tüm sorgular giriş yapan kullanıcının id'si ile servise gider; başkasının hayvanı için 404 döner.
/// </summary>
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanlarController(EvcilHayvanServisi servis, FotografServisi fotograflar) : Controller
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await servis.SahibinHayvanlariAsync(KullaniciId);
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await servis.SahibinHayvaniAsync(id, KullaniciId);
        if (hayvan is null)
            return NotFound();

        return View(new EvcilHayvanDetayViewModel
        {
            Hayvan = hayvan,
            AsiTakvimi = EvcilHayvanServisi.AsiTakvimiOlustur(hayvan, DateOnly.FromDateTime(DateTime.Today))
        });
    }

    [HttpGet]
    public IActionResult Ekle() => View(new EvcilHayvanFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var hayvan = FormdanHayvan(model);
        if (model.Fotograf is not null)
            hayvan.FotografYolu = await fotograflar.KaydetAsync(model.Fotograf);

        await servis.EkleAsync(hayvan, KullaniciId);

        TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await servis.SahibinHayvaniAsync(id, KullaniciId);
        if (hayvan is null)
            return NotFound();

        return View(new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        var mevcut = await servis.SahibinHayvaniAsync(id, KullaniciId);
        if (mevcut is null)
            return NotFound();

        model.Id = id;
        model.MevcutFotografYolu = mevcut.FotografYolu;
        if (!ModelState.IsValid)
            return View(model);

        var yeni = FormdanHayvan(model);
        yeni.FotografYolu = mevcut.FotografYolu;

        // Yeni fotoğraf yüklendiyse veya kaldırılması istendiyse eski dosya silinir.
        if (model.Fotograf is not null || model.FotografiKaldir)
        {
            fotograflar.Sil(mevcut.FotografYolu);
            yeni.FotografYolu = model.Fotograf is not null ? await fotograflar.KaydetAsync(model.Fotograf) : null;
        }

        await servis.GuncelleAsync(id, KullaniciId, yeni);

        TempData["Mesaj"] = $"{yeni.Ad} bilgileri güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await servis.SahibinHayvaniAsync(id, KullaniciId);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await servis.SahibinHayvaniAsync(id, KullaniciId);
        if (hayvan is null)
            return NotFound();

        var fotograf = hayvan.FotografYolu;
        var sonuc = await servis.SilAsync(id, KullaniciId);
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.HataMesaji;
            return RedirectToAction(nameof(Detay), new { id });
        }

        fotograflar.Sil(fotograf);
        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private static EvcilHayvan FormdanHayvan(EvcilHayvanFormViewModel model) => new()
    {
        Ad = model.Ad.Trim(),
        Tur = model.Tur!.Value,
        Irk = model.Irk,
        DogumTarihi = model.DogumTarihi!.Value,
        Kilo = model.Kilo!.Value
    };
}
