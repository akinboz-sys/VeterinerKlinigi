using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Dto;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>
/// Veteriner hekimler ve hizmetler (herkese açık).
/// GET /api/veterinerler, /api/veterinerler/{id}, /api/veterinerler/uygun, /api/hizmetler
/// </summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
public class VeterinerlerApiController(ApplicationDbContext db, RandevuServisi randevular) : ControllerBase
{
    /// <summary>
    /// Tüm hekimler. İsteğe bağlı filtreler (LINQ ile):
    /// uzmanlik (ad içinde geçen metin), hizmetId (o hizmeti veren hekimler), gun (ör. Monday: o gün çalışanlar).
    /// </summary>
    [HttpGet("veterinerler")]
    [ProducesResponseType<List<VeterinerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId, DayOfWeek? gun)
    {
        var sorgu = db.Veterinerler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.ToLower().Contains(uzmanlik.Trim().ToLower())));
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId && h.Aktif));
        if (gun.HasValue)
            sorgu = sorgu.Where(v => v.MusaitlikSaatleri.Any(m => m.Gun == gun));

        var veterinerler = await sorgu
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .OrderBy(v => v.Kullanici!.AdSoyad)
            .ToListAsync();

        return Ok(veterinerler.Select(DtoyaCevir).ToList());
    }

    [HttpGet("veterinerler/{id:int}")]
    [ProducesResponseType<VeterinerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);

        return veteriner is null
            ? Problem(statusCode: 404, title: "Hekim bulunamadı.", detail: $"{id} numaralı hekim yok.")
            : Ok(DtoyaCevir(veteriner));
    }

    /// <summary>Belirli bir tarihte, seçilen hizmet için uygun hekimler ve boş saatleri.</summary>
    /// <example>GET /api/veterinerler/uygun?hizmetId=1&amp;tarih=2026-12-07</example>
    [HttpGet("veterinerler/uygun")]
    [ProducesResponseType<UygunHekimlerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UygunHekimlerDto>> Uygun(int? hizmetId, DateOnly? tarih)
    {
        if (hizmetId is null || tarih is null)
            return Problem(statusCode: 400, title: "Eksik parametre.", detail: "hizmetId ve tarih (yyyy-MM-dd) zorunludur.");

        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null)
            return Problem(statusCode: 404, title: "Hizmet bulunamadı.", detail: $"{hizmetId} numaralı aktif hizmet yok.");

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih < bugun || tarih > bugun.AddDays(RandevuServisi.EnFazlaGunIleri))
            return Problem(statusCode: 400, title: "Geçersiz tarih.",
                detail: $"Tarih bugün ile {RandevuServisi.EnFazlaGunIleri} gün sonrası arasında olmalıdır.");

        // Hesaplama MVC sayfasıyla aynı servis metodunda yapılır.
        var saatler = await randevular.UygunSaatleriGetirAsync(hizmet.Id, tarih.Value);
        var hekimler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunHekimDto(g.Key.VeterinerId, g.Key.VeterinerAdi,
                g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .ToList();

        return Ok(new UygunHekimlerDto(hizmet.Id, hizmet.Ad, hizmet.SureDakika, tarih.Value, hekimler));
    }

    /// <summary>Aktif hizmetler; isteğe bağlı en uzun süre (dakika) filtresiyle.</summary>
    [HttpGet("hizmetler")]
    [ProducesResponseType<List<HizmetDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HizmetDto>>> Hizmetler(int? enFazlaSure)
    {
        var hizmetler = await db.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif)
            .Where(h => enFazlaSure == null || h.SureDakika <= enFazlaSure)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();
        return Ok(hizmetler);
    }

    private static VeterinerDto DtoyaCevir(Veteriner v) => new(
        v.Id,
        v.Kullanici?.AdSoyad ?? string.Empty,
        v.Unvan,
        v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
        v.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).Select(h => new HizmetOzetDto(h.Id, h.Ad)).ToList(),
        v.MusaitlikSaatleri.Select(m => m.Gun).Distinct().OrderBy(g => g.HaftaSirasi()).Select(g => g.TurkceAd()).ToList());
}
