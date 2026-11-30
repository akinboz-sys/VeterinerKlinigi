using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>Veteriner uzmanlık alanı (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.).</summary>
public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = [];
}
