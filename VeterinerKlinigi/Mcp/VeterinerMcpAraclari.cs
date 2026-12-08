using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

/// <summary>
/// MCP sunucusunun araçları. Bir MCP istemcisi (ör. MCP Inspector) bu metotları araç olarak çağırır.
///
/// - İş kuralları burada YAZILMAZ: MVC sayfaları ve REST API ile aynı servisler (RandevuServisi,
///   EvcilHayvanServisi) kullanılır.
/// - Araçlar yalnızca MCP anahtarının sahibi olan üyenin verisiyle çalışır
///   (kullanıcı id'si HTTP isteğindeki kimlikten alınır, istemciden gelmez).
/// </summary>
[McpServerToolType]
public class VeterinerMcpAraclari(
    IHttpContextAccessor httpBaglami,
    EvcilHayvanServisi hayvanlar,
    RandevuServisi randevular,
    ApplicationDbContext db)
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    private string KullaniciId =>
        httpBaglami.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Kimliği doğrulanmış kullanıcı bulunamadı.");

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Kliniğin sunduğu aktif hizmetleri (id, ad, süre, ücret) ve bu hizmeti veren hekimleri listeler. " +
                 "Diğer araçlarda kullanılacak hizmetId ve veterinerId değerleri buradan öğrenilir.")]
    public async Task<object> HizmetleriListele()
    {
        var hizmetler = await db.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif)
            .Include(h => h.Veterinerler).ThenInclude(v => v.Kullanici)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return hizmetler.Select(h => new
        {
            hizmetId = h.Id,
            ad = h.Ad,
            sureDakika = h.SureDakika,
            ucretTL = h.Ucret,
            hekimler = h.Veterinerler.Select(v => new { veterinerId = v.Id, ad = $"{v.Unvan} {v.Kullanici?.AdSoyad}".Trim() })
        });
    }

    [McpServerTool(Name = "evcil_hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan hayvan sahibinin kayıtlı evcil hayvanlarını (id, ad, tür, ırk, yaş, kilo) listeler.")]
    public async Task<object> EvcilHayvanlarim()
    {
        var liste = await hayvanlar.SahibinHayvanlariAsync(KullaniciId);
        return liste.Select(h => new
        {
            evcilHayvanId = h.Id,
            ad = h.Ad,
            tur = h.Tur.Ad(),
            irk = h.Irk,
            yas = h.YasMetni,
            kiloKg = h.Kilo
        });
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen gün ve hizmet için boş olan hekimleri ve randevu başlangıç saatlerini listeler. " +
                 "Hizmet süresi ve hekimlerin mevcut randevuları hesaba katılır.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmet numarası (hizmetleri_listele aracından).")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-14).")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-14).");

        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null)
            return Hata($"{hizmetId} numaralı aktif bir hizmet yok. Önce hizmetleri_listele aracını kullanın.");

        var saatler = await randevular.UygunSaatleriGetirAsync(hizmetId, gun);
        var hekimler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new { veterinerId = g.Key.VeterinerId, hekim = g.Key.VeterinerAdi, bosSaatler = g.Select(s => s.Baslangic.ToString("HH:mm")) })
            .ToList();

        return new
        {
            hizmet = hizmet.Ad,
            sureDakika = hizmet.SureDakika,
            tarih = gun.ToString("yyyy-MM-dd"),
            gun = gun.ToString("dddd", Turkce),
            hekimler,
            aciklama = hekimler.Count == 0 ? "Bu gün için boş saat yok (hekimler çalışmıyor olabilir veya tüm saatler dolu)." : null
        };
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Evcil hayvanın geçmiş aşılarını, yaklaşan ve geciken aşılarını döner. " +
                 "Ör. \"Pamuk'un bir sonraki aşısı ne zaman?\" sorusu için kullanılır.")]
    public async Task<object> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi)
    {
        var (hayvan, hata) = await HayvaniBulAsync(hayvanAdi);
        if (hayvan is null)
            return Hata(hata!);

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var takvim = EvcilHayvanServisi.AsiTakvimiOlustur(hayvan, bugun);
        var siradaki = takvim.Yaklasan.FirstOrDefault();

        return new
        {
            evcilHayvan = hayvan.Ad,
            bugun = bugun.ToString("yyyy-MM-dd"),
            siradakiAsi = siradaki is null ? null : new
            {
                asi = siradaki.AsiAdi,
                tarih = siradaki.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                kalanGun = siradaki.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber
            },
            yaklasan = takvim.Yaklasan.Select(a => new { asi = a.AsiAdi, tarih = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") }),
            geciken = takvim.Geciken.Select(a => new { asi = a.AsiAdi, gerekenTarih = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") }),
            gecmis = takvim.Gecmis.Select(a => new { asi = a.AsiAdi, yapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd") })
        };
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false, Idempotent = false)]
    [Description("Evcil hayvan için \"Bekliyor\" durumunda randevu oluşturur; hekim veya admin onaylayınca kesinleşir. " +
                 "Saat uygun değilse (çakışma, hekimin çalışmadığı saat, hizmeti vermemesi vb.) randevu oluşmaz ve nedeni açıklanır. " +
                 "Önce uygun_saatler aracıyla boş saatleri kontrol etmek önerilir.")]
    public async Task<object> RandevuOlustur(
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi,
        [Description("Hizmet numarası (hizmetleri_listele aracından).")] int hizmetId,
        [Description("Hekim numarası (hizmetleri_listele veya uygun_saatler aracından).")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd biçiminde.")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde (ör. 10:30).")] string saat,
        [Description("İsteğe bağlı: hekime iletilecek not (şikâyet vb.).")] string? not = null)
    {
        var (hayvan, hata) = await HayvaniBulAsync(hayvanAdi);
        if (hayvan is null)
            return Hata(hata!);

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır.");
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicSaati))
            return Hata("Saat HH:mm biçiminde olmalıdır (ör. 10:30).");

        // Çakışma ve müsaitlik kuralları MVC ve REST API ile aynı metotta kontrol edilir.
        var sonuc = await randevular.RandevuOlusturAsync(
            KullaniciId, hayvan.Id, hizmetId, veterinerId, gun.ToDateTime(baslangicSaati), not);

        if (!sonuc.Basarili)
            return new { basarili = false, neden = sonuc.HataMesaji };

        var r = sonuc.Deger!;
        return new
        {
            basarili = true,
            randevuId = r.Id,
            durum = r.Durum.Ad(),
            evcilHayvan = hayvan.Ad,
            baslangic = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
            bitis = r.BitisZamani.ToString("HH:mm"),
            ucretTL = r.Ucret,
            mesaj = "Randevu talebi alındı. Hekim veya admin onayladığında durum \"Onaylandı\" olacak."
        };
    }

    /// <summary>Kullanıcının hayvanları arasında adıyla arar (büyük/küçük harf ve Türkçe karakter duyarsız).</summary>
    private async Task<(EvcilHayvan? Hayvan, string? Hata)> HayvaniBulAsync(string hayvanAdi)
    {
        var liste = await hayvanlar.SahibinHayvanlariAsync(KullaniciId);
        var eslesenler = liste
            .Where(h => string.Compare(h.Ad.Trim(), hayvanAdi?.Trim(), Turkce, CompareOptions.IgnoreCase) == 0)
            .ToList();

        return eslesenler.Count switch
        {
            1 => (eslesenler[0], null),
            0 => (null, liste.Count == 0
                ? "Kayıtlı evcil hayvanınız yok."
                : $"'{hayvanAdi}' adında bir evcil hayvanınız yok. Kayıtlı hayvanlarınız: {string.Join(", ", liste.Select(h => h.Ad))}."),
            _ => (null, $"'{hayvanAdi}' adında birden fazla hayvanınız var; lütfen web sitesinden işlem yapın.")
        };
    }

    private static object Hata(string mesaj) => new { basarili = false, hata = mesaj };
}
