using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigi.Models.ViewModels;

/// <summary>
/// Randevu alma formu. Hekim ve saat, sayfadaki uygun saat listesinden (jQuery ile) seçilir;
/// sunucu aynı kuralları tekrar kontrol eder.
/// </summary>
public class RandevuAlViewModel
{
    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Tarih")]
    [DataType(DataType.Date)]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Listeden bir hekim ve saat seçiniz.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Listeden bir hekim ve saat seçiniz.")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Not (isteğe bağlı)")]
    public string? SahipNotu { get; set; }

    // Seçenek listeleri (formdan gelmez).
    [ValidateNever] public List<EvcilHayvan> Hayvanlar { get; set; } = [];
    [ValidateNever] public List<Hizmet> Hizmetler { get; set; } = [];
}
