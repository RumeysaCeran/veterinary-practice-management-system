using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Hizmet ciro raporu sayfası: filtreler, sonuç veya hata.</summary>
public class ReportViewModel
{
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public int? ClinicId { get; init; }
    public required List<Clinic> Clinics { get; init; }
    public ServiceRevenueReport? Report { get; init; }
    public string? ErrorMessage { get; init; }
}
