namespace VeterinaryPracticeManagementSystem.DTOs;

/// <summary>GET /api/reports/services yanıtı.</summary>
public record ServiceRevenueReportDto(
    DateOnly From,
    DateOnly To,
    int? ClinicId,
    int TotalAppointments,
    int CompletedAppointments,
    decimal TotalRevenue,
    decimal ExpectedRevenue,
    List<ServiceRevenueRowDto> Services);

public record ServiceRevenueRowDto(
    int ServiceTypeId,
    string ServiceName,
    string ClinicName,
    int TotalAppointments,
    int Completed,
    int Approved,
    int Pending,
    int CancelledOrRejected,
    decimal Revenue,
    decimal ExpectedRevenue);
