using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Controllers;

/// <summary>
/// Herkese açık "Uygun Saatler" sayfası: seçilen hizmet ve gün için boş hekim saatleri.
/// Hesap IAppointmentService.GetAvailableSlotsAsync'te yapılır; API ve MCP de aynı metodu kullanacak.
/// </summary>
public class SlotsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IServiceTypeService _serviceTypeService;
    private readonly TimeProvider _timeProvider;

    public SlotsController(IAppointmentService appointmentService, IServiceTypeService serviceTypeService, TimeProvider timeProvider)
    {
        _appointmentService = appointmentService;
        _serviceTypeService = serviceTypeService;
        _timeProvider = timeProvider;
    }

    /// <summary>/Slots?serviceTypeId=1&amp;date=2026-12-14</summary>
    public async Task<IActionResult> Index(int? serviceTypeId, DateOnly? date)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var services = (await _serviceTypeService.GetAllAsync(activeOnly: true))
            .Where(s => s.Clinic?.IsActive == true)
            .ToList();

        var selectedDate = date ?? today;
        AvailableSlotsResult? result = null;
        string? error = null;

        if (serviceTypeId.HasValue)
        {
            var search = await _appointmentService.GetAvailableSlotsAsync(serviceTypeId.Value, selectedDate);
            if (search.Succeeded)
            {
                result = search.Data;
            }
            else
            {
                error = search.ErrorMessage;
            }
        }

        return View(new SlotSearchViewModel
        {
            ServiceTypeId = serviceTypeId,
            Date = selectedDate,
            MinDate = today,
            MaxDate = today.AddDays(IAppointmentService.MaxDaysAhead),
            Services = services,
            Result = result,
            ErrorMessage = error
        });
    }
}
