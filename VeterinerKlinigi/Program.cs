using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol;
using VeterinerKlinigi.Mcp;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQLite (bağlantı dizesinde parola yok, appsettings.json içinde tutulabilir).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi bulunamadı.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Kimlik doğrulama: ASP.NET Core Identity + roller.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" istendiği için şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddDefaultTokenProviders();

// İş kuralları servis katmanında (MVC, REST API ve MCP aynı servisleri kullanır).
builder.Services.AddScoped<EvcilHayvanServisi>();
builder.Services.AddScoped<FotografServisi>();
builder.Services.AddScoped<RandevuServisi>();

// ---------------- MCP (Model Context Protocol) sunucusu ----------------
// İstemci (ör. MCP Inspector) "Authorization: Bearer vk_..." başlığıyla bağlanır.
// Anahtar, üyenin "MCP Erişimi" sayfasında oluşturulur. Uç yalnızca Üye rolüne açıktır.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<McpAnahtarServisi>();
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.SemaAdi, null);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(McpAnahtarDogrulayici.PolitikaAdi, politika => politika
        .AddAuthenticationSchemes(McpAnahtarDogrulayici.SemaAdi)
        .RequireAuthenticatedUser()
        .RequireRole(Roller.Uye));

builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "veteriner-klinigi", Version = "1.0.0" };
    })
    // Durumsuz (stateless) HTTP: her istek kendi kimliğiyle ayrı işlenir.
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VeterinerMcpAraclari>(new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
    {
        // Araç cevapları HTML'e gömülmez; Türkçe karakterler ve tırnaklar kaçış dizisi (ç, ') olmadan yazılsın.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    });

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // REST API (/api/...) isteklerinde giriş sayfasına yönlendirmek yerine doğru HTTP kodu döner:
    // giriş yapılmamışsa 401, yetkisi yoksa 403.
    options.Events.OnRedirectToLogin = baglam => ApiIstegiMi(baglam.Request)
        ? DurumKoduYaz(baglam.Response, StatusCodes.Status401Unauthorized)
        : VarsayilanYonlendirme(baglam);
    options.Events.OnRedirectToAccessDenied = baglam => ApiIstegiMi(baglam.Request)
        ? DurumKoduYaz(baglam.Response, StatusCodes.Status403Forbidden)
        : VarsayilanYonlendirme(baglam);

    static bool ApiIstegiMi(HttpRequest istek) => istek.Path.StartsWithSegments("/api");
    static Task DurumKoduYaz(HttpResponse cevap, int kod) { cevap.StatusCode = kod; return Task.CompletedTask; }
    static Task VarsayilanYonlendirme(Microsoft.AspNetCore.Authentication.RedirectContext<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions> baglam)
    {
        baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    }
});

builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama (ör. sayı alanına harf girilmesi) hata mesajları Türkçe.
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı giriniz.");
    mesajlar.SetValueMustNotBeNullAccessor(alan => $"{alan} alanı boş bırakılamaz.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçersiz.");
    mesajlar.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' geçersiz bir değer.");
    mesajlar.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçersiz.");
    mesajlar.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' geçersiz bir değer.");
    mesajlar.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçersiz.");
    mesajlar.SetNonPropertyValueMustBeANumberAccessor(() => "Geçerli bir sayı giriniz.");
    mesajlar.SetMissingKeyOrValueAccessor(() => "Değer zorunludur.");
    mesajlar.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
})
.AddJsonOptions(options =>
{
    // API cevaplarında enum'lar metin ("Bekliyor"), Türkçe karakterler okunur biçimde yazılır.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Tarih, saat ve para birimi Türkçe biçimde gösterilir.
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Admin paneli: /Admin/{controller}/{action}
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: http://localhost:5026/mcp (geçerli üye anahtarı olmadan 401).
app.MapMcp("/mcp").RequireAuthorization(McpAnahtarDogrulayici.PolitikaAdi);

// Migration'ları uygula, rolleri, admin hesabını ve örnek verileri oluştur.
await VeriTohumlayici.TohumlaAsync(app.Services);

app.Run();
