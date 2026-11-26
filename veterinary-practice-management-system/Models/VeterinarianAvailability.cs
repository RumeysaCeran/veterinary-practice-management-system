using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>
/// Hekimin haftalık tekrar eden müsaitlik aralığı (ör. Pazartesi 09:00-12:00).
/// Bir günde birden fazla aralık olabilir (ör. öğle arası için 09:00-12:00 ve 13:00-17:00).
/// Randevular yalnızca bu aralıkların içine alınabilir.
/// </summary>
public class VeterinarianAvailability : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}
