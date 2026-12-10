using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

/// <summary>Klinikte görev yapan veteriner hekim. Giriş yapabilmesi için bir kullanıcı hesabına bağlıdır.</summary>
public class Veteriner
{
    public int Id { get; set; }

    [Required]
    public string KullaniciId { get; set; } = string.Empty;
    public ApplicationUser? Kullanici { get; set; }

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    /// <summary>Ör. "Vet. Hekim Elif Yılmaz". Kullanici yüklenmiş olmalıdır; veritabanında tutulmaz.</summary>
    [NotMapped]
    public string TamAd => $"{Unvan} {Kullanici?.AdSoyad}".Trim();

    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = [];

    /// <summary>Hekimin verebildiği hizmetler.</summary>
    public ICollection<Hizmet> Hizmetler { get; set; } = [];

    public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = [];

    public ICollection<Randevu> Randevular { get; set; } = [];
}
