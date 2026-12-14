using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models;

/// <summary>Admin randevu düzenleme formu: hekim, tarih, saat ve not değiştirilebilir.</summary>
public class RandevuDuzenleViewModel
{
    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    // Formdan gelmeyen bilgiler.
    [ValidateNever] public Randevu Randevu { get; set; } = null!;
    [ValidateNever] public List<Veteriner> Veterinerler { get; set; } = [];
}
