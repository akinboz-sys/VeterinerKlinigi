using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>Klinik bilgileri. Uygulama tek bir klinik üzerinde çalışır (tabloda tek kayıt bulunur).</summary>
public class Klinik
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

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);
}
