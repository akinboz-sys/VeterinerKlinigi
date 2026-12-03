namespace VeterinerKlinigi.Services;

/// <summary>Evcil hayvan fotoğraflarını wwwroot/uploads/hayvanlar klasörüne kaydeder ve siler.</summary>
public class FotografServisi(IWebHostEnvironment ortam)
{
    public const long EnBuyukBoyut = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const string Klasor = "uploads/hayvanlar";

    /// <summary>Dosya uygun değilse hata mesajı, uygunsa null döner.</summary>
    public static string? Dogrula(IFormFile dosya)
    {
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            return "Yalnızca JPG, PNG veya WEBP fotoğraf yükleyebilirsiniz.";
        if (dosya.Length == 0)
            return "Seçilen dosya boş.";
        if (dosya.Length > EnBuyukBoyut)
            return "Fotoğraf en fazla 2 MB olabilir.";
        return null;
    }

    /// <summary>Dosyayı rastgele bir adla kaydeder ve sayfada kullanılacak yolu döndürür (ör. /uploads/hayvanlar/abc.jpg).</summary>
    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var klasorYolu = Path.Combine(ortam.WebRootPath, Klasor);
        Directory.CreateDirectory(klasorYolu);

        // Kullanıcının verdiği dosya adı kullanılmaz (güvenlik): GUID + uzantı.
        var dosyaAdi = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using var akis = File.Create(Path.Combine(klasorYolu, dosyaAdi));
        await dosya.CopyToAsync(akis);

        return $"/{Klasor}/{dosyaAdi}";
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith($"/{Klasor}/"))
            return;

        var tamYol = Path.Combine(ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(tamYol))
            File.Delete(tamYol);
    }
}
