using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>
/// Randevu iş kuralları: uygun saat hesabı, çakışma kontrolü ve durum geçişleri.
/// MVC sayfaları, REST API ve MCP araçları bu kuralları buradan kullanır.
/// </summary>
public interface IAppointmentService
{
    /// <summary>Randevular bu aralıklarla başlar (10:00, 10:15, 10:30 ...).</summary>
    const int SlotStepMinutes = 15;

    /// <summary>En fazla bu kadar gün sonrasına randevu alınabilir.</summary>
    const int MaxDaysAhead = 60;

    /// <summary>
    /// Seçilen gün, hizmeti verebilen hekimlerin boş başlangıç saatleri.
    /// excludedAppointmentId: randevu değiştirilirken o randevunun kendi saati boş sayılır.
    /// </summary>
    Task<ServiceResult<AvailableSlotsResult>> GetAvailableSlotsAsync(
        int serviceTypeId, DateOnly date, int? veterinarianId = null, int? excludedAppointmentId = null);

    /// <summary>Randevuyu "Bekliyor" durumunda oluşturur; uygun değilse nedenini açıklar.</summary>
    Task<ServiceResult<Appointment>> CreateAsync(AppointmentRequest request, string ownerId);

    /// <summary>
    /// Bekleyen veya onaylı randevuyu değiştirir; randevu yeniden "Bekliyor" olur.
    /// Sahip ve Admin yapabilir. Hayvan yalnızca aynı sahibin başka bir hayvanıyla değiştirilebilir.
    /// </summary>
    Task<ServiceResult<Appointment>> UpdateAsync(int id, AppointmentRequest request, AppointmentActor actor);

    /// <summary>Randevuyu kalıcı olarak siler. Yalnızca Admin; tamamlanan randevular (muayene kaydı) silinmez.</summary>
    Task<ServiceResult> DeleteAsync(int id, AppointmentActor actor);

    /// <summary>Tüm randevular (Admin), filtrelerle, en yeniden eskiye.</summary>
    Task<List<Appointment>> GetAllAsync(AppointmentFilter filter);

    /// <summary>Onaylama, reddetme, tamamlama ve iptal. Kimin neyi yapabileceği actor'a göre denetlenir.</summary>
    Task<ServiceResult<Appointment>> ChangeStatusAsync(int id, AppointmentStatus newStatus, AppointmentActor actor, string? reason = null);

    /// <summary>Üyenin tüm hayvanlarının randevuları, en yeniden eskiye.</summary>
    Task<List<Appointment>> GetForOwnerAsync(string ownerId);

    /// <summary>Hekimin randevuları; isteğe bağlı durum ve tarih aralığı (dahil) filtresiyle, saat sırasıyla.</summary>
    Task<List<Appointment>> GetForVeterinarianAsync(int veterinarianId, AppointmentStatus? status = null, DateOnly? from = null, DateOnly? to = null);

    /// <summary>
    /// Tamamlanan randevunun muayene notunu ekler veya günceller (randevu başına bir not).
    /// Yalnızca randevunun hekimi veya Admin yapabilir.
    /// </summary>
    Task<ServiceResult<ExaminationNote>> SaveExaminationNoteAsync(int appointmentId, ExaminationNote note, AppointmentActor actor);

    /// <summary>Randevuyu, işlemi yapan kişi görebiliyorsa döndürür; göremiyorsa null.</summary>
    Task<Appointment?> GetByIdAsync(int id, AppointmentActor actor);
}
