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

_Proje geliştikçe bu bölüme veritabanı modeli (ER diyagramı) ve ekran görüntüleri eklenecektir._

### REST API

API, veritabanı tablolarını (entity) değil **DTO**'ları döndürür (`Models/Dto/ApiDtolari.cs`).
Filtrelemeler LINQ ile yapılır; iş kuralları (uygun saat hesabı, çakışma kontrolü) MVC sayfalarıyla
aynı servis katmanındadır (`Services/RandevuServisi.cs`, `Services/EvcilHayvanServisi.cs`).
Hatalar `application/problem+json` biçiminde döner. Örnek istekler: [`VeterinerKlinigi/VeterinerKlinigi.http`](VeterinerKlinigi/VeterinerKlinigi.http)

| Yöntem | Uç | Yetki | Açıklama | Durum kodları |
|--------|----|-------|----------|---------------|
| GET | `/api/veterinerler?uzmanlik=&hizmetId=&gun=` | Herkes | Tüm hekimler; uzmanlık, hizmet veya çalışma gününe göre filtre | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Tek hekim | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | Belirli bir tarihte, seçilen hizmet için uygun hekimler ve boş saatleri | 200, 400, 404 |
| GET | `/api/hizmetler?enFazlaSure=` | Herkes | Aktif hizmetler | 200 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Üye (kendi hayvanı) | Aşı geçmişi, yaklaşan ve geciken aşılar | 200, 401, 403, 404 |
| GET | `/api/randevular?durum=&yaklasan=` | Üye | Kendi randevuları | 200, 401, 403 |
| GET | `/api/randevular/{id}` | Üye (kendi randevusu) | Tek randevu | 200, 401, 403, 404 |
| POST | `/api/randevular` | Üye | Randevu oluşturur ("Bekliyor"); çakışma varsa nedenini döner | 201, 400, 401, 403 |
| GET | `/api/raporlar/hizmet-ciro?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro | 200, 400, 401, 403 |

- **401:** giriş yapılmamış · **403:** rol yetkisi yok · **404:** kayıt yok _veya başka bir kullanıcıya ait_ (varlığı belli edilmez)
- Üye uçları giriş çerezini kullanır: önce siteye giriş yapın, sonra aynı tarayıcıdan/oturumdan çağırın.

#### Örnek: Belirli bir tarihte uygun hekimler

```http
GET /api/veterinerler/uygun?hizmetId=3&tarih=2026-12-07
```

```json
HTTP/1.1 200 OK
{
  "hizmetId": 3,
  "hizmetAdi": "Kısırlaştırma",
  "sureDakika": 120,
  "tarih": "2026-12-07",
  "hekimler": [
    {
      "veterinerId": 2,
      "veterinerAdi": "Uzm. Vet. Hekim Can Kaya",
      "bosSaatler": ["12:00", "12:15", "12:30", "…", "16:00"]
    }
  ]
}
```

#### Örnek: Randevu oluşturma (başarılı ve çakışmalı)

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 2, "hizmetId": 2, "veterinerId": 1, "baslangic": "2026-12-09T11:15:00" }
```

```json
HTTP/1.1 201 Created
Location: http://localhost:5026/api/randevular/7

{
  "id": 7, "evcilHayvanId": 2, "evcilHayvanAdi": "Karabaş", "hizmet": "Aşı Uygulaması",
  "veteriner": "Vet. Hekim Elif Yılmaz", "baslangic": "2026-12-09T11:15:00", "bitis": "2026-12-09T11:30:00",
  "sureDakika": 15, "ucret": 500.0, "durum": "Bekliyor", "redNedeni": null, "muayeneNotu": null
}
```

Aynı hekime 11:00'de 30 dakikalık muayene istenirse (11:15'teki randevuyla çakışır):

```json
HTTP/1.1 400 Bad Request
{
  "title": "Randevu oluşturulamadı.",
  "status": 400,
  "detail": "Vet. Hekim Elif Yılmaz 11:15–11:30 arasında başka bir randevuda. 'Genel Muayene' 30 dakika sürdüğü için 11:00–11:30 aralığı bu randevuyla çakışıyor."
}
```

#### Örnek: Hizmet türüne göre randevu sayısı ve ciro (Admin)

```http
GET /api/raporlar/hizmet-ciro?baslangic=2026-11-01&bitis=2026-12-31
```

