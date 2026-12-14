# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b191210030
- **Adı Soyadı:** Akın Boz
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub:** https://github.com/akinboz-sys/VeterinerKlinigi

Sakarya Üniversitesi — Web Programlama Dersi Proje Ödevi (2026-2027 Güz)

## Proje Hakkında

Bu proje, ASP.NET Core MVC ile geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.
Kliniğin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve çalışma saatlerini, evcil hayvanların
aşı ve muayene geçmişni ve hayvan sahiplerinin randevularını yönetir. Ayrıca bir **REST API** ve bir yapay zekâ
asistanının araç olarak çağırabileceği bir **MCP sunucusu** içerir.

| Rol | Yapabildikleri |
|-----|----------------|
| **Üye** (hayvan sahibi) | Üye olur; evcil hayvanlarını (fotoğrafıyla) ve aşı kayıtlarını yönetir; boş saatleri görüp randevu alır, iptal eder; red nedenini ve muayene notunu görür; MCP erişim anahtarı oluşturur |
| **Veteriner** | Yalnızca kendi randevularını görür; onaylar veya reddeder; saati gelen randevuya muayene notu girip randevuyu tamamlar |
| **Admin** | Klinik bilgileri, hizmetler, uzmanlık alanları ve hekimler (hesap, uzmanlık, verdiği hizmetler, müsaitlik saatleri) için CRUD; tüm randevuları filtreleyip onaylar/reddeder, hekimini veya saatini değiştirir (aynı çakışma kurallarıyla) ve siler; özet sayılar; hizmet türüne göre randevu ve ciro raporu |
| **Ziyaretçi** | Ana sayfada hizmetleri ve hekimleri görür; "Hekimlerimiz" sayfasında hekimleri uzmanlık, hizmet ve çalışma gününe göre filtreler |

### Randevu kuralları

Randevu **"Bekliyor"** durumunda oluşur; hekim veya admin onaylar yada (neden yazarak) reddeder. Bir saat ancak şu
koşulların hepsi sağlanırsa uygundur (`Services/RandevuServisi.cs`):

1. Hekim seçilen hizmeti veriyordur ve hizmet aktiftir.
2. Başlangıç + **hizmet süresi** hekimin o günkü müsaitlik aralığına sığar (müsaitlik aralıkları da klinik saatleri içindedir).
3. Hekimin bu aralıkla çakışan bekleyen/onaylı başka randevusu yoktur (iki aralık çakışır: `A.başlangıç < B.bitiş` ve `B.başlangıç < A.bitiş`).
4. Aynı hayvanın aynı saatte başka randevusu yoktur; saat geçmişte değildir ve en fazla 60 gün sonrasıdır.

