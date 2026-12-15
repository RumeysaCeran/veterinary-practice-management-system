# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

ASP.NET Core MVC (.NET 10) ile geliştirilen; veteriner kliniklerinin hizmetlerini, hekimlerini,
evcil hayvanların muayene/aşı geçmişini ve randevuları yöneten web uygulaması. Uygulama ayrıca
bir yapay zeka asistanının çağırabileceği bir MCP (Model Context Protocol) sunucusu içerir.

## Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- PostgreSQL + Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation)

## Proje Yapısı

```
veterinary-practice-management-system.sln
veterinary-practice-management-system/
├── Areas/Admin/     Admin paneli (controller + view)
├── Areas/Vet/       Veteriner hekim paneli
├── Api/             REST API controller'ları
├── Controllers/     Üye ve herkese açık sayfaların controller'ları
├── Data/            DbContext, migration'lar, seed verisi
├── DTOs/            API ve MCP'nin döndürdüğü veri transfer nesneleri
├── Infrastructure/  Model binder, kimlik doğrulama, ortak yardımcılar
├── Mcp/             MCP sunucusu araçları
├── Models/          Domain (entity) sınıfları ve form/view modelleri
├── Services/        İş kuralları (MVC, API ve MCP ortak kullanır)
├── Views/           Razor view'ları
└── wwwroot/         Statik dosyalar (css, js, kütüphaneler)
```

## Kurulum

