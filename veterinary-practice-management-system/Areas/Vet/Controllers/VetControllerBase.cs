using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Vet.Controllers;

/// <summary>
/// Hekim panelindeki tüm controller'ların temel sınıfı.
/// Yalnızca Veteriner rolüne açıktır. Her istekten önce giriş yapan kullanıcının hekim kaydı
/// bulunur; kayıt yoksa veya pasifse panel açılmaz.
/// </summary>
[Area("Vet")]
[Authorize(Roles = RoleNames.Veterinarian)]
public abstract class VetControllerBase : Controller
{
    /// <summary>Giriş yapan hekim. Action'lar çalışırken her zaman doludur.</summary>
    protected Veterinarian CurrentVeterinarian { get; private set; } = null!;

    /// <summary>Randevu servisine "bu işlemi şu hekim yapıyor" bilgisini verir.</summary>
    protected AppointmentActor CurrentActor =>
        AppointmentActor.Veterinarian(CurrentVeterinarian.UserId!, CurrentVeterinarian.Id);

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = HttpContext.RequestServices;
        var userId = services.GetRequiredService<UserManager<ApplicationUser>>().GetUserId(User);
        var veterinarian = userId is null
            ? null
            : await services.GetRequiredService<IVeterinarianService>().GetByUserIdAsync(userId);

        if (veterinarian is null || !veterinarian.IsActive)
        {
            // Pasif hekim veya hekim kaydına bağlı olmayan Veteriner hesabı paneli kullanamaz.
            var inactive = View("Inactive");
            inactive.StatusCode = StatusCodes.Status403Forbidden;
            context.Result = inactive;
            return;
        }

        CurrentVeterinarian = veterinarian;
        await next();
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
