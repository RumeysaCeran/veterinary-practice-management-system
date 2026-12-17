using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinaryPracticeManagementSystem.DTOs;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Mcp;

/// <summary>
/// Yapay zeka asistanının çağırabileceği MCP araçları.
/// Araçlar yalnızca servis katmanını çağırır; iş kuralları MVC sayfaları ve REST API ile aynıdır.
/// "user" parametresi istemciye gösterilmez: SDK, isteği yapan kullanıcıyı (erişim anahtarının sahibi) buraya verir.
/// Hata durumunda McpException fırlatılır; mesaj asistana "araç hatası" olarak iletilir.
/// </summary>
[McpServerToolType]
public class VetClinicTools
{
    private readonly IAppointmentService _appointmentService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IServiceTypeService _serviceTypeService;
    private readonly TimeProvider _timeProvider;

    public VetClinicTools(
        IAppointmentService appointmentService,
        IVaccinationService vaccinationService,
        IPetService petService,
        IServiceTypeService serviceTypeService,
        TimeProvider timeProvider)
    {
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _petService = petService;
        _serviceTypeService = serviceTypeService;
        _timeProvider = timeProvider;
    }

    [McpServerTool(Name = "hizmetler", Title = "Klinik hizmetleri", ReadOnly = true)]
    [Description("Kliniğin sunduğu hizmetleri Id, süre (dakika) ve ücretiyle listeler. Uygun saat ararken ve randevu alırken gereken hizmetId buradan alınır.")]
    public async Task<List<ServiceTypeDto>> Hizmetler()
    {
        var services = await _serviceTypeService.GetAllAsync(activeOnly: true);
        return services.Where(s => s.Clinic?.IsActive == true).Select(s => s.ToDto()).ToList();
    }

