using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Uygulama açılırken veritabanını günceller (migration), rolleri ve admin hesabını oluşturur.
/// Veritabanı boşsa denemek için örnek klinik, hizmet, hekim, üye ve evcil hayvan verisi ekler.
/// </summary>
public static class VeriTohumlayici
{
    public const string AdminEmail = "b191210030@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    /// <summary>Örnek hesapların (veteriner ve üye) ortak deneme şifresi.</summary>
    private const string OrnekSifre = "sau";

    public static async Task TohumlaAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var rolYoneticisi = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var rol in Roller.Tumu)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        await KullaniciGetirVeyaOlusturAsync(kullaniciYoneticisi, AdminEmail, "Site Yöneticisi", AdminSifre, Roller.Admin);

        // Örnek veri yalnızca ilk çalıştırmada eklenir.
        if (await db.Hizmetler.AnyAsync())
            return;

        db.Klinikler.Add(new Klinik
        {
            Ad = "Sakarya Veteriner Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        var muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 750, Aciklama = "Genel sağlık kontrolü" };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500 };
        var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4000 };
        var disTemizligi = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2000 };
        var bakim = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 900 };
        db.Hizmetler.AddRange(muayene, asi, kisirlastirma, disTemizligi, bakim);

        var kucukHayvan = new Uzmanlik { Ad = "Küçük Hayvan" };
        var egzotik = new Uzmanlik { Ad = "Egzotik Hayvan" };
        var cerrahi = new Uzmanlik { Ad = "Cerrahi" };
        var dermatoloji = new Uzmanlik { Ad = "Dermatoloji" };
        db.Uzmanliklar.AddRange(kucukHayvan, egzotik, cerrahi, dermatoloji);

        var elifHesap = await KullaniciGetirVeyaOlusturAsync(kullaniciYoneticisi, "elif.yilmaz@vetklinik.com", "Elif Yılmaz", OrnekSifre, Roller.Veteriner);
        var canHesap = await KullaniciGetirVeyaOlusturAsync(kullaniciYoneticisi, "can.kaya@vetklinik.com", "Can Kaya", OrnekSifre, Roller.Veteriner);

        var elif = new Veteriner
        {
            KullaniciId = elifHesap.Id,
            Unvan = "Vet. Hekim",
            Uzmanliklar = [kucukHayvan, dermatoloji],
            Hizmetler = [muayene, asi, bakim],
            MusaitlikSaatleri = HaftaIci(new TimeOnly(9, 0), new TimeOnly(17, 0))
        };
        var can = new Veteriner
        {
            KullaniciId = canHesap.Id,
            Unvan = "Uzm. Vet. Hekim",
            Uzmanliklar = [cerrahi, egzotik, kucukHayvan],
            Hizmetler = [muayene, asi, kisirlastirma, disTemizligi],
            MusaitlikSaatleri = HaftaIci(new TimeOnly(10, 0), new TimeOnly(18, 0))
        };
        db.Veterinerler.AddRange(elif, can);

        var ayse = await KullaniciGetirVeyaOlusturAsync(kullaniciYoneticisi, "ayse.demir@ornek.com", "Ayşe Demir", OrnekSifre, Roller.Uye);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        db.EvcilHayvanlar.AddRange(
            new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = HayvanTuru.Kedi,
                Irk = "Van Kedisi",
                DogumTarihi = bugun.AddYears(-3),
                Kilo = 4.2m,
                SahipId = ayse.Id,
                AsiKayitlari =
                [
                    new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddMonths(-8), SonrakiDozTarihi = bugun.AddMonths(4) },
                    new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddDays(-358), SonrakiDozTarihi = bugun.AddDays(7) }
                ]
            },
            new EvcilHayvan
            {
                Ad = "Karabaş",
                Tur = HayvanTuru.Kopek,
                Irk = "Golden Retriever",
                DogumTarihi = bugun.AddYears(-5),
                Kilo = 31.5m,
                SahipId = ayse.Id,
                AsiKayitlari =
                [
                    new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-2), SonrakiDozTarihi = bugun.AddMonths(10) }
                ]
            });

        await db.SaveChangesAsync();
    }

    private static readonly DayOfWeek[] HaftaIciGunleri =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    private static List<MusaitlikSaati> HaftaIci(TimeOnly baslangic, TimeOnly bitis) =>
        HaftaIciGunleri
            .Select(gun => new MusaitlikSaati { Gun = gun, BaslangicSaati = baslangic, BitisSaati = bitis })
            .ToList();

    private static async Task<ApplicationUser> KullaniciGetirVeyaOlusturAsync(
        UserManager<ApplicationUser> yonetici, string email, string adSoyad, string sifre, string rol)
    {
        var kullanici = await yonetici.FindByEmailAsync(email);
        if (kullanici is null)
        {
            kullanici = new ApplicationUser { UserName = email, Email = email, AdSoyad = adSoyad, EmailConfirmed = true };
            var sonuc = await yonetici.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException(
                    $"{email} oluşturulamadı: {string.Join(", ", sonuc.Errors.Select(e => e.Description))}");
        }

        if (!await yonetici.IsInRoleAsync(kullanici, rol))
            await yonetici.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }
}
