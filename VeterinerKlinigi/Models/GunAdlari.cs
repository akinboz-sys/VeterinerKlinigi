using System.Globalization;

namespace VeterinerKlinigi.Models;

/// <summary>Haftanın günlerini Türkçe adlarıyla ve Pazartesi'den başlayan sırayla kullanmak için yardımcılar.</summary>
public static class GunAdlari
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    /// <summary>Pazartesi'den Pazar'a hafta günleri.</summary>
    public static readonly DayOfWeek[] HaftaninGunleri =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    /// <summary>Ör. DayOfWeek.Monday → "Pazartesi"</summary>
    public static string TurkceAd(this DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);

    /// <summary>Sıralama için: Pazartesi = 0 ... Pazar = 6 (DayOfWeek'te Pazar = 0'dır).</summary>
    public static int HaftaSirasi(this DayOfWeek gun) => ((int)gun + 6) % 7;
}
