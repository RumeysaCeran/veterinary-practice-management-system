using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Raporlar sayfası. Veri, REST API ile aynı IReportService'ten gelir.</summary>
public class ReportsController : AdminControllerBase
{
    private readonly IReportService _reportService;
    private readonly IClinicService _clinicService;
    private readonly TimeProvider _timeProvider;

    public ReportsController(IReportService reportService, IClinicService clinicService, TimeProvider timeProvider)
    {
        _reportService = reportService;
        _clinicService = clinicService;
        _timeProvider = timeProvider;
    }

    /// <summary>/Admin/Reports?from=2026-12-01&amp;to=2026-12-31&amp;clinicId=1</summary>
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int? clinicId)
    {
        var (start, end) = ReportPeriod.Resolve(from, to, _timeProvider);
        var result = await _reportService.GetServiceRevenueReportAsync(start, end, clinicId);

        return View(new ReportViewModel
        {
            From = start,
            To = end,
            ClinicId = clinicId,
            Clinics = await _clinicService.GetAllAsync(),
            Report = result.Succeeded ? result.Data : null,
            ErrorMessage = result.Succeeded ? null : result.ErrorMessage
        });
    }
}
