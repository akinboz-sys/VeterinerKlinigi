using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>Bir evcil hayvana yapılan aşı ve bir sonraki doz tarihi.</summary>
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    [DataType(DataType.Date)]
    public DateOnly YapildigiTarih { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    [DataType(DataType.Date)]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500)]
    [Display(Name = "Not")]
    public string? Notlar { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Yapıldığı tarih ileri bir tarih olamaz.", [nameof(YapildigiTarih)]);

        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi <= YapildigiTarih)
            yield return new ValidationResult("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);
    }
}
