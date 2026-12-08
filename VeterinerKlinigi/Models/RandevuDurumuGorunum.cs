using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinerKlinigi.Models;

/// <summary>Hayvan türünün Türkçe adı ([Display] niteliğinden, ör. Kopek → "Köpek").</summary>
public static class HayvanTuruGorunum
{
    public static string Ad(this HayvanTuru tur) =>
        typeof(HayvanTuru).GetField(tur.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? tur.ToString();
}

/// <summary>Randevu durumunun sayfalardaki Türkçe adı ve rozet rengi.</summary>
public static class RandevuDurumuGorunum
{
    public static string Ad(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        _ => durum.ToString()
    };

    public static string RozetSinifi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-success",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.Tamamlandi => "text-bg-primary",
        _ => "text-bg-secondary"
    };
}
