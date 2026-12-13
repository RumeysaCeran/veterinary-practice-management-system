using System.ComponentModel.DataAnnotations;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Admin randevu listesi: filtreler ve sonuç.</summary>
public class AdminAppointmentListViewModel
{
    public AppointmentStatus? Status { get; init; }
    public int? VeterinarianId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public string? Search { get; init; }
    public required List<Veterinarian> Veterinarians { get; init; }
    public required List<Appointment> Appointments { get; init; }
}

/// <summary>Admin randevu ayrıntısı ve duruma göre yapılabilecek işlemler.</summary>
public class AdminAppointmentDetailsViewModel
{
    public required Appointment Appointment { get; init; }
    public required DateTime Now { get; init; }

    public bool IsActive => Appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Approved;
    public bool CanApprove => Appointment.Status == AppointmentStatus.Pending && Appointment.StartTime > Now;
    public bool CanReject => Appointment.Status == AppointmentStatus.Pending;
    public bool CanComplete => Appointment.Status == AppointmentStatus.Approved && Appointment.StartTime <= Now;
    public bool CanCancel => IsActive;
    public bool CanEdit => IsActive && Appointment.StartTime > Now;
    public bool CanDelete => Appointment.Status != AppointmentStatus.Completed;
}

/// <summary>Admin'in reddetme formu (ayrıntı sayfasında).</summary>
public class AdminRejectFormModel
{
    [Required(ErrorMessage = "{0} yazılmalıdır.")]
    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Red gerekçesi")]
    public string Reason { get; set; } = string.Empty;
}
