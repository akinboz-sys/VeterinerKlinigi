using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Dto;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>
/// Giriş yapmış üyenin (hayvan sahibinin) kendi verileri: aşı takvimi ve randevular.
/// Başka bir üyenin hayvanı veya randevusu istenirse 404 döner (varlığı bile belli edilmez).
/// Giriş yapılmamışsa 401, üye rolü yoksa 403 döner.
/// </summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize(Roles = Roller.Uye)]
public class UyeApiController(EvcilHayvanServisi hayvanlar, RandevuServisi randevular) : ControllerBase
{
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>Bir evcil hayvanın aşı geçmişi, yaklaşan ve geciken aşıları.</summary>
    [HttpGet("evcilhayvanlar/{id:int}/asilar")]
    [ProducesResponseType<AsiTakvimiDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var hayvan = await hayvanlar.SahibinHayvaniAsync(id, KullaniciId);
        if (hayvan is null)
            return Problem(statusCode: 404, title: "Evcil hayvan bulunamadı.");

        var takvim = EvcilHayvanServisi.AsiTakvimiOlustur(hayvan, DateOnly.FromDateTime(DateTime.Today));
        return Ok(new AsiTakvimiDto(
            hayvan.Id,
            hayvan.Ad,
            takvim.Gecmis.Select(AsiDtosu).ToList(),
            takvim.Yaklasan.Select(AsiDtosu).ToList(),
            takvim.Geciken.Select(AsiDtosu).ToList()));
    }

    /// <summary>Üyenin randevuları; isteğe bağlı durum ve "yalnızca gelecektekiler" filtresi.</summary>
    [HttpGet("randevular")]
    [ProducesResponseType<List<RandevuDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RandevuDto>>> Randevularim(RandevuDurumu? durum, bool? yaklasan)
    {
        var simdi = DateTime.Now;
        var liste = (await randevular.SahibinRandevulariAsync(KullaniciId))
            .Where(r => durum == null || r.Durum == durum)
            .Where(r => yaklasan != true || r.BaslangicZamani >= simdi)
            .OrderBy(r => r.BaslangicZamani)
            .Select(RandevuDtosu)
            .ToList();
        return Ok(liste);
    }

    [HttpGet("randevular/{id:int}")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Randevu(int id)
    {
        var randevu = (await randevular.SahibinRandevulariAsync(KullaniciId)).FirstOrDefault(r => r.Id == id);
        return randevu is null
            ? Problem(statusCode: 404, title: "Randevu bulunamadı.")
            : Ok(RandevuDtosu(randevu));
    }

    /// <summary>
    /// Yeni randevu ("Bekliyor" durumunda). Başarılıysa 201 + Location başlığı,
    /// çakışma/müsaitlik sorunu varsa 400 ve nedeni döner. Kurallar MVC sayfasıyla aynı servistedir.
    /// </summary>
    [HttpPost("randevular")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur(RandevuOlusturDto istek)
    {
        // [ApiController] eksik/hatalı alanlarda otomatik 400 (ValidationProblem) döndürür.
        var sonuc = await randevular.RandevuOlusturAsync(
            KullaniciId, istek.EvcilHayvanId!.Value, istek.HizmetId!.Value, istek.VeterinerId!.Value,
            istek.Baslangic!.Value, istek.Not);

        if (!sonuc.Basarili)
            return Problem(statusCode: 400, title: "Randevu oluşturulamadı.", detail: sonuc.HataMesaji);

        // Oluşan randevuyu ilişkileriyle birlikte tekrar okuyup DTO'ya çevir.
        var olusan = (await randevular.SahibinRandevulariAsync(KullaniciId)).First(r => r.Id == sonuc.Deger!.Id);
        return CreatedAtAction(nameof(Randevu), new { id = olusan.Id }, RandevuDtosu(olusan));
    }

    private static AsiDto AsiDtosu(AsiKaydi a) =>
        new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.Notlar);

    private static RandevuDto RandevuDtosu(Randevu r) => new(
        r.Id,
        r.EvcilHayvanId,
        r.EvcilHayvan?.Ad ?? string.Empty,
        r.Hizmet?.Ad ?? string.Empty,
        $"{r.Veteriner?.Unvan} {r.Veteriner?.Kullanici?.AdSoyad}".Trim(),
        r.BaslangicZamani,
        r.BitisZamani,
        r.SureDakika,
        r.Ucret,
        r.Durum.Ad(),
        r.RedNedeni,
        r.MuayeneNotu);
}
