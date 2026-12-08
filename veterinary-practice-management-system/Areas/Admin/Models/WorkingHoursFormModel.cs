using System.ComponentModel.DataAnnotations;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Bir kliniğin yedi günlük çalışma saatleri formu.</summary>
public class WorkingHoursFormModel
{
    public List<WorkingHourRow> Days { get; set; } = [];

    /// <summary>Haftanın her günü için bir satır üretir; kaydı olmayan günler kapalı gelir.</summary>
    public static WorkingHoursFormModel FromEntities(IEnumerable<ClinicWorkingHour> hours)
    {
        var byDay = hours.ToDictionary(h => h.DayOfWeek);

        return new WorkingHoursFormModel
        {
            Days = Enum.GetValues<DayOfWeek>()
                .OrderBy(day => day.MondayFirstOrder())
                .Select(day => byDay.TryGetValue(day, out var hour)
                    ? new WorkingHourRow
                    {
                        DayOfWeek = day,
                        OpenTime = hour.OpenTime,
                        CloseTime = hour.CloseTime,
                        IsClosed = hour.IsClosed
                    }
                    : new WorkingHourRow { DayOfWeek = day, IsClosed = true })
                .ToList()
        };
    }

    public IEnumerable<ClinicWorkingHour> ToEntities() => Days.Select(day => new ClinicWorkingHour
    {
        DayOfWeek = day.DayOfWeek,
        OpenTime = day.OpenTime ?? new TimeOnly(9, 0),
        CloseTime = day.CloseTime ?? new TimeOnly(18, 0),
        IsClosed = day.IsClosed
    });
}

/// <summary>Çalışma saatleri formundaki tek bir gün. Kapalı günlerde saat girilmesi gerekmez.</summary>
public class WorkingHourRow : IValidatableObject
{
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly? OpenTime { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly? CloseTime { get; set; }

    [Display(Name = "Kapalı")]
    public bool IsClosed { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsClosed)
        {
            yield break;
        }

        if (OpenTime is null)
        {
            yield return new ValidationResult("Açılış saatini giriniz.", [nameof(OpenTime)]);
        }

        if (CloseTime is null)
        {
            yield return new ValidationResult("Kapanış saatini giriniz.", [nameof(CloseTime)]);
        }

        if (CloseTime <= OpenTime)
        {
            yield return new ValidationResult("Kapanış, açılıştan sonra olmalıdır.", [nameof(CloseTime)]);
        }
    }
}
