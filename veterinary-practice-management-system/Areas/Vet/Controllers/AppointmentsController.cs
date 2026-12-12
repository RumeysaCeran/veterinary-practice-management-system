using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Vet.Models;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Vet.Controllers;

/// <summary>
/// Hekimin kendi randevuları: onaylama, reddetme, tamamlama ve muayene notu.
/// Başka hekimin randevusu servis tarafından "bulunamadı" sayılır (404).
/// </summary>
public class AppointmentsController : VetControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IVaccinationService _vaccinationService;
    private readonly TimeProvider _timeProvider;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IVaccinationService vaccinationService,
        TimeProvider timeProvider)
    {
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _timeProvider = timeProvider;
    }

    /// <summary>/Vet/Appointments?status=Pending&amp;from=2026-12-14&amp;to=2026-12-20</summary>
    public async Task<IActionResult> Index(AppointmentStatus? status, DateOnly? from, DateOnly? to)
    {
        var appointments = await _appointmentService.GetForVeterinarianAsync(CurrentVeterinarian.Id, status, from, to);
        return View(new VetAppointmentListViewModel
        {
            Status = status,
            From = from,
            To = to,
            Appointments = appointments
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        return View(new VetAppointmentDetailsViewModel
        {
            Appointment = appointment,
            Vaccinations = await _vaccinationService.GetScheduleForVeterinarianAsync(appointment.PetId, CurrentVeterinarian.Id),
            Now = _timeProvider.GetLocalNow().DateTime
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ChangeStatusAsync(id, AppointmentStatus.Approved, CurrentActor);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        SetResultMessage(result, "Randevu onaylandı.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Reject(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        ViewData["Appointment"] = appointment;
        return View(new RejectFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, RejectFormModel model)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _appointmentService.ChangeStatusAsync(id, AppointmentStatus.Rejected, CurrentActor, model.Reason);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Randevu reddedildi; gerekçe hayvan sahibine gösterilecek.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        ViewData["Appointment"] = appointment;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var result = await _appointmentService.ChangeStatusAsync(id, AppointmentStatus.Completed, CurrentActor);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        // Tamamlanan randevunun ardından doğrudan muayene notu formu açılır.
        TempData["SuccessMessage"] = "Randevu tamamlandı. Muayene notunu girebilirsiniz.";
        return RedirectToAction(nameof(Note), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Note(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        if (appointment.Status != AppointmentStatus.Completed)
        {
            TempData["ErrorMessage"] = "Muayene notu yalnızca tamamlanan randevular için girilebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        ViewData["Appointment"] = appointment;
        return View(ExaminationNoteFormModel.FromEntity(appointment.ExaminationNote));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Note(int id, ExaminationNoteFormModel model)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _appointmentService.SaveExaminationNoteAsync(id, model.ToEntity(), CurrentActor);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Muayene notu kaydedildi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        ViewData["Appointment"] = appointment;
        return View(model);
    }
}
