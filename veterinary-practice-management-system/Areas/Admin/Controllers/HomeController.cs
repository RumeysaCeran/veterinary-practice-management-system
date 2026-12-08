using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Areas.Admin.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>Admin panelinin giriş sayfası.</summary>
public class HomeController : AdminControllerBase
{
    private readonly IClinicService _clinicService;
    private readonly IServiceTypeService _serviceTypeService;
    private readonly ISpecialtyService _specialtyService;

    public HomeController(
        IClinicService clinicService,
        IServiceTypeService serviceTypeService,
        ISpecialtyService specialtyService)
    {
        _clinicService = clinicService;
        _serviceTypeService = serviceTypeService;
        _specialtyService = specialtyService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();

        var model = new AdminHomeViewModel
        {
            ClinicCount = clinics.Count,
            VeterinarianCount = clinics.Sum(c => c.Veterinarians.Count),
            ServiceTypeCount = (await _serviceTypeService.GetAllAsync()).Count,
            SpecialtyCount = (await _specialtyService.GetAllAsync()).Count
        };

        return View(model);
    }
}
