using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Vet.Controllers;

/// <summary>
/// Hekimin aşı kaydı girmesi. Hekim yalnızca kendi hastasına (kendisinden randevusu olan hayvana)
/// aşı ekleyebilir ve yalnızca kendi girdiği kayıtları değiştirebilir.
/// </summary>
public class VaccinationsController : VetControllerBase
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IAppointmentService _appointmentService;

    public VaccinationsController(IVaccinationService vaccinationService, IAppointmentService appointmentService)
    {
        _vaccinationService = vaccinationService;
        _appointmentService = appointmentService;
    }

    /// <summary>/Vet/Vaccinations/Create?appointmentId=5 (randevu sayfasından açılır)</summary>
    [HttpGet]
    public async Task<IActionResult> Create(int appointmentId)
    {
        var appointment = await _appointmentService.GetByIdAsync(appointmentId, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        ViewData["AppointmentId"] = appointmentId;
        return View(new VaccinationFormModel
        {
            PetId = appointment.PetId,
            PetName = appointment.Pet!.Name,
            AdministeredDate = DateOnly.FromDateTime(appointment.StartTime)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int appointmentId, VaccinationFormModel model)
    {
        var appointment = await _appointmentService.GetByIdAsync(appointmentId, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        // Hayvan formdan değil, hekimin kendi randevusundan alınır.
        model.PetId = appointment.PetId;
        model.PetName = appointment.Pet!.Name;

        if (ModelState.IsValid)
        {
            var result = await _vaccinationService.CreateByVeterinarianAsync(model.ToEntity(), CurrentVeterinarian.Id);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Aşı kaydı eklendi.";
                return RedirectToAction("Details", "Appointments", new { id = appointmentId });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        ViewData["AppointmentId"] = appointmentId;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, int appointmentId)
    {
        var vaccination = await _vaccinationService.GetForVeterinarianAsync(id, CurrentVeterinarian.Id);
        if (vaccination is null)
        {
            return NotFound();
        }

        ViewData["AppointmentId"] = appointmentId;
        return View(VaccinationFormModel.FromEntity(vaccination));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, int appointmentId, VaccinationFormModel model)
    {
        var vaccination = await _vaccinationService.GetForVeterinarianAsync(id, CurrentVeterinarian.Id);
        if (vaccination is null)
        {
            return NotFound();
        }

        model.PetId = vaccination.PetId;
        model.PetName = vaccination.Pet!.Name;

        if (ModelState.IsValid)
        {
            var result = await _vaccinationService.UpdateByVeterinarianAsync(model.ToEntity(id), CurrentVeterinarian.Id);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
                return RedirectToAction("Details", "Appointments", new { id = appointmentId });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        ViewData["AppointmentId"] = appointmentId;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int appointmentId)
    {
        var result = await _vaccinationService.DeleteByVeterinarianAsync(id, CurrentVeterinarian.Id);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        SetResultMessage(result, "Aşı kaydı silindi.");
        return RedirectToAction("Details", "Appointments", new { id = appointmentId });
    }
}
