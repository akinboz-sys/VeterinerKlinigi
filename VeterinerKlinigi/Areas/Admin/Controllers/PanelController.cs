using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>Admin panelinin giriş sayfası: sistemdeki kayıtların özet sayıları.</summary>
public class PanelController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);

        var model = new PanelOzetViewModel
        {
            HizmetSayisi = await db.Hizmetler.CountAsync(h => h.Aktif),
            VeterinerSayisi = await db.Veterinerler.CountAsync(),
            UyeSayisi = (await kullaniciYoneticisi.GetUsersInRoleAsync(Roller.Uye)).Count,
            EvcilHayvanSayisi = await db.EvcilHayvanlar.CountAsync(),
            // Saati geçmiş bekleyen talepler artık onaylanamayacağı için sayılmaz.
            BekleyenRandevuSayisi = await db.Randevular.CountAsync(r =>
                r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > DateTime.Now),
            BugunkuRandevuSayisi = await db.Randevular.CountAsync(r =>
                r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin &&
                (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Bekliyor))
        };

        return View(model);
    }
}
