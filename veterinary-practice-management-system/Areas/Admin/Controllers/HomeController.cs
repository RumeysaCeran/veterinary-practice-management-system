using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Admin panelinin giriş sayfası: özet sayılar, bugünün randevuları, onay bekleyenler.</summary>
public class HomeController : AdminControllerBase
{
    private readonly IAdminDashboardService _dashboardService;
    private readonly TimeProvider _timeProvider;

    public HomeController(IAdminDashboardService dashboardService, TimeProvider timeProvider)
    {
        _dashboardService = dashboardService;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index()
    {
        return View(new AdminHomeViewModel
        {
            Summary = await _dashboardService.GetSummaryAsync(),
            Today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime)
        });
    }
}
