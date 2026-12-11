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
}
