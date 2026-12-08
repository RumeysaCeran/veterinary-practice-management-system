using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>
/// Admin panelindeki tüm controller'ların temel sınıfı.
/// Yetki kuralı burada bir kez yazılır; türeyen her controller yalnızca Admin rolüne açılır.
/// </summary>
[Area("Admin")]
[Authorize(Roles = RoleNames.Admin)]
public abstract class AdminControllerBase : Controller
{
    /// <summary>Servisin döndürdüğü iş kuralı hatasını formun üstünde gösterir.</summary>
    protected void AddServiceError(ServiceResult result)
    {
        ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "İşlem tamamlanamadı.");
    }

    /// <summary>İşlemin sonucunu, yönlendirilen sayfada gösterilecek mesaja çevirir.</summary>
    protected void SetResultMessage(ServiceResult result, string successMessage)
    {
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = successMessage;
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
    }
}
