using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Kliniklerin sunduğu hizmet türleri için iş kurallarını tanımlar.</summary>
public interface IServiceTypeService
{
    Task<List<ServiceType>> GetAllAsync(int? clinicId = null, bool activeOnly = false);
    Task<ServiceType?> GetByIdAsync(int id);
    Task<ServiceResult<ServiceType>> CreateAsync(ServiceType serviceType);
    Task<ServiceResult<ServiceType>> UpdateAsync(ServiceType serviceType);
    Task<ServiceResult> DeleteAsync(int id);
}
