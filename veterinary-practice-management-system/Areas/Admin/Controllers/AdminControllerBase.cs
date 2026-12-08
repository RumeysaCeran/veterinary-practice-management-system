using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Controllers;

/// <summary>
/// Admin panelindeki tüm controller'ların temel sınıfı.
/// Yetki kuralı burada bir kez yazılır; türeyen her controller yalnızca Admin rolüne açılır.
/// </summary>
[Area("Admin")]
[Authorize(Roles = RoleNames.Admin)]
public abstract class AdminControllerBase : Controller
{
}
