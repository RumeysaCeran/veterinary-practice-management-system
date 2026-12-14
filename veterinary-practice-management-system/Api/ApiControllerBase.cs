using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Api;

/// <summary>
/// REST API controller'larının temel sınıfı.
/// [ApiController]: model doğrulaması başarısızsa action çalışmadan otomatik 400 döner,
/// parametreler gövdeden/rotadan/sorgudan kendiliğinden okunur.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Servisin hata türünü HTTP durum koduna çevirir ve RFC 7807 "problem details" gövdesiyle döner.
    /// Validation 400, NotFound 404, Conflict 409, Forbidden 403.
    /// </summary>
    protected ActionResult ToProblem(ServiceResult result)
    {
        var status = result.ErrorType switch
        {
            ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
            ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
            ServiceErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(detail: result.ErrorMessage, statusCode: status);
    }

    /// <summary>
    /// Giriş yapan kullanıcıyı randevu servisinin anladığı "actor"a çevirir:
    /// Admin, hekim (hekim kaydıyla) veya hayvan sahibi.
    /// </summary>
    protected async Task<AppointmentActor> GetActorAsync()
    {
        var userId = HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>().GetUserId(User)!;

        if (User.IsInRole(RoleNames.Admin))
        {
            return AppointmentActor.Admin(userId);
        }

        if (User.IsInRole(RoleNames.Veterinarian))
        {
            var vet = await HttpContext.RequestServices.GetRequiredService<IVeterinarianService>().GetByUserIdAsync(userId);
            if (vet is not null)
            {
                return AppointmentActor.Veterinarian(userId, vet.Id);
            }
        }

        return AppointmentActor.Owner(userId);
    }
}
