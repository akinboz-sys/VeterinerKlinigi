using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Models.ViewModels;

/// <summary>Evcil hayvan ekleme/düzenleme formu (fotoğraf yükleme dahil).</summary>
public class EvcilHayvanFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Türü")]
    public HayvanTuru? Tur { get; set; }

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    [DataType(DataType.Date)]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(0.01, 500, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    /// <summary>Düzenlemede mevcut fotoğrafı göstermek için.</summary>
    public string? MevcutFotografYolu { get; set; }

    [Display(Name = "Fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (DogumTarihi > bugun)
            yield return new ValidationResult("Doğum tarihi ileri bir tarih olamaz.", [nameof(DogumTarihi)]);
        if (DogumTarihi < bugun.AddYears(-50))
            yield return new ValidationResult("Doğum tarihi 50 yıldan eski olamaz.", [nameof(DogumTarihi)]);

        if (Fotograf is not null && FotografServisi.Dogrula(Fotograf) is { } hata)
            yield return new ValidationResult(hata, [nameof(Fotograf)]);
    }
}

/// <summary>Evcil hayvan detay sayfası: hayvan bilgisi ve aşı takvimi.</summary>
public class EvcilHayvanDetayViewModel
{
    public EvcilHayvan Hayvan { get; set; } = null!;
    public AsiTakvimi AsiTakvimi { get; set; } = null!;
}
