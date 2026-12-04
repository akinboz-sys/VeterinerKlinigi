using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models;

/// <summary>
/// Veteriner ekleme/düzenleme formu. Hekim bilgileri iki tabloya yazılır:
/// ad, e-posta, telefon ve şifre kullanıcı hesabına (AspNetUsers); unvan ve biyografi Veterinerler tablosuna.
/// </summary>
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta (giriş için)")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    /// <summary>Eklerken zorunlu; düzenlerken boş bırakılırsa şifre değişmez.</summary>
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanlikIdleri { get; set; } = [];

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = [];

    // Formdaki onay kutuları için seçenek listeleri (formdan gelmez, doğrulanmaz).
    [ValidateNever] public List<Uzmanlik> TumUzmanliklar { get; set; } = [];
    [ValidateNever] public List<Hizmet> TumHizmetler { get; set; } = [];
}

/// <summary>Bir hekime müsaitlik saati ekleme formu.</summary>
public class MusaitlikFormViewModel
{
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Başlangıç")]
    [DataType(DataType.Time)]
    public TimeOnly BaslangicSaati { get; set; } = new(9, 0);

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Bitiş")]
    [DataType(DataType.Time)]
    public TimeOnly BitisSaati { get; set; } = new(17, 0);
}

/// <summary>Müsaitlik sayfası: hekim, mevcut saatleri ve yeni saat formu.</summary>
public class MusaitlikSayfasiViewModel
{
    public Veteriner Veteriner { get; set; } = null!;
    public Klinik? Klinik { get; set; }
    public MusaitlikFormViewModel YeniSaat { get; set; } = new();
}
