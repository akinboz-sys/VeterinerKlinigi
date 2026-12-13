using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Dto;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>Yönetim raporları (yalnızca Admin).</summary>
[ApiController]
[Route("api/raporlar")]
[Produces("application/json")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController(ApplicationDbContext db) : ControllerBase
{
    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro.
    /// Randevu sayısı: iptal edilen, reddedilen ve zaman aşımına uğrayanlar hariç tüm randevular.
    /// Ciro: yalnızca tamamlanan randevuların ücret toplamı.
    /// Tarih verilmezse içinde bulunulan ay raporlanır.
    /// </summary>
    /// <example>GET /api/raporlar/hizmet-ciro?baslangic=2026-11-01&amp;bitis=2026-12-31</example>
    [HttpGet("hizmet-ciro")]
    [ProducesResponseType<CiroRaporuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CiroRaporuDto>> HizmetCiro(DateOnly? baslangic, DateOnly? bitis)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var bas = baslangic ?? new DateOnly(bugun.Year, bugun.Month, 1);
        var bit = bitis ?? bas.AddMonths(1).AddDays(-1);
        if (bit < bas)
            return Problem(statusCode: 400, title: "Geçersiz tarih aralığı.", detail: "bitis, baslangic tarihinden önce olamaz.");

        var aralikBasi = bas.ToDateTime(TimeOnly.MinValue);
        var aralikSonu = bit.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // 1) Filtreleme veritabanında (LINQ → SQL).
        var randevular = await db.Randevular.AsNoTracking()
            .Where(r => r.BaslangicZamani >= aralikBasi && r.BaslangicZamani < aralikSonu)
            .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.ZamanAsimi)
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        // 2) Gruplama ve toplama bellekte (LINQ to Objects).
        //    SQLite decimal türünü desteklemediği için EF Core decimal Sum işlemini SQL'e çeviremez.
        var hizmetler = randevular
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g => new HizmetCiroDto(
                g.Key.HizmetId,
                g.Key.HizmetAdi,
                RandevuSayisi: g.Count(),
                TamamlananSayisi: g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                Ciro: g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .OrderByDescending(h => h.Ciro)
            .ThenByDescending(h => h.RandevuSayisi)
            .ToList();

        return Ok(new CiroRaporuDto(bas, bit, hizmetler.Sum(h => h.RandevuSayisi), hizmetler.Sum(h => h.Ciro), hizmetler));
    }
}
