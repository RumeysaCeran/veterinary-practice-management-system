using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Controllers;

/// <summary>Üyenin aşı takvimi ve kendi girdiği aşı kayıtları.</summary>
[Authorize(Roles = RoleNames.Member)]
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly UserManager<ApplicationUser> _userManager;

    public VaccinationsController(
        IVaccinationService vaccinationService,
        IPetService petService,
        UserManager<ApplicationUser> userManager)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;

    /// <summary>Tüm hayvanların geciken ve yaklaşan aşıları.</summary>
    public async Task<IActionResult> Index()
    {
        return View(await _vaccinationService.GetSchedulesForOwnerAsync(CurrentUserId));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _petService.GetForOwnerAsync(petId, CurrentUserId);
        if (pet is null)
        {
            return NotFound();
        }

        return View(new VaccinationFormModel { PetId = pet.Id, PetName = pet.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormModel model)
    {
        var pet = await _petService.GetForOwnerAsync(model.PetId, CurrentUserId);
        if (pet is null)
        {
            return NotFound();
        }

        model.PetName = pet.Name;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _vaccinationService.CreateAsync(model.ToEntity(), CurrentUserId);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = pet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vaccination = await _vaccinationService.GetForOwnerAsync(id, CurrentUserId);
        if (vaccination is null)
        {
            return NotFound();
        }

        if (vaccination.VeterinarianId is not null)
        {
            return RedirectWithVetRecordMessage(vaccination.PetId);
        }

        return View(VaccinationFormModel.FromEntity(vaccination));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormModel model)
    {
        var vaccination = await _vaccinationService.GetForOwnerAsync(id, CurrentUserId);
        if (vaccination is null)
        {
            return NotFound();
        }

        // Hayvan formdan değil kayıttan alınır.
        model.PetId = vaccination.PetId;
        model.PetName = vaccination.Pet!.Name;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _vaccinationService.UpdateAsync(model.ToEntity(id), CurrentUserId);
        if (result.ErrorType == ServiceErrorType.Forbidden)
        {
            return RedirectWithVetRecordMessage(vaccination.PetId);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vaccination = await _vaccinationService.GetForOwnerAsync(id, CurrentUserId);
        if (vaccination is null)
        {
            return NotFound();
        }

        return vaccination.VeterinarianId is null ? View(vaccination) : RedirectWithVetRecordMessage(vaccination.PetId);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _vaccinationService.DeleteAsync(id, CurrentUserId);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = result.Data!.PetId });
    }

    private IActionResult RedirectWithVetRecordMessage(int petId)
    {
        TempData["ErrorMessage"] = "Hekimin girdiği aşı kayıtları yalnızca hekim tarafından değiştirilebilir.";
        return RedirectToAction("Details", "Pets", new { id = petId });
    }
}
