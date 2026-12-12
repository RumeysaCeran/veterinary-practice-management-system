using System.ComponentModel.DataAnnotations;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Vet.Models;

/// <summary>Hekim panelinin giriş sayfası: bugünün programı ve onay bekleyen talepler.</summary>
public class VetDashboardViewModel
{
    public required Veterinarian Veterinarian { get; init; }
    public required DateOnly Today { get; init; }
    public required List<Appointment> TodaysAppointments { get; init; }
    public required List<Appointment> PendingAppointments { get; init; }
}

/// <summary>Hekimin randevu listesi ve filtreleri.</summary>
public class VetAppointmentListViewModel
{
    public AppointmentStatus? Status { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public required List<Appointment> Appointments { get; init; }
}

/// <summary>Hekimin gördüğü randevu ayrıntısı: randevu, hayvanın aşı karnesi ve yapılabilecek işlemler.</summary>
public class VetAppointmentDetailsViewModel
{
    public required Appointment Appointment { get; init; }
    public VaccinationSchedule? Vaccinations { get; init; }
    public required DateTime Now { get; init; }

    public bool CanApprove => Appointment.Status == AppointmentStatus.Pending && Appointment.StartTime > Now;
    public bool CanReject => Appointment.Status == AppointmentStatus.Pending;
    public bool CanComplete => Appointment.Status == AppointmentStatus.Approved && Appointment.StartTime <= Now;
    public bool CanWriteNote => Appointment.Status == AppointmentStatus.Completed;
}

/// <summary>Reddetme formu: gerekçe zorunludur ve üyeye gösterilir.</summary>
public class RejectFormModel
{
    [Required(ErrorMessage = "{0} yazılmalıdır.")]
    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Red gerekçesi")]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Muayene notu formu.</summary>
public class ExaminationNoteFormModel
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Bulguları")]
    public string Findings { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string? Diagnosis { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Treatment { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Öneriler")]
    public string? Recommendations { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ParseLimitsInInvariantCulture = true, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Ölçülen Kilo (kg)")]
    public decimal? MeasuredWeight { get; set; }

    public static ExaminationNoteFormModel FromEntity(ExaminationNote? note) => note is null
        ? new ExaminationNoteFormModel()
        : new ExaminationNoteFormModel
        {
            Findings = note.Findings,
            Diagnosis = note.Diagnosis,
            Treatment = note.Treatment,
            Recommendations = note.Recommendations,
            MeasuredWeight = note.MeasuredWeight
        };

    public ExaminationNote ToEntity() => new()
    {
        Findings = Findings,
        Diagnosis = Diagnosis,
        Treatment = Treatment,
        Recommendations = Recommendations,
        MeasuredWeight = MeasuredWeight
    };
}
