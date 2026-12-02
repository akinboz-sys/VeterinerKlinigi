using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Veteriner hekim yönetimi: hekim ekleme (kullanıcı hesabıyla birlikte), düzenleme, silme
/// ve hekimin müsaitlik saatlerinin tanımlanması.
/// </summary>
public class VeterinerlerController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> kullaniciYoneticisi) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var veterinerler = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .OrderBy(v => v.Kullanici!.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // ---------------- Ekle ----------------

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var model = new VeterinerFormViewModel { Unvan = "Vet. Hekim" };
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni hekim için şifre zorunludur.");
        if (await kullaniciYoneticisi.FindByEmailAsync(model.Email) is not null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle kayıtlı bir hesap zaten var.");

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        // Kullanıcı hesabı ve veteriner kaydı birlikte oluşur; biri başarısız olursa ikisi de geri alınır.
        await using var islem = await db.Database.BeginTransactionAsync();

        var kullanici = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = model.Telefon
        };
        var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            IdentityHatalariniEkle(sonuc);
            await SecenekleriDoldurAsync(model);
            return View(model);
        }
        await kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);

        var veteriner = new Veteriner
        {
            KullaniciId = kullanici.Id,
            Unvan = model.Unvan,
            Biyografi = model.Biyografi,
            Uzmanliklar = await SeciliUzmanliklarAsync(model),
            Hizmetler = await SeciliHizmetlerAsync(model)
        };
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
        await islem.CommitAsync();

        BasariMesaji($"{kullanici.AdSoyad} eklendi. Şimdi müsaitlik saatlerini tanımlayın.");
        return RedirectToAction(nameof(Musaitlik), new { id = veteriner.Id });
    }

    // ---------------- Düzenle ----------------

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await VeterinerGetirAsync(id);
        if (veteriner is null)
            return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.Kullanici!.AdSoyad,
            Email = veteriner.Kullanici.Email ?? string.Empty,
            Telefon = veteriner.Kullanici.PhoneNumber,
            Unvan = veteriner.Unvan,
            Biyografi = veteriner.Biyografi,
            SeciliUzmanlikIdleri = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        var veteriner = await VeterinerGetirAsync(id);
        if (veteriner is null)
            return NotFound();

        var kullanici = veteriner.Kullanici!;
        var baskaHesap = await kullaniciYoneticisi.FindByEmailAsync(model.Email);
        if (baskaHesap is not null && baskaHesap.Id != kullanici.Id)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");

        model.Id = id;
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        await using var islem = await db.Database.BeginTransactionAsync();

        kullanici.AdSoyad = model.AdSoyad.Trim();
        kullanici.Email = model.Email;
        kullanici.UserName = model.Email;
        kullanici.PhoneNumber = model.Telefon;
        var sonuc = await kullaniciYoneticisi.UpdateAsync(kullanici);

        // Şifre alanı doldurulduysa şifre yenilenir.
        if (sonuc.Succeeded && !string.IsNullOrWhiteSpace(model.Sifre))
        {
            var token = await kullaniciYoneticisi.GeneratePasswordResetTokenAsync(kullanici);
            sonuc = await kullaniciYoneticisi.ResetPasswordAsync(kullanici, token, model.Sifre);
        }

        if (!sonuc.Succeeded)
        {
            IdentityHatalariniEkle(sonuc);
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        veteriner.Unvan = model.Unvan;
        veteriner.Biyografi = model.Biyografi;

        // Çoka çok ilişkiler: eski seçimler temizlenip yenileri eklenir.
        veteriner.Uzmanliklar.Clear();
        foreach (var uzmanlik in await SeciliUzmanliklarAsync(model))
            veteriner.Uzmanliklar.Add(uzmanlik);

        veteriner.Hizmetler.Clear();
        foreach (var hizmet in await SeciliHizmetlerAsync(model))
            veteriner.Hizmetler.Add(hizmet);

        await db.SaveChangesAsync();
        await islem.CommitAsync();

        BasariMesaji($"{kullanici.AdSoyad} bilgileri güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Sil ----------------

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var veteriner = await db.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return NotFound();

        // Randevu geçmişi olan hekim silinemez (muayene kayıtları kaybolmasın).
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            HataMesaji($"{veteriner.Kullanici?.AdSoyad} adlı hekimin randevuları olduğu için silinemez.");
            return RedirectToAction(nameof(Index));
        }

        var adSoyad = veteriner.Kullanici?.AdSoyad;
        await using var islem = await db.Database.BeginTransactionAsync();

        // Müsaitlik saatleri ve uzmanlık/hizmet bağlantıları veteriner kaydıyla birlikte silinir.
        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();

        // Hekimin giriş hesabı da silinir.
        if (veteriner.Kullanici is not null)
            await kullaniciYoneticisi.DeleteAsync(veteriner.Kullanici);

        await islem.CommitAsync();

        BasariMesaji($"{adSoyad} ve giriş hesabı silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Müsaitlik saatleri ----------------

    [HttpGet]
    public async Task<IActionResult> Musaitlik(int id)
    {
        var model = await MusaitlikSayfasiGetirAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int id, [Bind(Prefix = "YeniSaat")] MusaitlikFormViewModel yeniSaat)
    {
        var sayfa = await MusaitlikSayfasiGetirAsync(id);
        if (sayfa is null)
            return NotFound();

        MusaitlikKurallariniKontrolEt(yeniSaat, sayfa);

        if (!ModelState.IsValid)
        {
            sayfa.YeniSaat = yeniSaat;
            return View(nameof(Musaitlik), sayfa);
        }

        db.MusaitlikSaatleri.Add(new MusaitlikSaati
        {
            VeterinerId = id,
            Gun = yeniSaat.Gun,
            BaslangicSaati = yeniSaat.BaslangicSaati,
            BitisSaati = yeniSaat.BitisSaati
        });
        await db.SaveChangesAsync();

        BasariMesaji($"{yeniSaat.Gun.TurkceAd()} {yeniSaat.BaslangicSaati:HH\\:mm}–{yeniSaat.BitisSaati:HH\\:mm} eklendi.");
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int saatId)
    {
        // Saatin gerçekten bu hekime ait olduğu da kontrol edilir.
        var saat = await db.MusaitlikSaatleri.FirstOrDefaultAsync(m => m.Id == saatId && m.VeterinerId == id);
        if (saat is null)
            return NotFound();

        db.MusaitlikSaatleri.Remove(saat);
        await db.SaveChangesAsync();

        BasariMesaji("Müsaitlik saati silindi.");
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    /// <summary>
    /// Yeni müsaitlik aralığı için kurallar:
    /// bitiş başlangıçtan sonra olmalı, klinik çalışma saatleri içinde kalmalı
    /// ve aynı gündeki diğer aralıklarla çakışmamalı.
    /// </summary>
    private void MusaitlikKurallariniKontrolEt(MusaitlikFormViewModel yeni, MusaitlikSayfasiViewModel sayfa)
    {
        const string alan = "YeniSaat.BitisSaati";

        if (yeni.BitisSaati <= yeni.BaslangicSaati)
        {
            ModelState.AddModelError(alan, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }

        if (sayfa.Klinik is not null &&
            (yeni.BaslangicSaati < sayfa.Klinik.AcilisSaati || yeni.BitisSaati > sayfa.Klinik.KapanisSaati))
        {
            ModelState.AddModelError(alan,
                $"Saatler klinik çalışma saatleri ({sayfa.Klinik.AcilisSaati:HH\\:mm}–{sayfa.Klinik.KapanisSaati:HH\\:mm}) içinde olmalıdır.");
        }

        // İki aralık çakışır: mevcut.Baslangic < yeni.Bitis VE yeni.Baslangic < mevcut.Bitis
        var cakisan = sayfa.Veteriner.MusaitlikSaatleri.FirstOrDefault(m =>
            m.Gun == yeni.Gun && m.BaslangicSaati < yeni.BitisSaati && yeni.BaslangicSaati < m.BitisSaati);
        if (cakisan is not null)
        {
            ModelState.AddModelError(alan,
                $"{yeni.Gun.TurkceAd()} günü {cakisan.BaslangicSaati:HH\\:mm}–{cakisan.BitisSaati:HH\\:mm} aralığıyla çakışıyor.");
        }
    }

    // ---------------- Yardımcılar ----------------

    private Task<Veteriner?> VeterinerGetirAsync(int id) =>
        db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

    private async Task<MusaitlikSayfasiViewModel?> MusaitlikSayfasiGetirAsync(int id)
    {
        var veteriner = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner is null)
            return null;

        return new MusaitlikSayfasiViewModel
        {
            Veteriner = veteriner,
            Klinik = await db.Klinikler.AsNoTracking().FirstOrDefaultAsync()
        };
    }

    private async Task SecenekleriDoldurAsync(VeterinerFormViewModel model)
    {
        model.TumUzmanliklar = await db.Uzmanliklar.AsNoTracking().OrderBy(u => u.Ad).ToListAsync();
        // Pasif hizmetler de listelenir; aksi halde düzenlemede hekimden sessizce kaldırılırlardı.
        model.TumHizmetler = await db.Hizmetler.AsNoTracking()
            .OrderByDescending(h => h.Aktif).ThenBy(h => h.Ad)
            .ToListAsync();
    }

    private Task<List<Uzmanlik>> SeciliUzmanliklarAsync(VeterinerFormViewModel model) =>
        db.Uzmanliklar.Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync();

    private Task<List<Hizmet>> SeciliHizmetlerAsync(VeterinerFormViewModel model) =>
        db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync();

    private void IdentityHatalariniEkle(IdentityResult sonuc)
    {
        foreach (var hata in sonuc.Errors.Where(h => h.Code != nameof(IdentityErrorDescriber.DuplicateUserName)))
            ModelState.AddModelError(string.Empty, hata.Description);
    }
}
