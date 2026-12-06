using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.Dto;

// REST API entity yerine bu DTO'ları döndürür:
// - veritabanı yapısı (ör. SahipId, navigasyon özellikleri) dışarı açılmaz,
// - JSON'a dönüştürürken döngüsel referans sorunu olmaz,
// - API'nin sözleşmesi entity değişse de sabit kalır.

public record HizmetOzetDto(int Id, string Ad);

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(
    int Id,
    string AdSoyad,
    string? Unvan,
    List<string> Uzmanliklar,
    List<HizmetOzetDto> Hizmetler,
    List<string> CalismaGunleri);

public record UygunHekimDto(int VeterinerId, string VeterinerAdi, List<string> BosSaatler);

public record UygunHekimlerDto(int HizmetId, string HizmetAdi, int SureDakika, DateOnly Tarih, List<UygunHekimDto> Hekimler);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi, string? Notlar);

public record AsiTakvimiDto(
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    List<AsiDto> Gecmis,
    List<AsiDto> Yaklasan,
    List<AsiDto> Geciken);

public record RandevuDto(
    int Id,
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    string Hizmet,
    string Veteriner,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    string Durum,
    string? RedNedeni,
    string? MuayeneNotu);

/// <summary>POST /api/randevular istek gövdesi (doğrulama nitelikleri için sınıf olarak tanımlandı).</summary>
public class RandevuOlusturDto
{
    [Required(ErrorMessage = "evcilHayvanId zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "hizmetId zorunludur.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "veterinerId zorunludur.")]
    public int? VeterinerId { get; set; }

    /// <summary>Ör. "2026-12-09T11:00:00"</summary>
    [Required(ErrorMessage = "baslangic zorunludur (ör. 2026-12-09T11:00:00).")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "not en fazla 500 karakter olabilir.")]
    public string? Not { get; set; }
}

public record HizmetCiroDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public record CiroRaporuDto(
    DateOnly Baslangic,
    DateOnly Bitis,
    int ToplamRandevu,
    decimal ToplamCiro,
    List<HizmetCiroDto> Hizmetler);
