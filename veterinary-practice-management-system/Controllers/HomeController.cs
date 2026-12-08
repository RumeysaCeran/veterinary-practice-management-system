using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Controllers;

/// <summary>Herkese açık sayfalar: ana sayfa, gizlilik ve hata.</summary>
public class HomeController : Controller
{
    private readonly IClinicService _clinicService;

    public HomeController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeIndexViewModel
        {
            Clinics = await _clinicService.GetAllAsync(activeOnly: true),
            Today = DateOnly.FromDateTime(DateTime.Today)
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
