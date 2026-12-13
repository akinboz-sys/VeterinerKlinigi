using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

/// <summary>
/// Arka plan görevi: uygulama açıkken 5 dakikada bir çalışır ve saati geldiği hâlde
/// onaylanmamış ("Bekliyor") randevu taleplerini "Zaman Aşımı" durumuna çeker.
/// Böylece listelerde sonsuza kadar "Bekliyor" görünen eski talepler kalmaz.
/// </summary>
public class ZamanAsimiGorevi(IServiceScopeFactory kapsamFabrikasi, ILogger<ZamanAsimiGorevi> gunluk) : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        using var zamanlayici = new PeriodicTimer(Aralik);
        do
        {
            try
            {
                await CalistirAsync(iptal);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Görev hata verse de uygulama çalışmaya devam eder; bir sonraki turda tekrar denenir.
                gunluk.LogError(ex, "Zaman aşımı görevi çalışırken hata oluştu.");
            }
        }
        while (await zamanlayici.WaitForNextTickAsync(iptal));
    }

    private async Task CalistirAsync(CancellationToken iptal)
    {
        // BackgroundService tek örnektir; DbContext gibi "scoped" servisler her turda yeni kapsamdan alınır.
        using var kapsam = kapsamFabrikasi.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var simdi = DateTime.Now;
        var guncellenen = await db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani <= simdi)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Durum, RandevuDurumu.ZamanAsimi), iptal);

        if (guncellenen > 0)
            gunluk.LogInformation("{Sayi} bekleyen randevu talebi zaman aşımına uğradı.", guncellenen);
    }
}
