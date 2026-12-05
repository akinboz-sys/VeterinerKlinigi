using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels;

/// <summary>Admin ve veteriner randevu listesinin filtreleri ve sonuçları.</summary>
public class RandevuListesiViewModel
{
    public RandevuDurumu? Durum { get; set; }
    public int? VeterinerId { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? Tarih { get; set; }

    public List<Randevu> Randevular { get; set; } = [];

    /// <summary>Hekim filtresi için (yalnızca admin sayfasında dolu).</summary>
    public List<Veteriner> Veterinerler { get; set; } = [];
}

/// <summary>Randevu reddetme formu.</summary>
public class RandevuReddetViewModel
{
    public Randevu Randevu { get; set; } = null!;

    [Required(ErrorMessage = "{0} yazınız.")]
    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Red nedeni")]
    public string? RedNedeni { get; set; }
}

/// <summary>Muayene notu formu (hekim).</summary>
public class MuayeneViewModel
{
    public Randevu Randevu { get; set; } = null!;

    [Required(ErrorMessage = "{0} boş olamaz.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string? MuayeneNotu { get; set; }
}
