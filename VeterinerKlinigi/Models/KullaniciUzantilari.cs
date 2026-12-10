using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.Models;

public static class KullaniciUzantilari
{
    /// <summary>Giriş yapan kullanıcının id'si (AspNetUsers.Id).</summary>
    public static string KullaniciId(this ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Kullanıcı giriş yapmamış.");

    /// <summary>
    /// Identity hatalarını forma ekler. Kullanıcı adı = e-posta olduğu için
    /// "kullanıcı adı alınmış" hatası, "e-posta kayıtlı" hatasının tekrarıdır ve gösterilmez.
    /// </summary>
    public static void IdentityHatalariniEkle(this ModelStateDictionary modelState, IdentityResult sonuc)
    {
        foreach (var hata in sonuc.Errors.Where(h => h.Code != nameof(IdentityErrorDescriber.DuplicateUserName)))
            modelState.AddModelError(string.Empty, hata.Description);
    }
}
