using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinerKlinigi.Models;

public static class EnumUzantilari
{
    /// <summary>Enum değerinin [Display(Name = ...)] ile verilen Türkçe adı (ör. Kopek → "Köpek", Onaylandi → "Onaylandı").</summary>
    public static string Ad(this Enum deger) =>
        deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? deger.ToString();

    /// <summary>Randevu durumunun Bootstrap rozet rengi.</summary>
    public static string RozetSinifi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-success",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.Tamamlandi => "text-bg-primary",
        RandevuDurumu.ZamanAsimi => "text-bg-dark",
        _ => "text-bg-secondary"
    };
}
