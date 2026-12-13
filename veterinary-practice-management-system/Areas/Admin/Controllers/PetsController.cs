using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Tüm üyelerin evcil hayvanlarının yönetimi. Hayvanı üye ekler; Admin görür, düzenler ve siler.</summary>
public class PetsController : AdminControllerBase
{
    private readonly IPetService _petService;
    private readonly IPetPhotoStorage _photoStorage;

    public PetsController(IPetService petService, IPetPhotoStorage photoStorage)
    {
        _petService = petService;
        _photoStorage = photoStorage;
    }

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        return View(await _petService.GetAllAsync(search));
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        ViewData["OwnerName"] = pet.Owner?.FullName;
        return View(PetFormModel.FromEntity(pet));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormModel model)
    {
        var existing = await _petService.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        ViewData["OwnerName"] = existing.Owner?.FullName;
        model.CurrentPhotoPath = existing.PhotoPath;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Fotoğraf akışı üye sayfasıyla aynıdır: yeni dosya kaydedilir, başarısız kayıtta silinir,
        // başarılı kayıtta eski dosya silinir.
        var photoPath = model.RemovePhoto ? null : existing.PhotoPath;
        string? uploadedPath = null;
        if (model.Photo is not null)
        {
            var saved = await _photoStorage.SaveAsync(model.Photo);
            if (!saved.Succeeded)
            {
                ModelState.AddModelError(nameof(model.Photo), saved.ErrorMessage!);
                return View(model);
            }

            uploadedPath = saved.RelativePath;
            photoPath = uploadedPath;
        }

        var result = await _petService.UpdateByAdminAsync(model.ToEntity(id, photoPath));
        if (!result.Succeeded)
        {
            _photoStorage.Delete(uploadedPath);
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        if (existing.PhotoPath != photoPath)
        {
            _photoStorage.Delete(existing.PhotoPath);
        }

        TempData["SuccessMessage"] = "Hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _petService.DeleteByAdminAsync(id);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        _photoStorage.Delete(result.Data!.PhotoPath);
        TempData["SuccessMessage"] = $"{result.Data.Name} kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