1. .NET 10 SDK (veya Visual Studio 2026) ve PostgreSQL kurulu olmalıdır.
2. Veritabanı bağlantı dizesini **user-secrets** ile tanımlayın (parola depoya konmaz):

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=veterinary_practice_management_system;Username=postgres;Password=PAROLANIZ" --project veterinary-practice-management-system
   ```

   Visual Studio'da: proje üzerinde sağ tık → **Manage User Secrets**.

3. Projeyi çalıştırın: Visual Studio'da `veterinary-practice-management-system.sln` açılıp F5, ya da:

   ```powershell
   dotnet run --project veterinary-practice-management-system
   ```

   NuGet paketleri ilk derlemede otomatik indirilir. Uygulama açılırken bekleyen migration'lar
   uygulanır ve örnek veriler eklenir; ayrıca `dotnet ef database update` çalıştırmak gerekmez.

## Demo Hesaplar

| Rol | E-posta | Parola |
|---|---|---|
| Admin | admin@vetklinik.com | Admin123! |
| Veteriner | ayse.yilmaz@vetklinik.com | Vet123! |
| Veteriner | mehmet.kaya@vetklinik.com | Vet123! |
| Üye | zeynep.demir@ornek.com | Uye123! |
| Üye | can.ozturk@ornek.com | Uye123! |

Parolalar `Seed:AdminPassword`, `Seed:DefaultVetPassword` ve `Seed:DefaultMemberPassword`
ayarlarıyla (ör. user-secrets) değiştirilebilir.

Örnek veriler: 1 klinik ve çalışma saatleri, 5 hizmet, 5 uzmanlık, 2 hekim ve haftalık müsaitlikleri,
4 evcil hayvan, aşı kayıtları (biri gecikmiş) ve farklı durumlarda 10 randevu (tamamlanmış ve muayene
notlu, reddedilmiş, iptal edilmiş, onaylı, bekleyen). Randevu tarihleri uygulamanın ilk açıldığı güne
göre hesaplanır. Randevu örnekleri yalnızca veritabanında hiç randevu yokken eklenir.

## Roller ve Özellikler

**Ziyaretçi:** Ana sayfa, hekim listesi (uzmanlık/hizmete göre filtre), bir hizmet için seçilen
günde uygun saatler. Kayıt olan kullanıcı **Üye** rolünü alır.

**Üye:**
- Evcil hayvan ekleme, düzenleme, silme (fotoğraf yükleme dahil)
- Aşı kaydı ekleme ve aşı takvimi (geciken ve yaklaşan dozlar)
- Uygun saati seçerek randevu talebi; bekleyen randevuyu düzenleme veya iptal etme
- Randevu geçmişi ve hekimin muayene notları
- Yapay zekâ asistanı için kişisel erişim anahtarı (MCP)

**Veteriner:**
- Kendisine gelen randevuları onaylama, gerekçeyle reddetme, tamamlama
- Muayene notu girme (ölçülen kilo hayvanın kaydına işlenir)
- Hastalarına aşı kaydı ekleme

**Admin:**
- Genel bakış paneli
- Klinik (çalışma saatleriyle), hizmet, uzmanlık, hekim ve hekim müsaitliği CRUD
- Hekim hesabı oluşturma, parola sıfırlama, pasifleştirme
- Tüm randevular (filtre ve arama), evcil hayvanlar ve aşı kayıtları
- Hizmet ciro raporu (LINQ GroupBy)

## Randevu Kuralları

- Randevu, kliniğin çalışma saatleri ve hekimin müsaitlik aralıkları içinde olmalıdır.
- Başlangıç saatleri 15 dakikalık aralıklardadır; bitiş = başlangıç + hizmet süresi.
- Aynı hekimin bekleyen, onaylı veya tamamlanmış randevularıyla çakışamaz
  (`mevcut.Başlangıç < yeni.Bitiş && yeni.Başlangıç < mevcut.Bitiş`).
- Geçmişe ve 60 günden ileriye randevu alınamaz.
- Aynı anda gelen iki talepte Serializable transaction ile yalnızca biri kaydedilir.
- Randevu "Bekliyor" olarak oluşur. Durum geçişleri: Bekliyor → Onaylandı / Reddedildi / İptal,
  Onaylandı → Tamamlandı / İptal.
- Ücret ve süre randevu alındığı anki değerleriyle saklanır; hizmet fiyatı sonradan değişse de
  ciro raporu etkilenmez.

## REST API

JSON döner, DTO kullanır ve hata durumlarında `ProblemDetails` gönderir. Kimlik doğrulama sitenin
oturum çereziyle yapılır. Örnek istekler: `veterinary-practice-management-system/Api/veterinary-api.http`
(Visual Studio'da açıp istekleri doğrudan çalıştırabilirsiniz).

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/veterinarians?clinicId=&specialtyId=&serviceTypeId=` | Herkes | Hekim listesi (LINQ filtre) |
| GET | `/api/veterinarians/{id}` | Herkes | Hekim ayrıntısı |
| GET | `/api/veterinarians/available?serviceTypeId=&date=` | Herkes | Seçilen gün uygun saatler |
| GET | `/api/services?clinicId=` | Herkes | Aktif hizmetler |
| GET | `/api/pets?search=` | Üye, Admin | Üye: kendi hayvanları, Admin: hepsi |
| GET | `/api/pets/{id}/vaccinations` | Giriş yapmış | Aşı takvimi |
| GET | `/api/appointments?status=&from=&to=` | Giriş yapmış | Kullanıcının görebildiği randevular |
| GET | `/api/appointments/{id}` | Giriş yapmış | Randevu ayrıntısı |
| POST | `/api/appointments` | Üye | Randevu talebi → 201 Created |
| POST | `/api/appointments/{id}/status` | Giriş yapmış | Durum değişikliği (hekim onaylar/reddeder/tamamlar, sahip iptal eder) |
| GET | `/api/reports/services?from=&to=&clinicId=` | Admin | Hizmet ciro raporu |

Durum kodları: 200, 201, 400 (doğrulama), 401 (giriş yok), 403 (rol yetkisiz),
404 (kayıt yok veya kullanıcıya ait değil), 409 (çakışma, geçersiz durum geçişi).

## MCP Sunucusu

Adres: `/mcp` (Streamable HTTP, stateless). Yalnızca **Üye** rolündeki kullanıcılar, sitedeki
**Yapay Zekâ Asistanı** sayfasından ürettikleri kişisel erişim anahtarıyla bağlanabilir:

```
Authorization: Bearer vk_...
```

