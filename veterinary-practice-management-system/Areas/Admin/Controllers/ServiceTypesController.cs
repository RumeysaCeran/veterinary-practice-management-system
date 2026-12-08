using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Kliniklerin sunduğu hizmetlerin yönetimi.</summary>
public class ServiceTypesController : AdminControllerBase
{
    private readonly IServiceTypeService _serviceTypeService;
    private readonly IClinicService _clinicService;

    public ServiceTypesController(IServiceTypeService serviceTypeService, IClinicService clinicService)
    {
        _serviceTypeService = serviceTypeService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        ViewData["Clinics"] = await GetClinicOptionsAsync(clinicId);
        return View(await _serviceTypeService.GetAllAsync(clinicId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var service = await _serviceTypeService.GetByIdAsync(id);
        return service is null ? NotFound() : View(service);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? clinicId)
    {
        return await FormViewAsync(new ServiceTypeFormModel { ClinicId = clinicId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceTypeFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return await FormViewAsync(model);
        }

        var result = await _serviceTypeService.CreateAsync(model.ToEntity());
        if (!result.Succeeded)
        {
            AddServiceError(result);
            return await FormViewAsync(model);
        }

        TempData["SuccessMessage"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceTypeService.GetByIdAsync(id);
        return service is null ? NotFound() : await FormViewAsync(ServiceTypeFormModel.FromEntity(service));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceTypeFormModel model)
    {
        if (await _serviceTypeService.GetByIdAsync(id) is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return await FormViewAsync(model);
        }

        var result = await _serviceTypeService.UpdateAsync(model.ToEntity(id));
        if (!result.Succeeded)
        {
            AddServiceError(result);
            return await FormViewAsync(model);
        }

        TempData["SuccessMessage"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _serviceTypeService.GetByIdAsync(id);
        return service is null ? NotFound() : View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        SetResultMessage(await _serviceTypeService.DeleteAsync(id), "Hizmet silindi.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Klinik listesini doldurup çağıran action'ın (Create veya Edit) view'ını döndürür.</summary>
    private async Task<IActionResult> FormViewAsync(ServiceTypeFormModel model)
    {
        model.Clinics = await GetClinicOptionsAsync(model.ClinicId);
        return View(model);
    }

    private async Task<SelectList> GetClinicOptionsAsync(int? selectedId)
    {
        var clinics = await _clinicService.GetAllAsync();
        return new SelectList(clinics, "Id", "Name", selectedId);
    }
}
