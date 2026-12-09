using System.ComponentModel.DataAnnotations;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Müsaitlik aralığı ekleme ve düzenleme formu.</summary>
public class AvailabilityFormModel : IValidatableObject
{
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek? DayOfWeek { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? StartTime { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime.HasValue && EndTime.HasValue && EndTime <= StartTime)
        {
            yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.", [nameof(EndTime)]);
        }
    }

    public static AvailabilityFormModel FromEntity(VeterinarianAvailability availability) => new()
    {
        VeterinarianId = availability.VeterinarianId,
        DayOfWeek = availability.DayOfWeek,
        StartTime = availability.StartTime,
        EndTime = availability.EndTime
    };

    /// <summary>Yalnızca doğrulama başarılıysa çağrılır; zorunlu alanlar bu noktada doludur.</summary>
    public VeterinarianAvailability ToEntity(int id = 0) => new()
    {
        Id = id,
        VeterinarianId = VeterinarianId,
        DayOfWeek = DayOfWeek!.Value,
        StartTime = StartTime!.Value,
        EndTime = EndTime!.Value
    };
}

/// <summary>Bir hekimin haftalık müsaitlik sayfası: mevcut aralıklar, kliniğin saatleri ve ekleme formu.</summary>
public class AvailabilityPageModel
{
    public required Veterinarian Veterinarian { get; init; }
    public required List<VeterinarianAvailability> Availabilities { get; init; }
    public required List<ClinicWorkingHour> ClinicHours { get; init; }
    public required AvailabilityFormModel NewItem { get; init; }
}
