using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>
/// Hayvan sahibinin bir evcil hayvan için, seçtiği hizmet ve hekimle aldığı randevu.
/// Randevu "Bekliyor" durumunda oluşur; Admin veya ilgili hekim onaylar ya da reddeder.
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Hizmet")]
    public int ServiceTypeId { get; set; }
    public ServiceType? ServiceType { get; set; }

    /// <summary>Randevu başlangıcı (kliniğin yerel saati).</summary>
    [Display(Name = "Başlangıç")]
    public DateTime StartTime { get; set; }

    /// <summary>Randevu bitişi = Başlangıç + hizmet süresi. Çakışma kontrolünde kullanılır.</summary>
    [Display(Name = "Bitiş")]
    public DateTime EndTime { get; set; }

    /// <summary>Randevu alındığı andaki hizmet süresi (hizmet süresi sonradan değişse bile korunur).</summary>
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; }

    /// <summary>Randevu alındığı andaki ücret (hizmet ücreti sonradan değişse bile korunur).</summary>
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Sahibin Notu")]
    public string? OwnerNote { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Red Gerekçesi")]
    public string? RejectionReason { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Durum Değişiklik Tarihi")]
    public DateTime? StatusChangedAt { get; set; }

    /// <summary>Randevu tamamlandıktan sonra hekimin girdiği muayene notu (bire bir).</summary>
    public ExaminationNote? ExaminationNote { get; set; }
}
