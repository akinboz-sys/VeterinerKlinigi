# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b191210030
- **Adı Soyadı:** Akın Boz
- **Ders Grubu:** _(doldurulacak)_
- **GitHub:** https://github.com/akinboz-sys/VeterinerKlinigi

Sakarya Üniversitesi — Web Programlama Dersi Proje Ödevi (2026-2027 Güz)

## Proje Hakkında

Bu proje, ASP.NET Core MVC ile geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.
Sistem; kliniğin sunduğu hizmetleri (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.),
veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, evcil hayvanların muayene ve aşı
geçmişini ve hayvan sahiplerinin randevularını yönetir.

Planlanan başlıca özellikler:

- **Hizmet ve hekim yönetimi:** Hizmetlerin süre/ücret bilgileri, hekimlerin uzmanlık alanları ve müsaitlik saatleri
- **Hayvan sahibi ve evcil hayvan:** Üyelik, birden fazla evcil hayvan kaydı, aşı kayıtları ve muayene notları
- **Randevu sistemi:** Hekim müsaitliği ve hizmet süresi dikkate alınarak çakışma kontrolü; "Bekliyor → Onaylandı / Reddedildi" onay akışı
- **REST API:** LINQ ile filtreleme yapan, DTO döndüren raporlama uçları
- **MCP sunucusu:** Bir yapay zekâ asistanının çağırabileceği araçlar (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`)
- **Rol bazlı yetkilendirme:** Admin, Veteriner ve Üye rolleri (ASP.NET Core Identity)

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
cd VeterinerKlinigi
dotnet run
```

Uygulama ilk açılışta SQLite veritabanını (`veteriner.db`) oluşturur, rolleri ve örnek verileri ekler.

### Deneme Hesapları

| Rol | E-posta | Şifre |
|-----|---------|-------|
| Admin | b191210030@sakarya.edu.tr | sau |
| Veteriner | elif.yilmaz@vetklinik.com | sau |
| Veteriner | can.kaya@vetklinik.com | sau |
| Üye | ayse.demir@ornek.com | sau |

## Rapor

_Proje geliştikçe bu bölüme veritabanı modeli (ER diyagramı), ekran görüntüleri, REST API uçları ve
MCP araçları eklenecektir._
