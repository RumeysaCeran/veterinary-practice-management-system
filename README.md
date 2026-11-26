# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

ASP.NET Core MVC (.NET 10) ile geliştirilen; veteriner kliniklerinin hizmetlerini, hekimlerini,
evcil hayvanların muayene/aşı geçmişini ve randevuları yöneten web uygulaması. Uygulama ayrıca
bir yapay zeka asistanının çağırabileceği bir MCP (Model Context Protocol) sunucusu içerir.

## Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- PostgreSQL + Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Proje Yapısı

```
veterinary-practice-management-system.sln
veterinary-practice-management-system/
├── Areas/Admin/   Admin paneli (controller + view)
├── Api/           REST API controller'ları
├── Controllers/   MVC controller'ları
├── Data/          DbContext, migration'lar, seed verisi
├── DTOs/          API ve MCP'nin döndürdüğü veri transfer nesneleri
├── Mcp/           MCP sunucusu araçları
├── Models/        Domain (entity) sınıfları
├── Services/      İş kuralları (MVC, API ve MCP ortak kullanır)
├── Views/         Razor view'ları
└── wwwroot/       Statik dosyalar (css, js, kütüphaneler)
```

## Kurulum

1. .NET 10 SDK ve PostgreSQL kurulu olmalıdır.
2. Veritabanı bağlantı dizesini **user-secrets** ile tanımlayın (parola depoya konmaz):

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=veterinary_practice_management_system;Username=postgres;Password=PAROLANIZ" --project veterinary-practice-management-system
   ```

   Visual Studio'da: proje üzerinde sağ tık → **Manage User Secrets**.

3. Projeyi çalıştırın: Visual Studio'da `veterinary-practice-management-system.sln` açılıp F5, ya da:

   ```powershell
   dotnet run --project veterinary-practice-management-system
   ```
