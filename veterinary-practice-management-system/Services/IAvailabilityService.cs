using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Hekimlerin haftalık müsaitlik aralıkları için iş kurallarını tanımlar.</summary>
public interface IAvailabilityService
{
    Task<List<VeterinarianAvailability>> GetByVeterinarianAsync(int veterinarianId);
    Task<VeterinarianAvailability?> GetByIdAsync(int id);
    Task<ServiceResult<VeterinarianAvailability>> CreateAsync(VeterinarianAvailability availability);
    Task<ServiceResult<VeterinarianAvailability>> UpdateAsync(VeterinarianAvailability availability);
    Task<ServiceResult> DeleteAsync(int id);
}
