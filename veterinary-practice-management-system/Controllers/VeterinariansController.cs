using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Controllers;

/// <summary>Herkese açık hekim listesi: uzmanlık alanları ve verdikleri hizmetler.</summary>
public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _veterinarianService;

    public VeterinariansController(IVeterinarianService veterinarianService)
    {
        _veterinarianService = veterinarianService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _veterinarianService.GetAllAsync(activeOnly: true));
    }
}
