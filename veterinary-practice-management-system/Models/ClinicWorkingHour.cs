using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>
/// Kliniğin haftanın belirli bir günündeki çalışma saatleri.
/// Her klinik için haftanın her günü en fazla bir kayıt olur.
/// </summary>
public class ClinicWorkingHour : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly OpenTime { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly CloseTime { get; set; }

    [Display(Name = "Kapalı")]
    public bool IsClosed { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsClosed && CloseTime <= OpenTime)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(CloseTime) });
        }
    }
}
