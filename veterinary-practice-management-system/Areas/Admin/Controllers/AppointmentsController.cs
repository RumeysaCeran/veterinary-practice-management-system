using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>
/// Tüm randevuların yönetimi: listeleme, onay/red/tamamlama/iptal, değiştirme ve silme.
/// Kurallar IAppointmentService'tedir; Admin "AppointmentActor.Admin" olarak çağırır.
/// </summary>
public class AppointmentsController : AdminControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IPetService _petService;
    private readonly IServiceTypeService _serviceTypeService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IVeterinarianService veterinarianService,
        IPetService petService,
        IServiceTypeService serviceTypeService,
        UserManager<ApplicationUser> userManager,
        TimeProvider timeProvider)
    {
        _appointmentService = appointmentService;
        _veterinarianService = veterinarianService;
        _petService = petService;
        _serviceTypeService = serviceTypeService;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    private AppointmentActor CurrentActor => AppointmentActor.Admin(_userManager.GetUserId(User)!);
    private DateTime Now => _timeProvider.GetLocalNow().DateTime;

    /// <summary>/Admin/Appointments?status=Pending&amp;veterinarianId=1&amp;from=...&amp;to=...&amp;search=pamuk</summary>
    public async Task<IActionResult> Index(AppointmentStatus? status, int? veterinarianId, DateOnly? from, DateOnly? to, string? search)
    {
        var filter = new AppointmentFilter(status, veterinarianId, from, to, search);
        return View(new AdminAppointmentListViewModel
        {
            Status = status,
            VeterinarianId = veterinarianId,
            From = from,
            To = to,
            Search = search,
            Veterinarians = await _veterinarianService.GetAllAsync(),
            Appointments = await _appointmentService.GetAllAsync(filter)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        ViewData["RejectForm"] = new AdminRejectFormModel();
        return View(new AdminAppointmentDetailsViewModel { Appointment = appointment, Now = Now });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(int id) => ChangeStatusAsync(id, AppointmentStatus.Approved, null, "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Complete(int id) => ChangeStatusAsync(id, AppointmentStatus.Completed, null, "Randevu tamamlandı olarak işaretlendi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel(int id) => ChangeStatusAsync(id, AppointmentStatus.Cancelled, null, "Randevu iptal edildi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, AdminRejectFormModel model)
    {
        if (!ModelState.IsValid)
        {
            var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
            if (appointment is null)
            {
                return NotFound();
            }

            ViewData["RejectForm"] = model;
            return View(nameof(Details), new AdminAppointmentDetailsViewModel { Appointment = appointment, Now = Now });
        }

        return await ChangeStatusAsync(id, AppointmentStatus.Rejected, model.Reason, "Randevu reddedildi.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        var model = AppointmentFormModel.FromEntity(appointment);
        await FillOptionsAsync(model, appointment.Pet!.OwnerId);
        ViewData["Appointment"] = appointment;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormModel model)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        model.AppointmentId = id;
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.UpdateAsync(id, model.ToRequest(), CurrentActor);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Randevu değiştirildi; yeniden onay bekliyor.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        await FillOptionsAsync(model, appointment.Pet!.OwnerId);
        ViewData["Appointment"] = appointment;
        return View(model);
    }

    /// <summary>Düzenleme formundaki hekim/saat listeleri için JSON (üye formundaki uç noktanın Admin karşılığı).</summary>
    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int serviceTypeId, DateOnly date, int? appointmentId)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(serviceTypeId, date, excludedAppointmentId: appointmentId);
        if (!result.Succeeded)
        {
            return Json(new SlotOptionsResponse(result.ErrorMessage, []));
        }

        return Json(new SlotOptionsResponse(
            result.Data!.Message,
            result.Data.Veterinarians
                .Select(v => new SlotOptionsVeterinarian(v.VeterinarianId, v.VeterinarianName, v.StartTimes.Select(t => t.ToString("HH:mm")).ToList()))
                .ToList()));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        return appointment is null ? NotFound() : View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _appointmentService.DeleteAsync(id, CurrentActor);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = "Randevu kalıcı olarak silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> ChangeStatusAsync(int id, AppointmentStatus status, string? reason, string successMessage)
    {
        var result = await _appointmentService.ChangeStatusAsync(id, status, CurrentActor, reason);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        SetResultMessage(result, successMessage);
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Hayvan listesi yalnızca randevunun sahibinin hayvanlarıdır; randevu başka üyeye aktarılamaz.</summary>
    private async Task FillOptionsAsync(AppointmentFormModel model, string ownerId)
    {
        var today = DateOnly.FromDateTime(Now);
        model.Pets = await _petService.GetByOwnerAsync(ownerId);
        model.Services = (await _serviceTypeService.GetAllAsync(activeOnly: true))
            .Where(s => s.Clinic?.IsActive == true)
            .ToList();
        model.MinDate = today;
        model.MaxDate = today.AddDays(IAppointmentService.MaxDaysAhead);
    }
}
