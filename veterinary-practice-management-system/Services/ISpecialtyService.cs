using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Veteriner hekim uzmanlık alanları için iş kurallarını tanımlar.</summary>
public interface ISpecialtyService
{
    Task<List<Specialty>> GetAllAsync();
    Task<Specialty?> GetByIdAsync(int id);
    Task<ServiceResult<Specialty>> CreateAsync(Specialty specialty);
    Task<ServiceResult<Specialty>> UpdateAsync(Specialty specialty);
    Task<ServiceResult> DeleteAsync(int id);
}
