using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Mcp;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Add services to the container.
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IServiceTypeService, ServiceTypeService>();
builder.Services.AddScoped<ISpecialtyService, SpecialtyService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<IAvailabilityService, AvailabilityService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IMcpTokenService, McpTokenService>();

// MCP (Model Context Protocol) sunucusu: yapay zekâ asistanının çağırabileceği araçlar.
// Stateless: her istek bağımsızdır, sunucuda oturum tutulmaz (SDK'nın önerdiği mod).
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "veteriner-klinigi", Version = "1.0.0" };
    })
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<VetClinicTools>(McpJson.Options);

// MCP istemcileri site çerezini kullanamaz; kişisel erişim anahtarıyla (Bearer) kimlik doğrulanır.
// Varsayılan şema Identity çerezi olarak kalır; bu şema yalnızca MCP ucunda kullanılır.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenAuthenticationHandler>(McpTokenAuthenticationHandler.SchemeName, null);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpMember", policy => policy
        .AddAuthenticationSchemes(McpTokenAuthenticationHandler.SchemeName)
        .RequireAuthenticatedUser()
        .RequireRole(RoleNames.Member));
});

// Şu anki zamanı veren servis. Randevu kuralları DateTime.Now yerine bunu kullanır.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPetPhotoStorage, PetPhotoStorage>();
builder.Services.AddControllersWithViews(TurkishMvcOptions.Configure)
    // API'de enum'lar sayı yerine adıyla yazılır/okunur: "status": "Approved".
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // [ApiController]'ın otomatik 400 yanıtı Türkçe ve sade olsun.
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ApiValidationResponse.Create);

// Tarih, saat ve para biçimi, çalıştığı bilgisayardan bağımsız olarak her zaman Türkçe olsun.
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var turkish = new CultureInfo("tr-TR");
    options.DefaultRequestCulture = new RequestCulture(turkish);
    options.SupportedCultures = [turkish];
    options.SupportedUICultures = [turkish];
    options.RequestCultureProviders.Clear();
});

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();

// MapStaticAssets yalnızca derleme anında var olan dosyaları sunar.
// Çalışırken yüklenen fotoğraflar (wwwroot/uploads) için klasik statik dosya ara katmanı gerekir.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MCP ucu: yalnızca geçerli erişim anahtarı olan Üye kullanıcılar.
app.MapMcp("/mcp").RequireAuthorization("McpMember");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