```json
HTTP/1.1 200 OK
{
  "baslangic": "2026-11-01", "bitis": "2026-12-31", "toplamRandevu": 4, "toplamCiro": 1250.0,
  "hizmetler": [
    { "hizmetId": 1, "hizmetAdi": "Genel Muayene", "randevuSayisi": 2, "tamamlananSayisi": 1, "ciro": 750.0 },
    { "hizmetId": 2, "hizmetAdi": "Aşı Uygulaması", "randevuSayisi": 1, "tamamlananSayisi": 1, "ciro": 500.0 },
    { "hizmetId": 3, "hizmetAdi": "Kısırlaştırma", "randevuSayisi": 1, "tamamlananSayisi": 0, "ciro": 0 }
  ]
}
```

Randevu sayısına iptal edilen ve reddedilen randevular dahil edilmez; ciro yalnızca tamamlanan randevulardan hesaplanır.

### MCP Sunucusu (Model Context Protocol)

Uygulama, MCP destekleyen bir asistanın / istemcinin araç olarak çağırabileceği bir MCP sunucusu içerir
(resmî `ModelContextProtocol.AspNetCore` paketi). Böylece hayvan sahibi "Pamuk'un bir sonraki aşısı ne zaman?"
diye sorduğunda cevap doğrudan bu uygulamadan alınır.

- **Adres:** `http://localhost:5026/mcp` · **Bağlantı türü:** Streamable HTTP (durumsuz)
- **Yetkilendirme:** `Authorization: Bearer <erişim anahtarı>`. Üye, anahtarını sitede **MCP Erişimi** sayfasından oluşturur
  veya iptal eder. Anahtar yalnızca oluşturulduğu anda gösterilir; veritabanında yalnızca SHA-256 özeti tutulur.
  Anahtarsız, yanlış veya iptal edilmiş anahtarla gelen istekler **401** alır.
- **Veri izolasyonu:** Araçlar kullanıcı kimliğini istemciden değil, doğrulanan anahtardan alır; yalnızca o üyenin
  hayvanları ve randevuları görülebilir.
- **Tek yerde iş kuralı:** Araçlar MVC sayfaları ve REST API ile aynı servisleri (`RandevuServisi`, `EvcilHayvanServisi`) kullanır.

| Araç | Parametreler | Ne yapar | Veri yazar mı? |
|------|--------------|----------|----------------|
| `hizmetleri_listele` | – | Aktif hizmetler (id, süre, ücret) ve hizmeti veren hekimler | Hayır |
| `evcil_hayvanlarim` | – | Üyenin evcil hayvanları | Hayır |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün boş olan hekim ve saatler | Hayır |
| `asi_takvimi` | `hayvanAdi` | Geçmiş, yaklaşan ve geciken aşılar; sıradaki aşı ve kalan gün | Hayır |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `not` | "Bekliyor" durumunda randevu; çakışma varsa nedenini açıklar | **Evet** |

Kod: [`VeterinerKlinigi/Mcp/VeterinerMcpAraclari.cs`](VeterinerKlinigi/Mcp/VeterinerMcpAraclari.cs),
kimlik doğrulama: [`VeterinerKlinigi/Mcp/McpAnahtarDogrulayici.cs`](VeterinerKlinigi/Mcp/McpAnahtarDogrulayici.cs)

#### MCP Inspector ile bağlanma

1. Uygulamayı çalıştırın, üye olarak giriş yapın ve **MCP Erişimi → Anahtar Oluştur** ile anahtarınızı alın.
2. `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
3. Transport Type: **Streamable HTTP**, URL: `http://localhost:5026/mcp`
4. Authentication bölümüne başlık adı `Authorization`, değeri `Bearer vk_...` yazın → **Connect** → **Tools → List Tools**.

#### Örnek araç çağrıları

`asi_takvimi` · `{ "hayvanAdi": "Pamuk" }`

```json
{
  "evcilHayvan": "Pamuk",
  "bugun": "2026-12-08",
  "siradakiAsi": { "asi": "Karma Aşı", "tarih": "2027-03-30", "kalanGun": 112 },
  "yaklasan": [ { "asi": "Karma Aşı", "tarih": "2027-03-30" } ],
  "geciken": [ { "asi": "Kuduz", "gerekenTarih": "2026-12-07" } ],
  "gecmis": [
    { "asi": "Karma Aşı", "yapildigiTarih": "2026-03-30" },
    { "asi": "Kuduz", "yapildigiTarih": "2025-12-07" }
  ]
}
```

`randevu_olustur` · `{ "hayvanAdi": "Karabaş", "hizmetId": 1, "veterinerId": 1, "tarih": "2026-12-14", "saat": "09:45" }`

```json
{
  "basarili": false,
  "neden": "Vet. Hekim Elif Yılmaz 10:00–10:15 arasında başka bir randevuda. 'Genel Muayene' 30 dakika sürdüğü için 09:45–10:15 aralığı bu randevuyla çakışıyor."
}
```

_MCP Inspector ekran görüntüsü eklenecektir._
