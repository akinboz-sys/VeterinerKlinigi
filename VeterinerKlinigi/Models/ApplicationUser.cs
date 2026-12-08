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

    /// <summary>
    /// MCP erişim anahtarının SHA-256 özeti (hex). Anahtarın kendisi saklanmaz;
    /// kullanıcıya yalnızca oluşturulduğu anda bir kez gösterilir.
    /// </summary>
    [StringLength(64)]
    public string? McpAnahtarOzeti { get; set; }

    public DateTime? McpAnahtarOlusturma { get; set; }
}
