using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Controllers;

/// <summary>
/// Üyenin kendi evcil hayvanları. Her işlemde giriş yapan kullanıcının kimliği servise verilir;
/// adres çubuğunda başka bir id yazılsa bile başkasının hayvanı açılamaz (404).
/// </summary>
[Authorize(Roles = RoleNames.Member)]
public class PetsController : Controller
{
    private readonly IPetService _petService;
    private readonly IPetPhotoStorage _photoStorage;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(IPetService petService, IPetPhotoStorage photoStorage, UserManager<ApplicationUser> userManager)
    {
        _petService = petService;
        _photoStorage = photoStorage;
        _userManager = userManager;
    }

    /// <summary>Giriş yapan kullanıcının Id'si. [Authorize] olduğu için her zaman doludur.</summary>
    private string CurrentUserId => _userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        return View(await _petService.GetByOwnerAsync(CurrentUserId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetForOwnerAsync(id, CurrentUserId);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? photoPath = null;
        if (model.Photo is not null)
        {
            var saved = await _photoStorage.SaveAsync(model.Photo);
            if (!saved.Succeeded)
            {
                ModelState.AddModelError(nameof(model.Photo), saved.ErrorMessage!);
                return View(model);
            }

            photoPath = saved.RelativePath;
        }

        var result = await _petService.CreateAsync(model.ToEntity(0, photoPath), CurrentUserId);
        if (!result.Succeeded)
        {
            // Kayıt oluşmadıysa yüklenen fotoğraf da silinir; sahipsiz dosya kalmaz.
            _photoStorage.Delete(photoPath);
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"{result.Data!.Name} kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = result.Data.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetForOwnerAsync(id, CurrentUserId);
        return pet is null ? NotFound() : View(PetFormModel.FromEntity(pet));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormModel model)
    {
        var existing = await _petService.GetForOwnerAsync(id, CurrentUserId);
        if (existing is null)
        {
            return NotFound();
        }

        model.CurrentPhotoPath = existing.PhotoPath;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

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

        var result = await _petService.UpdateAsync(model.ToEntity(id, photoPath), CurrentUserId);
        if (!result.Succeeded)
        {
            _photoStorage.Delete(uploadedPath);
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        // Eski fotoğraf değiştiyse veya kaldırıldıysa dosyası silinir.
        if (existing.PhotoPath != photoPath)
        {
            _photoStorage.Delete(existing.PhotoPath);
        }

        TempData["SuccessMessage"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetForOwnerAsync(id, CurrentUserId);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _petService.DeleteAsync(id, CurrentUserId);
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
