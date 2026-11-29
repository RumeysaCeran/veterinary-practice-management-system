using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Veteriner klinikleri ve çalışma saatleri için iş kurallarını tanımlar.</summary>
public interface IClinicService
{
    Task<List<Clinic>> GetAllAsync(bool activeOnly = false);
    Task<Clinic?> GetByIdAsync(int id);
    Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic, IEnumerable<ClinicWorkingHour>? workingHours = null);
    Task<ServiceResult<Clinic>> UpdateAsync(Clinic clinic);
    Task<ServiceResult> UpdateWorkingHoursAsync(int clinicId, IEnumerable<ClinicWorkingHour> workingHours);
    Task<ServiceResult> DeleteAsync(int id);
}
