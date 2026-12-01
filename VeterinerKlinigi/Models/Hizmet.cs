using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>Kliniğin sunduğu hizmet (muayene, aşı, kısırlaştırma vb.).</summary>
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(0, 1_000_000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    /// <summary>Bu hizmeti verebilen veterinerler (çoka çok).</summary>
    public ICollection<Veteriner> Veterinerler { get; set; } = [];
}
