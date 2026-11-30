namespace VeterinerKlinigi.Models;

/// <summary>Sistemdeki rol adları. [Authorize(Roles = ...)] içinde bu sabitler kullanılır.</summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] Tumu = [Admin, Veteriner, Uye];
}
