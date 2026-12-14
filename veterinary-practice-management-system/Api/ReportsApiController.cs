using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.DTOs;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Api;

/// <summary>Raporlar. Yalnızca Admin.</summary>
[Route("api/reports")]
[Authorize(Roles = RoleNames.Admin)]
public class ReportsApiController : ApiControllerBase
{
    private readonly IReportService _reportService;
    private readonly TimeProvider _timeProvider;

    public ReportsApiController(IReportService reportService, TimeProvider timeProvider)
    {
        _reportService = reportService;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro raporu.
    /// GET /api/reports/services?from=2026-12-01&amp;to=2026-12-31&amp;clinicId=1
    /// Tarih verilmezse içinde bulunulan ay raporlanır.
    /// </summary>
    [HttpGet("services")]
    [ProducesResponseType<ServiceRevenueReportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceRevenueReportDto>> GetServiceReport(DateOnly? from, DateOnly? to, int? clinicId)
    {
        var (start, end) = ReportPeriod.Resolve(from, to, _timeProvider);
        var result = await _reportService.GetServiceRevenueReportAsync(start, end, clinicId);
        if (!result.Succeeded)
        {
            return ToProblem(result);
        }

        var report = result.Data!;
        return Ok(new ServiceRevenueReportDto(
            report.From,
            report.To,
            report.ClinicId,
            report.TotalCount,
            report.CompletedCount,
            report.TotalRevenue,
            report.TotalExpectedRevenue,
            report.Rows.Select(r => new ServiceRevenueRowDto(
                r.ServiceTypeId, r.ServiceName, r.ClinicName, r.TotalCount, r.CompletedCount,
                r.ApprovedCount, r.PendingCount, r.CancelledOrRejectedCount, r.Revenue, r.ExpectedRevenue)).ToList()));
    }
}
