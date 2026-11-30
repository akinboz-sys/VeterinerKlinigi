using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

/// <summary>Identity kullanıcısı. Admin, veteriner ve hayvan sahibi (üye) bu tabloda tutulur.</summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    /// <summary>Kullanıcı bir veteriner ise bağlı veteriner kaydı.</summary>
    public Veteriner? Veteriner { get; set; }

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = [];
}
