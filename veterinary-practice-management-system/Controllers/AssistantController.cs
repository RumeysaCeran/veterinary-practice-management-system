using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Controllers;

/// <summary>Üyenin yapay zeka asistanı (MCP) erişim anahtarını oluşturduğu ve iptal ettiği sayfa.</summary>
[Authorize(Roles = RoleNames.Member)]
public class AssistantController : Controller
{
    private readonly IMcpTokenService _tokenService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AssistantController(IMcpTokenService tokenService, UserManager<ApplicationUser> userManager)
    {
        _tokenService = tokenService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        // Yeni anahtar yalnızca oluşturulduktan sonraki ilk açılışta gösterilir (TempData okununca silinir).
        var newToken = TempData["NewMcpToken"] as string;
        return View(await BuildModelAsync(newToken));
    }

    /// <summary>
    /// Yeni anahtar üretir ve Index'e yönlendirir (Post/Redirect/Get: sayfa yenilenince yeni anahtar üretilmez).
    /// TempData çerezi Data Protection ile şifrelenir ve bir kez okunduktan sonra silinir.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create()
    {
        TempData["NewMcpToken"] = await _tokenService.CreateAsync(CurrentUserId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke()
    {
        await _tokenService.RevokeAsync(CurrentUserId);
        TempData["SuccessMessage"] = "Erişim anahtarı iptal edildi. Asistan artık hesabınıza bağlanamaz.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<AssistantViewModel> BuildModelAsync(string? newToken) => new()
    {
        McpUrl = $"{Request.Scheme}://{Request.Host}/mcp",
        TokenCreatedAt = await _tokenService.GetCreatedAtAsync(CurrentUserId),
        NewToken = newToken
    };
}
