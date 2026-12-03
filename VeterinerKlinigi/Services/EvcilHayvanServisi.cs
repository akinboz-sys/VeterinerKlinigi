using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Evcil hayvan ve aşı kayıtlarıyla ilgili iş kuralları.
/// MVC sayfaları, REST API ve MCP araçları bu servisi kullanır; kurallar tek yerde yazılır.
///
/// Yetki kuralı: Tüm metotlar "sahipId" alır ve yalnızca o kullanıcının kayıtlarını döndürür/değiştirir.
/// Böylece bir üye adres çubuğunda id değiştirse bile başkasının hayvanına ulaşamaz (sonuç null döner → 404).
/// </summary>
public class EvcilHayvanServisi(ApplicationDbContext db)
{
    // ---------------- Evcil hayvan ----------------

    public Task<List<EvcilHayvan>> SahibinHayvanlariAsync(string sahipId) =>
        db.EvcilHayvanlar.AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .Where(h => h.SahipId == sahipId)
            .OrderBy(h => h.Ad)
            .ToListAsync();

    /// <summary>Hayvan bu kullanıcıya ait değilse null döner.</summary>
    public Task<EvcilHayvan?> SahibinHayvaniAsync(int id, string sahipId) =>
        db.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    public async Task<EvcilHayvan> EkleAsync(EvcilHayvan hayvan, string sahipId)
    {
        hayvan.Id = 0;
        hayvan.SahipId = sahipId; // Sahip her zaman giriş yapan kullanıcıdır, formdan alınmaz.
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        return hayvan;
    }

    public async Task<EvcilHayvan?> GuncelleAsync(int id, string sahipId, EvcilHayvan yeni)
    {
        var hayvan = await SahibinHayvaniAsync(id, sahipId);
        if (hayvan is null)
            return null;

        hayvan.Ad = yeni.Ad.Trim();
        hayvan.Tur = yeni.Tur;
        hayvan.Irk = yeni.Irk;
        hayvan.DogumTarihi = yeni.DogumTarihi;
        hayvan.Kilo = yeni.Kilo;
        hayvan.FotografYolu = yeni.FotografYolu;
        await db.SaveChangesAsync();
        return hayvan;
    }

    /// <summary>
    /// Yaklaşan (bekleyen veya onaylı) randevusu olan hayvan silinemez.
    /// Silinirse aşı kayıtları ve geçmiş randevuları da silinir.
    /// </summary>
    public async Task<IslemSonucu> SilAsync(int id, string sahipId)
    {
        var hayvan = await SahibinHayvaniAsync(id, sahipId);
        if (hayvan is null)
            return IslemSonucu.Hata("Evcil hayvan bulunamadı.");

        var yaklasanRandevuVar = await db.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == id &&
            r.BaslangicZamani >= DateTime.Now &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
        if (yaklasanRandevuVar)
            return IslemSonucu.Hata($"{hayvan.Ad} için yaklaşan bir randevu var. Önce randevuyu iptal edin.");

        db.EvcilHayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // ---------------- Aşı kayıtları ----------------

    /// <summary>Aşı kaydı, hayvanı bu kullanıcıya ait değilse null döner.</summary>
    public Task<AsiKaydi?> SahibinAsiKaydiAsync(int asiId, string sahipId) =>
        db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiId && a.EvcilHayvan!.SahipId == sahipId);

    public async Task<AsiKaydi?> AsiEkleAsync(int hayvanId, string sahipId, AsiKaydi asi)
    {
        var hayvan = await SahibinHayvaniAsync(hayvanId, sahipId);
        if (hayvan is null)
            return null;

        var yeni = new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = asi.AsiAdi.Trim(),
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Notlar = asi.Notlar
        };
        db.AsiKayitlari.Add(yeni);
        await db.SaveChangesAsync();
        return yeni;
    }

    public async Task<AsiKaydi?> AsiGuncelleAsync(int asiId, string sahipId, AsiKaydi yeni)
    {
        var asi = await SahibinAsiKaydiAsync(asiId, sahipId);
        if (asi is null)
            return null;

        asi.AsiAdi = yeni.AsiAdi.Trim();
        asi.YapildigiTarih = yeni.YapildigiTarih;
        asi.SonrakiDozTarihi = yeni.SonrakiDozTarihi;
        asi.Notlar = yeni.Notlar;
        await db.SaveChangesAsync();
        return asi;
    }

    public async Task<AsiKaydi?> AsiSilAsync(int asiId, string sahipId)
    {
        var asi = await SahibinAsiKaydiAsync(asiId, sahipId);
        if (asi is null)
            return null;

        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        return asi;
    }

    /// <summary>
    /// Bir hayvanın aşı takvimi.
    /// Geçmiş: yapılan tüm aşılar (yeniden eskiye).
    /// Yaklaşan / Geciken: her aşı türünün yalnızca EN SON kaydına bakılır
    /// (ör. kuduz aşısı tekrar yapıldıysa eski kaydın sonraki doz tarihi artık önemli değildir).
    /// Sonraki doz tarihi bugün veya sonrasıysa "yaklaşan", geçmişse "geciken" sayılır.
    /// </summary>
    public static AsiTakvimi AsiTakvimiOlustur(EvcilHayvan hayvan, DateOnly bugun)
    {
        var herAsininSonKaydi = hayvan.AsiKayitlari
            .GroupBy(a => a.AsiAdi.Trim().ToLower())
            .Select(grup => grup.OrderByDescending(a => a.YapildigiTarih).First())
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .ToList();

        return new AsiTakvimi(
            Gecmis: hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .ToList(),
            Yaklasan: herAsininSonKaydi
                .Where(a => a.SonrakiDozTarihi >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToList(),
            Geciken: herAsininSonKaydi
                .Where(a => a.SonrakiDozTarihi < bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToList());
    }
}

public record AsiTakvimi(List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan, List<AsiKaydi> Geciken);

/// <summary>Başarılı/başarısız sonucu ve hata mesajını taşıyan basit tip.</summary>
public record IslemSonucu(bool Basarili, string? HataMesaji)
{
    public static IslemSonucu Tamam() => new(true, null);
    public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
}
