using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Admin panelindeki tüm controller'ların temel sınıfı.
/// Area ve yetki burada bir kez tanımlanır; yalnızca Admin rolü erişebilir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public abstract class AdminControllerBase : Controller
{
    protected void BasariMesaji(string mesaj) => TempData["Mesaj"] = mesaj;

    protected void HataMesaji(string mesaj) => TempData["Hata"] = mesaj;
}
