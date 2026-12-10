using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>
/// Evcil hayvanlar için iş kurallarını tanımlar.
/// Üyeye ait işlemlerin hepsi sahibin kimliğini (ownerId) alır; başkasının hayvanı "bulunamadı" sayılır.
/// </summary>
public interface IPetService
{
    Task<List<Pet>> GetByOwnerAsync(string ownerId);
    Task<Pet?> GetForOwnerAsync(int id, string ownerId);
    Task<ServiceResult<Pet>> CreateAsync(Pet pet, string ownerId);
    Task<ServiceResult<Pet>> UpdateAsync(Pet pet, string ownerId);

    /// <summary>Hayvanı siler ve silinen kaydı döndürür (fotoğrafının da silinebilmesi için).</summary>
    Task<ServiceResult<Pet>> DeleteAsync(int id, string ownerId);
}
