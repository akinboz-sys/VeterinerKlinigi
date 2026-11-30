namespace VeterinerKlinigi.Models.ViewModels;

public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Veteriner> Veterinerler { get; set; } = [];
}
