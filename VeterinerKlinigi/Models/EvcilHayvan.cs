using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>Bir hayvan sahibine (üye) ait evcil hayvan.</summary>
public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Türü")]
    public HayvanTuru Tur { get; set; }

    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [StringLength(260)]
    public string? FotografYolu { get; set; }

    /// <summary>Hayvanın sahibi olan kullanıcı. Yetki kontrolü bu alana göre yapılır.</summary>
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = [];

    public ICollection<Randevu> Randevular { get; set; } = [];
}