    [McpServerTool(Name = "hayvanlarim", Title = "Evcil hayvanlarım", ReadOnly = true)]
    [Description("Kullanıcının kayıtlı evcil hayvanlarını tür, ırk, doğum tarihi ve kilosuyla listeler.")]
    public async Task<List<PetDto>> Hayvanlarim(ClaimsPrincipal user)
    {
        var pets = await _petService.GetByOwnerAsync(GetUserId(user));
        return pets.Select(p => p.ToDto()).ToList();
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun saatler", ReadOnly = true)]
    [Description("Seçilen gün, hizmeti verebilen hekimleri ve boş başlangıç saatlerini listeler. Saatler 15 dakikalık aralıklarla verilir; hizmet süresi ve hekimin diğer randevuları hesaba katılmıştır.")]
    public async Task<AvailableVeterinariansDto> UygunSaatler(
        [Description("Hizmetin Id'si (hizmetler aracından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-21)")] string tarih)
    {
        var date = ParseDate(tarih);
        var result = await _appointmentService.GetAvailableSlotsAsync(hizmetId, date);
        return result.Succeeded ? result.Data!.ToDto() : throw new McpException(result.ErrorMessage!);
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının yapılmış aşılarını (geçmiş), yaklaşan dozlarını ve geciken dozlarını döner. Ör. \"Pamuk'un bir sonraki aşısı ne zaman?\" sorusu için kullanılır.")]
    public async Task<VaccinationScheduleDto> AsiTakvimi(
        ClaimsPrincipal user,
        [Description("Evcil hayvanın adı (ör. Pamuk); büyük/küçük harf fark etmez")] string hayvanAdi)
    {
        var userId = GetUserId(user);
        var pet = await FindPetAsync(userId, hayvanAdi);

        // Sahiplik kontrolü serviste de yapılır: yalnızca bu kullanıcının hayvanının karnesi döner.
        var schedule = await _vaccinationService.GetScheduleForPetAsync(pet.Id, userId)
            ?? throw new McpException("Evcil hayvan bulunamadı.");

        return schedule.ToDto();
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", Destructive = false, Idempotent = false)]
    [Description("Kullanıcının evcil hayvanı için \"Bekliyor\" durumunda randevu talebi oluşturur; hekim onaylayınca kesinleşir. Saat uygun değilse (çakışma, müsaitlik, kapalı gün) nedenini ve o gün o hekimin boş saatlerini açıklar.")]
    public async Task<AppointmentDto> RandevuOlustur(
        ClaimsPrincipal user,
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi,
        [Description("Hizmetin Id'si (hizmetler aracından)")] int hizmetId,
        [Description("Hekimin Id'si (uygun_saatler aracından)")] int hekimId,
        [Description("Tarih, yyyy-MM-dd biçiminde")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde (ör. 10:30)")] string saat,
        [Description("Hekime iletilecek not (isteğe bağlı)")] string? not = null)
    {
        var userId = GetUserId(user);
        var pet = await FindPetAsync(userId, hayvanAdi);
        var date = ParseDate(tarih);

        if (!TimeOnly.TryParseExact(saat.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            throw new McpException("Saat HH:mm biçiminde olmalıdır (ör. 10:30).");
        }

        // Randevu, MVC sayfası ve REST API ile aynı servisle oluşturulur: çakışma ve müsaitlik kuralları aynıdır.
        var request = new AppointmentRequest(pet.Id, hekimId, hizmetId, date.ToDateTime(time), not);
        var result = await _appointmentService.CreateAsync(request, userId);

        if (!result.Succeeded)
        {
            throw new McpException(result.ErrorMessage + await SuggestTimesAsync(hizmetId, date, hekimId));
        }

        var created = await _appointmentService.GetByIdAsync(result.Data!.Id, AppointmentActor.Owner(userId));
        return created!.ToDto();
    }

    [McpServerTool(Name = "randevularim", Title = "Randevularım", ReadOnly = true)]
    [Description("Kullanıcının bekleyen ve onaylanmış, saati gelmemiş randevularını tarih sırasıyla listeler.")]
    public async Task<List<AppointmentDto>> Randevularim(ClaimsPrincipal user)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var appointments = await _appointmentService.GetForOwnerAsync(GetUserId(user));

        return appointments
            .Where(a => a.StartTime > now && a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved)
            .OrderBy(a => a.StartTime)
            .Select(a => a.ToDto())
            .ToList();
    }

    /// <summary>Erişim anahtarının sahibinin Id'si. MCP ucu yetkilendirmeli olduğu için normalde her zaman doludur.</summary>
    private static string GetUserId(ClaimsPrincipal? user) =>
        user?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new McpException("Kimlik doğrulanamadı.");

    private async Task<Pet> FindPetAsync(string userId, string petName)
    {
        var pets = await _petService.GetByOwnerAsync(userId);
        var pet = pets.FirstOrDefault(p => TurkishText.EqualsIgnoreCase(p.Name, petName.Trim()));
        if (pet is not null)
        {
            return pet;
        }

        // Asistan doğru adı seçebilsin diye kullanıcının hayvanları mesajda listelenir (yalnızca kendi hayvanları).
        var names = pets.Count == 0 ? "kayıtlı hayvanınız yok" : "kayıtlı hayvanlarınız: " + string.Join(", ", pets.Select(p => p.Name));
        throw new McpException($"'{petName}' adında bir evcil hayvanınız bulunamadı ({names}).");
    }

    private static DateOnly ParseDate(string text) =>
        DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new McpException("Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-21).");

    /// <summary>Randevu oluşturulamadığında, o gün seçilen hekimin boş saatlerini öneri olarak ekler.</summary>
    private async Task<string> SuggestTimesAsync(int serviceTypeId, DateOnly date, int veterinarianId)
    {
        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceTypeId, date, veterinarianId);
        var times = slots.Data?.Veterinarians.FirstOrDefault()?.StartTimes;
        return times is { Count: > 0 }
            ? $" Bu hekimin {date:dd.MM.yyyy} günü boş saatleri: {string.Join(", ", times.Select(t => t.ToString("HH:mm")))}."
            : string.Empty;
    }
}
