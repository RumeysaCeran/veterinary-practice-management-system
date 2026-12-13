using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Randevu oluşturma veya değiştirme isteği. MVC formu, API ve MCP aynı nesneyi kullanır.</summary>
public record AppointmentRequest(
    int PetId,
    int VeterinarianId,
    int ServiceTypeId,
    DateTime StartTime,
    string? OwnerNote = null);

/// <summary>
/// İşlemi yapan kişi. Servis, kimin hangi randevuya erişebileceğine ve hangi durum
/// değişikliğini yapabileceğine buna göre karar verir.
/// </summary>
public record AppointmentActor(string UserId, bool IsAdmin = false, int? VeterinarianId = null)
{
    public static AppointmentActor Owner(string userId) => new(userId);
    public static AppointmentActor Veterinarian(string userId, int veterinarianId) => new(userId, VeterinarianId: veterinarianId);
    public static AppointmentActor Admin(string userId) => new(userId, IsAdmin: true);
}

/// <summary>Admin randevu listesinin filtreleri. Boş bırakılan filtre uygulanmaz.</summary>
public record AppointmentFilter(
    AppointmentStatus? Status = null,
    int? VeterinarianId = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Search = null);

/// <summary>Bir hekimin seçilen gündeki boş başlangıç saatleri.</summary>
public record VeterinarianSlots(int VeterinarianId, string VeterinarianName, List<TimeOnly> StartTimes);

/// <summary>Bir hizmet ve tarih için uygun hekimler ve saatler.</summary>
public record AvailableSlotsResult(
    ServiceType ServiceType,
    DateOnly Date,
    List<VeterinarianSlots> Veterinarians,
    string? Message);
