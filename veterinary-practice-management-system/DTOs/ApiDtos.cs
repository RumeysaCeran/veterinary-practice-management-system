using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.DTOs;

// API'nin döndürdüğü ve aldığı veri transfer nesneleri (DTO).
// Entity'ler doğrudan döndürülmez: istemci yalnızca gereken alanları görür, şifre özeti gibi
// alanlar sızmaz, ilişkilerdeki döngüler JSON'u bozmaz ve veritabanı değişse de API sözleşmesi korunur.

/// <summary>Kısa referans: başka bir kayda Id ve adıyla işaret eder.</summary>
public record ReferenceDto(int Id, string Name);

public record ServiceTypeDto(int Id, string Name, string? Description, int DurationMinutes, decimal Price, int ClinicId, string ClinicName);

public record AvailabilityRangeDto(string Day, string Start, string End);

public record VeterinarianDto(
    int Id,
    string FullName,
    string? Title,
    string ClinicName,
    bool IsActive,
    List<string> Specialties,
    List<ReferenceDto> Services,
    List<AvailabilityRangeDto> Availability);

/// <summary>"Belirli bir tarihte, seçilen hizmet için uygun hekimler" yanıtı.</summary>
public record AvailableVeterinariansDto(
    ServiceTypeDto Service,
    DateOnly Date,
    string? Message,
    List<AvailableVeterinarianDto> Veterinarians);

public record AvailableVeterinarianDto(int VeterinarianId, string FullName, List<string> StartTimes);

public record PetDto(
    int Id,
    string Name,
    string Species,
    string? Breed,
    string Gender,
    DateOnly BirthDate,
    decimal Weight,
    string OwnerName);

public record VaccinationDto(
    int Id,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string? VeterinarianName,
    string? Notes);

/// <summary>"Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları" yanıtı.</summary>
public record VaccinationScheduleDto(
    int PetId,
    string PetName,
    List<VaccinationDto> Overdue,
    List<VaccinationDto> Upcoming,
    List<VaccinationDto> History);

public record ExaminationNoteDto(
    string Findings,
    string? Diagnosis,
    string? Treatment,
    string? Recommendations,
    decimal? MeasuredWeight);

public record AppointmentDto(
    int Id,
    ReferenceDto Pet,
    ReferenceDto Veterinarian,
    ReferenceDto Service,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    decimal Price,
    string Status,
    string StatusText,
    string? OwnerNote,
    string? RejectionReason,
    ExaminationNoteDto? ExaminationNote);

/// <summary>POST /api/appointments gövdesi.</summary>
public class CreateAppointmentDto
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "{0} geçerli bir Id olmalıdır.")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "{0} geçerli bir Id olmalıdır.")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "{0} geçerli bir Id olmalıdır.")]
    public int? ServiceTypeId { get; set; }

    /// <summary>Kliniğin yerel saatiyle başlangıç, ör. "2026-12-15T10:30:00".</summary>
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateTime? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? OwnerNote { get; set; }
}

/// <summary>POST /api/appointments/{id}/status gövdesi.</summary>
public class ChangeAppointmentStatusDto
{
    /// <summary>Approved, Rejected, Completed veya Cancelled.</summary>
    [Required(ErrorMessage = "{0} zorunludur.")]
    public Models.AppointmentStatus? Status { get; set; }

    /// <summary>Reddetmede zorunlu gerekçe.</summary>
    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Reason { get; set; }
}
