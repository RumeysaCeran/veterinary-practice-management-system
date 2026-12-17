# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci numarası** | ................ |
| **Adı soyadı** | ................ |
| **Ders grubu** | ................ |
| **GitHub bağlantısı** | https://github.com/RumeysaCeran/veterinary-practice-management-system |

---

## İçindekiler

1. [Projenin tanıtımı](#1-projenin-tanıtımı)
2. [Veritabanı modeli (ER diyagramı)](#2-veritabanı-modeli-er-diyagramı)
3. [Ekran görüntüleri](#3-ekran-görüntüleri)
4. [REST API](#4-rest-api)
5. [MCP sunucusu](#5-mcp-sunucusu)
6. [Güvenlik ve yetkilendirme](#6-güvenlik-ve-yetkilendirme)
7. [Kurulum ve çalıştırma](#7-kurulum-ve-çalıştırma)
8. [Proje yapısı ve diyagramlar](#8-proje-yapısı-ve-diyagramlar)
9. [Gereksinim kontrol listesi](#9-gereksinim-kontrol-listesi)

---

## 1. Projenin tanıtımı

Bu proje, bir veteriner kliniğinin günlük işlerini tek bir web uygulamasında toplar. Evcil hayvan sahipleri hayvanlarını kaydeder, aşı takvimlerini takip eder ve hekimlerin boş saatlerine randevu talebi oluşturur. Veteriner hekimler kendilerine gelen randevuları onaylar ya da reddeder, muayene notu ve aşı kaydı girer. Yönetici ise kliniği, hizmetleri, hekimleri ve çalışma saatlerini yönetir, ciro raporunu görür.

Uygulama ayrıca bir **MCP (Model Context Protocol) sunucusu** içerir. Bu sayede bir yapay zeka asistanı, kullanıcının adına "Pamuk'un bir sonraki aşısı ne zaman?" gibi soruları yanıtlayabilir ve randevu talebi oluşturabilir.

### Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10), C# |
| Veritabanı | PostgreSQL, Entity Framework Core (Code First, Migration), LINQ |
| Kimlik ve yetki | ASP.NET Core Identity, rol bazlı yetkilendirme |
| API | ASP.NET Core Web API (DTO, ProblemDetails) |
| Yapay zeka entegrasyonu | ModelContextProtocol.AspNetCore 2.4.1 (resmi MCP C# SDK) |
| Arayüz | Razor, Bootstrap 5, jQuery, jQuery Validation, HTML5, CSS3 |

### Roller

| Rol | Yapabildikleri |
|---|---|
| **Ziyaretçi** | Ana sayfayı, hekim listesini (uzmanlık ve hizmete göre filtreli) ve bir hizmet için seçilen günün boş saatlerini görür, üye olur. |
| **Üye** | Evcil hayvan ekler, düzenler, siler (fotoğraf dahil); aşı kaydı girer ve aşı takvimini görür; randevu talebi oluşturur, düzenler, iptal eder; muayene notlarını görür; yapay zeka asistanı için erişim anahtarı oluşturur. |
| **Veteriner** | Kendisine gelen randevuları onaylar, gerekçe yazarak reddeder, tamamlar; muayene notu girer (ölçülen kilo hayvanın kaydına işlenir); hastalarına aşı kaydı ekler. |
| **Admin** | Klinik (çalışma saatleriyle), hizmet, uzmanlık, hekim ve hekim müsaitliği için ekleme, listeleme, düzenleme ve silme işlemlerini yapar; hekim hesabı açar ve şifre sıfırlar; tüm randevuları, hayvanları ve aşı kayıtlarını yönetir; hizmet ciro raporunu görür. |

### Mimari

Bütün iş kuralları **servis katmanında** (`Services/`) bulunur. MVC sayfaları, REST API ve MCP araçları bu servisleri çağıran ince katmanlardır. Böylece bir randevunun çakışma kontrolü, hangi kanaldan gelirse gelsin aynı kurallarla yapılır.

![Mimari](diyagrams/01_mimari.png)

### Randevu kuralları

- Randevu, kliniğin çalışma saatleri ve hekimin müsaitlik aralıkları içinde olmalıdır.
- Başlangıç saatleri 15 dakikalık aralıklardadır; bitiş saati, başlangıç ile hizmet süresinin toplamıdır.
- Aynı hekimin bekleyen, onaylı ya da tamamlanmış randevularıyla çakışamaz. Çakışma koşulu: `mevcut.Başlangıç < yeni.Bitiş && yeni.Başlangıç < mevcut.Bitiş`.
- Geçmişe ve 60 günden sonrasına randevu alınamaz.
- Aynı saate aynı anda gelen iki talepte, Serializable transaction sayesinde yalnızca biri kaydedilir.
- Randevu "Bekliyor" durumunda oluşur. Durum geçişleri aşağıdaki diyagramda gösterilmiştir.
- Ücret ve süre, randevu alındığı andaki değerleriyle saklanır; hizmetin fiyatı sonradan değişse de ciro raporu etkilenmez.

![Randevu durum diyagramı](diyagrams/05_randevu_durum_diyagrami.png)

---

## 2. Veritabanı modeli (ER diyagramı)

Veritabanı EF Core **Code First** yaklaşımıyla oluşturulmuştur. Tablolar C# sınıflarından (`Models/`) migration ile üretilir ve PostgreSQL üzerinde çalışır.

![ER diyagramı](diyagrams/02_er_diyagrami.png)

### Tablolar

| Tablo | Açıklama |
|---|---|
| **AspNetUsers** | Identity kullanıcıları (ad, soyad, e-posta, şifre özeti). Üye, veteriner ve admin hesapları bu tabloda tutulur. |
| **AspNetRoles / AspNetUserRoles** | Roller (Admin, Veteriner, Üye) ve kullanıcı-rol eşleşmeleri. |
| **AspNetUserTokens** | MCP erişim anahtarlarının SHA-256 özetleri. Anahtarın kendisi saklanmaz. |
| **Clinics** | Klinik bilgileri (ad, adres, telefon, e-posta, açıklama, aktiflik). |
| **ClinicWorkingHours** | Kliniğin her gün için açılış ve kapanış saati ya da kapalı olduğu. Bir klinikte her gün için tek kayıt olabilir. |
| **ServiceTypes** | Kliniğin sunduğu hizmetler; süre (dakika) ve ücret. |
| **Specialties** | Uzmanlık alanları (Cerrahi, Dermatoloji, Diş Sağlığı vb.). |
| **Veterinarians** | Hekimler; çalıştıkları klinik ve giriş hesapları (`UserId`). |
| **VeterinarianSpecialties** | Hekim ile uzmanlık arasındaki çoka-çok ilişki tablosu. |
| **VeterinarianServiceTypes** | Hekim ile verebildiği hizmetler arasındaki çoka-çok ilişki tablosu. |
| **VeterinarianAvailabilities** | Hekimin haftalık müsaitlik aralıkları (gün, başlangıç, bitiş). Bir güne birden çok aralık girilebilir, örneğin öğle arası için. |
| **Pets** | Evcil hayvanlar; sahibi (`OwnerId`), tür, ırk, cinsiyet, doğum tarihi, kilo, fotoğraf. |
| **Vaccinations** | Aşı kayıtları; uygulama tarihi, sonraki doz tarihi ve kaydı giren hekim (sahibin kendi girdiği kayıtlarda boş). |
| **Appointments** | Randevular; hayvan, hekim, hizmet, başlangıç-bitiş saati, alındığı andaki süre ve ücret, durum, sahibin notu, red gerekçesi. |
| **ExaminationNotes** | Tamamlanan randevunun muayene notu (bulgular, teşhis, tedavi, öneriler, ölçülen kilo). Her randevunun en fazla bir notu olur. |

### İlişkiler

- Bir **klinik**in birçok çalışma saati, hizmeti ve hekimi vardır.
- Bir **hekim** birçok uzmanlığa sahip olabilir ve birçok hizmeti verebilir; bu iki ilişki çoka-çoktur.
- Bir **kullanıcı** (Üye) birçok **evcil hayvan**a sahip olabilir. Bir hayvanın birçok aşı kaydı ve randevusu olur.
- Bir **randevu** bir hayvan, bir hekim ve bir hizmete bağlıdır; tamamlandığında bir **muayene notu** alır.
- Hekim hesabı ile kullanıcı arasında bire-bir ilişki vardır: her hekimin en fazla bir giriş hesabı olur.

Sınıf düzeyindeki model için: [Sınıf diyagramı](diyagrams/03_sinif_diyagrami.png)

---

## 3. Ekran görüntüleri

### Ziyaretçi ekranları

**Ana sayfa:** Klinik bilgileri, hizmetler ve ücretler, çalışma saatleri ve hekimler.

![Ana sayfa](website-screenshots/main_page.png)

**Hekimlerimiz:** Uzmanlık alanları, verdikleri hizmetler ve haftalık müsaitlikleri.

![Hekimler](website-screenshots/02_veterinarians.png)

**Uygun saatler:** Seçilen hizmet ve gün için her hekimin boş başlangıç saatleri.

![Uygun saatler](website-screenshots/03_available_Slots.png)

### Kayıt ve doğrulama

**Kayıt formunda istemci tarafı doğrulama:** Hatalar sayfa yenilenmeden, Türkçe olarak gösterilir.

![Kayıt doğrulama hataları](website-screenshots/04_register_%20validation_errors.png)

**Başarılı kayıt:** Yeni kullanıcı Üye rolüyle sisteme girer.

![Kayıt başarılı](website-screenshots/05_register_success.png)

### Üye ekranları

**Evcil hayvan ekleme formunda doğrulama:**

![Hayvan ekleme doğrulama](website-screenshots/06_pet_create_validation.png)

**Hayvanlarım:** Her hayvanın yaşı, kilosu, sonraki aşısı ve geciken aşı uyarısı.

![Hayvanlarım](website-screenshots/07_pet_list.png)

**Hayvan detayı:** Bilgiler, aşı kayıtları ve randevu geçmişi.

![Hayvan detayı](website-screenshots/08_pet_details.png)

**Silme onayı:**

![Silme onayı](website-screenshots/09_pet_delete_confirm.png)

**Aşı takvimi:** Geciken ve yaklaşan dozlar.

![Aşı takvimi](website-screenshots/10_vaccination_schedule.png)

**Aşı kaydı ekleme:**

![Aşı ekleme](website-screenshots/11_vaccination_create.png)

**Randevu formu:** Hizmet ve tarih seçildiğinde hekim ve saat listeleri yalnızca uygun saatlerle dolar.

![Randevu formu](website-screenshots/12_appointment_form.png)

**Randevu detayı (Bekliyor):**

![Randevu detayı](website-screenshots/13_appointment_details_pending.png)

**Randevularım:**

![Randevularım](website-screenshots/14_my_appointments.png)

### Yetkilendirme

**Başka bir üyenin hayvanı:** Zeynep, Can'ın hayvanının adresini yazdığında 404 alır.

![Başka üyenin hayvanı 404](website-screenshots/15_other_member_pet_404.png)

**Başka bir üyenin randevusu:**

![Başka üyenin randevusu 404](website-screenshots/16_other_member_appointment_404.png)

**Üyenin yönetim paneline girmeye çalışması:** Erişim reddedilir (403).

![Admin erişim reddi](website-screenshots/17_member_admin_access_denied.png)

**Üyenin hekim paneline girmeye çalışması:**

![Hekim paneli erişim reddi](website-screenshots/17b_member_vet_access_denied.png)

### Veteriner ekranları

**Hekim paneli:** Bugünün randevuları ve onay bekleyen talepler.

![Hekim paneli](website-screenshots/18_vet_dashboard.png)

**Randevu onayı:** Hekim randevuyu onayladıktan sonra hasta bilgileri ve aşı karnesiyle birlikte görür.

![Randevu onayı](website-screenshots/19_appointment_accept.png)

**Muayene notu:**

![Muayene notu](website-screenshots/20_examination_note.png)

### Admin ekranları

**Yönetim paneli, genel bakış:**

![Admin genel bakış](website-screenshots/21_admin_dashboard.png)

**Hizmet yönetimi:**

![Hizmetler](website-screenshots/22_admin_services.png)

**Randevuların filtrelenmesi:**

![Randevu filtre](website-screenshots/23_admin_appointments_filter.png)

**Hekim müsaitlik saatleri:**

![Müsaitlik](website-screenshots/24_admin_availability.png)

**Hizmet ciro raporu:** LINQ `GroupBy` ile hizmet bazında randevu sayıları ve ciro.

![Ciro raporu](website-screenshots/25_revenue_report.png)

---

## 4. REST API

API, `[ApiController]` ile yazılmıştır. Veritabanı nesnelerini değil **DTO**'ları döndürür, hatalarda standart `ProblemDetails` gövdesi gönderir. Kimlik doğrulama sitenin oturum çereziyle yapılır; girişsiz isteklerde yönlendirme yerine `401`, yetkisiz rolde `403` döner. Örnek istekler projedeki `Api/veterinary-api.http` dosyasındadır; dosya Visual Studio'da açılıp her istek doğrudan çalıştırılabilir.

### Uç noktalar

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/veterinarians?clinicId=&specialtyId=&serviceTypeId=` | Herkes | Hekim listesi (LINQ ile filtre) |
| GET | `/api/veterinarians/{id}` | Herkes | Hekim ayrıntısı |
| GET | `/api/veterinarians/available?serviceTypeId=&date=` | Herkes | Seçilen gün hizmeti verebilen hekimler ve boş saatleri |
| GET | `/api/services?clinicId=` | Herkes | Aktif hizmetler |
| GET | `/api/pets?search=` | Üye, Admin | Üye yalnızca kendi hayvanlarını, Admin hepsini görür |
| GET | `/api/pets/{id}/vaccinations` | Giriş yapmış | Hayvanın aşı takvimi |
| GET | `/api/appointments?status=&from=&to=` | Giriş yapmış | Kullanıcının görebildiği randevular |
| GET | `/api/appointments/{id}` | Giriş yapmış | Randevu ayrıntısı |
| POST | `/api/appointments` | Üye | Randevu talebi oluşturur, `201 Created` döner |
| POST | `/api/appointments/{id}/status` | Giriş yapmış | Durum değişikliği (hekim onaylar, reddeder, tamamlar; sahip iptal eder) |
| GET | `/api/reports/services?from=&to=&clinicId=` | Admin | Hizmet ciro raporu |

**Durum kodları:**

| Kod | Ne zaman |
|---|---|
| 200 | Başarılı sorgu |
| 201 | Randevu oluşturuldu |
| 400 | Eksik ya da hatalı veri |
| 401 | Giriş yapılmamış |
| 403 | Rol yetkisi yok |
| 404 | Kayıt yok ya da kullanıcıya ait değil |
| 409 | Çakışan randevu ya da geçersiz durum geçişi |

### Örnek 1: Uygun saatler (LINQ filtre, 200)

**İstek**
```http
GET /api/veterinarians/available?serviceTypeId=1&date=2026-12-22
```

**Cevap: `200 OK`** (saat listeleri kısaltılmıştır)
```json
{
  "service": {
    "id": 1,
    "name": "Genel Muayene",
    "description": "Kapsamlı fiziksel muayene ve sağlık değerlendirmesi.",
    "durationMinutes": 30,
    "price": 650.0,
    "clinicId": 1,
    "clinicName": "Pati Dostu Veteriner Kliniği"
  },
  "date": "2026-12-22",
  "message": null,
  "veterinarians": [
    {
      "veterinarianId": 1,
      "fullName": "Vet. Hek. Ayşe Yılmaz",
      "startTimes": ["09:00", "10:00", "10:15", "10:30", "10:45", "11:00"]
    },
    {
      "veterinarianId": 2,
      "fullName": "Uzm. Vet. Hek. Mehmet Kaya",
      "startTimes": ["10:00", "10:15", "10:30", "10:45", "11:00", "11:15"]
    }
  ]
}
```

### Örnek 2: Randevu oluşturma (201) ve çakışma (409)

**İstek** (Üye olarak giriş yapılmışken)
```http
POST /api/appointments
Content-Type: application/json

{
  "petId": 1,
  "veterinarianId": 1,
  "serviceTypeId": 1,
  "startTime": "2026-12-22T10:15:00",
  "ownerNote": "Son günlerde iştahı azaldı."
}
```

**Cevap: `201 Created`**, `Location: /api/appointments/34`
```json
{
  "id": 34,
  "pet": { "id": 1, "name": "Pamuk" },
  "veterinarian": { "id": 1, "name": "Vet. Hek. Ayşe Yılmaz" },
  "service": { "id": 1, "name": "Genel Muayene" },
  "startTime": "2026-12-22T10:15:00",
  "endTime": "2026-12-22T10:45:00",
  "durationMinutes": 30,
  "price": 650.0,
  "status": "Pending",
  "statusText": "Bekliyor",
  "ownerNote": "Son günlerde iştahı azaldı.",
  "rejectionReason": null,
  "examinationNote": null
}
```

Aynı istek ikinci kez gönderildiğinde: **`409 Conflict`**
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Vet. Hek. Ayşe Yılmaz, 10:15 - 10:45 arasında başka bir randevuya sahip. 'Genel Muayene' 30 dakika sürdüğü için 10:15 - 10:45 uygun değil."
}
```

### Örnek 3: Eksik parametre (400)

**İstek**
```http
GET /api/veterinarians/available?serviceTypeId=1
```

**Cevap: `400 Bad Request`**
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "serviceTypeId ve date (yyyy-MM-dd) parametreleri zorunludur."
}
```

### API ekran görüntüleri

**Visual Studio `.http` dosyasından istek ve 200 cevabı:**

![API 200](website-screenshots/26_api_http_file_200.png)

**Eksik parametre, 400:**

![API 400](website-screenshots/27_api_validation_400.png)

**Girişsiz istek, 401:**

![API 401](website-screenshots/28_api_401.png)

---

## 5. MCP sunucusu

Uygulama, resmi MCP C# SDK'sı ile `/mcp` adresinde bir **Streamable HTTP** MCP sunucusu yayınlar. Sunucu durumsuz (stateless) çalışır; her istek bağımsız olarak doğrulanır.

### Araçlar

| Araç | Parametreler | Ne yapar | Veri yazar mı? |
|---|---|---|---|
| `hizmetler` | yok | Hizmetleri Id, süre ve ücretiyle listeler | Hayır |
| `hayvanlarim` | yok | Kullanıcının evcil hayvanlarını listeler | Hayır |
| `uygun_saatler` | `hizmetId`, `tarih` | Seçilen gün hizmeti verebilen hekimler ve boş saatleri | Hayır |
| `asi_takvimi` | `hayvanAdi` | Hayvanın aşı geçmişi, yaklaşan ve geciken dozları | Hayır |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `hekimId`, `tarih`, `saat`, `not` | "Bekliyor" durumunda randevu talebi oluşturur; saat uygun değilse nedenini ve o günün boş saatlerini döner | **Evet** |
| `randevularim` | yok | Kullanıcının yaklaşan randevuları | Hayır |

### Nasıl çalışır?

- **Aynı servis katmanı:** Araçlar yalnızca servis katmanını çağırır (`IAppointmentService`, `IVaccinationService`, `IPetService`, `IServiceTypeService`). `randevu_olustur`, web sitesindeki randevu formu ve `POST /api/appointments` ile aynı metodu kullanır; çakışma ve müsaitlik kuralları birebir aynıdır.
- **Yetkilendirme:** `/mcp` ucu `McpMember` politikasıyla korunur. Üye, sitedeki **Yapay Zeka Asistanı** sayfasından kişisel bir erişim anahtarı üretir ve MCP istemcisi bu anahtarı `Authorization: Bearer vk_...` başlığıyla gönderir. Anahtar yoksa ya da geçersizse `401`, kullanıcı Üye değilse `403` döner.
- **Anahtar güvenliği:** Anahtarın kendisi saklanmaz; yalnızca SHA-256 özeti Identity'nin `AspNetUserTokens` tablosunda tutulur. Yeni anahtar üretmek eskisini geçersiz kılar, anahtar istendiği an iptal edilebilir.
- **Yalnızca kendi verisi:** Kullanıcı kimliği araç parametresinden değil, erişim anahtarından gelir; araçlarda "kullanıcı Id'si" diye bir parametre yoktur. `asi_takvimi` hayvanı yalnızca anahtarın sahibinin hayvanları arasında arar. Başka bir üyenin hayvanının adı yazılırsa "bulunamadı" cevabı döner ve mesajda yalnızca kullanıcının kendi hayvanları listelenir.

### MCP istemcisinden çağrılması

MCP istemcisi olarak resmi **MCP Inspector** (2.x) kullanılmıştır. Inspector, Visual Studio'nun Developer PowerShell penceresinden komut satırı modunda çalıştırılmış ve uygulamanın `/mcp` ucuna Streamable HTTP ile bağlanmıştır. Erişim anahtarı, sitedeki **Yapay Zeka Asistanı** sayfasından alınmış ve `Authorization` başlığıyla gönderilmiştir. Ekran görüntülerinde anahtar kapatılmıştır.

```powershell
npx -y @modelcontextprotocol/inspector@latest --cli --stored-auth-only --protocol-era auto `
  --server-url http://localhost:5168/mcp `
  --header "Authorization: Bearer <erişim anahtarı>" `
  --method tools/list
```

Bir aracı çağırmak için `--method tools/call --tool-name <araç> --tool-arg <ad=değer> ...` eklenir. Aynı sunucuya MCP Inspector'ın web arayüzünden ya da VS Code gibi başka bir MCP istemcisinden de aynı adres ve başlıkla bağlanılabilir.

**Araç listesi (`tools/list`):** Sunucu altı aracı adı, başlığı, açıklaması, parametre şeması ve yalnızca okuma yapıp yapmadığı (`readOnlyHint`) bilgisiyle döndürür.

![MCP araç listesi](website-screenshots/29_mcp_tools_list.png)

**`asi_takvimi` çağrısı:** `--tool-name asi_takvimi --tool-arg hayvanAdi=Pamuk`

![MCP aşı takvimi](website-screenshots/30_mcp_vaccination_schedule.png)

Dönen sonuç (okunabilirlik için biçimlendirilmiş ve kısaltılmıştır):

```json
{
  "petId": 1,
  "petName": "Pamuk",
  "overdue": [],
  "upcoming": [
    {
      "vaccineName": "Karma Aşı (FVRCP)",
      "administeredDate": "2026-01-17",
      "nextDueDate": "2027-01-17",
      "veterinarianName": "Vet. Hek. Ayşe Yılmaz",
      "notes": "Yıllık rapel dozu planlandı."
    },
    {
      "vaccineName": "Kuduz Aşısı",
      "administeredDate": "2026-06-17",
      "nextDueDate": "2027-06-17",
      "veterinarianName": "Vet. Hek. Ayşe Yılmaz",
      "notes": null
    }
  ]
}
```

**`randevu_olustur` çağrısı (veri yazan araç):** `--tool-name randevu_olustur --tool-arg hayvanAdi=Pamuk hizmetId=1 hekimId=2 tarih=2026-12-22 saat=11:30`

Sunucu, web sitesindeki randevu formuyla aynı servis metodunu kullanarak 12 numaralı randevuyu "Bekliyor" durumunda oluşturmuştur. Randevu sitede kullanıcının **Randevularım** sayfasında da görünür.

![MCP randevu oluşturma](website-screenshots/31_mcp_create_appointment.png)

**Geçersiz anahtarla çağrı:** Sunucu isteği `HTTP 401` ile reddeder: `"Version negotiation failed: the server requires authorization (HTTP 401)"`.

![MCP yetkisiz erişim](website-screenshots/32_mcp_unauthorized.png)

![MCP araç çağrısı sıralı diyagramı](diyagrams/07_mcp_arac_cagrisi_sirali.png)

---

## 6. Güvenlik ve yetkilendirme

- **Rol bazlı yetkilendirme:** Admin ve Veteriner alanları `[Authorize(Roles = ...)]` ile işaretli taban controller'larla korunur. Pasif hekim paneli kullanamaz.
- **Sahiplik kontrolü:** Üyenin verisi sorguda `OwnerId == kullanıcı` koşuluyla filtrelenir. Başka bir üyenin kaydının id'si adres çubuğuna ya da API'ye yazıldığında **404** döner. 403 yerine 404 dönmesinin nedeni, o id'de bir kayıt olduğu bilgisinin de sızmamasıdır. Hekim yalnızca kendi randevularını ve hastalarını görür.
- **Form güvenliği:** Bütün POST formlarında anti-forgery token doğrulanır. Formlarda entity yerine form modeli kullanılır, böylece fazladan alan gönderilerek (overposting) veri değiştirilemez.
- **Doğrulama:** İstemci tarafında jQuery Validation (Türkçe mesajlarla), sunucu tarafında DataAnnotations ve servis katmanındaki iş kuralları kullanılır.
- **Hesap güvenliği:** Üye şifreleri en az 6 karakter, rakam, büyük ve küçük harf içermelidir. 5 hatalı girişte hesap 5 dakika kilitlenir. Girişten sonra yalnızca uygulamanın kendi adreslerine yönlendirme yapılır.
- **Dosya yükleme:** Fotoğraflarda dosya içeriği (imza baytları) ve 2 MB sınırı kontrol edilir, dosya adı rastgele (Guid) verilir.
- **HTTP güvenlik başlıkları:** Yanıtlara `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` ve `Permissions-Policy` başlıkları eklenir.
- **Gizli bilgiler:** Veritabanı bağlantı dizesinin şifresi kaynak koda değil User Secrets'a yazılır.

---

## 7. Kurulum ve çalıştırma

1. .NET 10 SDK (Visual Studio 2026, "ASP.NET and web development" iş yükü) ve PostgreSQL kurulu olmalıdır.
2. Veritabanı bağlantı dizesini **User Secrets** ile tanımlayın. Visual Studio'da projeye sağ tıklayıp **Manage User Secrets** seçeneğini açın ya da komut satırında:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=veterinary_practice_management_system;Username=postgres;Password=SIFRENIZ" --project veterinary-practice-management-system
   ```

3. `veterinary-practice-management-system.sln` dosyasını Visual Studio'da açıp **F5** ile çalıştırın, ya da:

   ```powershell
   dotnet run --project veterinary-practice-management-system
   ```

   NuGet paketleri ilk derlemede otomatik iner. Uygulama açılırken bekleyen migration'lar uygulanır ve örnek veriler eklenir; ayrıca `dotnet ef database update` çalıştırmak gerekmez.

### Hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241210370@sakarya.edu.tr | sau |
| Veteriner | ayse.yilmaz@vetklinik.com | Vet123! |
| Veteriner | mehmet.kaya@vetklinik.com | Vet123! |
| Üye | zeynep.demir@ornek.com | Uye123! |
| Üye | can.ozturk@ornek.com | Uye123! |

### Örnek veriler

Uygulama ilk açılışta şunları ekler:
- 1 klinik ve çalışma saatleri
- 5 hizmet ve 5 uzmanlık
- 2 hekim ve haftalık müsaitlikleri
- 4 evcil hayvan ve aşı kayıtları (biri gecikmiş)
- Farklı durumlarda 10 randevu: tamamlanmış ve muayene notlu, reddedilmiş, iptal edilmiş, onaylı, bekleyen

Randevu tarihleri uygulamanın ilk açıldığı haftaya göre hesaplanır. Örnek randevular yalnızca veritabanında hiç randevu yokken eklenir.

---

## 8. Proje yapısı ve diyagramlar

```
veterinary-practice-management-system.sln
README.md
diyagrams/                     Proje diyagramları (.mmd kaynak, .svg, .png)
website-screenshots/           Rapordaki ekran görüntüleri
veterinary-practice-management-system/
├── Areas/Admin/               Yönetim paneli
├── Areas/Vet/                 Veteriner hekim paneli
├── Api/                       REST API controller'ları ve .http deneme dosyası
├── Controllers/               Üye ve ziyaretçi sayfalarının controller'ları
├── Data/                      DbContext, migration'lar, örnek veri
├── DTOs/                      API ve MCP'nin döndürdüğü veri transfer nesneleri
├── Infrastructure/            Model binder, MCP kimlik doğrulama, ortak yardımcılar
├── Mcp/                       MCP sunucusu araçları
├── Models/                    Entity sınıfları, form ve view modelleri
├── Services/                  İş kuralları (MVC, API ve MCP ortak kullanır)
├── Views/                     Razor view'ları
└── wwwroot/                   CSS, JavaScript, kütüphaneler, yazı tipleri
```

| Diyagram | Türü |
|---|---|
| [Mimari](diyagrams/01_mimari.png) | Bileşen / katman |
| [ER diyagramı](diyagrams/02_er_diyagrami.png) | Varlık-ilişki |
| [Sınıf diyagramı](diyagrams/03_sinif_diyagrami.png) | UML sınıf |
| [Kullanım durumu](diyagrams/04_kullanim_durumu.png) | UML kullanım durumu |
| [Randevu durumları](diyagrams/05_randevu_durum_diyagrami.png) | UML durum |
| [Randevu oluşturma](diyagrams/06_randevu_olusturma_sirali.png) | UML sıralı |
| [MCP araç çağrısı](diyagrams/07_mcp_arac_cagrisi_sirali.png) | UML sıralı |
| [Uygun saat hesaplama](diyagrams/08_uygun_saat_hesaplama_aktivite.png) | Aktivite |
| [Servis katmanı](diyagrams/09_servis_katmani_sinif_diyagrami.png) | UML sınıf |
| [Dağıtım](diyagrams/10_dagitim_diyagrami.png) | Dağıtım |

---

## 9. Gereksinim kontrol listesi

| Gereksinim | Karşılığı |
|---|---|
| Tüm varlıklar için CRUD | Klinik, hizmet, uzmanlık, hekim, müsaitlik, evcil hayvan, aşı, randevu, muayene notu |
| İstemci ve sunucu tarafı doğrulama | jQuery Validation, DataAnnotations, servis katmanı kuralları |
| Admin paneli | `/Admin` alanı |
| Kayıt sayfası | `/Account/Register` (yeni kullanıcıya Üye rolü verilir) |
| En az 3 rol | Admin, Veteriner, Üye |
| Doğru yetkilendirme (id değiştirerek başkasının verisi görülemez) | Sorgu düzeyinde sahiplik filtresi, 404 (bkz. ekran görüntüleri 15-17) |
| REST API (LINQ filtre, DTO, doğru durum kodları) | `/api/...`, `DTOs/`, ProblemDetails (bkz. bölüm 4) |
| EF Core Code First, PostgreSQL, Migration | `Data/ApplicationDbContext.cs`, `Data/Migrations` |
| MCP sunucusu, en az 3 araç, en az biri veri yazan | 6 araç; `randevu_olustur` veri yazar |
| MCP araçları aynı servis katmanını kullanır | `Mcp/VetClinicTools.cs` → `Services/` |
| MCP ucu yetkilendirmeli, yalnızca kullanıcının verisi döner | Bearer erişim anahtarı, `McpMember` politikası |
| Bootstrap 5 ve jQuery | Bütün arayüz, mobil uyumlu |
