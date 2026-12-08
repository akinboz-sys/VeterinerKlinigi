using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

/// <summary>Üyenin MCP istemcisini bağlamak için erişim anahtarı oluşturduğu / iptal ettiği sayfa.</summary>
[Authorize(Roles = Roller.Uye)]
public class McpErisimController(McpAnahtarServisi anahtarlar, UserManager<ApplicationUser> kullanicilar) : Controller
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var kullanici = await kullanicilar.FindByIdAsync(KullaniciId);
        ViewBag.AnahtarVar = kullanici?.McpAnahtarOzeti is not null;
        ViewBag.OlusturmaTarihi = kullanici?.McpAnahtarOlusturma;
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        // Yeni oluşturulan anahtar yalnızca bu yönlendirmede bir kez gösterilir.
        ViewBag.YeniAnahtar = TempData["YeniAnahtar"] as string;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        TempData["YeniAnahtar"] = await anahtarlar.YeniAnahtarOlusturAsync(KullaniciId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal()
    {
        await anahtarlar.IptalEtAsync(KullaniciId);
        TempData["Mesaj"] = "MCP erişim anahtarı iptal edildi. Bağlı istemciler artık veri alamaz.";
        return RedirectToAction(nameof(Index));
    }
}
