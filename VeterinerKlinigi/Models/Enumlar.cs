using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public enum HayvanTuru
{
    Kedi,
    [Display(Name = "Köpek")] Kopek,
    [Display(Name = "Kuş")] Kus,
    [Display(Name = "Tavşan")] Tavsan,
    Hamster,
    [Display(Name = "Sürüngen")] Surungen,
    [Display(Name = "Diğer")] Diger
}

public enum RandevuDurumu
{
    Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    Reddedildi,
    [Display(Name = "Tamamlandı")] Tamamlandi,
    [Display(Name = "İptal Edildi")] IptalEdildi,

    /// <summary>Saati geldiği hâlde onaylanmamış talep (arka plan görevi tarafından işaretlenir).</summary>
    [Display(Name = "Zaman Aşımı")] ZamanAsimi
}
