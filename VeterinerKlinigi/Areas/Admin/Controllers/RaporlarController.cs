using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Raporlar sayfası. Sayfa yalnızca iskeleti döndürür; veriler tarayıcıda jQuery ile
/// REST API'den (GET /api/raporlar/hizmet-ciro) alınır ve tabloya yazılır.
/// </summary>
public class RaporlarController : AdminControllerBase
{
    public IActionResult Index() => View();
}
