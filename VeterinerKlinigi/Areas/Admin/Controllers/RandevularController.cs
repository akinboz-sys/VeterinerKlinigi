using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Controllers;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>Admin: tüm randevuları filtreleyerek görür, onaylar veya reddeder.</summary>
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
}
