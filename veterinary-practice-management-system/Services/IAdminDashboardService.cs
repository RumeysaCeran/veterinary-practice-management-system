using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Admin panelinin giriş sayfasındaki özet bilgiler.</summary>
public record AdminDashboardSummary(
    int ClinicCount,
    int ActiveVeterinarianCount,
    int ServiceTypeCount,
    int SpecialtyCount,
    int MemberCount,
    int PetCount,
    int PendingAppointmentCount,
    int TodayAppointmentCount,
    int CompletedThisMonthCount,
    int OverdueVaccinationCount,
    List<Appointment> TodaysAppointments,
    List<Appointment> PendingAppointments);

public interface IAdminDashboardService
{
    Task<AdminDashboardSummary> GetSummaryAsync();
}
