using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>Klinik bilgileri. Uygulama tek bir klinik üzerinde çalışır (tabloda tek kayıt bulunur).</summary>
public class Klinik : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Açılış Saati")]
    [DataType(DataType.Time)]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    [DataType(DataType.Time)]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    /// <summary>Sunucu tarafı doğrulama: kapanış saati açılış saatinden sonra olmalı.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
            yield return new ValidationResult("Kapanış saati açılış saatinden sonra olmalıdır.", [nameof(KapanisSaati)]);
    }
}
