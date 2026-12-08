using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Hekim uzmanlık alanlarının yönetimi.</summary>
public class SpecialtiesController : AdminControllerBase
{
    private readonly ISpecialtyService _specialtyService;

    public SpecialtiesController(ISpecialtyService specialtyService)
    {
        _specialtyService = specialtyService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _specialtyService.GetAllAsync());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new SpecialtyFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialtyFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _specialtyService.CreateAsync(model.ToEntity());
        if (!result.Succeeded)
        {
            AddServiceError(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await _specialtyService.GetByIdAsync(id);
        return specialty is null ? NotFound() : View(SpecialtyFormModel.FromEntity(specialty));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SpecialtyFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _specialtyService.UpdateAsync(model.ToEntity(id));
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddServiceError(result);
            return View(model);
        }

        TempData["SuccessMessage"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var specialty = await _specialtyService.GetByIdAsync(id);
        return specialty is null ? NotFound() : View(specialty);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        SetResultMessage(await _specialtyService.DeleteAsync(id), "Uzmanlık alanı silindi.");
        return RedirectToAction(nameof(Index));
    }
}
