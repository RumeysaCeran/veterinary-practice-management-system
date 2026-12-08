using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Klinik ve çalışma saati yönetimi.</summary>
public class ClinicsController : AdminControllerBase
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _clinicService.GetAllAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _clinicService.CreateAsync(model.ToEntity());
        if (!result.Succeeded)
        {
            AddServiceError(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik eklendi. Şimdi çalışma saatlerini kontrol edin.";
        return RedirectToAction(nameof(WorkingHours), new { id = result.Data!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        return clinic is null ? NotFound() : View(ClinicFormModel.FromEntity(clinic));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _clinicService.UpdateAsync(model.ToEntity(id));
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddServiceError(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> WorkingHours(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        ViewData["ClinicName"] = clinic.Name;
        return View(WorkingHoursFormModel.FromEntities(clinic.WorkingHours));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WorkingHours(int id, WorkingHoursFormModel model)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await _clinicService.UpdateWorkingHoursAsync(id, model.ToEntities());
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Çalışma saatleri güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            AddServiceError(result);
        }

        ViewData["ClinicName"] = clinic.Name;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        SetResultMessage(await _clinicService.DeleteAsync(id), "Klinik silindi.");
        return RedirectToAction(nameof(Index));
    }
}
