using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Hekimlerin haftalık müsaitlik aralıklarının yönetimi.</summary>
public class AvailabilitiesController : AdminControllerBase
{
    private readonly IAvailabilityService _availabilityService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;

    public AvailabilitiesController(
        IAvailabilityService availabilityService,
        IVeterinarianService veterinarianService,
        IClinicService clinicService)
    {
        _availabilityService = availabilityService;
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
    }

    /// <summary>/Admin/Availabilities?veterinarianId=1</summary>
    public async Task<IActionResult> Index(int veterinarianId)
    {
        return await PageViewAsync(veterinarianId, new AvailabilityFormModel { VeterinarianId = veterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AvailabilityFormModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _availabilityService.CreateAsync(model.ToEntity());
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Müsaitlik aralığı eklendi.";
                return RedirectToAction(nameof(Index), new { veterinarianId = model.VeterinarianId });
            }

            if (result.ErrorType == ServiceErrorType.NotFound)
            {
                return NotFound();
            }

            AddServiceError(result);
        }

        // Hata varsa sayfa, girilen değerler ve mesajlarla yeniden gösterilir.
        return await PageViewAsync(model.VeterinarianId, model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var availability = await _availabilityService.GetByIdAsync(id);
        if (availability is null)
        {
            return NotFound();
        }

        ViewData["VeterinarianName"] = availability.Veterinarian?.FullName;
        return View(AvailabilityFormModel.FromEntity(availability));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AvailabilityFormModel model)
    {
        var availability = await _availabilityService.GetByIdAsync(id);
        if (availability is null)
        {
            return NotFound();
        }

        model.VeterinarianId = availability.VeterinarianId;

        if (ModelState.IsValid)
        {
            var result = await _availabilityService.UpdateAsync(model.ToEntity(id));
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Müsaitlik aralığı güncellendi.";
                return RedirectToAction(nameof(Index), new { veterinarianId = availability.VeterinarianId });
            }

            AddServiceError(result);
        }

        ViewData["VeterinarianName"] = availability.Veterinarian?.FullName;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var availability = await _availabilityService.GetByIdAsync(id);
        if (availability is null)
        {
            return NotFound();
        }

        SetResultMessage(await _availabilityService.DeleteAsync(id), "Müsaitlik aralığı silindi.");
        return RedirectToAction(nameof(Index), new { veterinarianId = availability.VeterinarianId });
    }

    private async Task<IActionResult> PageViewAsync(int veterinarianId, AvailabilityFormModel form)
    {
        var veterinarian = await _veterinarianService.GetByIdAsync(veterinarianId);
        if (veterinarian is null)
        {
            return NotFound();
        }

        var clinic = await _clinicService.GetByIdAsync(veterinarian.ClinicId);

        var model = new AvailabilityPageModel
        {
            Veterinarian = veterinarian,
            Availabilities = await _availabilityService.GetByVeterinarianAsync(veterinarianId),
            ClinicHours = clinic?.WorkingHours.ToList() ?? [],
            NewItem = form
        };

        return View(nameof(Index), model);
    }
}
