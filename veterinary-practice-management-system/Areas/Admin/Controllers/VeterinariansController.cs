using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Veteriner hekimlerin ve giriş hesaplarının yönetimi.</summary>
public class VeterinariansController : AdminControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;
    private readonly ISpecialtyService _specialtyService;
    private readonly IServiceTypeService _serviceTypeService;

    public VeterinariansController(
        IVeterinarianService veterinarianService,
        IClinicService clinicService,
        ISpecialtyService specialtyService,
        IServiceTypeService serviceTypeService)
    {
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
        _specialtyService = specialtyService;
        _serviceTypeService = serviceTypeService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _veterinarianService.GetAllAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var veterinarian = await _veterinarianService.GetByIdAsync(id);
        return veterinarian is null ? NotFound() : View(veterinarian);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var clinics = await _clinicService.GetAllAsync();
        var model = new VeterinarianCreateModel
        {
            // Tek klinik varsa önceden seçili gelsin.
            ClinicId = clinics.Count == 1 ? clinics[0].Id : null
        };
        return await FormViewAsync(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateModel model)
    {
        if (!ModelState.IsValid)
        {
            return await FormViewAsync(model);
        }

        var result = await _veterinarianService.CreateAsync(
            model.ToEntity(),
            model.SpecialtyIds,
            model.ServiceTypeIds,
            model.Email,
            model.Password);

        if (!result.Succeeded)
        {
            AddServiceError(result);
            return await FormViewAsync(model);
        }

        TempData["SuccessMessage"] = "Hekim ve giriş hesabı oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veterinarian = await _veterinarianService.GetByIdAsync(id);
        return veterinarian is null ? NotFound() : await FormViewAsync(VeterinarianEditModel.FromEntity(veterinarian));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditModel model)
    {
        var veterinarian = await _veterinarianService.GetByIdAsync(id);
        if (veterinarian is null)
        {
            return NotFound();
        }

        model.AccountEmail = veterinarian.User?.Email;

        if (!ModelState.IsValid)
        {
            return await FormViewAsync(model);
        }

        var result = await _veterinarianService.UpdateAsync(
            model.ToEntity(id),
            model.SpecialtyIds,
            model.ServiceTypeIds,
            model.NewPassword);

        if (!result.Succeeded)
        {
            AddServiceError(result);
            return await FormViewAsync(model);
        }

        TempData["SuccessMessage"] = string.IsNullOrEmpty(model.NewPassword)
            ? "Hekim güncellendi."
            : "Hekim güncellendi ve şifresi değiştirildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var veterinarian = await _veterinarianService.GetByIdAsync(id);
        return veterinarian is null ? NotFound() : View(veterinarian);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        SetResultMessage(await _veterinarianService.DeleteAsync(id), "Hekim ve giriş hesabı silindi.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Seçenek listelerini doldurup çağıran action'ın (Create veya Edit) view'ını döndürür.</summary>
    private async Task<IActionResult> FormViewAsync(VeterinarianFormModel model)
    {
        model.Clinics = await _clinicService.GetAllAsync();
        model.Specialties = await _specialtyService.GetAllAsync();
        model.ServiceTypes = await _serviceTypeService.GetAllAsync();
        return View(model);
    }
}
