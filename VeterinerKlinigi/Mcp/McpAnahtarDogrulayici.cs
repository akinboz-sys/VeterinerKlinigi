using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Mcp;

/// <summary>
/// MCP ucu için kimlik doğrulama: "Authorization: Bearer vk_..." başlığındaki anahtarı kontrol eder.
/// Anahtar geçerliyse kullanıcıyı rolleriyle birlikte oturum açmış sayar; değilse 401 döner.
/// </summary>
public class McpAnahtarDogrulayici(
    IOptionsMonitor<AuthenticationSchemeOptions> secenekler,
    ILoggerFactory gunluk,
    UrlEncoder kodlayici,
    McpAnahtarServisi anahtarlar,
    SignInManager<ApplicationUser> girisYoneticisi)
    : AuthenticationHandler<AuthenticationSchemeOptions>(secenekler, gunluk, kodlayici)
{
    public const string SemaAdi = "McpAnahtari";
    public const string PolitikaAdi = "McpUye";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var kullanici = await anahtarlar.KullaniciBulAsync(baslik["Bearer ".Length..].Trim());
        if (kullanici is null)
            return AuthenticateResult.Fail("Geçersiz MCP erişim anahtarı.");

        // Identity'nin kendi yöntemiyle kullanıcı kimliği (id, e-posta, roller) oluşturulur.
        var kimlik = await girisYoneticisi.CreateUserPrincipalAsync(kullanici);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(kimlik.Claims, SemaAdi));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
