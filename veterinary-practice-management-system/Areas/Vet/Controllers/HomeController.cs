using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Vet.Models;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Vet.Controllers;

/// <summary>Hekim panelinin giriş sayfası (/Vet).</summary>
public class HomeController : VetControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly TimeProvider _timeProvider;

    public HomeController(IAppointmentService appointmentService, TimeProvider timeProvider)
    {
        _appointmentService = appointmentService;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index()
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(now);

        var todays = await _appointmentService.GetForVeterinarianAsync(CurrentVeterinarian.Id, from: today, to: today);
        var pending = await _appointmentService.GetForVeterinarianAsync(CurrentVeterinarian.Id, AppointmentStatus.Pending, from: today);

        return View(new VetDashboardViewModel
        {
            Veterinarian = CurrentVeterinarian,
            Today = today,
            // İptal edilen ve reddedilen randevular bugünün programında gösterilmez.
            TodaysAppointments = todays
                .Where(a => a.Status is AppointmentStatus.Pending or AppointmentStatus.Approved or AppointmentStatus.Completed)
                .ToList(),
            PendingAppointments = pending.Where(a => a.StartTime > now).ToList()
        });
    }
}
