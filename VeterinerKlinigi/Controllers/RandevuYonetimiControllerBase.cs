using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Admin ve veteriner panellerindeki ortak randevu işlemleri (onayla / reddet).
/// Kimin hangi randevuyu yönetebileceğine RandevuServisi karar verir:
/// admin tüm randevuları, hekim yalnızca kendi randevularını.
/// </summary>
public abstract class RandevuYonetimiControllerBase(RandevuServisi randevular) : Controller
{
    protected RandevuServisi Randevular => randevular;

    protected KullaniciBilgisi Kullanici =>
        new(User.FindFirstValue(ClaimTypes.NameIdentifier)!, User.IsInRole(Roller.Admin));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? donusAdresi)
    {
        var sonuc = await randevular.OnaylaAsync(id, Kullanici);
        if (sonuc.Basarili)
            TempData["Mesaj"] = $"{sonuc.Deger!.EvcilHayvan?.Ad} – {sonuc.Deger.BaslangicZamani:d MMMM HH:mm} randevusu onaylandı.";
        else
            TempData["Hata"] = sonuc.HataMesaji;
        return Geri(donusAdresi);
    }

    [HttpGet]
    public async Task<IActionResult> Reddet(int id, string? donusAdresi)
    {
        var randevu = await randevular.YonetilebilirRandevuAsync(id, Kullanici);
        if (randevu is null)
            return NotFound();

        ViewData["DonusAdresi"] = donusAdresi;
        return View("~/Views/RandevuYonetimi/Reddet.cshtml", new RandevuReddetViewModel { Randevu = randevu });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, [Bind(nameof(RandevuReddetViewModel.RedNedeni))] RandevuReddetViewModel model, string? donusAdresi)
    {
        var randevu = await randevular.YonetilebilirRandevuAsync(id, Kullanici);
        if (randevu is null)
            return NotFound();

        // Randevu nesnesi formdan gelmez; doğrulama yalnızca red nedeni için yapılır.
        ModelState.Remove(nameof(RandevuReddetViewModel.Randevu));
        if (!ModelState.IsValid)
        {
            model.Randevu = randevu;
            ViewData["DonusAdresi"] = donusAdresi;
            return View("~/Views/RandevuYonetimi/Reddet.cshtml", model);
        }

        var sonuc = await randevular.ReddetAsync(id, Kullanici, model.RedNedeni);
        if (sonuc.Basarili)
            TempData["Mesaj"] = $"{randevu.EvcilHayvan?.Ad} – {randevu.BaslangicZamani:d MMMM HH:mm} randevusu reddedildi.";
        else
            TempData["Hata"] = sonuc.HataMesaji;
        return Geri(donusAdresi);
    }

    /// <summary>İşlemden sonra listeye (filtreleri koruyarak) dönülür; yalnızca site içi adres kabul edilir.</summary>
    protected IActionResult Geri(string? donusAdresi) =>
        Url.IsLocalUrl(donusAdresi) ? LocalRedirect(donusAdresi!) : RedirectToAction("Index");
}
