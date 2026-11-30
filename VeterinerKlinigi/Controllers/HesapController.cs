using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;

namespace VeterinerKlinigi.Controllers;

/// <summary>Giriş, üye olma ve çıkış işlemleri.</summary>
public class HesapController(
    UserManager<ApplicationUser> kullaniciYoneticisi,
    SignInManager<ApplicationUser> girisYoneticisi) : Controller
{
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        // Kullanıcı adı olarak e-posta kullanılır.
        var sonuc = await girisYoneticisi.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (sonuc.Succeeded)
            return YerelAdreseDon(returnUrl);

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };

        var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            // Kullanıcı adı = e-posta olduğu için "kullanıcı adı alınmış" hatası, e-posta hatasının tekrarıdır.
            foreach (var hata in sonuc.Errors.Where(h => h.Code != nameof(IdentityErrorDescriber.DuplicateUserName)))
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        // Kendi kendine kayıt olan herkes "Üye" (hayvan sahibi) rolündedir.
        await kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
        await girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

        TempData["Mesaj"] = $"Hoş geldiniz, {kullanici.AdSoyad}! Üyeliğiniz oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ErisimEngellendi() => View();

    private IActionResult YerelAdreseDon(string? returnUrl) =>
        // Açık yönlendirme (open redirect) saldırısını önlemek için yalnızca site içi adreslere dönülür.
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");
}
