using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Evcil hayvan için bir hekimden alınan randevu.
/// Süre ve ücret, randevu alındığı andaki hizmet bilgisinden kopyalanır;
/// böylece hizmetin fiyatı sonradan değişse de geçmiş randevular etkilenmez.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [DataType(DataType.Currency)]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [StringLength(500)]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}
