using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Mcp;

/// <summary>
/// Üyelerin MCP istemcisini bağlamak için kullandığı kişisel erişim anahtarı.
/// Anahtar rastgele üretilir, kullanıcıya bir kez gösterilir; veritabanında yalnızca SHA-256 özeti tutulur
/// (veritabanı ele geçse bile anahtarlar okunamaz).
/// </summary>
public class McpAnahtarServisi(ApplicationDbContext db)
{
    private const string OnEk = "vk_";

    /// <summary>Yeni anahtar üretir (eskisi geçersiz olur) ve düz metin anahtarı döndürür.</summary>
    public async Task<string> YeniAnahtarOlusturAsync(string kullaniciId)
    {
        var kullanici = await db.Users.FirstAsync(k => k.Id == kullaniciId);
        var anahtar = OnEk + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

        kullanici.McpAnahtarOzeti = Ozet(anahtar);
        kullanici.McpAnahtarOlusturma = DateTime.Now;
        await db.SaveChangesAsync();
        return anahtar;
    }

    public async Task IptalEtAsync(string kullaniciId)
    {
        var kullanici = await db.Users.FirstAsync(k => k.Id == kullaniciId);
        kullanici.McpAnahtarOzeti = null;
        kullanici.McpAnahtarOlusturma = null;
        await db.SaveChangesAsync();
    }

    /// <summary>Anahtara sahip kullanıcıyı bulur; geçersizse null.</summary>
    public Task<ApplicationUser?> KullaniciBulAsync(string anahtar)
    {
        if (string.IsNullOrWhiteSpace(anahtar) || !anahtar.StartsWith(OnEk))
            return Task.FromResult<ApplicationUser?>(null);

        var ozet = Ozet(anahtar.Trim());
        return db.Users.FirstOrDefaultAsync(k => k.McpAnahtarOzeti == ozet);
    }

    private static string Ozet(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar))).ToLowerInvariant();
}