Uygun değilse randevu oluşmaz ve neden açıkça yazılır (ör. _"Vet. Hekim Elif Yılmaz 10:00–10:30 arasında başka bir
randevuda. 'Genel Muayene' 30 dakika sürdüğü için 09:45–10:15 aralığı bu randevuyla çakışıyor."_). Süre ve ücret
randevu anındaki hizmet bilgisinden kopyalanır; hizmetin fiyatı sonradan değişse de geçmiş randevular etkilenmez.

Saati geldiği hâlde onaylanmamış talepler, uygulama içinde 5 dakikada bir çalışan bir arka plan görevi
(`Services/ZamanAsimiGorevi.cs`, `BackgroundService`) tarafından **"Zaman Aşımı"** durumuna çekilir; böylece listelerde
süresi geçmiş "Bekliyor" talepler kalmaz ve raporlara dahil edilmez.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ — veritabanı: SQLite
- ASP.NET Core Identity (roller: Admin, Veteriner, Uye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation ile istemci tarafı doğrulama)

## Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
cd VeterinerKlinigi
dotnet run
```

Uygulama `http://localhost:5026` adresinde açılır. İlk açılışta SQLite veritabanını (`veteriner.db`) migration'larla
oluşturur; rolleri, admin hesabını ve örnek verileri (klinik, 5 hizmet, 2 hekim, 1 üye ve 2 evcil hayvan) ekler.
Bağlantı dizesinde parola yoktur; depoda gizli bilgi bulunmaz.

### Deneme Hesapları

| Rol | E-posta | Şifre |
|-----|---------|-------|
| Admin | b191210030@sakarya.edu.tr | sau |
| Veteriner | elif.yilmaz@vetklinik.com | sau |
| Veteriner | can.kaya@vetklinik.com | sau |
| Üye | ayse.demir@ornek.com | sau |

## Proje Yapısı

```
VeterinerKlinigi/
├── Areas/Admin/          Admin paneli (Panel, Randevular, Hizmetler, Veterinerler, Uzmanliklar, Klinik)
├── Controllers/          Üye ve veteriner sayfaları (EvcilHayvanlar, AsiKayitlari, Randevular, VeterinerPaneli, Hesap, McpErisim)
│   └── Api/              REST API (VeterinerlerApi, UyeApi, RaporlarApi)
├── Services/             İş kuralları — MVC, REST API ve MCP aynı servisleri kullanır; zaman aşımı arka plan görevi
├── Mcp/                  MCP araçları ve erişim anahtarı doğrulaması
├── Data/                 DbContext, migration'lar, örnek veri, Türkçe Identity mesajları
├── Models/               Varlıklar (entity), ViewModel'ler, API DTO'ları
├── Views/                Razor sayfaları (Bootstrap 5)
└── wwwroot/js/dogrulama-tr.js   Türkçe istemci doğrulaması (virgüllü ondalık, tarih sınırları)
```

## Rapor

### Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o| Veterinerler : "hekim hesabı"
    AspNetUsers ||--o{ EvcilHayvanlar : "sahibi"
    AspNetUsers ||--o{ AspNetUserRoles : ""
    AspNetRoles ||--o{ AspNetUserRoles : ""
    Veterinerler ||--o{ MusaitlikSaatleri : "çalışma saatleri"
    Veterinerler ||--o{ VeterinerUzmanliklari : ""
    Uzmanliklar ||--o{ VeterinerUzmanliklari : ""
    Veterinerler ||--o{ VeterinerHizmetleri : "verebildiği"
    Hizmetler ||--o{ VeterinerHizmetleri : ""
    EvcilHayvanlar ||--o{ AsiKayitlari : "aşıları"
    EvcilHayvanlar ||--o{ Randevular : ""
    Veterinerler ||--o{ Randevular : ""
    Hizmetler ||--o{ Randevular : ""

    AspNetUsers {
        string Id PK
        string AdSoyad
        string Email
        string PhoneNumber
        string McpAnahtarOzeti "SHA-256, benzersiz"
        datetime McpAnahtarOlusturma
    }
    AspNetRoles {
        string Id PK
        string Name "Admin, Veteriner, Uye"
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    Klinikler {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    Hizmetler {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    Uzmanliklar {
        int Id PK
        string Ad "benzersiz"
    }
    Veterinerler {
        int Id PK
        string KullaniciId FK "benzersiz"
        string Unvan
        string Biyografi
    }
    VeterinerUzmanliklari {
        int VeterinerlerId PK, FK
        int UzmanliklarId PK, FK
    }
    VeterinerHizmetleri {
        int VeterinerlerId PK, FK
        int HizmetlerId PK, FK
    }
    MusaitlikSaatleri {
        int Id PK
        int VeterinerId FK
        int Gun "DayOfWeek"
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvanlar {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        string Notlar
    }
    Randevular {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        int SureDakika "randevu anındaki"
        decimal Ucret "randevu anındaki"
        string Durum "Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi, ZamanAsimi"
        string SahipNotu
        string MuayeneNotu
        string RedNedeni
        datetime OlusturmaZamani
    }
```

- **Çoka çok ilişkiler:** Hekim ↔ uzmanlık (`VeterinerUzmanliklari`) ve hekim ↔ verebildiği hizmet (`VeterinerHizmetleri`).
- **Bire bir:** Her veteriner kaydı bir kullanıcı hesabına bağlıdır; hekim bu hesapla giriş yapar.
- **Silme kuralları:** Randevusu olan hekim veya hizmet silinemez (`Restrict`); hizmet pasif yapılabilir.
  Evcil hayvan silinirse aşı kayıtları ve randevuları da silinir (`Cascade`), ancak yaklaşan randevusu olan hayvan silinemez.
- Enum'lar (tür, durum) okunabilir olsun diye metin olarak saklanır. Çakışma sorgusu için `(VeterinerId, BaslangicZamani)` indeksi vardır.

### Yetkilendirme ve Doğrulama

- **Rol bazlı yetki:** `[Authorize(Roles = ...)]` — Admin paneli yalnızca Admin, veteriner paneli yalnızca Veteriner,
  evcil hayvan/randevu sayfaları yalnızca Üye rolüne açıktır. Yetkisiz kullanıcı "Erişim Engellendi" sayfasını görür.
- **Kayıt düzeyinde yetki:** Servisler her sorguyu giriş yapan kullanıcının id'si ile filtreler. Bir üye adres çubuğunda
  id değiştirerek başka bir üyenin hayvanını, aşı kaydını veya randevusunu açamaz (404 döner). Hekimde yalnızca kendi
  randevularını onaylayabilir.
- **Doğrulama:** Hem sunucu (DataAnnotations, `IValidatableObject`, servis kuralları) hem istemci tarafında (jQuery
  Validation, Türkçe mesajlar) yapılır. Ör. kapanış saati açılıştan sonra olmalı, sonraki aşı dozu yapılış tarihinden
  sonra olmalı, doğum tarihi ileri bir tarih olamaz, fotoğraf yalnızca JPG/PNG/WEBP ve en fazla 2 MB olabilir.

### Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | **Randevu alma: boş hekim ve saatler (jQuery)** ![Randevu al](docs/ekran-goruntuleri/02-randevu-al.png) |
| **Evcil hayvan detayı ve aşı takvimi** ![Aşı takvimi](docs/ekran-goruntuleri/03-evcil-hayvan-asi-takvimi.png) | **Randevularım: durumlar, red nedeni** ![Randevularım](docs/ekran-goruntuleri/04-randevularim.png) |
| **Veteriner paneli: onay bekleyenler** ![Veteriner paneli](docs/ekran-goruntuleri/06-veteriner-paneli.png) | **Muayene notu ve önceki muayeneler** ![Muayene](docs/ekran-goruntuleri/07-muayene-notu.png) |
| **Admin paneli: özet** ![Admin özet](docs/ekran-goruntuleri/08-admin-ozet.png) | **Admin: randevular ve filtreler** ![Admin randevular](docs/ekran-goruntuleri/09-admin-randevular.png) |
| **Admin: hekim müsaitlik saatleri** ![Müsaitlik](docs/ekran-goruntuleri/10-admin-musaitlik.png) | **Üye: MCP erişim anahtarı** ![MCP erişimi](docs/ekran-goruntuleri/05-mcp-erisimi.png) |
| **Admin: ciro raporu (veriler REST API'den)** ![Rapor](docs/ekran-goruntuleri/12-admin-rapor.png) | **Hekimlerimiz: filtreler (veriler REST API'den)** ![Hekimlerimiz](docs/ekran-goruntuleri/11-hekimlerimiz.png) |

### REST API

API, veritabanı tablolarını (entity) değil **DTO**'ları döndürür (`Models/Dto/ApiDtolari.cs`).
Filtrelemeler LINQ ile yapılır; iş kuralları (uygun saat hesabı, çakışma kontrolü) MVC sayfalarıyla
aynı servis katmanındadır (`Services/RandevuServisi.cs`, `Services/EvcilHayvanServisi.cs`).
Hatalar `application/problem+json` biçiminde döner. Örnek istekler: [`VeterinerKlinigi/VeterinerKlinigi.http`](VeterinerKlinigi/VeterinerKlinigi.http)

**API'yi kullanan sayfalar** (veriler tarayıcıda jQuery ile API'den alınır):

- **Hekimlerimiz** (`/Hekimler`): `GET /api/veterinerler` — uzmanlık, hizmet ve gün filtreleri LINQ ile API tarafında uygulanır.
- **Admin → Raporlar** (`/Admin/Raporlar`): `GET /api/raporlar/hizmet-ciro` — tarih aralığına göre hizmet bazında randevu sayısı ve ciro; hatalı aralıkta API'nin 400 cevabı sayfada gösterilir.
- **Randevu Al** (`/Randevular/Al`): seçilen hizmet ve gün için boş hekim/saatler aynı servis metoduyla JSON olarak alınır.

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

İptal edilen, reddedilen veya zaman aşımına uğrayan randevular toplam sayıya dahil edilmez. Ciro yanlızca tamamlanan randevulardan hesaplanır.

### MCP Sunucusu (Model Context Protocol)

Uygulama, MCP destekleyen bir asistanın / istemcinin araç olarak çağırabileceği bir MCP sunucusu içerir
(resmî `ModelContextProtocol.AspNetCore` paketi). Böylece hayvan sahibi "Pamuk'un bir sonraki aşısı ne zaman?"
diye sorduğunda cevep doğrudan bu uygulamadan alınır.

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

#### MCP istemcisinden (MCP Inspector) çağrılar

Uygulamanın `/mcp` ucuna MCP Inspector ile `Authorization: Bearer <üye anahtarı>` başlığıyla bağlanıldı; 5 araç listelendi ve çağrıldı.

**`asi_takvimi` — "Pamuk'un bir sonraki aşısı ne zaman?"** (sıradaki aşı: Karma Aşı, 106 gün sonra; Kuduz gecikmiş)

![MCP Inspector – asi_takvimi](docs/ekran-goruntuleri/13-mcp-inspector-asi-takvimi.png)

**`randevu_olustur` — veri yazan araç:** girdiler ve sonuç (randevu "Bekliyor" durumunda oluştu)

| Girdiler | Sonuç |
|---|---|
| ![randevu_olustur girdileri](docs/ekran-goruntuleri/14-mcp-inspector-randevu-olustur-girdi.png) | ![randevu_olustur sonucu](docs/ekran-goruntuleri/15-mcp-inspector-randevu-olustur-sonuc.png) |

**`randevu_olustur` — çakışan saat:** randevu oluşmaz, nedeni açıklanır (_"Uzm. Vet. Hekim Can Kaya 11:00–11:15 arasında başka bir randevuda. 'Genel Muayene' 30 dakika sürdüğü için…"_)

![randevu_olustur çakışma](docs/ekran-goruntuleri/16-mcp-inspector-randevu-cakisma.png)
