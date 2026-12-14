using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Veteriner hekimler, giriş hesapları, uzmanlıkları ve verdikleri hizmetler için iş kurallarını tanımlar.</summary>
public interface IVeterinarianService
{
    Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool activeOnly = false);
    Task<Veterinarian?> GetByIdAsync(int id);

    /// <summary>Aktif hekimleri klinik, uzmanlık ve verdiği hizmete göre filtreler (boş filtre uygulanmaz).</summary>
    Task<List<Veterinarian>> SearchAsync(int? clinicId, int? specialtyId, int? serviceTypeId);

    /// <summary>Giriş yapan kullanıcının hekim kaydı (Veteriner rolündeki hesaplar için).</summary>
    Task<Veterinarian?> GetByUserIdAsync(string userId);

    /// <summary>Hekimi, Veteriner rolünde yeni bir giriş hesabıyla birlikte oluşturur.</summary>
    Task<ServiceResult<Veterinarian>> CreateAsync(
        Veterinarian veterinarian,
        IEnumerable<int> specialtyIds,
        IEnumerable<int> serviceTypeIds,
        string email,
        string password);

    /// <summary>Hekim bilgilerini günceller; yeni şifre verilirse hesabın şifresini değiştirir.</summary>
    Task<ServiceResult<Veterinarian>> UpdateAsync(
        Veterinarian veterinarian,
        IEnumerable<int> specialtyIds,
        IEnumerable<int> serviceTypeIds,
        string? newPassword = null);

    Task<ServiceResult> DeleteAsync(int id);
}
