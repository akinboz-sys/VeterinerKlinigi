using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Randevu iş kuralları: uygun saatlerin hesaplanması, randevu oluşturma (çakışma kontrolü) ve iptal.
/// MVC sayfaları, REST API ve MCP araçları bu servisi kullanır; kurallar yalnızca burada yazılır.
/// </summary>
public class RandevuServisi(ApplicationDbContext db)
{
    /// <summary>Uygun saatler bu aralıklarla listelenir (09:00, 09:15, 09:30 ...).</summary>
    public const int SaatAraligiDakika = 15;

    /// <summary>En fazla kaç gün sonrasına randevu alınabilir.</summary>
    public const int EnFazlaGunIleri = 60;

    /// <summary>Takvimde yer tutan (çakışma hesabına giren) durumlar.</summary>
    private static readonly RandevuDurumu[] AktifDurumlar = [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi];

    // ---------------- Uygun saatler ----------------

    /// <summary>
    /// Seçilen gün ve hizmet için boş saati olan hekimler ve boş başlangıç saatleri ("09:00", "09:15" ...).
    /// Bir saat uygunsa: hekim o hizmeti veriyordur, başlangıç + hizmet süresi hekimin müsaitlik aralığına sığar,
    /// hekimin o aralıkta bekleyen/onaylı başka randevusu yoktur ve saat geçmişte değildir.
    /// MVC sayfası (jQuery), REST API ve MCP aracı bu metodu kullanır.
    /// </summary>
    public async Task<List<UygunHekim>> UygunHekimleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null || !TarihAraliktaMi(tarih))
            return [];

        var veterinerler = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.MusaitlikSaatleri)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .ToListAsync();

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var veterinerIdleri = veterinerler.Select(v => v.Id).ToList();

        // O gün bu hekimlerin dolu saatleri (tek sorguda).
        var doluSaatler = await db.Randevular.AsNoTracking()
            .Where(r => veterinerIdleri.Contains(r.VeterinerId)
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var simdi = DateTime.Now;
        var sonuc = new List<UygunHekim>();

        foreach (var vet in veterinerler)
        {
            var bosSaatler = new List<DateTime>();
            var vetDolu = doluSaatler.Where(d => d.VeterinerId == vet.Id).ToList();
            var aralikler = vet.MusaitlikSaatleri
                .Where(m => m.Gun == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati);

            foreach (var aralik in aralikler)
            {
                // Dakika cinsinden çalışılır (ör. 09:00 → 540); başlangıç + süre aralığın sonunu geçemez.
                var araligBasi = aralik.BaslangicSaati.Hour * 60 + aralik.BaslangicSaati.Minute;
                var araligSonu = aralik.BitisSaati.Hour * 60 + aralik.BitisSaati.Minute;

                for (var dakika = araligBasi; dakika + hizmet.SureDakika <= araligSonu; dakika += SaatAraligiDakika)
                {
                    var baslangic = gunBasi.AddMinutes(dakika);
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                    if (baslangic <= simdi)
                        continue;
                    if (vetDolu.Any(d => d.BaslangicZamani < bitis && baslangic < d.BitisZamani))
                        continue;

                    bosSaatler.Add(baslangic);
                }
            }

            if (bosSaatler.Count > 0)
                sonuc.Add(new UygunHekim(vet.Id, vet.TamAd, bosSaatler.Order().Select(s => s.ToString("HH:mm")).ToList()));
        }

        // En erken boş saati olan hekim önce listelenir.
        return sonuc.OrderBy(h => h.BosSaatler[0]).ThenBy(h => h.VeterinerAdi).ToList();
    }

    // ---------------- Randevu oluşturma ----------------

    /// <summary>
    /// Randevuyu "Bekliyor" durumunda oluşturur. Uygun değilse nedenini açıklayan bir hata döner.
    /// Hizmet süresi çakışma hesabına dahildir: randevu [başlangıç, başlangıç + süre) aralığını kaplar.
    /// </summary>
    public async Task<IslemSonucu<Randevu>> RandevuOlusturAsync(
        string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic, string? sahipNotu = null)
    {
        var hayvan = await db.EvcilHayvanlar.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == sahipId);
        if (hayvan is null)
            return IslemSonucu<Randevu>.Hata("Evcil hayvan bulunamadı.");

        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null || !hizmet.Aktif)
            return IslemSonucu<Randevu>.Hata("Seçilen hizmet şu anda verilmiyor.");

        var veteriner = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner is null)
            return IslemSonucu<Randevu>.Hata("Hekim bulunamadı.");

        var hekimAdi = veteriner.TamAd;
        if (veteriner.Hizmetler.All(h => h.Id != hizmetId))
            return IslemSonucu<Randevu>.Hata($"{hekimAdi} '{hizmet.Ad}' hizmetini vermiyor.");

        // Saniyeleri at: 10:00:37 → 10:00
        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        if (baslangic <= DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Geçmiş bir saate randevu alınamaz.");
        if (!TarihAraliktaMi(DateOnly.FromDateTime(baslangic)))
            return IslemSonucu<Randevu>.Hata($"En fazla {EnFazlaGunIleri} gün sonrasına randevu alınabilir.");

        // Müsaitlik: başlangıç ve bitiş, hekimin o günkü aralıklarından birinin içinde olmalı.
        var baslangicSaati = TimeOnly.FromDateTime(baslangic);
        var bitisSaati = TimeOnly.FromDateTime(bitis);
        var gunIcinde = bitis.Date == baslangic.Date;
        var musaitAralikVar = gunIcinde && veteriner.MusaitlikSaatleri.Any(m =>
            m.Gun == baslangic.DayOfWeek && m.BaslangicSaati <= baslangicSaati && bitisSaati <= m.BitisSaati);
        if (!musaitAralikVar)
        {
            var gununAraliklari = veteriner.MusaitlikSaatleri
                .Where(m => m.Gun == baslangic.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .Select(m => $"{m.BaslangicSaati:HH\\:mm}–{m.BitisSaati:HH\\:mm}")
                .ToList();
            var gunAdi = baslangic.DayOfWeek.TurkceAd();
            return IslemSonucu<Randevu>.Hata(gununAraliklari.Count == 0
                ? $"{hekimAdi} {gunAdi} günleri çalışmıyor."
                : $"{hekimAdi} {gunAdi} günü yalnızca {string.Join(", ", gununAraliklari)} saatlerinde müsait. " +
                  $"'{hizmet.Ad}' {hizmet.SureDakika} dakika sürdüğü için {baslangicSaati:HH\\:mm}–{bitisSaati:HH\\:mm} aralığı sığmıyor.");
        }

        // Hekimin çakışan randevusu var mı? (iki aralık çakışır: A.bas < B.bit VE B.bas < A.bit)
        var hekimCakisma = await db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < bitis && baslangic < r.BitisZamani)
            .OrderBy(r => r.BaslangicZamani)
            .FirstOrDefaultAsync();
        if (hekimCakisma is not null)
            return IslemSonucu<Randevu>.Hata(
                $"{hekimAdi} {hekimCakisma.BaslangicZamani:HH\\:mm}–{hekimCakisma.BitisZamani:HH\\:mm} arasında başka bir randevuda. " +
                $"'{hizmet.Ad}' {hizmet.SureDakika} dakika sürdüğü için {baslangicSaati:HH\\:mm}–{bitisSaati:HH\\:mm} aralığı bu randevuyla çakışıyor.");

        // Aynı hayvanın aynı saatte başka randevusu olamaz.
        var hayvanCakisma = await db.Randevular.AsNoTracking()
            .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && AktifDurumlar.Contains(r.Durum)
                           && r.BaslangicZamani < bitis && baslangic < r.BitisZamani);
        if (hayvanCakisma)
            return IslemSonucu<Randevu>.Hata($"{hayvan.Ad} için bu saatlerde zaten bir randevu var.");

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic,
            BitisZamani = bitis,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = string.IsNullOrWhiteSpace(sahipNotu) ? null : sahipNotu.Trim(),
            OlusturmaZamani = DateTime.Now
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();

        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    // ---------------- Üyenin randevuları ----------------

    public Task<List<Randevu>> SahibinRandevulariAsync(string sahipId) =>
        db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
            .Where(r => r.EvcilHayvan!.SahipId == sahipId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

    /// <summary>Üye yalnızca kendi, henüz başlamamış, bekleyen veya onaylı randevusunu iptal edebilir.</summary>
    public async Task<IslemSonucu<Randevu>> SahipIptalEtAsync(int randevuId, string sahipId)
    {
        var randevu = await db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu is null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");
        if (!AktifDurumlar.Contains(randevu.Durum))
            return IslemSonucu<Randevu>.Hata("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
        if (randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Başlamış veya geçmiş bir randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    // ---------------- Yönetim: listeleme, onay, red, tamamlama ----------------

    /// <summary>
    /// Admin için tüm randevular, veteriner için yalnızca kendi randevuları (isteğe bağlı filtrelerle).
    /// </summary>
    public async Task<List<Randevu>> YonetimRandevulariAsync(
        KullaniciBilgisi kullanici, RandevuDurumu? durum = null, int? veterinerId = null, DateOnly? tarih = null)
    {
        var sorgu = db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
            .AsQueryable();

        if (!kullanici.AdminMi)
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullanici.Id);
        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        if (veterinerId.HasValue)
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
        if (tarih.HasValue)
        {
            var gunBasi = tarih.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunBasi.AddDays(1));
        }

        return await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
    }

    /// <summary>Randevu bu kullanıcının yönetebileceği bir randevu değilse null döner (admin hepsini, hekim kendisininkini).</summary>
    public Task<Randevu?> YonetilebilirRandevuAsync(int randevuId, KullaniciBilgisi kullanici) =>
        db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.AsiKayitlari)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
            .FirstOrDefaultAsync(r => r.Id == randevuId
                                      && (kullanici.AdminMi || r.Veteriner!.KullaniciId == kullanici.Id));

    public async Task<IslemSonucu<Randevu>> OnaylaAsync(int randevuId, KullaniciBilgisi kullanici)
    {
        var randevu = await YonetilebilirRandevuAsync(randevuId, kullanici);
        if (randevu is null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu<Randevu>.Hata($"Yalnızca bekleyen randevular onaylanabilir (şu anki durum: {randevu.Durum.Ad()}).");
        if (randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Saati geçmiş bir randevu onaylanamaz.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        randevu.RedNedeni = null;
        await db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    public async Task<IslemSonucu<Randevu>> ReddetAsync(int randevuId, KullaniciBilgisi kullanici, string? neden)
    {
        if (string.IsNullOrWhiteSpace(neden))
            return IslemSonucu<Randevu>.Hata("Red nedeni yazılmalıdır.");

        var randevu = await YonetilebilirRandevuAsync(randevuId, kullanici);
        if (randevu is null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");
        // Onaylanmış randevu da (ör. hekim izne çıkarsa) başlamadan reddedilebilir.
        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return IslemSonucu<Randevu>.Hata($"Bu randevu reddedilemez (şu anki durum: {randevu.Durum.Ad()}).");
        if (randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Saati geçmiş bir randevu reddedilemez.");

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = neden.Trim();
        await db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    /// <summary>
    /// Hekim, saati gelmiş onaylı randevuyu muayene notuyla tamamlar.
    /// Tamamlanmış randevunun notu sonradan düzeltilebilir. Muayene notunu yalnızca randevunun hekimi girer.
    /// </summary>
    public async Task<IslemSonucu<Randevu>> MuayeneNotuKaydetAsync(int randevuId, string hekimKullaniciId, string? muayeneNotu)
    {
        if (string.IsNullOrWhiteSpace(muayeneNotu))
            return IslemSonucu<Randevu>.Hata("Muayene notu boş olamaz.");

        var randevu = await YonetilebilirRandevuAsync(randevuId, new KullaniciBilgisi(hekimKullaniciId, AdminMi: false));
        if (randevu is null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");
        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return IslemSonucu<Randevu>.Hata("Muayene notu yalnızca onaylanmış veya tamamlanmış randevulara girilebilir.");
        if (randevu.BaslangicZamani > DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Randevu saati gelmeden muayene notu girilemez.");

        randevu.MuayeneNotu = muayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    private static bool TarihAraliktaMi(DateOnly tarih)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        return tarih >= bugun && tarih <= bugun.AddDays(EnFazlaGunIleri);
    }
}

/// <summary>İşlemi yapan kullanıcı: id ve admin olup olmadığı (yetki kontrolü için).</summary>
public record KullaniciBilgisi(string Id, bool AdminMi);

/// <summary>Seçilen gün ve hizmet için boş saati olan bir hekim ve boş başlangıç saatleri ("HH:mm").</summary>
public record UygunHekim(int VeterinerId, string VeterinerAdi, List<string> BosSaatler);
