using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Tüm aşı kayıtlarının yönetimi (hayvanın Admin sayfasından açılır).</summary>
public class VaccinationsController : AdminControllerBase
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IVeterinarianService _veterinarianService;

    public VaccinationsController(IVaccinationService vaccinationService, IPetService petService, IVeterinarianService veterinarianService)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _veterinarianService = veterinarianService;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _petService.GetByIdAsync(petId);
        if (pet is null)
        {
            return NotFound();
        }

        return await FormViewAsync(new AdminVaccinationFormModel { PetId = pet.Id, PetName = pet.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminVaccinationFormModel model)
    {
        var pet = await _petService.GetByIdAsync(model.PetId);
        if (pet is null)
        {
            return NotFound();
        }

        model.PetName = pet.Name;
        if (ModelState.IsValid)
        {
            var result = await _vaccinationService.CreateByAdminAsync(model.ToAdminEntity());
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Aşı kaydı eklendi.";
                return RedirectToAction("Details", "Pets", new { id = pet.Id });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        return await FormViewAsync(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        return vaccination is null ? NotFound() : await FormViewAsync(AdminVaccinationFormModel.FromVaccination(vaccination));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminVaccinationFormModel model)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        if (vaccination is null)
        {
            return NotFound();
        }

        // Kayıt başka bir hayvana taşınamaz.
        model.PetId = vaccination.PetId;
        model.PetName = vaccination.Pet!.Name;
        if (ModelState.IsValid)
        {
            var result = await _vaccinationService.UpdateByAdminAsync(model.ToAdminEntity(id));
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
                return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        return await FormViewAsync(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vaccinationService.DeleteByAdminAsync(id);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = result.Data!.PetId });
    }

    private async Task<IActionResult> FormViewAsync(AdminVaccinationFormModel model)
    {
        model.Veterinarians = await _veterinarianService.GetAllAsync();
        return View(model);
    }
}
