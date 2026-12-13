using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>
/// Aşı kayıtları için iş kurallarını tanımlar. Üye işlemleri sahibin kimliğini alır;
/// başka üyenin hayvanına ait kayıt "bulunamadı" sayılır.
/// </summary>
public interface IVaccinationService
{
    /// <summary>Üyenin tüm hayvanlarının aşı karneleri.</summary>
    Task<List<VaccinationSchedule>> GetSchedulesForOwnerAsync(string ownerId);

    /// <summary>Tek bir hayvanın aşı karnesi; hayvan üyeye ait değilse null.</summary>
    Task<VaccinationSchedule?> GetScheduleForPetAsync(int petId, string ownerId);

    Task<Vaccination?> GetForOwnerAsync(int id, string ownerId);
    Task<ServiceResult<Vaccination>> CreateAsync(Vaccination vaccination, string ownerId);
    Task<ServiceResult<Vaccination>> UpdateAsync(Vaccination vaccination, string ownerId);
    Task<ServiceResult<Vaccination>> DeleteAsync(int id, string ownerId);

    // Hekim işlemleri: hekim yalnızca kendisinden randevu almış hayvanların karnesini görür,
    // aşı ekler ve yalnızca kendi girdiği kayıtları değiştirir.

    Task<VaccinationSchedule?> GetScheduleForVeterinarianAsync(int petId, int veterinarianId);
    Task<Vaccination?> GetForVeterinarianAsync(int id, int veterinarianId);
    Task<ServiceResult<Vaccination>> CreateByVeterinarianAsync(Vaccination vaccination, int veterinarianId);
    Task<ServiceResult<Vaccination>> UpdateByVeterinarianAsync(Vaccination vaccination, int veterinarianId);
    Task<ServiceResult<Vaccination>> DeleteByVeterinarianAsync(int id, int veterinarianId);

    // Admin işlemleri: tüm kayıtlar; aşıyı yapan hekim seçilebilir veya boş bırakılabilir.

    Task<Vaccination?> GetByIdAsync(int id);
    Task<ServiceResult<Vaccination>> CreateByAdminAsync(Vaccination vaccination);
    Task<ServiceResult<Vaccination>> UpdateByAdminAsync(Vaccination vaccination);
    Task<ServiceResult<Vaccination>> DeleteByAdminAsync(int id);
}