| Araç | Ne yapar |
|---|---|
| `hizmetler` | Hizmetleri Id, süre ve ücretiyle listeler |
| `hayvanlarim` | Kullanıcının evcil hayvanları |
| `uygun_saatler(hizmetId, tarih)` | Seçilen gün hizmeti verebilen hekimler ve boş saatleri |
| `asi_takvimi(hayvanAdi)` | Hayvanın aşı geçmişi, yaklaşan ve geciken dozları |
| `randevu_olustur(hayvanAdi, hizmetId, hekimId, tarih, saat, not)` | Randevu talebi oluşturur (veri yazar) |
| `randevularim` | Kullanıcının yaklaşan randevuları |

- Araçlar, MVC sayfaları ve REST API ile **aynı servis katmanını** kullanır.
- Kullanıcı kimliği araç parametresinden değil erişim anahtarından gelir; araçlar yalnızca o
  kullanıcının verisini döndürür.
- Anahtarın yalnızca SHA-256 özeti saklanır. Yeni anahtar eskisini geçersiz kılar, iptal edilebilir.

Test için MCP Inspector:

```powershell
npx @modelcontextprotocol/inspector
```

Transport Type: **Streamable HTTP**, URL: `https://localhost:7258/mcp`, Authentication bölümüne
anahtarı Bearer Token olarak girip bağlanın. Örnek: `asi_takvimi` aracını `hayvanAdi = Pamuk` ile
çalıştırın (zeynep.demir@ornek.com hesabının anahtarıyla).

## Güvenlik

- Rol bazlı yetkilendirme: Admin ve Veteriner alanları `[Authorize(Roles = ...)]` taban
  controller'larla korunur. Pasif hekim paneli kullanamaz.
- Sahiplik kontrolü: Üyenin verisi sorguda `OwnerId == kullanıcı` ile filtrelenir. Başka bir üyenin
  kaydının id'si adres çubuğuna veya API'ye yazıldığında 404 döner (kaydın varlığı da sızmaz).
  Hekim yalnızca kendi randevularını ve hastalarını görür.
- Tüm POST formlarında anti-forgery token doğrulanır.
- Formlarda entity yerine form modeli kullanılır (overposting engellenir).
- İstemci (jQuery Validation, Türkçe mesajlar) ve sunucu tarafı doğrulama (DataAnnotations + servis kuralları).
- Parola kuralları, 5 hatalı denemede 5 dakika hesap kilidi, yalnızca yerel adrese `returnUrl` yönlendirmesi.
- Fotoğraf yüklemede dosya içeriği (imza baytları) ve 2 MB sınırı kontrol edilir, dosya adı rastgele (Guid) verilir.
- Yanıtlara `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` ve `Permissions-Policy`
  başlıkları eklenir.
- Bağlantı dizesi parolası kaynak koda değil user-secrets'a yazılır.

## Gereksinim Kontrol Listesi

| Gereksinim | Karşılığı |
|---|---|
| Tüm varlıklar için CRUD | Klinik, hizmet, uzmanlık, hekim, müsaitlik, evcil hayvan, aşı, randevu, muayene notu |
| İstemci + sunucu tarafı doğrulama | jQuery Validation + DataAnnotations + servis katmanı kuralları |
| Admin paneli | `/Admin` alanı |
| Kayıt sayfası | `/Account/Register` (Üye rolü verilir) |
| En az 3 rol | Admin, Veteriner, Üye |
| Doğru yetkilendirme (id değiştirerek başkasının verisi görülemez) | Sorgu düzeyinde sahiplik filtresi, 404 |
| REST API (LINQ filtre, DTO, doğru durum kodları) | `/api/...`, `DTOs/`, ProblemDetails |
| EF Core Code First + PostgreSQL + Migration | `Data/ApplicationDbContext.cs`, `Data/Migrations` |
| MCP sunucusu, en az 3 araç, en az biri yazan | 6 araç, `randevu_olustur` yazar |
| MCP aynı servis katmanını kullanır | `Mcp/VetClinicTools.cs` → `Services/` |
| MCP ucu yetkilendirmeli, yalnızca kullanıcının verisi | Bearer erişim anahtarı + `McpMember` politikası |
| Bootstrap 5 + jQuery | Tüm arayüz, mobil uyumlu |
